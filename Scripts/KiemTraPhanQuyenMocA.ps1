<# .SYNOPSIS Chạy bộ kiểm thử phân quyền trên database SQL ngẫu nhiên. #>
[CmdletBinding()]
param([ValidateSet('MocA','MocBC','MocDE')] [string] $Moc = 'MocA')
$ErrorActionPreference = 'Stop'
$gocDuAn = Split-Path -Parent $PSScriptRoot
$tepMoiTruong = Join-Path $gocDuAn '.env'
$matKhauSql = $null
foreach ($dong in Get-Content -LiteralPath $tepMoiTruong -Encoding UTF8) {
    if ($dong -match '^MAT_KHAU_SQL=(.*)$') { $matKhauSql = $Matches[1].Trim().Trim('"').Trim("'"); break }
}
if (-not $matKhauSql) { throw 'Thiếu MAT_KHAU_SQL trong .env; không dùng kết nối mặc định.' }
$chuoiCu = $env:KIEM_THU_SQL
try {
    # Chuỗi kết nối chỉ truyền qua môi trường, không in vào log hoặc dòng lệnh.
    $cong = if ($Moc -eq 'MocDE') { 15335 } else { 14335 }
    $env:KIEM_THU_SQL = "Server=127.0.0.1,$cong" + ';Database=master;User Id=sa;Password="' +
        $matKhauSql.Replace('"', '""') + '";TrustServerCertificate=True;Encrypt=False'
    $thamSo = @()
    if ($Moc -eq 'MocA') { $thamSo = @('--filter', 'TestCategory!=MocB&TestCategory!=MocC') }
    dotnet test (Join-Path $gocDuAn 'KiemThu/PhanQuyen.MocA/PhanQuyen.MocA.csproj') --no-restore @thamSo `
        --logger "trx;LogFileName=KetQuaPhanQuyen$Moc.trx" --results-directory (Join-Path $gocDuAn "KiemTraChay/$Moc")
    if ($LASTEXITCODE -ne 0) { throw "Kiểm thử không đạt. Xem kết quả trong KiemTraChay/$Moc." }
}
finally { $env:KIEM_THU_SQL = $chuoiCu }
