# Cập nhật mục lục và xuất PDF bằng một phiên Word riêng chạy ẩn.
$ErrorActionPreference = 'Stop'
$tepWord = Join-Path (Split-Path -Parent $PSScriptRoot) 'BaoCaoTongQuanDuAn_KienTrucNghiepVu.docx'
$tepPdf = Join-Path $PSScriptRoot 'BaoCaoMoRongKiemTra.pdf'
$ungDung = $null
$taiLieu = $null
try {
    $ungDung = New-Object -ComObject Word.Application
    $ungDung.Visible = $false
    $ungDung.DisplayAlerts = 0
    $ungDung.AutomationSecurity = 3
    $taiLieu = $ungDung.Documents.Open($tepWord,$false,$false,$false)
    if ($taiLieu.ReadOnly) { throw 'Tài liệu đang chỉ đọc, chưa thể cập nhật trực tiếp.' }
    $taiLieu.Repaginate()
    $taiLieu.Fields.Update() | Out-Null
    foreach ($mucLuc in $taiLieu.TablesOfContents) { $mucLuc.Update() }
    foreach ($maKieu in @(-20,-21)) {
        $kieu = $taiLieu.Styles.Item($maKieu)
        $kieu.Font.Name = 'Times New Roman'
        $kieu.Font.Size = $(if ($maKieu -eq -20) { 11 } else { 10 })
        $kieu.Font.Color = 0
        $kieu.ParagraphFormat.LineSpacingRule = 0
        $kieu.ParagraphFormat.SpaceBefore = 0
        $kieu.ParagraphFormat.SpaceAfter = $(if ($maKieu -eq -20) { 2 } else { 0 })
    }
    $taiLieu.Repaginate()
    foreach ($mucLuc in $taiLieu.TablesOfContents) { $mucLuc.UpdatePageNumbers() }
    $taiLieu.Save()
    $taiLieu.ExportAsFixedFormat($tepPdf,17)
    Write-Output ('PAGES='+$taiLieu.ComputeStatistics(2))
    Write-Output ('SECTIONS='+$taiLieu.Sections.Count)
} finally {
    if ($null -ne $taiLieu) { $taiLieu.Close(0); [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($taiLieu) }
    if ($null -ne $ungDung) { $ungDung.Quit(); [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($ungDung) }
}

