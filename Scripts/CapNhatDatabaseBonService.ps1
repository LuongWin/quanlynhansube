<# .SYNOPSIS Chạy migration và seed với tài khoản triển khai riêng; API thường không có quyền DDL. #>
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$gocDuAn=Split-Path -Parent $PSScriptRoot
$biMat=Get-Content -Raw (Join-Path $gocDuAn 'KiemTraChay/BonService/CauHinh.json')|ConvertFrom-Json -AsHashtable
$giaTriCu=$env:ConnectionStrings__Migration
try {
    foreach($ten in @('NhanSu','NghiPhep','DuAn','ThongBao')) {
        $matKhau=$biMat.DichVu[$ten].Migration
        $env:ConnectionStrings__Migration="Server=127.0.0.1,14335;Database=NhanSuMoi$ten;User Id=migration_$ten;Password=$matKhau;TrustServerCertificate=True;Encrypt=False"
        $tepCauHinh=Join-Path $gocDuAn "src/DichVu/$ten.Api/appsettings.Development.json"
        $cauHinh=Get-Content -Raw $tepCauHinh | ConvertFrom-Json
        if ($cauHinh.ConnectionStrings.Migration) {
            $env:ConnectionStrings__Migration=$cauHinh.ConnectionStrings.Migration
        } elseif ($cauHinh.ConnectionStrings.DefaultConnection -match 'Integrated Security=True') {
            $env:ConnectionStrings__Migration=$cauHinh.ConnectionStrings.DefaultConnection
        }
        Push-Location (Join-Path $gocDuAn "src/DichVu/$ten.Api")
        try {
            dotnet run --no-build --launch-profile http -- --khoi-tao-db
            if($LASTEXITCODE -ne 0){throw "Migration $ten thất bại."}
        } finally { Pop-Location }
    }
} finally { $env:ConnectionStrings__Migration=$giaTriCu }
