<# .SYNOPSIS Chạy kiểm thử phân quyền, tùy chọn SQL Server cô lập của mốc D và E. #>
param([switch]$MoiTruongRieng)
$moc = if ($MoiTruongRieng) { 'MocDE' } else { 'MocBC' }
& (Join-Path $PSScriptRoot 'KiemTraPhanQuyenMocA.ps1') -Moc $moc
