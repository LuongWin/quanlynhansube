# PowerShell script to run SQL migration
# Migrates ThanhVienCuocTroChuyen from NhanVienId to TaiKhoanId

$ErrorActionPreference = "Stop"

# SQL Server connection settings
$ServerInstance = "localhost"  # Change if needed
$Database = "HRM"              # Your database name
$SqlFile = "$PSScriptRoot\migrate_chat_to_taikhoanid.sql"

Write-Host "================================" -ForegroundColor Cyan
Write-Host "Chat Migration to TaiKhoanId" -ForegroundColor Cyan
Write-Host "================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Server: $ServerInstance" -ForegroundColor Yellow
Write-Host "Database: $Database" -ForegroundColor Yellow
Write-Host "SQL File: $SqlFile" -ForegroundColor Yellow
Write-Host ""

# Check if SQL file exists
if (-not (Test-Path $SqlFile)) {
    Write-Host "❌ Error: SQL file not found at $SqlFile" -ForegroundColor Red
    exit 1
}

Write-Host "Reading SQL script..." -ForegroundColor Green
$SqlScript = Get-Content $SqlFile -Raw

try {
    Write-Host "Connecting to SQL Server..." -ForegroundColor Green
    
    # Use Invoke-Sqlcmd if available (requires SqlServer module)
    if (Get-Command Invoke-Sqlcmd -ErrorAction SilentlyContinue) {
        Write-Host "Executing migration..." -ForegroundColor Green
        Invoke-Sqlcmd -ServerInstance $ServerInstance -Database $Database -Query $SqlScript -Verbose
        Write-Host ""
        Write-Host "✅ Migration completed successfully!" -ForegroundColor Green
    }
    else {
        # Fallback: Use sqlcmd.exe command line tool
        Write-Host "SqlServer module not found. Using sqlcmd.exe..." -ForegroundColor Yellow
        
        $TempFile = [System.IO.Path]::GetTempFileName() + ".sql"
        Set-Content -Path $TempFile -Value $SqlScript
        
        $result = & sqlcmd -S $ServerInstance -d $Database -i $TempFile -b
        
        Remove-Item $TempFile -Force
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host ""
            Write-Host "✅ Migration completed successfully!" -ForegroundColor Green
            Write-Host $result
        }
        else {
            Write-Host ""
            Write-Host "❌ Migration failed!" -ForegroundColor Red
            Write-Host $result
            exit 1
        }
    }
}
catch {
    Write-Host ""
    Write-Host "❌ Error executing migration:" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "================================" -ForegroundColor Cyan
Write-Host "Next Steps:" -ForegroundColor Cyan
Write-Host "1. Start backend: dotnet run" -ForegroundColor White
Write-Host "2. Reload frontend (F5)" -ForegroundColor White
Write-Host "3. Start a new chat conversation" -ForegroundColor White
Write-Host "4. Conversation name will show username (e.g., 'admin')" -ForegroundColor White
Write-Host "================================" -ForegroundColor Cyan
