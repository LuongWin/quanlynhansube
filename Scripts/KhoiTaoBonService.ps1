<# .SYNOPSIS Tạo bốn database và cấu hình riêng; không đổi dữ liệu database nền. #>
[CmdletBinding()]
param([switch]$ChiTaoCauHinh)
$ErrorActionPreference = 'Stop'
$gocDuAn = Split-Path -Parent $PSScriptRoot
$dungSqlWindows = Test-Path (Join-Path $gocDuAn 'KiemTraChay/ChuyenSqlWindows/DaChuyen.json')
$thuMucLocal = Join-Path $gocDuAn 'KiemTraChay/BonService'
New-Item -ItemType Directory -Path $thuMucLocal -Force | Out-Null
$tepBiMat = Join-Path $thuMucLocal 'CauHinh.json'
$cauHinhNhanSu = Join-Path $gocDuAn 'src/DichVu/NhanSu.Api/appsettings.Development.json'
$cauHinhNen = if (Test-Path $cauHinhNhanSu) { $cauHinhNhanSu } else { Join-Path $thuMucLocal 'CauHinhNen.json' }
if (-not (Test-Path $cauHinhNen)) { & (Join-Path $PSScriptRoot 'KhoiTaoMoiTruong.ps1') }
$nen = Get-Content -Raw $cauHinhNen | ConvertFrom-Json
if (-not (Test-Path $tepBiMat)) {
    $biMat = @{ Jwt = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)); DichVu = @{} }
    foreach ($ten in @('NhanSu','NghiPhep','DuAn','ThongBao')) {
        $biMat.DichVu[$ten] = @{
            UngDung = 'Aa1!' + [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
            Migration = 'Aa1!' + [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
        }
    }
    $biMat | ConvertTo-Json -Depth 8 | Set-Content $tepBiMat
}
$biMat = Get-Content -Raw $tepBiMat | ConvertFrom-Json -AsHashtable
if (-not $biMat.ContainsKey('KhoaNoiBoNghiPhep')) {
    $biMat.KhoaNoiBoNghiPhep = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    $biMat | ConvertTo-Json -Depth 8 | Set-Content $tepBiMat
}
if (-not $biMat.ContainsKey('KhoaNoiBoDuAn')) {
    $biMat.KhoaNoiBoDuAn = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    $biMat | ConvertTo-Json -Depth 8 | Set-Content $tepBiMat
}
if (-not $biMat.ContainsKey('KhoaNoiBoThongBao')) {
    $biMat.KhoaNoiBoThongBao = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    $biMat | ConvertTo-Json -Depth 8 | Set-Content $tepBiMat
}
$lenhSql = [Collections.Generic.List[string]]::new()
$lenhSql.Add('USE master;')
$lenhSql.Add('GO')
$envDocker = [Collections.Generic.List[string]]::new()
$cacDongEnvGoc = @(Get-Content (Join-Path $gocDuAn '.env') | Where-Object {
    $_ -match '^(MAT_KHAU_SQL|MAT_KHAU_REDIS|MAT_KHAU_RABBITMQ)='
})
$envDocker.AddRange([string[]]$cacDongEnvGoc)
$envDocker.Add("KHOA_JWT_BON_SERVICE=$($biMat.Jwt)")
$envDocker.Add("KHOA_MA_HOA_BON_SERVICE=$($nen.Security.EncryptionKey)")
$envDocker.Add("KHOA_NOI_BO_NGHI_PHEP=$($biMat.KhoaNoiBoNghiPhep)")
$envDocker.Add("KHOA_NOI_BO_DU_AN=$($biMat.KhoaNoiBoDuAn)")
$envDocker.Add("KHOA_NOI_BO_THONG_BAO=$($biMat.KhoaNoiBoThongBao)")
foreach ($ten in @('NhanSu','NghiPhep','DuAn','ThongBao')) {
    $database = "NhanSuMoi$ten"
    $taiKhoan = "api_$ten"
    $taiKhoanMigration = "migration_$ten"
    $matKhau = $biMat.DichVu[$ten].UngDung
    $matKhauMigration = $biMat.DichVu[$ten].Migration
    $lenhSql.Add("IF DB_ID(N'$database') IS NULL EXEC('CREATE DATABASE [$database]');")
    foreach ($dangNhap in @(@{Ten=$taiKhoan;MatKhau=$matKhau},@{Ten=$taiKhoanMigration;MatKhau=$matKhauMigration})) {
        $lenhSql.Add("IF SUSER_ID(N'$($dangNhap.Ten)') IS NULL CREATE LOGIN [$($dangNhap.Ten)] WITH PASSWORD=N'$($dangNhap.MatKhau)', CHECK_POLICY=ON;")
    }
    $lenhSql.Add('GO')
    $lenhSql.Add("USE [$database];")
    $lenhSql.Add("IF USER_ID(N'$taiKhoan') IS NULL CREATE USER [$taiKhoan] FOR LOGIN [$taiKhoan];")
    $lenhSql.Add("IF USER_ID(N'$taiKhoanMigration') IS NULL CREATE USER [$taiKhoanMigration] FOR LOGIN [$taiKhoanMigration];")
    $lenhSql.Add("ALTER ROLE db_datareader ADD MEMBER [$taiKhoan]; ALTER ROLE db_datawriter ADD MEMBER [$taiKhoan];")
    $lenhSql.Add("ALTER ROLE db_owner ADD MEMBER [$taiKhoanMigration];")
    $lenhSql.Add('GO')
    $lenhSql.Add('USE master;')
    $lenhSql.Add('GO')
    $ketNoiSql = if ($dungSqlWindows) { "Server=.;Database=$database;Integrated Security=True;Encrypt=True;TrustServerCertificate=True" } else { "Server=127.0.0.1,14335;Database=$database;User Id=$taiKhoan;Password=$matKhau;TrustServerCertificate=True;Encrypt=False" }
    $local = @{
        ConnectionStrings = @{ DefaultConnection = $ketNoiSql; Redis=$nen.ConnectionStrings.Redis }
        Jwt = @{ Key=$biMat.Jwt; Issuer='NhanSuMoi.NhanSu'; Audience='NhanSuMoi.BonService'; ExpireMinutes=60 }
        Security = $nen.Security; EncryptionSettings=$nen.EncryptionSettings; RabbitMq=$nen.RabbitMq
        LienService = @{KhoaNghiPhep=$biMat.KhoaNoiBoNghiPhep;KhoaDuAn=$biMat.KhoaNoiBoDuAn;KhoaThongBao=$biMat.KhoaNoiBoThongBao;NhanSuUrl='http://localhost:5215/';DuAnUrl='http://localhost:5217/'}
    }
    $local | ConvertTo-Json -Depth 12 | Set-Content (Join-Path $gocDuAn "src/DichVu/$ten.Api/appsettings.Development.json")
    $envDocker.Add("MAT_KHAU_API_$($ten.ToUpperInvariant())=$matKhau")
    $envDocker.Add("MAT_KHAU_MIGRATION_$($ten.ToUpperInvariant())=$matKhauMigration")
}
$envDocker | Set-Content (Join-Path $gocDuAn '.env.bon-service')
$envDocker | Set-Content (Join-Path $gocDuAn '.env')
if ($ChiTaoCauHinh) { Write-Host 'Đã tạo cấu hình local; chưa thay đổi SQL.'; return }
if ($dungSqlWindows) {
    Write-Host 'Đã giữ cấu hình SQL Server Windows, xác thực Windows. Dùng CapNhatDatabaseBonService.ps1 để chạy migration khi cần.'
    return
}
# SQL chứa mật khẩu chỉ đi qua stdin; không in ra log hay đưa lên Git.
Push-Location $gocDuAn
try {
    $lenhSql -join "`n" | docker compose exec -T sqlserver sh -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b'
    if ($LASTEXITCODE -ne 0) { throw 'Không tạo được database/user SQL.' }
    Write-Host 'Đã chuẩn bị bốn database và bốn cặp user ứng dụng/migration.'
}
finally { Pop-Location }

