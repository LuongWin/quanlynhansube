<#
.SYNOPSIS
Kiểm thử tích hợp các luồng chính trên database phát triển mới. Tạo dữ liệu thử có mã riêng, không dùng dữ liệu dự án cũ.
#>
[CmdletBinding()]
param([string]$diaChiApi = 'http://localhost:5214/api')

$ErrorActionPreference = 'Stop'
$gocDuAn = Split-Path -Parent $PSScriptRoot
$thuMucKetQua = Join-Path $gocDuAn 'KiemTraChay'
New-Item -ItemType Directory -Path $thuMucKetQua -Force | Out-Null
$cacKetQua = [Collections.Generic.List[object]]::new()
$maLanThu = 'KN' + [guid]::NewGuid().ToString('N').Substring(0, 6).ToUpperInvariant()
$matKhauThu = 'KiemThu@' + [guid]::NewGuid().ToString('N').Substring(0, 12)

function GoiApi {
    <# .SYNOPSIS Gửi yêu cầu HTTP và ghi mã phản hồi, không ghi token hoặc mật khẩu vào báo cáo. #>
    param([string]$ten, [string]$phuongThuc, [string]$duongDan, $noiDung = $null,
          [string]$token = '', [int[]]$maMongDoi = @(200), [switch]$batBuoc)
    $thamSo = @{ Uri = "$diaChiApi/$duongDan"; Method = $phuongThuc; SkipHttpErrorCheck = $true; TimeoutSec = 35 }
    if ($token) { $thamSo.Headers = @{ Authorization = "Bearer $token" } }
    if ($null -ne $noiDung) {
        $thamSo.ContentType = 'application/json; charset=utf-8'
        $thamSo.Body = [Text.Encoding]::UTF8.GetBytes(($noiDung | ConvertTo-Json -Depth 12 -Compress))
    }
    $phanHoi = Invoke-WebRequest @thamSo
    $duLieu = if ($phanHoi.Content) { try { $phanHoi.Content | ConvertFrom-Json } catch { $null } } else { $null }
    $dat = [int]$phanHoi.StatusCode -in $maMongDoi
    $cacKetQua.Add([pscustomobject]@{Ten=$ten;Dat=$dat;MaHttp=[int]$phanHoi.StatusCode;MongDoi=($maMongDoi -join ',')})
    Write-Host ("{0} {1}: HTTP {2}" -f $(if ($dat) {'DAT'} else {'LOI'}), $ten, $phanHoi.StatusCode)
    if (-not $dat -and $batBuoc) { throw "$ten không đạt: HTTP $($phanHoi.StatusCode); $($duLieu.message) $($duLieu.detail)" }
    return [pscustomobject]@{MaHttp=[int]$phanHoi.StatusCode;DuLieu=$duLieu}
}

function GhiKiemTra {
    <# .SYNOPSIS Ghi kết quả kiểm tra hành vi sau thao tác. #>
    param([string]$ten, [bool]$dat)
    $cacKetQua.Add([pscustomobject]@{Ten=$ten;Dat=$dat;MaHttp=$null;MongDoi='Hanh vi dung'})
    Write-Host ("{0} {1}" -f $(if ($dat) {'DAT'} else {'LOI'}), $ten)
}

function LayDanhSach {
    <# .SYNOPSIS Chuẩn hóa danh sách trả trực tiếp hoặc trong đối tượng phân trang. #>
    param($duLieu)
    if ($null -ne $duLieu -and $duLieu.PSObject.Properties.Name -contains 'danhSach') { return @($duLieu.danhSach) }
    return @($duLieu)
}

try {
    $null = GoiApi 'Chưa đăng nhập không xem được nhân sự' GET 'nhan-vien/danh-sach' -maMongDoi @(401)
    $quanTri = (GoiApi 'Đăng nhập quản trị' POST 'xac-thuc/dang-nhap' @{tenDangNhap='admin';matKhau='Admin@123';ghiNhoDangNhap=$false} -batBuoc).DuLieu
    $tokenQuanTri = $quanTri.accessToken
    GhiKiemTra 'Token có định danh nhân viên' (-not [string]::IsNullOrWhiteSpace($quanTri.nhanVienId))
    $vaiTro = (GoiApi 'Đọc vai trò mẫu' GET 'vai-tro' -token $tokenQuanTri -batBuoc).DuLieu
    $vaiTroQuanLy = @($vaiTro | Where-Object tenVaiTro -eq 'Quản lý')[0].id
    $vaiTroNhanVien = @($vaiTro | Where-Object tenVaiTro -eq 'Nhân viên')[0].id
    $chucVu = @(LayDanhSach (GoiApi 'Đọc chức vụ mẫu' GET 'chuc-vu' -token $tokenQuanTri -batBuoc).DuLieu)
    $chucVuQuanLy = @($chucVu | Where-Object maChucVu -eq 'TP')[0].id
    $chucVuNhanVien = @($chucVu | Where-Object maChucVu -eq 'DEV')[0].id
    $phongBan = (GoiApi 'Tạo phòng ban kiểm thử' POST 'phong-ban' @{maPhongBan=$maLanThu;tenPhongBan="Phòng kiểm thử $maLanThu";moTa='Dữ liệu thử của dự án mới'} -token $tokenQuanTri -maMongDoi @(200,201) -batBuoc).DuLieu
    $tenQuanLy = ($maLanThu + '_ql').ToLowerInvariant()
    $tenNhanVien = ($maLanThu + '_nv').ToLowerInvariant()
    $noiDungQuanLy = @{tenDangNhap=$tenQuanLy;matKhau=$matKhauThu;email="$tenQuanLy@example.invalid";hoTen="Quản lý kiểm thử $maLanThu";ngaySinh='1990-01-01T00:00:00';gioiTinh=0;phongBanId=$phongBan.id;chucVuId=$chucVuQuanLy;vaiTroIds=@($vaiTroQuanLy)}
    $null = GoiApi 'Tạo tài khoản quản lý và hồ sơ' POST 'tai-khoan/tao-moi' $noiDungQuanLy -token $tokenQuanTri -maMongDoi @(200,201) -batBuoc
    $quanLy = (GoiApi 'Đăng nhập quản lý' POST 'xac-thuc/dang-nhap' @{tenDangNhap=$tenQuanLy;matKhau=$matKhauThu} -batBuoc).DuLieu
    $null = GoiApi 'Phân công trưởng phòng' PUT "phong-ban/$($phongBan.id)" @{maPhongBan=$maLanThu;tenPhongBan="Phòng kiểm thử $maLanThu";truongPhongId=$quanLy.nhanVienId} -token $tokenQuanTri -batBuoc
    $noiDungNhanVien = @{tenDangNhap=$tenNhanVien;matKhau=$matKhauThu;email="$tenNhanVien@example.invalid";hoTen="Nhân viên kiểm thử $maLanThu";ngaySinh='1995-01-01T00:00:00';gioiTinh=0;phongBanId=$phongBan.id;chucVuId=$chucVuNhanVien;vaiTroIds=@($vaiTroNhanVien)}
    $null = GoiApi 'Tạo tài khoản nhân viên và hồ sơ' POST 'tai-khoan/tao-moi' $noiDungNhanVien -token $tokenQuanTri -maMongDoi @(200,201) -batBuoc
    $nhanVien = (GoiApi 'Đăng nhập nhân viên' POST 'xac-thuc/dang-nhap' @{tenDangNhap=$tenNhanVien;matKhau=$matKhauThu} -batBuoc).DuLieu
    $tokenNhanVien = $nhanVien.accessToken
    $tokenQuanLy = $quanLy.accessToken
    $null = GoiApi 'Nhân viên không xem danh sách tài khoản' GET 'tai-khoan/danh-sach' -token $tokenNhanVien -maMongDoi @(403)
    $null = GoiApi 'Nhân viên không tạo phòng ban' POST 'phong-ban' @{maPhongBan='CAM'+$maLanThu;tenPhongBan='Không được tạo'} -token $tokenNhanVien -maMongDoi @(403)
    $hoSo = (GoiApi 'Nhân viên xem hồ sơ của mình' GET 'nhan-vien/ho-so-cua-toi' -token $tokenNhanVien -batBuoc).DuLieu
    GhiKiemTra 'Hồ sơ trả đúng người đăng nhập' ($hoSo.id -eq $nhanVien.nhanVienId)
    $danhSachQuanTri = (GoiApi 'Quản trị xem danh sách nhân sự khác phòng' GET 'nhan-vien/danh-sach-tai-khoan?soLuong=100' -token $tokenQuanTri -batBuoc).DuLieu
    GhiKiemTra 'Quản trị thấy nhân viên vừa tạo khác phòng' (@(LayDanhSach $danhSachQuanTri | Where-Object taiKhoanId -eq $nhanVien.taiKhoanId).Count -eq 1)
    $null = GoiApi 'Tạo trùng tên đăng nhập trả 409' POST 'tai-khoan/tao-moi' $noiDungNhanVien -token $tokenQuanTri -maMongDoi @(409)
    $null = GoiApi 'Nhân viên không xem được hồ sơ người khác' GET "nhan-vien/$($quanLy.nhanVienId)" -token $tokenNhanVien -maMongDoi @(403)
    $null = GoiApi 'Nhân viên không sửa được hồ sơ người khác' PUT "nhan-vien/$($quanLy.nhanVienId)/ho-so" @{hoTen='Sửa trái phép'} -token $tokenNhanVien -maMongDoi @(403)
    $null = GoiApi 'Nhân viên xem được hồ sơ của chính mình qua ID' GET "nhan-vien/$($nhanVien.nhanVienId)" -token $tokenNhanVien -maMongDoi @(200)
    $null = GoiApi 'Quản lý cùng phòng xem được hồ sơ nhân viên' GET "nhan-vien/$($nhanVien.nhanVienId)" -token $tokenQuanLy -maMongDoi @(200)
    $rHealthGateway = Invoke-WebRequest 'http://localhost:5214/health' -TimeoutSec 10
    GhiKiemTra 'Gateway GET /health trả 200' ($rHealthGateway.StatusCode -eq 200)


    foreach($ten in @('nhansu','nghiphep','duan','thongbao')) {
        $r=Invoke-WebRequest "http://localhost:5214/health/$ten" -TimeoutSec 10
        $databaseMongDoi = @{nhansu='NhanSuMoiNhanSu';nghiphep='NhanSuMoiNghiPhep';duan='NhanSuMoiDuAn';thongbao='NhanSuMoiThongBao'}[$ten]
        GhiKiemTra "Gateway nối đúng database $ten" ($r.StatusCode -eq 200 -and ($r.Content|ConvertFrom-Json).database -eq $databaseMongDoi)
    }
    $null=GoiApi 'Chưa đăng nhập không xem đơn nghỉ phép' GET 'don-tu/cua-toi' -maMongDoi @(401)
    $null=GoiApi 'Chưa đăng nhập không xem dự án' GET 'du-an' -maMongDoi @(401)
    $null=GoiApi 'Chưa đăng nhập không xem hộp thư' GET 'thong-bao/cua-toi' -maMongDoi @(401)
    $cookie=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $r=Invoke-WebRequest "$diaChiApi/xac-thuc/dang-nhap" -Method Post -ContentType 'application/json' -Body '{"tenDangNhap":"admin","matKhau":"Admin@123"}' -WebSession $cookie
    GhiKiemTra 'Đăng nhập chuyển cookie qua Gateway' ($cookie.Cookies.GetCookies([uri]$diaChiApi).Count -ge 2)
    $r=Invoke-WebRequest "$diaChiApi/nhan-vien/ho-so-cua-toi" -WebSession $cookie
    GhiKiemTra 'Dùng cookie xem hồ sơ qua Gateway' ($r.StatusCode -eq 200)
    $r=Invoke-WebRequest "$diaChiApi/xac-thuc/lam-moi-token" -Method Post -WebSession $cookie
    GhiKiemTra 'Làm mới token qua Gateway' ($r.StatusCode -eq 200)
    $r=Invoke-WebRequest "$diaChiApi/xac-thuc/dang-xuat" -Method Post -WebSession $cookie
    GhiKiemTra 'Đăng xuất qua Gateway' ($r.StatusCode -eq 200)
    $r=Invoke-WebRequest "$diaChiApi/nhan-vien/ho-so-cua-toi" -WebSession $cookie -SkipHttpErrorCheck
    GhiKiemTra 'Cookie đăng xuất không truy cập được' ($r.StatusCode -eq 401)
    $null=GoiApi 'Phiên quản trị khác vẫn hoạt động' GET 'nhan-vien/ho-so-cua-toi' -token $tokenQuanTri -maMongDoi @(200)
    $null=GoiApi 'Đăng xuất token Bearer' POST 'xac-thuc/dang-xuat' -token $tokenNhanVien
    $null=GoiApi 'Bearer đã đăng xuất bị từ chối' GET 'nhan-vien/ho-so-cua-toi' -token $tokenNhanVien -maMongDoi @(401)
    $r=Invoke-WebRequest "$diaChiApi/nhan-vien/danh-sach" -Method Options -Headers @{Origin='http://localhost:4200';'Access-Control-Request-Method'='GET'}
    GhiKiemTra 'CORS cho FE 4200' (($r.Headers['Access-Control-Allow-Origin'] -join ',') -eq 'http://localhost:4200')
}

finally {
    $cacKetQua | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $thuMucKetQua 'KetQuaKiemTraNhanSu.json')
    $soLoi = @($cacKetQua | Where-Object { -not $_.Dat }).Count
    Write-Host ("Tổng kết: {0} đạt, {1} lỗi." -f ($cacKetQua.Count - $soLoi), $soLoi)
}
if (@($cacKetQua | Where-Object { -not $_.Dat }).Count -gt 0) { throw 'Bản nền chưa đạt tất cả kiểm tra. Xem KiemTraChay/KetQuaKiemTraNhanSu.json.' }
