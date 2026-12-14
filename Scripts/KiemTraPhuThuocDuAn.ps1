<# .SYNOPSIS Kiểm tra khi phụ thuộc tạm ngắt trong môi trường Docker phát triển; luôn khởi động lại trong finally. #>
[CmdletBinding()]
param([switch]$ThuNgatPhuThuoc)
$ErrorActionPreference='Stop'
if(-not $ThuNgatPhuThuoc){throw 'Chỉ chạy trên môi trường test với -ThuNgatPhuThuoc; script dừng tạm Nhân sự/RabbitMQ của project nhansu-moi.'}
$gocDuAn=Split-Path -Parent $PSScriptRoot
$thuMuc=Join-Path $gocDuAn 'KiemTraChay'
$taiKhoan=Get-Content -Raw (Join-Path $thuMuc 'DuAnLocal.json')|ConvertFrom-Json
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
    <# .SYNOPSIS Chỉ lấy số đếm kiểm thử từ DB Dự án, không in dữ liệu đơn hoặc thông tin đăng nhập. #>
    param([string]$lenh)
    $r="SET NOCOUNT ON; USE NhanSuMoiDuAn; $lenh"|docker compose exec -T sqlserver sh -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -W -h -1'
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


Push-Location $gocDuAn
try {
    # Mỗi lượt thử lấy phiên mới và việc chưa nhận, để chạy lại sau một lượt bị gián đoạn.
    foreach($vaiTro in @('NhanVien','QuanLy')) {
        $ten=$taiKhoan.PSObject.Properties["ten$vaiTro"].Value
        $dangNhap=GoiApi 'xac-thuc/dang-nhap' POST @{tenDangNhap=$ten;matKhau=$taiKhoan.matKhauThu} -token ''
        KiemTra "Dang nhap moi $vaiTro" ($dangNhap.Ma -eq 200)
        $taiKhoan.PSObject.Properties["token$vaiTro"].Value=$dangNhap.DuLieu.accessToken
    }
    $chuanBi=GoiApi "giaoviec/tao-giao-viec/$($taiKhoan.duAnId)" POST $taiKhoan.noiDungViec
    KiemTra 'Chuan bi viec chua nhan moi cho luot thu' ($chuanBi.Ma -eq 200)
    $taiKhoan.viecId=$chuanBi.DuLieu.id
    $taiKhoan|ConvertTo-Json -Depth 8|Set-Content (Join-Path $thuMuc 'DuAnLocal.json')
    $ma=$taiKhoan.TokenNhanVien|docker compose @compose exec -T nhansu sh -c 'token=$(tr -d "\r\n"); curl -s -o /dev/null -w "%{http_code}" -H "Authorization: Bearer $token" -H "Content-Type: application/json" -d "[]" http://localhost:8080/noi-bo/du-an/tra-cuu'
    KiemTra 'API noi bo thieu khoa bi tu choi' ($ma -eq '403')
    KiemTra 'Gateway khong cong khai API noi bo' ((Invoke-WebRequest 'http://localhost:5214/noi-bo/du-an/tra-cuu' -Method Post -Body '[]' -ContentType 'application/json' -SkipHttpErrorCheck).StatusCode -eq 404)
    KiemTra 'DB Du an co 9 bang rieng gom history va outbox' ((GoiSql 'SELECT COUNT(*) FROM sys.tables;') -eq 9)
    KiemTra 'Tai khoan API khong truy cap DB Nhan su' ((GoiSql "EXECUTE AS LOGIN='api_DuAn'; SELECT HAS_DBACCESS('NhanSuMoiNhanSu'); REVERT;") -eq 0)
    KiemTra 'Tai khoan API khong duoc ALTER schema' ((GoiSql "EXECUTE AS LOGIN='api_DuAn'; SELECT HAS_PERMS_BY_NAME('dbo','SCHEMA','ALTER'); REVERT;") -eq 0)
    # Hai request thực sự chạy song song, không tạo lịch sử hoặc sự kiện lặp.
    $thamSo=@{Uri="$api/du-an";Method='POST';ContentType='application/json';Body=[Text.Encoding]::UTF8.GetBytes(($taiKhoan.noiDungDuAn|ConvertTo-Json));Headers=@{Authorization="Bearer $($taiKhoan.tokenQuanLy)";'Idempotency-Key'=[guid]::NewGuid().ToString()};SkipHttpErrorCheck=$true;TimeoutSec=30}
    $dongThoi=@(1..2|ForEach-Object -Parallel {
        $thamSo=$using:thamSo;$r=Invoke-WebRequest @thamSo
        @{Ma=[int]$r.StatusCode;Id=$(try{($r.Content|ConvertFrom-Json).id}catch{$null})}
    })
    KiemTra 'Hai tao du an dong thoi cung thanh cong' (@($dongThoi|Where-Object Ma -eq 201).Count -eq 2)
    KiemTra 'Hai request tao du an tra cung ID' ($dongThoi[0].Id -eq $dongThoi[1].Id)
    $idSongSong=[guid]::Parse($dongThoi[0].Id).ToString()
    KiemTra 'Tao du an dong thoi chi mot lich su' ((GoiSql "SELECT COUNT(*) FROM LichSuDuAn WHERE DuAnId='$idSongSong';") -eq 1)
    $thamSo.Uri="$api/giaoviec/tao-giao-viec/$($taiKhoan.duAnId)"
    $thamSo.Body=[Text.Encoding]::UTF8.GetBytes(($taiKhoan.noiDungViec|ConvertTo-Json))
    $thamSo.Headers['Idempotency-Key']=[guid]::NewGuid().ToString()
    $dongThoi=@(1..2|ForEach-Object -Parallel {
        $thamSo=$using:thamSo;$r=Invoke-WebRequest @thamSo
        @{Ma=[int]$r.StatusCode;Id=$(try{($r.Content|ConvertFrom-Json).id}catch{$null})}
    })
    KiemTra 'Hai tao viec dong thoi cung thanh cong' (@($dongThoi|Where-Object Ma -eq 200).Count -eq 2)
    KiemTra 'Hai request tao viec tra cung ID' ($dongThoi[0].Id -eq $dongThoi[1].Id)
    $idSongSong=[guid]::Parse($dongThoi[0].Id).ToString()
    KiemTra 'Tao viec dong thoi chi mot lich su' ((GoiSql "SELECT COUNT(*) FROM LichSuDuAn WHERE GiaoViecId='$idSongSong';") -eq 1)
    KiemTra 'Nhan viec chuan bi duyet dong thoi' ((GoiApi "giaoviec/cap-nhat-trang-thai/$idSongSong" PUT @{trangThaiMoi='DangLam'}).Ma -eq 200)
    KiemTra 'Nop bao cao chuan bi duyet dong thoi' ((GoiApi "giaoviec/cap-nhat-trang-thai/$idSongSong" PUT @{trangThaiMoi='DanhGia';baoCaoKetQua='Đã kiểm tra đồng thời.'}).Ma -eq 200)
    $thamSo.Uri="$api/giaoviec/duyet-va-dong-task/$idSongSong"
    $thamSo.Headers.Remove('Idempotency-Key')
    $thamSo.Body=[Text.Encoding]::UTF8.GetBytes((@{diemDanhGia=5;nhanXet='Đồng thời.'}|ConvertTo-Json))
    $dongThoi=@(1..2|ForEach-Object -Parallel {
        $thamSo=$using:thamSo;$r=Invoke-WebRequest @thamSo;[int]$r.StatusCode
    })
    KiemTra 'Hai duyet dong thoi chi mot thanh cong' (@($dongThoi|Where-Object {$_ -eq 200}).Count -eq 1 -and @($dongThoi|Where-Object {$_ -eq 409}).Count -eq 1)
    KiemTra 'Duyet dong thoi khong lap lich su' ((GoiSql "SELECT COUNT(*) FROM LichSuDuAn WHERE GiaoViecId='$idSongSong';") -eq 4)
    $khoaLoi=[guid]::NewGuid().ToString()
    try {
        docker compose @compose stop nhansu | Out-Null
        $id=$taiKhoan.duAnId
        KiemTra 'Nhan su ngat van doc du an' ((GoiApi "du-an/$id").Ma -eq 200)
        KiemTra 'Nhan su ngat van doc cong viec' ((GoiApi "giaoviec/$($taiKhoan.viecId)/chi-tiet").Ma -eq 200)
        $r=GoiApi 'du-an' POST $taiKhoan.noiDungDuAn -token $taiKhoan.tokenQuanLy -khoa $khoaLoi
        KiemTra 'Nhan su ngat tao moi tra loi phu thuoc' ($r.Ma -in 503,504)
        KiemTra 'Khong luu du an do dang' ((GoiSql "SELECT COUNT(*) FROM DuAn WHERE MaYeuCau='$khoaLoi';") -eq 0)
        $r=GoiApi 'du-an' POST $taiKhoan.noiDungDuAn -token $taiKhoan.tokenQuanLy -khoa $taiKhoan.maYeuCau
        KiemTra 'Retry du an cu khong can Nhan su' ($r.Ma -eq 201 -and $r.DuLieu.id -eq $id)
        $r=GoiApi "giaoviec/cap-nhat-trang-thai/$($taiKhoan.viecId)" PUT @{trangThaiMoi='DangLam'}
        KiemTra 'Nhan su ngat van nhan viec tu du lieu cuc bo' ($r.Ma -eq 200)
    }
    finally { docker compose @compose start nhansu | Out-Null; DoiNhanSu }
    $khoaBroker=[guid]::NewGuid().ToString();$viecId=$null
    try {
        docker compose @compose stop rabbitmq | Out-Null
        $r=GoiApi "giaoviec/tao-giao-viec/$($taiKhoan.duAnId)" POST $taiKhoan.noiDungViec -token $taiKhoan.tokenQuanLy -khoa $khoaBroker
        KiemTra 'RabbitMQ ngat giao viec van thanh cong' ($r.Ma -eq 200)
        $viecId=[guid]::Parse($r.DuLieu.id).ToString()
        KiemTra 'Lich su luu cung cong viec khi broker ngat' ((GoiSql "SELECT COUNT(*) FROM LichSuDuAn WHERE GiaoViecId='$viecId';") -eq 1)
        KiemTra 'Su kien cho trong outbox' ((GoiSql "SELECT COUNT(*) FROM OutboxMessage WHERE Body LIKE '%$viecId%';") -eq 1)
        $lap=GoiApi "giaoviec/tao-giao-viec/$($taiKhoan.duAnId)" POST $taiKhoan.noiDungViec -token $taiKhoan.tokenQuanLy -khoa $khoaBroker
        KiemTra 'Retry khong tao viec thu hai' ($lap.Ma -eq 200 -and $lap.DuLieu.id -eq $viecId)
        KiemTra 'Retry khong tao su kien thu hai' ((GoiSql "SELECT COUNT(*) FROM OutboxMessage WHERE Body LIKE '%$viecId%';") -eq 1)
    }
    finally { docker compose @compose start rabbitmq | Out-Null }
    for($i=0;$i -lt 30;$i++){
        $conCho=GoiSql "SELECT COUNT(*) FROM OutboxMessage WHERE Body LIKE '%$viecId%';"
        if($conCho -eq 0){break};Start-Sleep -Seconds 2
    }
    KiemTra 'Broker khoi phuc gui duoc su kien dang cho' ($conCho -eq 0)
    KiemTra 'Cong viec van ton tai sau khoi phuc' ((GoiSql "SELECT COUNT(*) FROM GiaoViec WHERE Id='$viecId';") -eq 1)
    $tuTao=GoiApi "giaoviec/tao-giao-viec/$($taiKhoan.duAnId)" POST $taiKhoan.noiDungViec
    KiemTra 'Chuan bi viec tu giao de thu tu duyet' ($tuTao.Ma -eq 200)
    $idTuTao=$tuTao.DuLieu.id
    KiemTra 'PM nang thanh vien thanh PM' ((GoiApi "du-an/$($taiKhoan.duAnId)/thanh-vien/$($taiKhoan.nhanVienId)/vai-tro" PATCH @{vaiTroDuAn=1} -token $taiKhoan.tokenQuanLy).Ma -eq 200)
    KiemTra 'PM tu nhan viec cua minh' ((GoiApi "giaoviec/cap-nhat-trang-thai/$idTuTao" PUT @{trangThaiMoi='DangLam'}).Ma -eq 200)
    KiemTra 'PM nop bao cao viec cua minh' ((GoiApi "giaoviec/cap-nhat-trang-thai/$idTuTao" PUT @{trangThaiMoi='DanhGia';baoCaoKetQua='Báo cáo của PM.'}).Ma -eq 200)
    KiemTra 'PM khong duoc tu duyet viec cua minh' ((GoiApi "giaoviec/duyet-va-dong-task/$idTuTao" POST @{diemDanhGia=5}).Ma -eq 403)
    KiemTra 'PM khac duyet viec cua PM' ((GoiApi "giaoviec/duyet-va-dong-task/$idTuTao" POST @{diemDanhGia=5} -token $taiKhoan.tokenQuanLy).Ma -eq 200)
    KiemTra 'Khoi phuc vai tro thanh vien' ((GoiApi "du-an/$($taiKhoan.duAnId)/thanh-vien/$($taiKhoan.nhanVienId)/vai-tro" PATCH @{vaiTroDuAn=0} -token $taiKhoan.tokenQuanLy).Ma -eq 200)
    $tokenGia=$taiKhoan.tokenNhanVien+'x'
    KiemTra 'Token sua chu ky bi tu choi' ((GoiApi 'giaoviec/danh-sach-cua-toi' -token $tokenGia).Ma -eq 401)
    KiemTra 'Dang xuat tai issuer Nhan su' ((GoiApi 'xac-thuc/dang-xuat' POST @{}).Ma -eq 200)
    KiemTra 'Du an tu choi token da thu hoi' ((GoiApi 'giaoviec/danh-sach-cua-toi').Ma -eq 401)
    $dangNhap=GoiApi 'xac-thuc/dang-nhap' POST @{tenDangNhap=$taiKhoan.tenNhanVien;matKhau=$taiKhoan.matKhauThu} -token ''
    KiemTra 'Dang nhap lai sau kiem tra thu hoi' ($dangNhap.Ma -eq 200)
    $taiKhoan.tokenNhanVien=$dangNhap.DuLieu.accessToken
    $taiKhoan|ConvertTo-Json -Depth 8|Set-Content (Join-Path $thuMuc 'DuAnLocal.json')
}
finally {
    $ketQua|ConvertTo-Json -Depth 6|Set-Content (Join-Path $thuMuc 'KetQuaPhuThuocDuAn.json')
    Pop-Location
    Write-Host "Da ghi $($ketQua.Count) kiem tra phu thuoc."
}


