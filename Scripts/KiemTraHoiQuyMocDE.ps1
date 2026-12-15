<# .SYNOPSIS Chạy năm bộ hồi quy trên Gateway thử riêng và lưu kết quả trong MocDE. #>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$goc = Split-Path -Parent $PSScriptRoot
Push-Location $goc
try {
    $thuMuc = 'KiemTraChay/MocDE'
    New-Item -ItemType Directory -Path "$thuMuc/Scripts" -Force | Out-Null
    $loi = @()
    foreach ($ten in 'NhanSu','NghiPhep','DuAn','ThongBao','Nen') {
        $tep = "KiemTra$ten.ps1"
        $noiDung = (Get-Content "Scripts/$tep" -Raw).Replace('localhost:5214','localhost:15214')
        if ($noiDung -match 'docker compose|14335|127.0.0.1:5214') { throw "Cần đối chiếu môi trường của $tep." }
        $noiDung | Set-Content "$thuMuc/Scripts/$tep"
        pwsh -NoProfile -File "$thuMuc/Scripts/$tep" -diaChiApi http://localhost:15214/api *> "$thuMuc/$ten.log"
        if ($LASTEXITCODE) { $loi += $ten }
        Get-Content "$thuMuc/$ten.log" -Tail 1
    }
    if ($loi.Count) { throw "Các nhóm chưa đạt $($loi -join ', ')." }
}
finally { Pop-Location }
