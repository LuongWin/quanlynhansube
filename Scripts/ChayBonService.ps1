<# .SYNOPSIS Chạy Gateway và bốn API bằng SDK, ghi PID/log riêng cho mốc bốn service. #>
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$gocDuAn=Split-Path -Parent $PSScriptRoot
$thuMucLog=Join-Path $gocDuAn 'KiemTraChay/BonService'
New-Item -ItemType Directory -Path $thuMucLog -Force|Out-Null
$cacDichVu=@(@{Ten='NhanSu';Cong=5215},@{Ten='NghiPhep';Cong=5216},@{Ten='DuAn';Cong=5217},@{Ten='ThongBao';Cong=5218},@{Ten='Gateway';Cong=5214})
foreach($dichVu in $cacDichVu){
    if(Get-NetTCPConnection -State Listen -LocalPort $dichVu.Cong -ErrorAction SilentlyContinue){throw "Cổng $($dichVu.Cong) đang được dùng. Dừng đúng ứng dụng trước khi chạy."}
    if(-not (Test-Path (Join-Path $gocDuAn "src/DichVu/$($dichVu.Ten).Api/bin/Debug/net8.0/$($dichVu.Ten).Api.dll"))){throw 'Build src/DichVu/BonService.sln trước.'}
}
$tienTrinh=@()
foreach($dichVu in $cacDichVu){
    $ten=$dichVu.Ten
    $thuMuc=Join-Path $gocDuAn "src/DichVu/$ten.Api"
    $tepDll=Join-Path $thuMuc "bin/Debug/net8.0/$ten.Api.dll"
    $tienTrinhMoi=Start-Process dotnet -ArgumentList @("`"$tepDll`"") -WorkingDirectory $thuMuc -WindowStyle Hidden -Environment @{ASPNETCORE_ENVIRONMENT='Development';ASPNETCORE_URLS="http://localhost:$($dichVu.Cong)";TepTin__ClamAv__MayChu='127.0.0.1';TepTin__ClamAv__Cong='13310'} -RedirectStandardOutput (Join-Path $thuMucLog "$ten.out.log") -RedirectStandardError (Join-Path $thuMucLog "$ten.err.log") -PassThru
    $tienTrinh+=@{Ten=$ten;Cong=$dichVu.Cong;Pid=$tienTrinhMoi.Id;TepDll=$tepDll}
    $tienTrinh|ConvertTo-Json|Set-Content (Join-Path $thuMucLog 'TienTrinh.json')
}
Write-Host 'Đã khởi động năm tiến trình. Gateway: http://localhost:5214; FE tiếp tục dùng 4200.'
Write-Host 'Log và PID: KiemTraChay/BonService/. Dùng health endpoint để xác nhận sẵn sàng.'
