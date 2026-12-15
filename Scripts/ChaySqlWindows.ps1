[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$gocDuAn=Split-Path -Parent $PSScriptRoot
Push-Location $gocDuAn
try {
    $dichVuSql=Get-Service MSSQLSERVER
    if($dichVuSql.Status -ne 'Running'){throw 'Cần khởi động SQL Server (MSSQLSERVER) trên Windows.'}
    docker compose up -d --wait redis rabbitmq clamav
    if($LASTEXITCODE -ne 0){throw 'Không khởi động được Redis/RabbitMQ/ClamAV.'}
    & (Join-Path $PSScriptRoot 'ChayBonService.ps1')
} finally {Pop-Location}
