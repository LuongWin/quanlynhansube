<# .SYNOPSIS Kiểm tra khi phụ thuộc tạm ngắt trong môi trường Docker phát triển; luôn khởi động lại trong finally. #>
[CmdletBinding()]
param([switch]$ThuNgatPhuThuoc)
$ErrorActionPreference='Stop'
if(-not $ThuNgatPhuThuoc){throw 'Chỉ chạy trên môi trường test với -ThuNgatPhuThuoc; script dừng tạm Nhân sự/RabbitMQ của project nhansu-moi.'}
$gocDuAn=Split-Path -Parent $PSScriptRoot
$thuMuc=Join-Path $gocDuAn 'KiemTraChay'
$taiKhoan=Get-Content -Raw (Join-Path $thuMuc 'ThongBaoLocal.json')|ConvertFrom-Json
$ketQua=[Collections.Generic.List[object]]::new()
$api='http://localhost:5214/api'
$compose=@('--env-file','.env.bon-service','-f','docker-compose.yml','-f','docker-compose.bon-service.yml')

function KiemTra {
    <# .SYNOPSIS Ghi nhận kết quả và dừng nếu không đúng để tránh tiếp tục thao tác khi fixture hỏng. #>
    param([string]$ten,[bool]$dat)
    $ketQua.Add(@{Ten=$ten;Dat=$dat});Write-Host "$(if($dat){'DAT'}else{'LOI'}) $ten"
    if(-not $dat){throw "Không đạt: $ten"}
}
function GoiApi {
    <# .SYNOPSIS Gửi yêu cầu kiểm thử không ghi token vào kết quả. #>
    param([string]$duongDan,[string]$phuongThuc='GET',$noiDung=$null,[string]$token=$taiKhoan.TokenNhanVien,[string]$khoa='')
    $thamSo=@{Uri="$api/$duongDan";Method=$phuongThuc;SkipHttpErrorCheck=$true;TimeoutSec=20;Headers=@{Authorization="Bearer $token"}}
    if($khoa){$thamSo.Headers['Idempotency-Key']=$khoa}
    if($null -ne $noiDung){$thamSo.ContentType='application/json';$thamSo.Body=[Text.Encoding]::UTF8.GetBytes(($noiDung|ConvertTo-Json -Depth 6))}
    $r=Invoke-WebRequest @thamSo
    return @{Ma=[int]$r.StatusCode;DuLieu=$(try{$r.Content|ConvertFrom-Json}catch{$null})}
}
function GoiSql {
    <# .SYNOPSIS Chỉ lấy số đếm kiểm thử từ DB Thông báo, không in dữ liệu đơn hoặc thông tin đăng nhập. #>
    param([string]$lenh)
    $r="SET NOCOUNT ON; USE NhanSuMoiThongBao; $lenh"|docker compose exec -T sqlserver sh -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -W -h -1'
    if($LASTEXITCODE -ne 0){throw 'Truy vấn kiểm thử SQL thất bại.'}
    return [int](($r|Where-Object {$_ -match '^\d+$'})|Select-Object -Last 1)
}
function DoiNhanSu {
    <# .SYNOPSIS Đợi Nhân sự hoạt động lại qua Gateway. #>
    for($i=0;$i -lt 20;$i++){
        try{if((Invoke-WebRequest 'http://localhost:5214/health/nhansu' -TimeoutSec 3).StatusCode -eq 200){return}}catch{}
        Start-Sleep -Seconds 2
    }
    throw 'Nhân sự chưa khôi phục.'
}



function LayMaSuKien {
    <# .SYNOPSIS Lấy định danh sự kiện kiểm thử đã nhận, không đọc hồ sơ hoặc thông tin đăng nhập. #>
    $donId=[guid]::Parse($taiKhoan.donTuId).ToString()
    $r="SET NOCOUNT ON; USE NhanSuMoiThongBao; SELECT TOP 1 CONVERT(varchar(36),s.MaSuKien) FROM SuKienDaXuLy s JOIN ThongBao t ON t.Id=s.ThongBaoId WHERE t.TaiNguyenId='$donId' AND t.TieuDe=N'Có đơn từ chờ duyệt';" |
        docker compose exec -T sqlserver sh -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -W -h -1'
    if($LASTEXITCODE -ne 0){throw 'Khong lay duoc ID su kien'}
    return [guid]::Parse(($r|Where-Object {$_ -match '^[a-fA-F0-9-]{36}$'}|Select-Object -First 1)).ToString()
}
function GoiRabbit {
    <# .SYNOPSIS Gọi API quản trị chỉ trên RabbitMQ phát triển, không in thông tin xác thực. #>
    param([string]$duongDan,[string]$phuongThuc='GET',$noiDung=$null)
    $cauHinh=@{}
    foreach($dong in Get-Content (Join-Path $gocDuAn '.env')) {
        if($dong -match '^([^#=]+)=(.*)$'){$cauHinh[$Matches[1]]=$Matches[2]}
    }
    $khoa=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes('nhansu:'+$cauHinh.MAT_KHAU_RABBITMQ))
    $thamSo=@{Uri="http://127.0.0.1:15674/api/$duongDan";Method=$phuongThuc;Headers=@{Authorization="Basic $khoa"};TimeoutSec=20}
    if($null -ne $noiDung){$thamSo.ContentType='application/json';$thamSo.Body=[Text.Encoding]::UTF8.GetBytes(($noiDung|ConvertTo-Json -Depth 12))}
    return Invoke-RestMethod @thamSo
}
function PhatSuKien {
    <# .SYNOPSIS Phát lại envelope MassTransit của dữ liệu giả lập để kiểm chứng dedup và error queue. #>
    param($suKien,[string]$messageId=[guid]::NewGuid().ToString())
    $envelope=@{messageId=$messageId;messageType=@('urn:message:NhanSuMoi.HopDong:DonTuThayDoiEvent');message=$suKien}
    $goi=@{properties=@{content_type='application/vnd.masstransit+json';delivery_mode=2};routing_key='';payload=($envelope|ConvertTo-Json -Depth 10 -Compress);payload_encoding='string'}
    $r=GoiRabbit 'exchanges/%2F/NhanSuMoi.HopDong%3ADonTuThayDoiEvent/publish' POST $goi
    KiemTra 'Envelope duoc route toi queue' ($r.routed -eq $true)
}

Push-Location $gocDuAn
try {
    foreach($vaiTro in @('NhanVien','QuanLy')){
        $ten=$taiKhoan.PSObject.Properties["ten$vaiTro"].Value
        $dangNhap=GoiApi 'xac-thuc/dang-nhap' POST @{tenDangNhap=$ten;matKhau=$taiKhoan.matKhauThu} -token ''
        KiemTra "Dang nhap moi $vaiTro" ($dangNhap.Ma -eq 200)
        $taiKhoan.PSObject.Properties["token$vaiTro"].Value=$dangNhap.DuLieu.accessToken
    }
    $taiKhoan|ConvertTo-Json -Depth 8|Set-Content (Join-Path $thuMuc 'ThongBaoLocal.json')
    KiemTra 'DB Thong bao co 8 bang doc lap' ((GoiSql 'SELECT COUNT(*) FROM sys.tables;') -eq 8)
    KiemTra 'API Thong bao khong doc DB Nhan su' ((GoiSql "EXECUTE AS LOGIN='api_ThongBao'; SELECT HAS_DBACCESS('NhanSuMoiNhanSu'); REVERT;") -eq 0)
    KiemTra 'API Thong bao khong doc DB Du an' ((GoiSql "EXECUTE AS LOGIN='api_ThongBao'; SELECT HAS_DBACCESS('NhanSuMoiDuAn'); REVERT;") -eq 0)
    KiemTra 'API Thong bao khong duoc ALTER schema' ((GoiSql "EXECUTE AS LOGIN='api_ThongBao'; SELECT HAS_PERMS_BY_NAME('dbo','SCHEMA','ALTER'); REVERT;") -eq 0)
    foreach($nguon in @('nhansu','duan')){
        $ma=$taiKhoan.tokenNhanVien|docker compose @compose exec -T $nguon sh -c 'token=$(tr -d "\r\n"); curl -s -o /dev/null -w "%{http_code}" -H "Authorization: Bearer $token" -H "Content-Type: application/json" -d "{\"loaiDoiTuong\":0,\"doiTuongIds\":[]}" http://localhost:8080/noi-bo/thong-bao/nguoi-nhan'
        KiemTra "API noi bo $nguon thieu khoa bi chan" ($ma -eq '403')
    }
    KiemTra 'Gateway khong mo API noi bo' ((Invoke-WebRequest 'http://localhost:5214/noi-bo/thong-bao/nguoi-nhan' -Method Post -Body '{}' -ContentType 'application/json' -SkipHttpErrorCheck).StatusCode -eq 404)
    $khoa=[guid]::NewGuid().ToString()
    $thamSo=@{Uri="$api/thong-bao/gui-tin";Method='POST';ContentType='application/json';Body=[Text.Encoding]::UTF8.GetBytes(($taiKhoan.noiDungGui|ConvertTo-Json));Headers=@{Authorization="Bearer $($taiKhoan.tokenQuanLy)";'Idempotency-Key'=$khoa};SkipHttpErrorCheck=$true;TimeoutSec=30}
    $dongThoi=@(1..2|ForEach-Object -Parallel {
        $thamSo=$using:thamSo;$r=Invoke-WebRequest @thamSo
        @{Ma=[int]$r.StatusCode;Id=$(try{($r.Content|ConvertFrom-Json).id}catch{$null})}
    })
    KiemTra 'Hai gui dong thoi cung thanh cong' (@($dongThoi|Where-Object Ma -eq 200).Count -eq 2)
    KiemTra 'Gui dong thoi tra cung ID' ($dongThoi[0].Id -eq $dongThoi[1].Id)
    $id=[guid]::Parse($dongThoi[0].Id).ToString()
    KiemTra 'Gui dong thoi chi hai hop thu' ((GoiSql "SELECT COUNT(*) FROM ThongBaoNguoiNhan WHERE ThongBaoId='$id';") -eq 2)

    $maSuKien=LayMaSuKien
    $nguoiNhanId=[guid]::Parse($taiKhoan.quanLyId).ToString()
    $suKien=@{maSuKien=$maSuKien;phienBan=1;thoiDiemPhatSinh=[DateTime]::UtcNow.ToString('o');donTuId=$taiKhoan.donTuId;hanhDong='Tao';nhanVienId=$taiKhoan.nhanVienId;nguoiDuyetId=$taiKhoan.quanLyId;nguoiThucHienId=$taiKhoan.nhanVienId;nguoiNhanIds=@($nguoiNhanId);trangThai='ChoXetDuyet';maLienKet=$taiKhoan.donTuId}
    $messageId=[guid]::NewGuid().ToString()
    PhatSuKien $suKien $messageId; PhatSuKien $suKien $messageId; PhatSuKien $suKien
    Start-Sleep -Seconds 5
    KiemTra 'Nhan lai su kien giu mot dau xu ly' ((GoiSql "SELECT COUNT(*) FROM SuKienDaXuLy WHERE MaSuKien='$maSuKien';") -eq 1)
    KiemTra 'MessageId moi khong tao hop thu trung' ((GoiSql "SELECT COUNT(*) FROM ThongBaoNguoiNhan n JOIN SuKienDaXuLy s ON s.ThongBaoId=n.ThongBaoId WHERE s.MaSuKien='$maSuKien' AND n.NhanVienId='$nguoiNhanId';") -eq 1)
    $suKienLoi=$suKien.Clone();$suKienLoi.maSuKien=[guid]::NewGuid().ToString();$suKienLoi.phienBan=99
    PhatSuKien $suKienLoi
    for($i=0;$i -lt 20;$i++){
        try{$hangLoi=GoiRabbit 'queues/%2F/nhansu-moi-thongbao-nghiphep_error';if($hangLoi.messages -gt 0){break}}catch{}
        Start-Sleep -Seconds 1
    }
    KiemTra 'Hop dong sai phien ban vao hang doi loi sau retry' ($hangLoi.messages -gt 0)
    KiemTra 'Su kien loi khong luu inbox do dang' ((GoiSql "SELECT COUNT(*) FROM SuKienDaXuLy WHERE MaSuKien='$($suKienLoi.maSuKien)';") -eq 0)

    $khoaLoi=[guid]::NewGuid().ToString()
    try {
        docker compose @compose stop nhansu | Out-Null
        KiemTra 'Nhan su ngat van doc hop thu' ((GoiApi 'thong-bao/cua-toi').Ma -eq 200)
        KiemTra 'Nhan su ngat van danh dau doc' ((GoiApi "thong-bao/$($taiKhoan.hopThuId)/da-doc" PUT @{}).Ma -eq 200)
        $r=GoiApi 'thong-bao/gui-tin' POST $taiKhoan.noiDungGui -token $taiKhoan.tokenQuanLy -khoa $khoaLoi
        KiemTra 'Nhan su ngat gui moi tra 503 hoac 504' ($r.Ma -in 503,504)
        KiemTra 'Khong luu tin do khi phan giai that bai' ((GoiSql "SELECT COUNT(*) FROM ThongBao WHERE MaYeuCau='$khoaLoi';") -eq 0)
        $r=GoiApi 'thong-bao/gui-tin' POST $taiKhoan.noiDungGui -token $taiKhoan.tokenQuanLy -khoa $taiKhoan.maYeuCau
        KiemTra 'Retry tin cu khong can Nhan su' ($r.Ma -eq 200 -and $r.DuLieu.id -eq $taiKhoan.tinId)
    }
    finally { docker compose @compose start nhansu | Out-Null; DoiNhanSu }
    try {
        docker compose @compose stop duan | Out-Null
        $guiDuAn=@{tieuDe='Thử dự án ngắt';noiDung='Không lưu dở';loaiDoiTuong=3;doiTuongIds=@($taiKhoan.duAnId)}
        KiemTra 'Du an ngat van doc timeline cu' ((GoiApi "thong-bao?duAnId=$($taiKhoan.duAnId)").Ma -eq 200)
        $r=GoiApi 'thong-bao/gui-tin' POST $guiDuAn -token $taiKhoan.tokenQuanLy -khoa $khoaLoi
        KiemTra 'Du an ngat gui moi tra loi phu thuoc' ($r.Ma -in 503,504)
        KiemTra 'Du an ngat khong luu tin do' ((GoiSql "SELECT COUNT(*) FROM ThongBao WHERE MaYeuCau='$khoaLoi';") -eq 0)
    }
    finally { docker compose @compose start duan | Out-Null }
    try {
        docker compose @compose stop thongbao | Out-Null
        $r=GoiApi 'don-tu/tao-moi' POST $taiKhoan.noiDungDon
        KiemTra 'Thong bao dung Nghi phep van tao duoc don' ($r.Ma -eq 200)
        $donCho=[guid]::Parse($r.DuLieu.id).ToString()
        # Management API cập nhật số đếm theo chu kỳ; đợi outbox/queue thay vì dựa vào một lần lấy sau 3 giây.
        for($i=0;$i -lt 20;$i++){
            $hangDoi=GoiRabbit 'queues/%2F/nhansu-moi-thongbao-nghiphep'
            if($hangDoi.messages_ready -ge 1 -or $hangDoi.messages -ge 1){break}
            Start-Sleep -Seconds 1
        }
        KiemTra 'Su kien cho trong queue durable khi consumer dung' ($hangDoi.messages_ready -ge 1 -or $hangDoi.messages -ge 1)
    }
    finally { docker compose @compose start thongbao | Out-Null }
    for($i=0;$i -lt 30;$i++){
        $co=GoiSql "SELECT COUNT(*) FROM ThongBao WHERE TaiNguyenId='$donCho';"
        if($co -eq 1){break};Start-Sleep -Seconds 2
    }
    KiemTra 'Consumer khoi phuc luu dung mot thong bao dang cho' ($co -eq 1)
    $khoaBroker=[guid]::NewGuid().ToString();$tinId=$null
    try {
        docker compose @compose stop rabbitmq | Out-Null
        $r=GoiApi 'thong-bao/gui-tin' POST $taiKhoan.noiDungGui -token $taiKhoan.tokenQuanLy -khoa $khoaBroker
        KiemTra 'Broker ngat gui tin van luu thanh cong' ($r.Ma -eq 200)
        $tinId=[guid]::Parse($r.DuLieu.id).ToString()
        KiemTra 'Broker ngat luu du hai hop thu' ((GoiSql "SELECT COUNT(*) FROM ThongBaoNguoiNhan WHERE ThongBaoId='$tinId';") -eq 2)
        KiemTra 'Su kien hien thi cho trong outbox' ((GoiSql "SELECT COUNT(*) FROM OutboxMessage WHERE Body LIKE '%$tinId%';") -eq 1)
        $lap=GoiApi 'thong-bao/gui-tin' POST $taiKhoan.noiDungGui -token $taiKhoan.tokenQuanLy -khoa $khoaBroker
        KiemTra 'Retry broker ngat khong nhan doi' ($lap.Ma -eq 200 -and $lap.DuLieu.id -eq $tinId)
    }
    finally { docker compose @compose start rabbitmq | Out-Null }
    for($i=0;$i -lt 30;$i++){
        $cho=GoiSql "SELECT COUNT(*) FROM OutboxMessage WHERE Body LIKE '%$tinId%';"
        if($cho -eq 0){break};Start-Sleep -Seconds 2
    }
    KiemTra 'Broker khoi phuc gui duoc tin hieu hien thi' ($cho -eq 0)
    KiemTra 'Hop thu van ton tai sau khoi phuc' ((GoiSql "SELECT COUNT(*) FROM ThongBaoNguoiNhan WHERE ThongBaoId='$tinId';") -eq 2)
    $tokenGia=$taiKhoan.tokenNhanVien+'x'
    KiemTra 'Token gia khong doc duoc hop thu' ((GoiApi 'thong-bao/cua-toi' -token $tokenGia).Ma -eq 401)
    KiemTra 'Dang xuat tai issuer' ((GoiApi 'xac-thuc/dang-xuat' POST @{}).Ma -eq 200)
    KiemTra 'Thong bao tu choi token da thu hoi' ((GoiApi 'thong-bao/cua-toi').Ma -eq 401)
    $r=GoiApi 'xac-thuc/dang-nhap' POST @{tenDangNhap=$taiKhoan.tenNhanVien;matKhau=$taiKhoan.matKhauThu} -token ''
    KiemTra 'Dang nhap lai sau kiem tra thu hoi' ($r.Ma -eq 200)
    $taiKhoan.tokenNhanVien=$r.DuLieu.accessToken
    $taiKhoan|ConvertTo-Json -Depth 8|Set-Content (Join-Path $thuMuc 'ThongBaoLocal.json')
}
finally {
    $ketQua|ConvertTo-Json -Depth 8|Set-Content (Join-Path $thuMuc 'KetQuaPhuThuocThongBao.json')
    Pop-Location
    Write-Host "Da ghi $($ketQua.Count) kiem tra phu thuoc Thong bao."
}

