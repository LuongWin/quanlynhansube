#!/usr/bin/env pwsh
<#
.SYNOPSIS
Encrypt plaintext appsettings.secrets.encrypted file using Master Key

.PARAMETER MasterKey
Master encryption key (32+ characters)

.PARAMETER InputFile
Plaintext JSON file path

.PARAMETER OutputFile
Encrypted output file path
#>

param(
    [Parameter(Mandatory=$true)]
    [string]$MasterKey,
    
    [Parameter(Mandatory=$false)]
    [string]$InputFile = "src/Backend/appsettings.secrets.encrypted",
    
    [Parameter(Mandatory=$false)]
    [string]$OutputFile = "src/Backend/appsettings.secrets.encrypted"
)

# Check if input file exists
if (-not (Test-Path $InputFile)) {
    Write-Host "❌ Input file not found: $InputFile" -ForegroundColor Red
    exit 1
}

# Check Master Key length
if ($MasterKey.Length -lt 32) {
    Write-Host "❌ Master Key must be >= 32 characters" -ForegroundColor Red
    exit 1
}

# Read plaintext JSON
$plainJson = Get-Content $InputFile -Raw
$plainDict = $plainJson | ConvertFrom-Json | ConvertTo-Hashtable

# Create C# encryption helper
$encryptionCode = @"
using System;
using System.Security.Cryptography;
using System.Text;
using System.IO;

public class SecretEncryptor
{
    public static string EncryptString(string plainText, string key)
    {
        if (string.IsNullOrEmpty(plainText)) return plainText;

        byte[] iv = new byte[16];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(iv);
        }

        byte[] encryptedData;
        using (Aes aes = Aes.Create())
        {
            aes.Key = Encoding.UTF8.GetBytes(key.PadRight(32).Substring(0, 32));
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
            using (MemoryStream ms = new MemoryStream())
            {
                using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                {
                    using (StreamWriter sw = new StreamWriter(cs, Encoding.UTF8))
                    {
                        sw.Write(plainText);
                    }
                    encryptedData = ms.ToArray();
                }
            }
        }

        byte[] result = new byte[iv.Length + encryptedData.Length];
        Buffer.BlockCopy(iv, 0, result, 0, iv.Length);
        Buffer.BlockCopy(encryptedData, 0, result, iv.Length, encryptedData.Length);

        return Convert.ToBase64String(result);
    }
}
"@

# Compile encryption code
Add-Type -TypeDefinition $encryptionCode -Language CSharp

# Encrypt each secret
$encryptedDict = @{}
$plainDict.PSObject.Properties | ForEach-Object {
    $key = $_.Name
    $value = $_.Value
    $encrypted = [SecretEncryptor]::EncryptString($value, $MasterKey)
    $encryptedDict[$key] = $encrypted
    Write-Host "✅ Encrypted: $key" -ForegroundColor Green
}

# Convert to JSON and save
$encryptedJson = $encryptedDict | ConvertTo-Json
$encryptedJson | Set-Content $OutputFile -Encoding UTF8

Write-Host "✅ Secrets encrypted and saved to: $OutputFile" -ForegroundColor Green
Write-Host ""
Write-Host "📝 Summary:" -ForegroundColor Cyan
Write-Host "  - Master Key: $MasterKey" -ForegroundColor Yellow
Write-Host "  - Input file: $InputFile" -ForegroundColor Yellow
Write-Host "  - Output file: $OutputFile" -ForegroundColor Yellow
Write-Host "  - Encrypted secrets: $($encryptedDict.Count)" -ForegroundColor Yellow
