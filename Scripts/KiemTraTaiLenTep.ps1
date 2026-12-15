[CmdletBinding()]
param(
    [string]$GatewayUrl = 'http://localhost:5214',
    [string]$TenDangNhap = 'admin',
    [string]$MatKhau = $env:HRM_KIEM_THU_MAT_KHAU
)
$ErrorActionPreference = 'Stop'
if (-not $MatKhau) { $MatKhau = 'Admin@123' }
$gocDuAn = Split-Path -Parent $PSScriptRoot
$ketQua = [Collections.Generic.List[object]]::new()
$tepDaTao = [Collections.Generic.List[object]]::new()
$http = [Net.Http.HttpClient]::new()
$http.Timeout = [TimeSpan]::FromSeconds(30)
function KiemTra([string]$ten, [bool]$dat) {
    $ketQua.Add(@{ Ten = $ten; Dat = $dat })
    if (-not $dat) { throw "Không đạt: $ten" }
}
function TaiTep([string]$diaChi, [string]$ten, [byte[]]$noiDung) {
    $duLieu = [Net.Http.MultipartFormDataContent]::new()
    try {
        $duLieu.Add([Net.Http.ByteArrayContent]::new($noiDung), 'file', $ten)
        return $http.PostAsync($GatewayUrl + $diaChi, $duLieu).GetAwaiter().GetResult()
    } finally { $duLieu.Dispose() }
}
try {
    $dangNhap = Invoke-RestMethod -Uri "$GatewayUrl/api/xac-thuc/dang-nhap" -Method Post -ContentType 'application/json' -Body (@{ tenDangNhap = $TenDangNhap; matKhau = $MatKhau } | ConvertTo-Json)
    KiemTra 'Dang nhap qua Gateway' ([bool]$dangNhap.accessToken)
    $http.DefaultRequestHeaders.Authorization = [Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $dangNhap.accessToken)
    foreach ($phanHe in @('nhan-su', 'nghi-phep', 'du-an', 'thong-bao')) {
        $diaChi = "/api/$phanHe/tep-tin"
        $noiDung = [Text.Encoding]::UTF8.GetBytes('Tài liệu kiểm thử upload qua Gateway ' + [Guid]::NewGuid())
        $traLoi = TaiTep $diaChi 'kiem-tra-upload.txt' $noiDung
        KiemTra "$phanHe POST 201" ([int]$traLoi.StatusCode -eq 201)
        $tep = $traLoi.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
        $tepDaTao.Add(@{ DiaChi = $diaChi; Id = $tep.id })
        $danhSach = $http.GetStringAsync($GatewayUrl + $diaChi).GetAwaiter().GetResult() | ConvertFrom-Json
        KiemTra "$phanHe danh sach co tep vua tao" ([bool]($danhSach | Where-Object id -eq $tep.id))
        $taiVe = $http.GetAsync("$GatewayUrl$diaChi/$($tep.id)").GetAwaiter().GetResult()
        KiemTra "$phanHe tai xuong dung noi dung" ($taiVe.Content.ReadAsStringAsync().GetAwaiter().GetResult() -eq [Text.Encoding]::UTF8.GetString($noiDung))
        KiemTra "$phanHe tai xuong dang attachment" ($taiVe.Content.Headers.ContentDisposition.DispositionType -eq 'attachment')
        $xoa = $http.DeleteAsync("$GatewayUrl$diaChi/$($tep.id)").GetAwaiter().GetResult()
        KiemTra "$phanHe DELETE 204" ([int]$xoa.StatusCode -eq 204)
        $daXoa = $http.GetAsync("$GatewayUrl$diaChi/$($tep.id)").GetAwaiter().GetResult()
        KiemTra "$phanHe tep da xoa tra 404" ([int]$daXoa.StatusCode -eq 404)
    }
    $anh = [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aN1UAAAAASUVORK5CYII=')
    KiemTra 'Chan anh gia mao' ([int](TaiTep '/api/file/upload-anh-dai-dien' 'a.png' ([Text.Encoding]::UTF8.GetBytes('khong phai anh'))).StatusCode -eq 415)
    KiemTra 'Chan anh PNG doi duoi JPG' ([int](TaiTep '/api/file/upload-anh-dai-dien' 'a.jpg' $anh).StatusCode -eq 415)
    $traLoi = TaiTep '/api/file/upload-anh-dai-dien' 'avatar.png' $anh
    KiemTra 'Anh dai dien qua bo quet thanh cong' ([int]$traLoi.StatusCode -eq 200)
    $duongDanAnh = ($traLoi.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json).filePath
    KiemTra 'Anh co duong dan ngau nhien hop le' ($duongDanAnh -match '^/uploads/employee-avatars/[a-f0-9]{32}\.png$')
    $hienThi = $http.GetAsync($GatewayUrl + $duongDanAnh).GetAwaiter().GetResult()
    KiemTra 'Anh hien thi duoc qua Gateway' ([int]$hienThi.StatusCode -eq 200)
    $xoaAnh = $http.DeleteAsync("$GatewayUrl/api/file/delete/" + $duongDanAnh.TrimStart('/')).GetAwaiter().GetResult()
    KiemTra 'Don anh thu qua API' ([int]$xoaAnh.StatusCode -eq 200)
    $http.DefaultRequestHeaders.Authorization = $null
    $voDanh = $http.GetAsync("$GatewayUrl/api/nhan-su/tep-tin").GetAwaiter().GetResult()
    KiemTra 'Chan tai file khi chua dang nhap' ([int]$voDanh.StatusCode -eq 401)
    Write-Host ("Đạt {0}/{0} kiểm tra HTTP qua Gateway; không thay đổi hồ sơ hoặc dữ liệu nghiệp vụ." -f $ketQua.Count)
} finally {
    if ($dangNhap.accessToken) {
        $http.DefaultRequestHeaders.Authorization = [Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $dangNhap.accessToken)
        foreach ($tep in $tepDaTao) { $null = $http.DeleteAsync("$GatewayUrl$($tep.DiaChi)/$($tep.Id)").GetAwaiter().GetResult() }
    }
    $thuMuc = Join-Path $gocDuAn 'KiemTraChay/TepTin'
    New-Item -ItemType Directory -Force -Path $thuMuc | Out-Null
    $ketQua | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $thuMuc 'HTTP.json')
    $http.Dispose()
}
