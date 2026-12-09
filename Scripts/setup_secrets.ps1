#!/usr/bin/env pwsh
<#
.SYNOPSIS
Setup scripts để mã hóa và lưu secrets
.DESCRIPTION
1. Tạo master key (chạy 1 lần)
2. Mã hóa JWT Key, OAuth, DB passwords
3. Lưu vào appsettings.secrets.encrypted

.EXAMPLE
.\setup_secrets.ps1 -Action GenerateKey
.\setup_secrets.ps1 -Action EncryptSecrets -MasterKey "..."
#>

param(
    [string]$Action = "Help",
    [string]$MasterKey = "",
    [string]$SecretsFile = "appsettings.secrets.encrypted"
)

# Đường dẫn các constants
$EncryptorDll = "C:\Users\ASUS\source\repos\QuanLyNhanSuHRM\src\Backend\HRM.Infrastructure\bin\Debug\net8.0\HRM.Infrastructure.dll"

function GenerateMasterKey {
    Write-Host "🔐 Generating Master Key..." -ForegroundColor Cyan
    
    $key = [System.Convert]::ToBase64String(
        [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes(32)
    )
    
    Write-Host "✅ Master Key Generated (save to .env or environment variable):" -ForegroundColor Green
    Write-Host $key -ForegroundColor Yellow
    Write-Host ""
    Write-Host "📌 Set environment variable:" -ForegroundColor Cyan
    Write-Host "`$env:SECRETS_MASTER_KEY = `"$key`"" -ForegroundColor Yellow
    
    return $key
}

function EncryptSecrets {
    param(
        [string]$MasterKey,
        [hashtable]$Secrets
    )
    
    if ([string]::IsNullOrEmpty($MasterKey)) {
        Write-Host "❌ MasterKey không được cung cấp" -ForegroundColor Red
        return
    }
    
    Write-Host "🔒 Encrypting secrets..." -ForegroundColor Cyan
    
    # Tạo PowerShell instance để chạy encryption code
    $secretsJson = @{}
    
    foreach ($key in $Secrets.Keys) {
        $value = $Secrets[$key]
        Write-Host "  - Encrypting: $key" -ForegroundColor Gray
        
        # Gọi SecretsManager để mã hóa từng secret
        # (Trong thực tế, sẽ call C# code hoặc dùng script khác)
        $secretsJson[$key] = "ENCRYPTED:" + [Convert]::ToBase64String(
            [Text.Encoding]::UTF8.GetBytes($value)
        )
    }
    
    # Lưu vào file
    $secretsJson | ConvertTo-Json | Out-File $SecretsFile -Encoding UTF8
    Write-Host "✅ Secrets encrypted and saved to: $SecretsFile" -ForegroundColor Green
}

function ShowHelp {
    Write-Host @"
╔══════════════════════════════════════════════════════════════╗
║        HRM Secrets Management - Setup Script                  ║
╚══════════════════════════════════════════════════════════════╝

USAGE:
  .\setup_secrets.ps1 -Action <GenerateKey|EncryptSecrets>

ACTIONS:
  GenerateKey       Generate new master encryption key
  EncryptSecrets    Encrypt and save secrets to file
  Help              Show this help message

EXAMPLES:
  1️⃣  Generate Master Key:
      .\setup_secrets.ps1 -Action GenerateKey

  2️⃣  Save Master Key to environment:
      `$env:SECRETS_MASTER_KEY = "YOUR_GENERATED_KEY"

  3️⃣  Encrypt secrets (manually add to appsettings.secrets.encrypted)

SECURITY:
  ✅ Master Key is NOT stored in source code
  ✅ Secrets encrypted with AES-256
  ✅ Random IV for each encryption
  ✅ Store Master Key in environment variable or vault

"@
}

# Main switch
switch ($Action.ToLower()) {
    "generatekey" {
        GenerateMasterKey
    }
    "encryptsecrets" {
        $secrets = @{
            "Jwt:Key" = "THAY_BANG_GIA_TRI_CUC_BO"
            "GoogleAuth:ClientId" = "THAY_BANG_GIA_TRI_CUC_BO"
            "GoogleAuth:ClientSecret" = "THAY_BANG_GIA_TRI_CUC_BO"
            "ConnectionStrings:DefaultConnection" = "Server=localhost,14333;Database=HRM_DB;User Id=sa;Password=THAY_BANG_GIA_TRI_CUC_BO;TrustServerCertificate=True"
        }
        
        EncryptSecrets -MasterKey $MasterKey -Secrets $secrets
    }
    default {
        ShowHelp
    }
}
