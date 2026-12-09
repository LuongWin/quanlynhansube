# 🚨 Auto-Fix Chat Errors Script

Write-Host "=== CHAT ERROR AUTO-FIX ===" -ForegroundColor Cyan
Write-Host ""

# Step 1: Kill existing processes
Write-Host "Step 1: Killing existing processes..." -ForegroundColor Yellow
Get-Process | Where-Object { $_.ProcessName -like "*dotnet*" -or $_.ProcessName -like "*node*" } | Stop-Process -Force 2>$null
Start-Sleep -Seconds 2
Write-Host "✅ Processes killed" -ForegroundColor Green
Write-Host ""

# Step 2: Check Docker
Write-Host "Step 2: Checking Docker containers..." -ForegroundColor Yellow
$dockerRunning = docker ps 2>$null
if ($?) {
    Write-Host "✅ Docker is running" -ForegroundColor Green
    
    # Check SQL Server container
    $sqlContainer = docker ps --filter "name=sql" --format "{{.Names}}"
    if ($sqlContainer) {
        Write-Host "✅ SQL Server container: $sqlContainer" -ForegroundColor Green
    } else {
        Write-Host "⚠️ SQL Server not running. Starting..." -ForegroundColor Yellow
        docker-compose up -d
        Start-Sleep -Seconds 10
        Write-Host "✅ Docker services started" -ForegroundColor Green
    }
} else {
    Write-Host "❌ Docker not running! Please start Docker Desktop" -ForegroundColor Red
    exit 1
}
Write-Host ""

# Step 3: Build Backend
Write-Host "Step 3: Building Backend..." -ForegroundColor Yellow
Push-Location "src\Backend\HRM.Api"
$buildResult = dotnet build --configuration Debug 2>&1 | Select-String "Build succeeded|Build FAILED"
if ($buildResult -like "*succeeded*") {
    Write-Host "✅ Backend build: SUCCESS" -ForegroundColor Green
} else {
    Write-Host "❌ Backend build: FAILED" -ForegroundColor Red
    Write-Host $buildResult
    Pop-Location
    exit 1
}
Pop-Location
Write-Host ""

# Step 4: Start Backend (background)
Write-Host "Step 4: Starting Backend..." -ForegroundColor Yellow
Push-Location "src\Backend\HRM.Api"
Start-Process -FilePath "dotnet" -ArgumentList "run" -WindowStyle Minimized
Pop-Location
Start-Sleep -Seconds 5
Write-Host "✅ Backend starting..." -ForegroundColor Green
Write-Host ""

# Step 5: Start Frontend (background)
Write-Host "Step 5: Starting Frontend..." -ForegroundColor Yellow
Push-Location "..\quanlynhanfe"
Start-Process -FilePath "cmd.exe" -ArgumentList "/c ng serve" -WindowStyle Minimized
Pop-Location
Start-Sleep -Seconds 3
Write-Host "✅ Frontend starting..." -ForegroundColor Green
Write-Host ""

# Step 6: Wait for services
Write-Host "Step 6: Waiting for services to be ready..." -ForegroundColor Yellow
Start-Sleep -Seconds 10

# Check Backend
try {
    $backend = Invoke-WebRequest -Uri "http://localhost:5214" -Method GET -TimeoutSec 5 -ErrorAction SilentlyContinue
    Write-Host "✅ Backend: READY (http://localhost:5214)" -ForegroundColor Green
} catch {
    Write-Host "⚠️ Backend: Not responding yet (wait 10 more seconds)" -ForegroundColor Yellow
}

# Check Frontend
try {
    $frontend = Invoke-WebRequest -Uri "http://localhost:4200" -Method GET -TimeoutSec 5 -ErrorAction SilentlyContinue
    Write-Host "✅ Frontend: READY (http://localhost:4200)" -ForegroundColor Green
} catch {
    Write-Host "⚠️ Frontend: Not responding yet (wait 10 more seconds)" -ForegroundColor Yellow
}
Write-Host ""

# Final Instructions
Write-Host "=== NEXT STEPS ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "1. Open browser: http://localhost:4200" -ForegroundColor White
Write-Host "2. Open Console (F12) and run:" -ForegroundColor White
Write-Host "   localStorage.clear(); location.reload();" -ForegroundColor Yellow
Write-Host ""
Write-Host "3. Login: admin / Admin123!" -ForegroundColor White
Write-Host ""
Write-Host "4. Go to: Tin nhắn" -ForegroundColor White
Write-Host ""
Write-Host "5. If still 401 error:" -ForegroundColor White
Write-Host "   - Check backend console for errors" -ForegroundColor Yellow
Write-Host "   - Check F12 Network tab for failed requests" -ForegroundColor Yellow
Write-Host ""
Write-Host "6. If 500 error on chat create:" -ForegroundColor White
Write-Host "   - Look at backend console for exception details" -ForegroundColor Yellow
Write-Host "   - Share the error message for debugging" -ForegroundColor Yellow
Write-Host ""
Write-Host "=== SERVICES STARTED ===" -ForegroundColor Green
Write-Host "Backend: http://localhost:5214" -ForegroundColor White
Write-Host "Frontend: http://localhost:4200" -ForegroundColor White
Write-Host ""
Write-Host "Press Enter to exit (services will continue running)..." -ForegroundColor Gray
Read-Host
