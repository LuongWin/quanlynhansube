<# .SYNOPSIS Thử luồng Nghỉ phép–Thông báo với PENDING, mất xác nhận và phục hồi trên Docker phát triển. #>
[CmdletBinding()]
param([switch]$ThuNgatPhuThuoc)
$ErrorActionPreference='Stop'
if(-not $ThuNgatPhuThuoc){throw 'Chỉ chạy riêng trên môi trường phát triển với -ThuNgatPhuThuoc. Bộ thử tạm ngắt Thông báo/RabbitMQ và binding xác nhận.'}
$goc=Split-Path -Parent $PSScriptRoot
Set-Location $goc
$fixture=Get-Content -Raw KiemTraChay/ThongBaoLocal.json|ConvertFrom-Json
$compose=@('--env-file','.env.bon-service','-f','docker-compose.yml','-f','docker-compose.bon-service.yml')
$ketQua=[Collections.Generic.List[object]]::new()
$soLieu=[Collections.Generic.List[object]]::new()
$cacDon=[Collections.Generic.List[string]]::new()
$binding=$null
$duongBinding='bindings/%2F/e/NhanSuMoi.HopDong%3AThongBaoDonTuDaLuuEvent/e/nhansu-moi-nghiphep-xacnhan-thongbao'

function KiemTra {
    <# .SYNOPSIS Ghi bằng chứng không chứa phiên đăng nhập và dừng ngay nếu sai. #>
    param([string]$ten,[bool]$dat)
    $ketQua.Add(@{Ten=$ten;Dat=$dat});Write-Host "$(if($dat){'DAT'}else{'LOI'}) $ten"
    if(-not $dat){throw "Không đạt: $ten"}
}
function GoiApi {
    <# .SYNOPSIS Đo thời gian và trạng thái HTTP qua Gateway, không ghi token hoặc mật khẩu. #>
    param([string]$path,[string]$method='GET',$body=$null,[string]$token=$fixture.tokenNhanVien,[string]$khoa='')
    $p=@{Uri="http://localhost:5214/api/$path";Method=$method;Headers=@{};SkipHttpErrorCheck=$true;TimeoutSec=20}
    if($token){$p.Headers.Authorization="Bearer $token"};if($khoa){$p.Headers['Idempotency-Key']=$khoa}
    if($null -ne $body){$p.ContentType='application/json';$p.Body=[Text.Encoding]::UTF8.GetBytes(($body|ConvertTo-Json -Depth 12))}
    $dongHo=[Diagnostics.Stopwatch]::StartNew();$r=Invoke-WebRequest @p;$dongHo.Stop()
    $soLieu.Add(@{DuongDan=$path;PhuongThuc=$method;Http=[int]$r.StatusCode;MiliGiay=$dongHo.ElapsedMilliseconds})
    return @{Ma=[int]$r.StatusCode;DuLieu=$(if($r.Content){$r.Content|ConvertFrom-Json});Location=$r.Headers.Location}
}
function GoiSql {
    <# .SYNOPSIS Đọc số đếm fixture theo GUID đã xác thực, không sửa database. #>
    param([string]$sql)
    $r="SET NOCOUNT ON; $sql"|docker compose exec -T sqlserver sh -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -W -h -1'
    if($LASTEXITCODE -ne 0){throw 'Không đọc được số liệu SQL'}
    return [int](($r|Where-Object {$_ -match '^\d+$'})|Select-Object -Last 1)
}
function GoiRabbit {
    <# .SYNOPSIS Điều khiển binding thử lỗi riêng của luồng xác nhận, không in khóa quản trị. #>
    param([string]$path,[string]$method='GET',$body=$null)
    $c=@{};foreach($d in Get-Content .env){if($d -match '^([^#=]+)=(.*)$'){$c[$Matches[1]]=$Matches[2]}}
    $k=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes('nhansu:'+$c.MAT_KHAU_RABBITMQ))
    $p=@{Uri="http://127.0.0.1:15674/api/$path";Method=$method;Headers=@{Authorization="Basic $k"};TimeoutSec=10}
    if($null -ne $body){$p.ContentType='application/json';$p.Body=$body|ConvertTo-Json -Depth 15 -Compress}
    return Invoke-RestMethod @p
}
function DoiService {
    <# .SYNOPSIS Đợi API khôi phục sau thử lỗi, tránh chỉ dựa vào lệnh start. #>
    param([string]$ten)
    for($i=0;$i -lt 30;$i++){
        try{if((Invoke-WebRequest "http://localhost:5214/health/$ten" -TimeoutSec 8).StatusCode -eq 200){return}}catch{}
        Start-Sleep -Seconds 1
    };throw "Service $ten chưa phục hồi"
}
function TaoDon {
    <# .SYNOPSIS Nộp một đơn có khóa riêng và lưu ID để theo dõi dữ liệu thử. #>
    param([string]$khoa=[guid]::NewGuid().ToString())
    $r=GoiApi 'don-tu/tao-moi' POST $fixture.noiDungDon -khoa $khoa
    KiemTra 'Nop don duoc luu HTTP 200' ($r.Ma -eq 200)
    $id=[guid]::Parse($r.DuLieu.id).ToString();$cacDon.Add($id)
    return $id
}
function LayTienTrinh {
    <# .SYNOPSIS Lấy tiến trình theo ID đơn, không suy đoán từ trạng thái hàng đợi. #>
    param([string]$id)
    $r=GoiApi "don-tu/$id/tien-trinh-thong-bao"
    if($r.Ma -ne 200){throw "Không đọc được tiến trình: $($r.Ma)"}
    return @($r.DuLieu)
}
function DoiHoanTat {
    <# .SYNOPSIS Chờ toàn bộ bước của đơn có xác nhận và mã thông báo bền. #>
    param([string]$id,[int]$soBuoc=1)
    for($i=0;$i -lt 40;$i++){
        $ds=@(LayTienTrinh $id)
        if($ds.Count -eq $soBuoc -and @($ds|Where-Object {$_.trangThai -ne 'COMPLETED' -or -not $_.thongBaoId}).Count -eq 0){return $ds}
        Start-Sleep -Seconds 1
    };throw "Tiến trình $id chưa hoàn tất"
}
function DemTin {
    <# .SYNOPSIS Đếm thông báo của đúng đơn đang thử. #>
    param([string]$id)
    $id=[guid]::Parse($id).ToString()
    return GoiSql "SELECT COUNT(*) FROM NhanSuMoiThongBao.dbo.ThongBao WHERE TaiNguyenId='$id';"
}

try {
    foreach($vaiTro in @('NhanVien','QuanLy')){
        $r=GoiApi 'xac-thuc/dang-nhap' POST @{tenDangNhap=$fixture.PSObject.Properties["ten$vaiTro"].Value;matKhau=$fixture.matKhauThu} -token ''
        KiemTra "Dang nhap moi $vaiTro" ($r.Ma -eq 200)
        $fixture.PSObject.Properties["token$vaiTro"].Value=$r.DuLieu.accessToken
    }
    $id=TaoDon
    $t=@(DoiHoanTat $id)[0]
    KiemTra 'Luong binh thuong hoan tat kem ID thong bao va ngay xac nhan' ($t.ngayHoanTat -and $t.thongBaoId -and (DemTin $id) -eq 1)
    KiemTra 'Trang thai API khong lo snapshot su kien' (-not ($t.PSObject.Properties.Name -contains 'noiDungSuKien'))
    KiemTra 'Chua dang nhap khong doc tien trinh' ((GoiApi "don-tu/$id/tien-trinh-thong-bao" -token '').Ma -eq 401)
    KiemTra 'Nguoi ngoai khong doc tien trinh' ((GoiApi "don-tu/$id/tien-trinh-thong-bao" -token $fixture.tokenKhac).Ma -eq 403)
    KiemTra 'Nguoi ngoai khong thu lai' ((GoiApi "don-tu/$id/tien-trinh-thong-bao/$($t.maSuKien)/thu-lai" POST @{} -token $fixture.tokenKhac).Ma -eq 403)
    KiemTra 'Nguoi duyet doc duoc tien trinh' ((GoiApi "don-tu/$id/tien-trinh-thong-bao" -token $fixture.tokenQuanLy).Ma -eq 200)
    $lap=GoiApi "don-tu/$id/tien-trinh-thong-bao/$($t.maSuKien)/thu-lai" POST @{}
    KiemTra 'Thu lai buoc da xong tra 200 va giu ket qua' ($lap.Ma -eq 200 -and $lap.DuLieu.ngayHoanTat -eq $t.ngayHoanTat -and $lap.DuLieu.soLanGui -eq 1)
    KiemTra 'Don khong ton tai tra 404' ((GoiApi "don-tu/$([guid]::NewGuid())/tien-trinh-thong-bao").Ma -eq 404)
    KiemTra 'Ma buoc khong thuoc don tra 404' ((GoiApi "don-tu/$id/tien-trinh-thong-bao/$([guid]::NewGuid())/thu-lai" POST @{}).Ma -eq 404)

    try {
        docker compose @compose stop thongbao|Out-Null
        $khoa=[guid]::NewGuid().ToString();$idCho=TaoDon $khoa
        $p=@(LayTienTrinh $idCho)[0]
        KiemTra 'Thong bao dung thi tien trinh PENDING khong co ket qua gia' ($p.trangThai -eq 'PENDING' -and -not $p.thongBaoId -and -not $p.ngayHoanTat)
        KiemTra 'Thu lai qua som tra 409' ((GoiApi "don-tu/$idCho/tien-trinh-thong-bao/$($p.maSuKien)/thu-lai" POST @{}).Ma -eq 409)
        $lap=GoiApi 'don-tu/tao-moi' POST $fixture.noiDungDon -khoa $khoa
        KiemTra 'Mat phan hoi nop don thu lai cung khoa van cung ID' ($lap.Ma -eq 200 -and $lap.DuLieu.id -eq $idCho)
        KiemTra 'Chi mot tien trinh khi nop lai' (@(LayTienTrinh $idCho).Count -eq 1)
        KiemTra 'Chua tao thong bao khi consumer dung' ((DemTin $idCho) -eq 0)
        $soLieu.Add(@{TinhHuong='Dung Thong bao';GiaiDoan='Dang ngat';TrangThai=$p.trangThai;SoThongBao=0})
        $conDoi=6-([datetime]::UtcNow-([datetime]$p.lanGuiCuoi).ToUniversalTime()).TotalSeconds
        if($conDoi -gt 0){Start-Sleep -Milliseconds ([int]($conDoi*1000))}
        $urlThuLai="http://localhost:5214/api/don-tu/$idCho/tien-trinh-thong-bao/$($p.maSuKien)/thu-lai"
        $tokenThuLai=$fixture.tokenNhanVien
        $dongThoi=@(1..2|ForEach-Object -Parallel {
            $r=Invoke-WebRequest $using:urlThuLai -Method POST -ContentType 'application/json' -Body '{}' -Headers @{Authorization="Bearer $using:tokenThuLai"} -SkipHttpErrorCheck -TimeoutSec 20
            [int]$r.StatusCode
        })
        KiemTra 'Hai thu lai dong thoi chi mot lan duoc tiep nhan' (@($dongThoi|Where-Object {$_ -eq 202}).Count -eq 1 -and @($dongThoi|Where-Object {$_ -eq 409}).Count -eq 1)
        KiemTra 'Thu lai dong thoi van mot buoc voi hai lan gui' ((@(LayTienTrinh $idCho)[0]).soLanGui -eq 2)
        # Đơn có thêm quyết định khi bước trước còn chờ: mỗi bước có mã riêng.
        KiemTra 'Huy don khi thong bao chua xong van hop le' ((GoiApi "don-tu/$idCho/huy" PUT @{}).Ma -eq 200)
        KiemTra 'Hai buoc cho doc lap khong ghi de nhau' (@(LayTienTrinh $idCho).Count -eq 2)
    } finally {docker compose @compose start thongbao|Out-Null;DoiService thongbao}
    $ds=@(DoiHoanTat $idCho 2)
    KiemTra 'Phuc hoi tao va huy deu hoan tat khong trung' ((DemTin $idCho) -eq 2 -and @($ds.maSuKien|Select-Object -Unique).Count -eq 2)
    $soLieu.Add(@{TinhHuong='Dung Thong bao';GiaiDoan='Phuc hoi';TrangThai='COMPLETED';SoThongBao=(DemTin $idCho)})

    try {
        docker compose @compose stop rabbitmq|Out-Null
        $idBroker=TaoDon
        $p=@(LayTienTrinh $idBroker)[0]
        KiemTra 'Broker ngat van luu PENDING' ($p.trangThai -eq 'PENDING')
        $outbox=GoiSql "SELECT COUNT(*) FROM NhanSuMoiNghiPhep.dbo.OutboxMessage WHERE Body LIKE '%$($p.maSuKien)%';"
        KiemTra 'Broker ngat su kien duoc luu cung outbox' ($outbox -eq 1)
        $soLieu.Add(@{TinhHuong='Dung RabbitMQ';GiaiDoan='Dang ngat';TrangThai=$p.trangThai;SoOutbox=$outbox;SoThongBao=(DemTin $idBroker)})
    } finally {docker compose @compose start rabbitmq|Out-Null}
    $null=DoiHoanTat $idBroker
    KiemTra 'Broker khoi phuc hoan tat dung mot thong bao' ((DemTin $idBroker) -eq 1)
    $soLieu.Add(@{TinhHuong='Dung RabbitMQ';GiaiDoan='Phuc hoi';TrangThai='COMPLETED';SoOutbox=(GoiSql "SELECT COUNT(*) FROM NhanSuMoiNghiPhep.dbo.OutboxMessage WHERE Body LIKE '%$($p.maSuKien)%';");SoThongBao=(DemTin $idBroker)})

    # Mô phỏng mất ACK sau commit bằng tháo đúng một binding. Không xóa queue hoặc tắt toàn broker.
    for($i=0;$i -lt 20;$i++){
        try{$bindings=@(GoiRabbit $duongBinding);if($bindings.Count -eq 1){break}}catch{}
        Start-Sleep -Seconds 1
    }
    if($bindings.Count -ne 1){throw 'Không xác định duy nhất binding xác nhận; không thử thay đổi topology'}
    $binding=$bindings[0]
    try {
        $null=GoiRabbit ($duongBinding+'/'+[uri]::EscapeDataString($binding.properties_key)) DELETE
        $idMatAck=TaoDon
        for($i=0;$i -lt 30;$i++){if((DemTin $idMatAck) -eq 1){break};Start-Sleep -Seconds 1}
        KiemTra 'Mat xac nhan nhung Thong bao da commit' ((DemTin $idMatAck) -eq 1)
        # Đợi outbox Thông báo đã phát xong ACK bị mất rồi mới phục hồi binding.
        for($i=0;$i -lt 20;$i++){
            $cho=GoiSql 'SELECT COUNT(*) FROM NhanSuMoiThongBao.dbo.OutboxMessage;'
            if($cho -eq 0){break};Start-Sleep -Seconds 1
        }
        KiemTra 'ACK da roi outbox truoc khi phuc hoi duong truyen' ($cho -eq 0)
        $p=@(LayTienTrinh $idMatAck)[0]
        KiemTra 'Khong biet ket qua thi van PENDING du da luu hop thu' ($p.trangThai -eq 'PENDING' -and -not $p.thongBaoId)
        $soLieu.Add(@{TinhHuong='Mat ACK sau commit';GiaiDoan='Mat xac nhan';TrangThai=$p.trangThai;SoThongBao=(DemTin $idMatAck);SoLanGui=$p.soLanGui})
        # Chứng minh trạng thái chờ tồn tại qua lần khởi động lại service sở hữu.
        docker compose @compose restart nghiphep|Out-Null;DoiService nghiphep
        KiemTra 'PENDING ben qua khoi dong lai Nghiphep' ((@(LayTienTrinh $idMatAck)[0]).trangThai -eq 'PENDING')
    } finally {
        $null=GoiRabbit $duongBinding POST @{routing_key=$binding.routing_key;arguments=$binding.arguments}
        $binding=$null
    }
    $r=GoiApi "don-tu/$idMatAck/tien-trinh-thong-bao/$($p.maSuKien)/thu-lai" POST @{}
    KiemTra 'Phuc hoi yeu cau tra 202 kem dia chi tra cuu' ($r.Ma -eq 202 -and $r.Location -match 'tien-trinh-thong-bao')
    KiemTra 'Thu lai giu nguyen MaSuKien va tang lan gui' ($r.DuLieu.maSuKien -eq $p.maSuKien -and $r.DuLieu.soLanGui -eq 2)
    $xong=@(DoiHoanTat $idMatAck)[0]
    KiemTra 'Gui lai sau mat ACK tim dung ket qua cu khong nhan doi' ((DemTin $idMatAck) -eq 1 -and $xong.trangThai -eq 'COMPLETED')
    $soLieu.Add(@{TinhHuong='Mat ACK sau commit';GiaiDoan='Thu lai va phuc hoi';TrangThai=$xong.trangThai;SoThongBao=(DemTin $idMatAck);SoLanGui=$xong.soLanGui})
    $lap=GoiApi "don-tu/$idMatAck/tien-trinh-thong-bao/$($p.maSuKien)/thu-lai" POST @{}
    KiemTra 'Thu lai sau xong khong phat them su kien' ($lap.Ma -eq 200 -and $lap.DuLieu.soLanGui -eq 2 -and $lap.DuLieu.ngayHoanTat -eq $xong.ngayHoanTat)
    KiemTra 'Moi xac nhan deu tham chieu thong bao co that' ((GoiSql "SELECT COUNT(*) FROM NhanSuMoiNghiPhep.dbo.TienTrinhThongBaoDonTu t LEFT JOIN NhanSuMoiThongBao.dbo.ThongBao b ON b.Id=t.ThongBaoId WHERE t.TrangThai='COMPLETED' AND b.Id IS NULL;") -eq 0)
} finally {
    # Luôn trả môi trường về trạng thái hoạt động, kể cả khi kiểm tra giữa chừng thất bại.
    docker compose @compose start rabbitmq nghiphep thongbao|Out-Null
    if($binding){$null=GoiRabbit $duongBinding POST @{routing_key=$binding.routing_key;arguments=$binding.arguments}}
    $ketQua|ConvertTo-Json -Depth 10|Set-Content KiemTraChay/KetQuaTienTrinhThongBao.json
    $soLieu|ConvertTo-Json -Depth 10|Set-Content KiemTraChay/SoLieuTienTrinhThongBao.json
    @($cacDon)|ConvertTo-Json|Set-Content KiemTraChay/DonThuTienTrinh.json
    Write-Host "Da ghi $($ketQua.Count) kiem tra va $($soLieu.Count) phep do"
}
