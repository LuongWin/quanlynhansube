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
          [string]$token = '', [int[]]$maMongDoi = @(200), [switch]$batBuoc, [hashtable]$headers = @{})
    $thamSo = @{ Uri = "$diaChiApi/$duongDan"; Method = $phuongThuc; SkipHttpErrorCheck = $true; TimeoutSec = 35 }
    $thamSo.Headers = $headers.Clone(); if ($token) { $thamSo.Headers.Authorization = "Bearer $token" }
    if ($thamSo.Headers.ContainsKey('If-Match')) { $thamSo.Headers['If-Match'] = '"' + $thamSo.Headers['If-Match'] + '"' }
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
    $phongKhac=(GoiApi 'Tạo phòng khác' POST 'phong-ban' @{maPhongBan=$maLanThu+'B';tenPhongBan="Phòng khác $maLanThu"} -token $tokenQuanTri -maMongDoi @(201) -batBuoc).DuLieu
    $noiDungKhac=$noiDungQuanLy.Clone(); $noiDungKhac.tenDangNhap=$tenQuanLy+'b'; $noiDungKhac.email="$($tenQuanLy)b@example.invalid"; $noiDungKhac.phongBanId=$phongKhac.id
    $null=GoiApi 'Tạo quản lý ngoài phạm vi' POST 'tai-khoan/tao-moi' $noiDungKhac -token $tokenQuanTri -maMongDoi @(201) -batBuoc
    $nguoiKhac=(GoiApi 'Đăng nhập quản lý khác' POST 'xac-thuc/dang-nhap' @{tenDangNhap=$noiDungKhac.tenDangNhap;matKhau=$matKhauThu} -batBuoc).DuLieu
    $tokenKhac=$nguoiKhac.accessToken

    $null=GoiApi 'Du an yeu cau dang nhap' GET 'du-an' -maMongDoi @(401)
    $null=GoiApi 'Cong viec yeu cau dang nhap' GET 'giaoviec/danh-sach-cua-toi' -maMongDoi @(401)
    $noiDungDuAn=@{tenDuAn="Dự án $maLanThu";moTa='Tách DB riêng';ngayBatDau='2027-05-01';ngayKetThucDuKien='2027-06-30';trangThaiDuAn=1;loaiDuAn=0}
    $khoa=[guid]::NewGuid().ToString()
    $duAn=(GoiApi 'Tao du an qua Gateway' POST 'du-an' $noiDungDuAn -token $tokenQuanLy -headers @{'Idempotency-Key'=$khoa} -maMongDoi @(201) -batBuoc).DuLieu
    GhiKiemTra 'Nguoi tao duoc gan PM dung nhan vien' ($duAn.nguoiTaoId -eq $quanLy.nhanVienId -and $duAn.danhSachThanhVien.Count -eq 1 -and $duAn.danhSachThanhVien[0].vaiTro -eq 1)
    $lap=(GoiApi 'Retry tao du an cung khoa' POST 'du-an' $noiDungDuAn -token $tokenQuanLy -headers @{'Idempotency-Key'=$khoa} -maMongDoi @(201) -batBuoc).DuLieu
    GhiKiemTra 'Retry cung ID du an' ($lap.id -eq $duAn.id)
    $sai=$noiDungDuAn.Clone();$sai.tenDuAn='Khác nội dung'
    $null=GoiApi 'Chan khoa cu khac noi dung' POST 'du-an' $sai -token $tokenQuanLy -headers @{'Idempotency-Key'=$khoa} -maMongDoi @(409)
    $sai=$noiDungDuAn.Clone();$sai.ngayKetThucDuKien='2027-04-01'
    $null=GoiApi 'Chan ngay du an dao nguoc' POST 'du-an' $sai -token $tokenQuanLy -maMongDoi @(400)
    $sai=$noiDungDuAn.Clone();$sai.loaiDuAn=99
    $null=GoiApi 'Chan enum du an sai' POST 'du-an' $sai -token $tokenQuanLy -maMongDoi @(400)
    $id=$duAn.id
    foreach ($route in @("du-an/$id","du-an/$id/thanh-vien","du-an/$id/lich-su","du-an/$id/nhan-vien-co-the-them","giaoviec/danh-sach-du-an/$id")) {
        $null=GoiApi "Nguoi ngoai khong doc $route" GET $route -token $tokenKhac -maMongDoi @(403)
    }
    $danhSach=@((GoiApi 'Danh sach du an nguoi ngoai' GET 'du-an' -token $tokenKhac -batBuoc).DuLieu)
    GhiKiemTra 'Du an rieng khong lo trong danh sach' (@($danhSach|Where-Object id -eq $id).Count -eq 0)
    $ungVien=(GoiApi 'PM tim nhan vien' GET "du-an/$id/nhan-vien-co-the-them?search=$maLanThu&page=1&pageSize=20" -token $tokenQuanLy -batBuoc).DuLieu
    GhiKiemTra 'Tra cuu loai tru nguoi da tham gia' (@($ungVien.danhSach|Where-Object id -eq $quanLy.nhanVienId).Count -eq 0 -and @($ungVien.danhSach|Where-Object id -eq $nhanVien.nhanVienId).Count -eq 1)
    $null=GoiApi 'Nguoi ngoai khong tu them' POST "du-an/$id/thanh-vien" @{nhanVienIds=@($nguoiKhac.nhanVienId);vaiTroDuAn=1} -token $tokenKhac -maMongDoi @(403)
    $null=GoiApi 'Nhan vien khong ton tai' POST "du-an/$id/thanh-vien" @{nhanVienIds=@([guid]::NewGuid());vaiTroDuAn=0} -token $tokenQuanLy -maMongDoi @(422)
    $null=GoiApi 'Them thanh vien' POST "du-an/$id/thanh-vien" @{nhanVienIds=@($nhanVien.nhanVienId);vaiTroDuAn=0} -token $tokenQuanLy -batBuoc
    $null=GoiApi 'Them trung thanh vien' POST "du-an/$id/thanh-vien" @{nhanVienIds=@($nhanVien.nhanVienId);vaiTroDuAn=0} -token $tokenQuanLy -maMongDoi @(409)
    $null=GoiApi 'Thanh vien doc du an' GET "du-an/$id" -token $tokenNhanVien -batBuoc
    $null=GoiApi 'Thanh vien khong sua du an' PUT "du-an/$id" $noiDungDuAn -token $tokenNhanVien -maMongDoi @(403)
    $null=GoiApi 'Thanh vien khong tu nang quyen' PATCH "du-an/$id/thanh-vien/$($nhanVien.nhanVienId)/vai-tro" @{vaiTroDuAn=1} -token $tokenNhanVien -maMongDoi @(403)
    $null=GoiApi 'Khong go nguoi tao' DELETE "du-an/$id/thanh-vien/$($quanLy.nhanVienId)" -token $tokenQuanLy -maMongDoi @(409)
    $null=GoiApi 'Khong ha vai tro nguoi tao' PATCH "du-an/$id/thanh-vien/$($quanLy.nhanVienId)/vai-tro" @{vaiTroDuAn=0} -token $tokenQuanLy -maMongDoi @(409)
    $noiDungViec=@{nguoiNhanViecId=$nhanVien.nhanVienId;tieuDe="Công việc $maLanThu";moTa='Báo cáo có dấu';ngayBatDau='2027-05-02';ngayHanChot='2027-05-05';mucDoUuTien=1}
    $khoaViec=[guid]::NewGuid().ToString()
    $viec=(GoiApi 'PM giao viec' POST "giaoviec/tao-giao-viec/$id" $noiDungViec -token $tokenQuanLy -headers @{'Idempotency-Key'=$khoaViec} -batBuoc).DuLieu
    GhiKiemTra 'Viec gan dung du an va nhan vien' ($viec.duAnId -eq $id -and $viec.nguoiGiaoViecId -eq $quanLy.nhanVienId -and $viec.nguoiNhanViecId -eq $nhanVien.nhanVienId -and $viec.trangThaiViec -eq 'ChuaNhan')
    $lap=(GoiApi 'Retry tao viec cung khoa' POST "giaoviec/tao-giao-viec/$id" $noiDungViec -token $tokenQuanLy -headers @{'Idempotency-Key'=$khoaViec} -batBuoc).DuLieu
    GhiKiemTra 'Retry tra cung ID viec' ($lap.id -eq $viec.id)
    $sai=$noiDungViec.Clone();$sai.nguoiNhanViecId=$quanLy.nhanVienId
    $null=GoiApi 'Thanh vien khong giao cho nguoi khac' POST "giaoviec/tao-giao-viec/$id" $sai -token $tokenNhanVien -maMongDoi @(403)
    $sai=$noiDungViec.Clone();$sai.nguoiNhanViecId=$nguoiKhac.nhanVienId
    $null=GoiApi 'Khong giao cho nguoi ngoai du an' POST "giaoviec/tao-giao-viec/$id" $sai -token $tokenQuanLy -maMongDoi @(422)
    $sai=$noiDungViec.Clone();$sai.ngayHanChot='2027-04-01'
    $null=GoiApi 'Chan han viec dao nguoc' POST "giaoviec/tao-giao-viec/$id" $sai -token $tokenQuanLy -maMongDoi @(400)
    $sai=$noiDungViec.Clone();$sai.mucDoUuTien=99
    $null=GoiApi 'Chan uu tien sai' POST "giaoviec/tao-giao-viec/$id" $sai -token $tokenQuanLy -maMongDoi @(400)
    $viecId=$viec.id
    $null=GoiApi 'Nguoi ngoai khong doc bao cao' GET "giaoviec/$viecId/chi-tiet" -token $tokenKhac -maMongDoi @(403)
    $null=GoiApi 'Nguoi ngoai khong nhan viec' PUT "giaoviec/cap-nhat-trang-thai/$viecId" @{trangThaiMoi='DangLam'} -token $tokenKhac -maMongDoi @(403)
    $null=GoiApi 'Chua nhan khong nop vuot buoc' PUT "giaoviec/cap-nhat-trang-thai/$viecId" @{trangThaiMoi='DanhGia';baoCaoKetQua='Báo cáo'} -token $tokenNhanVien -maMongDoi @(409)
    $null=GoiApi 'Chua nop khong duyet dong' POST "giaoviec/duyet-va-dong-task/$viecId" @{diemDanhGia=5} -token $tokenQuanLy -maMongDoi @(409)
    $null=GoiApi 'Khong go nguoi con viec' DELETE "du-an/$id/thanh-vien/$($nhanVien.nhanVienId)" -token $tokenQuanLy -maMongDoi @(409)
    $nhan=(GoiApi 'Nhan viec' PUT "giaoviec/cap-nhat-trang-thai/$viecId" @{trangThaiMoi='DangLam'} -token $tokenNhanVien -headers @{'If-Match'=$viec.phienBan} -batBuoc).DuLieu
    $null=GoiApi 'Chan phien ban cu' PUT "giaoviec/cap-nhat-trang-thai/$viecId" @{trangThaiMoi='DanhGia';baoCaoKetQua='Báo cáo'} -token $tokenNhanVien -headers @{'If-Match'=$viec.phienBan} -maMongDoi @(409)
    $null=GoiApi 'Bao cao trong bi chan' PUT "giaoviec/cap-nhat-trang-thai/$viecId" @{trangThaiMoi='DanhGia';baoCaoKetQua=' '} -token $tokenNhanVien -maMongDoi @(400)
    $nop=(GoiApi 'Nop bao cao co dau' PUT "giaoviec/cap-nhat-trang-thai/$viecId" @{trangThaiMoi='DanhGia';baoCaoKetQua='Đã hoàn thành kiểm thử tiếng Việt và số 123.'} -token $tokenNhanVien -batBuoc).DuLieu
    GhiKiemTra 'Bao cao nen giai nen giu noi dung' ($nop.baoCaoKetQua -eq 'Đã hoàn thành kiểm thử tiếng Việt và số 123.')
    $viecCuaToi=@((GoiApi 'Doc viec cua toi' GET 'giaoviec/danh-sach-cua-toi?soLuong=100' -token $tokenNhanVien -batBuoc).DuLieu)
    GhiKiemTra 'Danh sach khong tai noi dung bao cao' (@($viecCuaToi|Where-Object id -eq $viecId)[0].coBaoCao -and -not @($viecCuaToi|Where-Object id -eq $viecId)[0].baoCaoKetQua)
    $null=GoiApi 'Thanh vien khong tu dong viec' POST "giaoviec/duyet-va-dong-task/$viecId" @{diemDanhGia=5} -token $tokenNhanVien -maMongDoi @(403)
    $null=GoiApi 'Khong dong bang API trang thai' PUT "giaoviec/cap-nhat-trang-thai/$viecId" @{trangThaiMoi='DaDong'} -token $tokenQuanLy -maMongDoi @(403)
    $null=GoiApi 'Chan diem ngoai 1 den 5' POST "giaoviec/duyet-va-dong-task/$viecId" @{diemDanhGia=6} -token $tokenQuanLy -maMongDoi @(400)
    $null=GoiApi 'PM tra viec lam lai' PUT "giaoviec/cap-nhat-trang-thai/$viecId" @{trangThaiMoi='DangLam'} -token $tokenQuanLy -batBuoc
    $null=GoiApi 'Nhan vien nop lai' PUT "giaoviec/cap-nhat-trang-thai/$viecId" @{trangThaiMoi='DanhGia';baoCaoKetQua='Đã sửa theo góp ý.'} -token $tokenNhanVien -batBuoc
    $dong=(GoiApi 'PM duyet dong' POST "giaoviec/duyet-va-dong-task/$viecId" @{diemDanhGia=5;nhanXet='Đạt yêu cầu.'} -token $tokenQuanLy -batBuoc).DuLieu
    GhiKiemTra 'Viec dong co diem va ngay hoan thanh' ($dong.trangThaiViec -eq 'DaDong' -and $dong.diemDanhGia -eq 5 -and $dong.ngayHoanThanh)
    $null=GoiApi 'Dong roi khong duyet lai' POST "giaoviec/duyet-va-dong-task/$viecId" @{diemDanhGia=1} -token $tokenQuanLy -maMongDoi @(409)
    $null=GoiApi 'Dong roi khong mo lai' PUT "giaoviec/cap-nhat-trang-thai/$viecId" @{trangThaiMoi='DangLam'} -token $tokenNhanVien -maMongDoi @(409)
    $lichSu=@((GoiApi 'Doc lich su du an' GET "du-an/$id/lich-su" -token $tokenQuanLy -batBuoc).DuLieu)
    GhiKiemTra 'Lich su viec ghi du 6 thao tac' (@($lichSu|Where-Object giaoViecId -eq $viecId).Count -eq 6)
    $null=GoiApi 'Chan phan trang am' GET "giaoviec/danh-sach-du-an/${id}?trang=0" -token $tokenQuanLy -maMongDoi @(400)
    $null=GoiApi 'Chan phan trang qua lon' GET "giaoviec/danh-sach-du-an/${id}?soLuong=1000" -token $tokenQuanLy -maMongDoi @(400)
    $null=GoiApi 'Go thanh vien sau khi dong viec' DELETE "du-an/$id/thanh-vien/$($nhanVien.nhanVienId)" -token $tokenQuanLy -maMongDoi @(204) -batBuoc
    $null=GoiApi 'Thanh vien bi go khong doc du an rieng' GET "du-an/$id" -token $tokenNhanVien -maMongDoi @(403)
    $null=GoiApi 'Them lai thanh vien' POST "du-an/$id/thanh-vien" @{nhanVienIds=@($nhanVien.nhanVienId);vaiTroDuAn=0} -token $tokenQuanLy -batBuoc
    $moi=(GoiApi 'Lay phien ban du an hien tai' GET "du-an/$id" -token $tokenQuanLy -batBuoc).DuLieu
    $null=GoiApi 'Chan sua du an phien ban cu' PUT "du-an/$id" $noiDungDuAn -token $tokenQuanLy -headers @{'If-Match'=$duAn.phienBan} -maMongDoi @(409)
    $tamDung=$noiDungDuAn.Clone();$tamDung.trangThaiDuAn=3
    $null=GoiApi 'Tam dung du an' PUT "du-an/$id" $tamDung -token $tokenQuanLy -headers @{'If-Match'=$moi.phienBan} -batBuoc
    $null=GoiApi 'Du an tam dung khong tao viec moi' POST "giaoviec/tao-giao-viec/$id" $noiDungViec -token $tokenQuanLy -maMongDoi @(409)
    $null=GoiApi 'Mo lai du an' PUT "du-an/$id" $noiDungDuAn -token $tokenQuanLy -batBuoc
    $tuTao=(GoiApi 'Thanh vien tu tao viec' POST "giaoviec/tao-giao-viec/$id" $noiDungViec -token $tokenNhanVien -batBuoc).DuLieu
    $congKhai=$noiDungDuAn.Clone();$congKhai.loaiDuAn=1;$congKhai.tenDuAn='Công khai '+$maLanThu
    $duAnCongKhai=(GoiApi 'Tao du an cong khai' POST 'du-an' $congKhai -token $tokenQuanLy -maMongDoi @(201) -batBuoc).DuLieu
    $xem=(GoiApi 'Nguoi ngoai xem du an cong khai' GET "du-an/$($duAnCongKhai.id)" -token $tokenKhac -batBuoc).DuLieu
    GhiKiemTra 'Nguoi ngoai la Viewer' ($xem.currentUserRole -eq 'Viewer')
    $null=GoiApi 'Viewer khong tao viec' POST "giaoviec/tao-giao-viec/$($duAnCongKhai.id)" $noiDungViec -token $tokenKhac -maMongDoi @(403)
    $null=GoiApi 'Xoa mem du an cong khai' DELETE "du-an/$($duAnCongKhai.id)" -token $tokenQuanLy -maMongDoi @(204) -batBuoc
    $null=GoiApi 'Du an da xoa tra 404' GET "du-an/$($duAnCongKhai.id)" -token $tokenQuanLy -maMongDoi @(404)
    @{duAnId=$id;viecId=$tuTao.id;tokenQuanTri=$tokenQuanTri;tokenQuanLy=$tokenQuanLy;tokenNhanVien=$tokenNhanVien;
      noiDungDuAn=$noiDungDuAn;noiDungViec=$noiDungViec;maYeuCau=$khoa;nhanVienId=$nhanVien.nhanVienId;
      tenNhanVien=$tenNhanVien;tenQuanLy=$tenQuanLy;matKhauThu=$matKhauThu} | ConvertTo-Json -Depth 8 |
        Set-Content (Join-Path $thuMucKetQua 'DuAnLocal.json')
}
finally {
    $cacKetQua | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $thuMucKetQua 'KetQuaDuAn.json')
    $loi=@($cacKetQua|Where-Object { -not $_.Dat }).Count
    Write-Host "Tong $($cacKetQua.Count) kiem tra; loi $loi"
}
if (@($cacKetQua|Where-Object { -not $_.Dat }).Count -gt 0) { exit 1 }

