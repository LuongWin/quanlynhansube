<# .SYNOPSIS Kiểm tra khi phụ thuộc tạm ngắt trong môi trường Docker phát triển; luôn khởi động lại trong finally. #>
[CmdletBinding()]
param([switch]$ThuNgatPhuThuoc)
$ErrorActionPreference='Stop'
if(-not $ThuNgatPhuThuoc){throw 'Chỉ chạy trên môi trường test với -ThuNgatPhuThuoc; script dừng tạm Nhân sự/RabbitMQ của project nhansu-moi.'}
$gocDuAn=Split-Path -Parent $PSScriptRoot
$thuMuc=Join-Path $gocDuAn 'KiemTraChay'
$taiKhoan=Get-Content -Raw (Join-Path $thuMuc 'NghiPhepLocal.json')|ConvertFrom-Json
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
    <# .SYNOPSIS Chỉ lấy số đếm kiểm thử từ DB Nghỉ phép, không in dữ liệu đơn hoặc thông tin đăng nhập. #>
    param([string]$lenh)
    $r="SET NOCOUNT ON; USE NhanSuMoiNghiPhep; $lenh"|docker compose exec -T sqlserver sh -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -W -h -1'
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
    # Kiểm tra endpoint nội bộ không chấp nhận chỉ JWT, dù gọi từ trong mạng Docker.
    $ma=$taiKhoan.TokenNhanVien|docker compose @compose exec -T nhansu sh -c 'token=$(tr -d "\r\n"); curl -s -o /dev/null -w "%{http_code}" -H "Authorization: Bearer $token" http://localhost:8080/noi-bo/nghi-phep/nguoi-nop'
    KiemTra 'API nội bộ thiếu khóa service bị từ chối' ($ma -eq '403')
    $khoaCoSan=[guid]::NewGuid().ToString()
    $coSan=GoiApi 'don-tu/tao-moi' POST $taiKhoan.NoiDungDon -khoa $khoaCoSan
    KiemTra 'Chuẩn bị đơn để thử đọc/duyệt offline' ($coSan.Ma -eq 200)
    $khoaThatBai=[guid]::NewGuid().ToString()
    try {
        docker compose @compose stop nhansu | Out-Null
        if($LASTEXITCODE -ne 0){throw 'Không dừng được Nhân sự.'}
        $doc=GoiApi 'don-tu/cua-toi'
        KiemTra 'Nhân sự ngắt: đọc đơn từ DB cục bộ vẫn chạy' ($doc.Ma -eq 200)
        $r=GoiApi 'don-tu/tao-moi' POST $taiKhoan.NoiDungDon -khoa $khoaThatBai
        KiemTra 'Nhân sự ngắt: nộp mới trả 503 hoặc 504' ($r.Ma -in 503,504)
        KiemTra 'Không lưu đơn dở khi chưa xác định được người duyệt' ((GoiSql "SELECT COUNT(*) FROM DonTu WHERE MaYeuCau='$khoaThatBai';") -eq 0)
        $lap=GoiApi 'don-tu/tao-moi' POST $taiKhoan.NoiDungDon -khoa $khoaCoSan
        KiemTra 'Retry đơn đã có không phụ thuộc Nhân sự' ($lap.Ma -eq 200 -and $lap.DuLieu.id -eq $coSan.DuLieu.id)
        $r=GoiApi "don-tu/$($coSan.DuLieu.id)/duyet" PUT @{trangThai=1} -token $taiKhoan.TokenQuanLy
        KiemTra 'Duyệt theo phân công đã lưu không cần Nhân sự online' ($r.Ma -eq 200)
    }
    finally {
        docker compose @compose start nhansu | Out-Null
        DoiNhanSu
    }
    $khoaBroker=[guid]::NewGuid().ToString();$donId=$null
    try {
        docker compose @compose stop rabbitmq | Out-Null
        if($LASTEXITCODE -ne 0){throw 'Không dừng được RabbitMQ.'}
        $r=GoiApi 'don-tu/tao-moi' POST $taiKhoan.NoiDungDon -khoa $khoaBroker
        KiemTra 'RabbitMQ ngắt: nộp đơn vẫn thành công nhờ outbox' ($r.Ma -eq 200)
        $donId=[guid]::Parse($r.DuLieu.id).ToString()
        KiemTra 'Đơn và lịch sử được lưu khi broker ngắt' ((GoiSql "SELECT COUNT(*) FROM LichSuDonTu WHERE DonTuId='$donId';") -eq 1)
        $cho=GoiSql "SELECT COUNT(*) FROM OutboxMessage WHERE Body LIKE '%$donId%';"
        KiemTra 'Sự kiện chờ trong outbox khi broker ngắt' ($cho -eq 1)
        $lap=GoiApi 'don-tu/tao-moi' POST $taiKhoan.NoiDungDon -khoa $khoaBroker
        KiemTra 'Retry lúc broker ngắt không tạo đơn khác' ($lap.Ma -eq 200 -and $lap.DuLieu.id -eq $donId)
        KiemTra 'Retry không tạo sự kiện outbox thứ hai' ((GoiSql "SELECT COUNT(*) FROM OutboxMessage WHERE Body LIKE '%$donId%';") -eq 1)
    }
    finally { docker compose @compose start rabbitmq | Out-Null }
    if($donId){
        $conCho=1
        for($i=0;$i -lt 30;$i++){
            $conCho=GoiSql "SELECT COUNT(*) FROM OutboxMessage WHERE Body LIKE '%$donId%';"
            if($conCho -eq 0){break}
            Start-Sleep -Seconds 2
        }
        KiemTra 'Broker khôi phục: dispatcher gửi được sự kiện đang chờ' ($conCho -eq 0)
        KiemTra 'Đơn vẫn tồn tại sau khi khôi phục broker' ((GoiSql "SELECT COUNT(*) FROM DonTu WHERE Id='$donId';") -eq 1)
    }
}
finally {
    $ketQua|ConvertTo-Json -Depth 6|Set-Content (Join-Path $thuMuc 'KetQuaPhuThuocNghiPhep.json')
    Pop-Location
    Write-Host "Đã ghi $($ketQua.Count) kiểm tra phụ thuộc."
}
