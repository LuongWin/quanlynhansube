<# .SYNOPSIS Tạo cấu hình và mật khẩu riêng trên từng máy; không khởi động dịch vụ. #>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$gocDuAn = Split-Path -Parent $PSScriptRoot
$tepEnv = Join-Path $gocDuAn '.env'
$tepCauHinh = Join-Path $gocDuAn 'src/Backend/HRM.Api/appsettings.Development.json'
$tepTurn = Join-Path $gocDuAn 'docker/coturn/turnserver.local.conf'

# Giữ nguyên cấu hình đã tạo, tránh đổi mật khẩu khi volume đã có dữ liệu.
if (Test-Path -LiteralPath $tepEnv) {
    if ((Test-Path -LiteralPath $tepCauHinh) -and (Test-Path -LiteralPath $tepTurn)) {
        Write-Host 'Cấu hình local đã tồn tại; không đổi khóa hoặc mật khẩu.'
        exit 0
    }
    throw 'Đã có .env nhưng thiếu cấu hình local. Khôi phục các file đồng bộ trước khi tiếp tục; không tự sinh mật khẩu khác.'
}

function TaoChuoiNgauNhien {
    <# .SYNOPSIS Tạo chuỗi hex từ bộ sinh số ngẫu nhiên mật mã. #>
    param([int]$soByte = 24)
    $boSinh = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $mangByte = New-Object byte[] $soByte
        $boSinh.GetBytes($mangByte)
        return ([BitConverter]::ToString($mangByte)).Replace('-', '').ToLowerInvariant()
    }
    finally { $boSinh.Dispose() }
}

$matKhauSql = 'Aa1!' + (TaoChuoiNgauNhien)
$matKhauRedis = TaoChuoiNgauNhien
$matKhauRabbitMq = TaoChuoiNgauNhien
$khoaJwt = TaoChuoiNgauNhien 32
$khoaMaHoa = TaoChuoiNgauNhien 32
$matKhauTurn = TaoChuoiNgauNhien
$tepMau = Join-Path $gocDuAn 'src/Backend/HRM.Api/appsettings.Development.example.json'
$cauHinh = Get-Content -LiteralPath $tepMau -Raw -Encoding UTF8 | ConvertFrom-Json
$cauHinh.ConnectionStrings.DefaultConnection = "Server=127.0.0.1,14335;Database=NhanSuMoiNen;User Id=sa;Password=$matKhauSql;TrustServerCertificate=True;Encrypt=False"
$cauHinh.ConnectionStrings.Redis = "127.0.0.1:6381,password=$matKhauRedis,abortConnect=false"
$cauHinh.Jwt.Key = $khoaJwt
$cauHinh.Security.EncryptionKey = $khoaMaHoa
$cauHinh.EncryptionSettings.Key = $khoaMaHoa
$cauHinh.RabbitMq.Password = $matKhauRabbitMq
$cauHinh.WebRtcSettings.IceServers = @(
    @{ Urls = @('stun:127.0.0.1:3479') },
    @{ Urls = @('turn:127.0.0.1:3479?transport=udp', 'turn:127.0.0.1:3479?transport=tcp'); Username = 'nhansu'; Credential = $matKhauTurn }
)
if (Test-Path -LiteralPath $tepCauHinh) {
    $thuMucLuu = Join-Path $gocDuAn 'KiemTraChay/TruocKhoiTao'
    New-Item -ItemType Directory -Path $thuMucLuu -Force | Out-Null
    $tepLuu = Join-Path $thuMucLuu ('appsettings.Development.' + [guid]::NewGuid().ToString('N') + '.json')
    Copy-Item -LiteralPath $tepCauHinh -Destination $tepLuu
}
$maHoaUtf8 = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllText($tepCauHinh, ($cauHinh | ConvertTo-Json -Depth 12), $maHoaUtf8)
$noiDungTurn = @"
listening-port=3478
realm=nhansu-moi.local
fingerprint
lt-cred-mech
user=nhansu:$matKhauTurn
min-port=49160
max-port=49200
no-cli
no-tls
no-dtls
"@
[IO.File]::WriteAllText($tepTurn, $noiDungTurn, $maHoaUtf8)
$noiDungEnv = "MAT_KHAU_SQL=$matKhauSql`nMAT_KHAU_REDIS=$matKhauRedis`nMAT_KHAU_RABBITMQ=$matKhauRabbitMq`n"
[IO.File]::WriteAllText($tepEnv, $noiDungEnv, $maHoaUtf8)
Write-Host 'Đã tạo cấu hình Development, .env và TURN riêng. Các file này không đưa lên Git.'
Write-Host 'Tiếp theo: docker compose up -d --wait (cần Docker Desktop đang chạy).'
