# Script to restart HRM Backend

Write-Host "🔴 Stopping backend..." -ForegroundColor Red
Get-Process | Where-Object {$_.ProcessName -like "*HRM.Api*"} | Stop-Process -Force
Start-Sleep -Seconds 2

Write-Host "🔨 Building backend..." -ForegroundColor Yellow
cd "c:\Users\ASUS\source\repos\QuanLyNhanSuHRM"
dotnet build src/Backend/HRM.Api/HRM.Api.csproj

if ($LASTEXITCODE -eq 0) {
    Write-Host "✅ Build succeeded!" -ForegroundColor Green
    Write-Host "🚀 Starting backend..." -ForegroundColor Cyan
    cd src/Backend/HRM.Api
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "dotnet run"
    Write-Host "✅ Backend started in new window!" -ForegroundColor Green
} else {
    Write-Host "❌ Build failed! Check errors above." -ForegroundColor Red
}
