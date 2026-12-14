<# .SYNOPSIS Chỉ dừng các tiến trình đã lưu và xác minh đúng DLL trong repo này. #>
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$gocDuAn=Split-Path -Parent $PSScriptRoot
$tepPid=Join-Path $gocDuAn 'KiemTraChay/BonService/TienTrinh.json'
if(-not (Test-Path $tepPid)){return}
foreach($muc in (Get-Content -Raw $tepPid|ConvertFrom-Json)){
    $tienTrinh=Get-CimInstance Win32_Process -Filter "ProcessId=$($muc.Pid)"
    if(-not $tienTrinh){continue}
    $tepDll=[IO.Path]::GetFullPath($muc.TepDll)
    if(-not $tepDll.StartsWith((Join-Path $gocDuAn 'src/DichVu/').Replace('/','\'),[StringComparison]::OrdinalIgnoreCase) -or $tienTrinh.Name -ne 'dotnet.exe' -or -not $tienTrinh.CommandLine.Contains($tepDll)){
        throw "PID $($muc.Pid) không khớp DLL đã lưu; không dừng tiến trình này."
    }
    Stop-Process -Id $muc.Pid -Force
    Write-Host "Đã dừng $($muc.Ten)."
}
