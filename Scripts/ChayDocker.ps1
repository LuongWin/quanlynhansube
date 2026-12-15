[CmdletBinding()]
param([switch]$BienDichLai)
$ErrorActionPreference='Stop'
$gocDuAn=Split-Path -Parent $PSScriptRoot
if(Test-Path (Join-Path $gocDuAn 'KiemTraChay/ChuyenSqlWindows/DaChuyen.json')) {
    throw 'Máy còn cấu hình SQL Server Windows. Cần hoàn tất chuyển dữ liệu về Docker trước.'
}
Push-Location $gocDuAn
try {
    $thamSo=@('compose','up','-d','--wait','--wait-timeout','600')
    if($BienDichLai){$thamSo+='--build'}
    docker @thamSo
    if($LASTEXITCODE -ne 0){throw 'Docker chưa khởi động đủ dịch vụ. Xem docker compose ps và docker compose logs.'}
    Write-Host 'Backend Docker đã sẵn sàng tại http://localhost:5214. Chạy npm start trong thư mục frontend.'
} finally {Pop-Location}
