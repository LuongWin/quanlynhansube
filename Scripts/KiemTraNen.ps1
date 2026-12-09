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

    $don = (GoiApi 'Nhân viên nộp đơn nghỉ' POST 'don-tu/tao-moi' @{loaiDon=0;tuNgay='2027-01-10T00:00:00';denNgay='2027-01-11T00:00:00';lyDo="Kiểm thử $maLanThu"} -token $tokenNhanVien -batBuoc).DuLieu
    $donCho = @(LayDanhSach (GoiApi 'Quản lý xem đơn chờ duyệt' GET 'don-tu/cho-duyet' -token $tokenQuanLy -batBuoc).DuLieu)
    GhiKiemTra 'Đơn đến đúng người duyệt' (@($donCho | Where-Object id -eq $don.id).Count -eq 1)
    $null = GoiApi 'Quản lý duyệt nghỉ phép' PUT "don-tu/$($don.id)/duyet" @{trangThai=1;ghiChu='Đồng ý kiểm thử'} -token $tokenQuanLy -batBuoc
    $donCuaToi = @(LayDanhSach (GoiApi 'Nhân viên xem lịch sử đơn' GET 'don-tu/cua-toi' -token $tokenNhanVien -batBuoc).DuLieu)
    GhiKiemTra 'Đơn đã nộp vẫn có trong lịch sử' (@($donCuaToi | Where-Object id -eq $don.id).Count -eq 1)
    $donHuy = (GoiApi 'Tạo đơn để hủy' POST 'don-tu/tao-moi' @{loaiDon=0;tuNgay='2027-02-10T00:00:00';denNgay='2027-02-11T00:00:00';lyDo="Kiểm thử hủy $maLanThu"} -token $tokenNhanVien -batBuoc).DuLieu
    $null = GoiApi 'Nhân viên hủy đơn đang chờ' PUT "don-tu/$($donHuy.id)/huy" -token $tokenNhanVien -batBuoc

    $duAn = (GoiApi 'Quản lý tạo dự án' POST 'du-an' @{tenDuAn="Dự án kiểm thử $maLanThu";moTa='Kiểm thử bản nền';ngayBatDau='2026-12-01T00:00:00';ngayKetThucDuKien='2027-12-01T00:00:00';trangThaiDuAn=1;loaiDuAn=0} -token $tokenQuanLy -maMongDoi @(200,201) -batBuoc).DuLieu
    $null = GoiApi 'Thêm nhân viên vào dự án' POST "du-an/$($duAn.id)/thanh-vien" @{nhanVienIds=@($nhanVien.nhanVienId);vaiTroDuAn=0} -token $tokenQuanLy -batBuoc
    $thanhVien = @(LayDanhSach (GoiApi 'Đọc thành viên dự án' GET "du-an/$($duAn.id)/thanh-vien" -token $tokenQuanLy -batBuoc).DuLieu)
    GhiKiemTra 'Dự án có quản lý và nhân viên' ($thanhVien.Count -ge 2)
    $congViec = (GoiApi 'Giao nhiệm vụ cho thành viên' POST "giaoviec/tao-giao-viec/$($duAn.id)" @{nguoiNhanViecId=$nhanVien.nhanVienId;tieuDe="Nhiệm vụ $maLanThu";moTa='Kiểm thử nộp và duyệt kết quả';ngayBatDau='2026-12-01T00:00:00';ngayHanChot='2027-12-01T00:00:00';mucDoUuTien=1} -token $tokenQuanLy -batBuoc).DuLieu
    $null = GoiApi 'Nhân viên nhận nhiệm vụ' PUT "giaoviec/cap-nhat-trang-thai/$($congViec.id)" @{trangThaiMoi=1} -token $tokenNhanVien -batBuoc
    $null = GoiApi 'Nhân viên nộp kết quả' PUT "giaoviec/cap-nhat-trang-thai/$($congViec.id)" @{trangThaiMoi=2;baoCaoKetQua="Kết quả kiểm thử $maLanThu"} -token $tokenNhanVien -batBuoc
    $null = GoiApi 'Quản lý duyệt và đóng nhiệm vụ' POST "giaoviec/duyet-va-dong-task/$($congViec.id)" @{diemDanhGia=4;nhanXet='Đạt yêu cầu kiểm thử'} -token $tokenQuanLy -batBuoc
    $null = GoiApi 'Nhân viên đọc nhiệm vụ đã xử lý' GET "giaoviec/$($congViec.id)/chi-tiet" -token $tokenNhanVien -batBuoc

    $tieuDeThongBao = "Thông báo kiểm thử $maLanThu"
    $null = GoiApi 'Quản trị gửi thông báo phòng ban' POST 'thong-bao/gui-tin' @{tieuDe=$tieuDeThongBao;noiDung='Nội dung kiểm thử hộp thư';loaiDoiTuong=2;doiTuongIds=@($phongBan.id)} -token $tokenQuanTri -batBuoc
    $hopThu = @(LayDanhSach (GoiApi 'Nhân viên nhận thông báo' GET 'thong-bao/cua-toi?soLuong=100' -token $tokenNhanVien -batBuoc).DuLieu)
    $tinNhan = @($hopThu | Where-Object tieuDe -eq $tieuDeThongBao)
    GhiKiemTra 'Thông báo xuất hiện đúng một lần trong hộp thư' ($tinNhan.Count -eq 1)
    if ($tinNhan.Count -eq 1) {
        $null = GoiApi 'Đánh dấu thông báo đã đọc' PUT "thong-bao/$($tinNhan[0].id)/da-doc" -token $tokenNhanVien -batBuoc
        $hopThuSau = @(LayDanhSach (GoiApi 'Đọc lại trạng thái hộp thư' GET 'thong-bao/cua-toi?soLuong=100' -token $tokenNhanVien -batBuoc).DuLieu)
        $tinSau = @($hopThuSau | Where-Object tieuDe -eq $tieuDeThongBao)[0]
        GhiKiemTra 'Trạng thái đã đọc được lưu' ([bool]$tinSau.daDoc)
    }
    $null = GoiApi 'Nhân viên không gửi thông báo toàn công ty' POST 'thong-bao/gui-tin' @{tieuDe='Không được gửi';noiDung='Kiểm thử quyền';loaiDoiTuong=1;doiTuongIds=@()} -token $tokenNhanVien -maMongDoi @(403)
    $null = GoiApi 'Nhân viên không gửi thông báo phòng ban' POST 'thong-bao/gui-tin' @{tieuDe='Không được gửi';noiDung='Kiểm thử quyền';loaiDoiTuong=2;doiTuongIds=@($phongBan.id)} -token $tokenNhanVien -maMongDoi @(403)

    $tieuDeToanCongTy = "Thông báo toàn công ty kiểm thử $maLanThu"
    $null = GoiApi 'Quản trị gửi thông báo toàn công ty' POST 'thong-bao/gui-tin' @{tieuDe=$tieuDeToanCongTy;noiDung='Kiểm thử phát thông báo toàn công ty';loaiDoiTuong=1;doiTuongIds=@()} -token $tokenQuanTri -batBuoc
    $hopThuToanCongTy = @(LayDanhSach (GoiApi 'Nhân viên nhận thông báo toàn công ty' GET 'thong-bao/cua-toi?soLuong=100' -token $tokenNhanVien -batBuoc).DuLieu)
    GhiKiemTra 'Thông báo toàn công ty đến hộp thư nhân viên' (@($hopThuToanCongTy | Where-Object tieuDe -eq $tieuDeToanCongTy).Count -eq 1)

    @{MaLanThu=$maLanThu;QuanLy=$tenQuanLy;NhanVien=$tenNhanVien;MatKhau=$matKhauThu;PhongBanId=$phongBan.id;DuAnId=$duAn.id;DonTuId=$don.id;CongViecId=$congViec.id} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $thuMucKetQua 'TaiKhoanKiemThu.json')
}
finally {
    $cacKetQua | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $thuMucKetQua 'KetQuaKiemTraNen.json')
    $soLoi = @($cacKetQua | Where-Object { -not $_.Dat }).Count
    Write-Host ("Tổng kết: {0} đạt, {1} lỗi." -f ($cacKetQua.Count - $soLoi), $soLoi)
}
if (@($cacKetQua | Where-Object { -not $_.Dat }).Count -gt 0) { throw 'Bản nền chưa đạt tất cả kiểm tra. Xem KiemTraChay/KetQuaKiemTraNen.json.' }
