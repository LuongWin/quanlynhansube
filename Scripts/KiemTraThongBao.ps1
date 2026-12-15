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


    $null=GoiApi 'Hop thu yeu cau dang nhap' GET 'thong-bao/cua-toi' -maMongDoi @(401)
    $null=GoiApi 'Hub yeu cau dang nhap' POST '../thongbaohub/negotiate?negotiateVersion=1' -maMongDoi @(401)
    $hopThu=(GoiApi 'Hop thu nhan vien hoat dong' GET 'thong-bao/cua-toi' -token $tokenNhanVien -batBuoc).DuLieu
    $gui=@{tieuDe="Thông báo $maLanThu";noiDung='Nội dung có dấu tiếng Việt';loaiDoiTuong=2;doiTuongIds=@($phongBan.id)}
    $khoa=[guid]::NewGuid().ToString()
    $tin=(GoiApi 'Truong phong gui toi phong minh' POST 'thong-bao/gui-tin' $gui -token $tokenQuanLy -headers @{'Idempotency-Key'=$khoa} -batBuoc).DuLieu
    GhiKiemTra 'Tin loai nguoi gui va luu dung mot hop thu trong phong' ($tin.soNguoiNhan -eq 1 -and $tin.id)
    $lap=(GoiApi 'Gui lai cung khoa' POST 'thong-bao/gui-tin' $gui -token $tokenQuanLy -headers @{'Idempotency-Key'=$khoa} -batBuoc).DuLieu
    GhiKiemTra 'Retry tra cung ID thong bao' ($lap.id -eq $tin.id)
    $sai=$gui.Clone();$sai.noiDung='Khác nội dung'
    $null=GoiApi 'Chan khoa cu khac noi dung' POST 'thong-bao/gui-tin' $sai -token $tokenQuanLy -headers @{'Idempotency-Key'=$khoa} -maMongDoi @(409)
    $null=GoiApi 'Nhan vien khong gui toi phong' POST 'thong-bao/gui-tin' $gui -token $tokenNhanVien -maMongDoi @(403)
    $null=GoiApi 'Quan ly khac khong gui phong ngoai' POST 'thong-bao/gui-tin' $gui -token $tokenKhac -maMongDoi @(403)
    $congTy=@{tieuDe="Toàn công ty $maLanThu";noiDung='Tin công ty';loaiDoiTuong=1;doiTuongIds=@()}
    $null=GoiApi 'Truong phong khong gui toan cong ty' POST 'thong-bao/gui-tin' $congTy -token $tokenQuanLy -maMongDoi @(403)
    $null=GoiApi 'Nhan vien khong gui toan cong ty' POST 'thong-bao/gui-tin' $congTy -token $tokenNhanVien -maMongDoi @(403)
    $null=GoiApi 'Quan tri gui toan cong ty' POST 'thong-bao/gui-tin' $congTy -token $tokenQuanTri -batBuoc
    $sai=$gui.Clone();$sai.doiTuongIds=@($phongBan.id,$phongKhac.id)
    $null=GoiApi 'Mot phong ngoai quyen lam ca yeu cau that bai' POST 'thong-bao/gui-tin' $sai -token $tokenQuanLy -maMongDoi @(403)
    $sai=$gui.Clone();$sai.doiTuongIds=@([guid]::NewGuid())
    $null=GoiApi 'Phong khong ton tai' POST 'thong-bao/gui-tin' $sai -token $tokenQuanTri -maMongDoi @(422)
    $sai=$gui.Clone();$sai.tieuDe=' '
    $null=GoiApi 'Chan tieu de rong' POST 'thong-bao/gui-tin' $sai -token $tokenQuanLy -maMongDoi @(400)
    $sai=$gui.Clone();$sai.loaiDoiTuong=99
    $null=GoiApi 'Chan loai ngoai danh muc' POST 'thong-bao/gui-tin' $sai -token $tokenQuanLy -maMongDoi @(400)
    $sai=$gui.Clone();$sai.doiTuongIds=@($phongBan.id,$phongBan.id)
    $null=GoiApi 'Chan doi tuong lap' POST 'thong-bao/gui-tin' $sai -token $tokenQuanLy -maMongDoi @(400)
    $hopThu=(GoiApi 'Nhan vien doc hop thu sau gui' GET 'thong-bao/cua-toi?soLuong=100' -token $tokenNhanVien -batBuoc).DuLieu
    $muc=@($hopThu.danhSach|Where-Object thongBaoId -eq $tin.id)[0]
    GhiKiemTra 'Hop thu dung noi dung va trang thai chua doc' ($muc.noiDung -eq $gui.noiDung -and -not $muc.daDoc -and $muc.tenNguoiGui -eq $quanLy.hoTen)
    $ngoai=(GoiApi 'Nguoi ngoai doc hop thu cua minh' GET 'thong-bao/cua-toi?soLuong=100' -token $tokenKhac -batBuoc).DuLieu
    GhiKiemTra 'Nguoi ngoai khong co tin phong rieng' (@($ngoai.danhSach|Where-Object thongBaoId -eq $tin.id).Count -eq 0)
    $null=GoiApi 'Nguoi ngoai khong danh dau hop thu nguoi khac' PUT "thong-bao/$($muc.id)/da-doc" @{} -token $tokenKhac -maMongDoi @(404)
    $demTruoc=(GoiApi 'Dem so luong chua doc' GET 'thong-bao/so-luong-chua-doc' -token $tokenNhanVien -batBuoc).DuLieu.unreadCount
    $null=GoiApi 'Chu hop thu danh dau da doc' PUT "thong-bao/$($muc.id)/da-doc" @{} -token $tokenNhanVien -batBuoc
    $null=GoiApi 'Danh dau lai van thanh cong' PUT "thong-bao/$($muc.id)/da-doc" @{} -token $tokenNhanVien -batBuoc
    $demSau=(GoiApi 'Dem sau danh dau doc' GET 'thong-bao/so-luong-chua-doc' -token $tokenNhanVien -batBuoc).DuLieu.unreadCount
    GhiKiemTra 'Danh dau lap chi giam mot lan' ($demSau -eq $demTruoc-1)
    $loc=(GoiApi 'Loc timeline phong' GET "thong-bao?phongBanId=$($phongBan.id)&soLuong=100" -token $tokenNhanVien -batBuoc).DuLieu
    GhiKiemTra 'Tin phong nam trong timeline' (@($loc.danhSach|Where-Object thongBaoId -eq $tin.id).Count -eq 1)
    $locKhac=(GoiApi 'Nguoi ngoai loc cung phong' GET "thong-bao?phongBanId=$($phongBan.id)&soLuong=100" -token $tokenKhac -batBuoc).DuLieu
    GhiKiemTra 'Bo loc khong mo rong quyen doc' (@($locKhac.danhSach|Where-Object thongBaoId -eq $tin.id).Count -eq 0)
    $lich=(GoiApi 'Lich su cua nguoi gui' GET 'thong-bao/lich-su-gui?soLuong=100' -token $tokenQuanLy -batBuoc).DuLieu
    GhiKiemTra 'Lich su co dung tin va so nguoi nhan' (@($lich.danhSach|Where-Object id -eq $tin.id).Count -eq 1 -and @($lich.danhSach|Where-Object id -eq $tin.id)[0].soNguoiNhan -eq 1)
    $null=GoiApi 'Phan trang am bi chan' GET 'thong-bao/cua-toi?trang=0' -token $tokenNhanVien -maMongDoi @(400)
    $null=GoiApi 'Phan trang qua lon bi chan' GET 'thong-bao/cua-toi?soLuong=101' -token $tokenNhanVien -maMongDoi @(400)
    $null=GoiApi 'Khong loc hai pham vi cung luc' GET "thong-bao?phongBanId=$($phongBan.id)&duAnId=$([guid]::NewGuid())" -token $tokenNhanVien -maMongDoi @(400)
    $caNhan=@{tieuDe="Tin cá nhân $maLanThu";noiDung='Tin trực tiếp';loaiDoiTuong=4;doiTuongIds=@($nhanVien.nhanVienId)}
    $null=GoiApi 'Truong phong gui ca nhan trong phong' POST 'thong-bao/gui-tin' $caNhan -token $tokenQuanLy -batBuoc
    $null=GoiApi 'Nguoi ngoai khong gui ca nhan phong khac' POST 'thong-bao/gui-tin' $caNhan -token $tokenKhac -maMongDoi @(403)
    $noiDungDuAn=@{tenDuAn="Thông báo dự án $maLanThu";moTa='Thử nhận sự kiện';ngayBatDau='2027-06-01';ngayKetThucDuKien='2027-07-01';trangThaiDuAn=1;loaiDuAn=0}
    $duAn=(GoiApi 'Tao du an de thu thong bao' POST 'du-an' $noiDungDuAn -token $tokenQuanLy -maMongDoi @(201) -batBuoc).DuLieu
    $null=GoiApi 'Them thanh vien de thu su kien' POST "du-an/$($duAn.id)/thanh-vien" @{nhanVienIds=@($nhanVien.nhanVienId);vaiTroDuAn=0} -token $tokenQuanLy -batBuoc
    $guiDuAn=@{tieuDe="Tin dự án $maLanThu";noiDung='Thông báo trong dự án';loaiDoiTuong=3;doiTuongIds=@($duAn.id)}
    $tinDuAn=(GoiApi 'PM gui thong bao du an' POST 'thong-bao/gui-tin' $guiDuAn -token $tokenQuanLy -batBuoc).DuLieu
    GhiKiemTra 'Gui du an loai nguoi gui con dung mot thanh vien' ($tinDuAn.soNguoiNhan -eq 1)
    $null=GoiApi 'Member khong gui thong bao du an' POST 'thong-bao/gui-tin' $guiDuAn -token $tokenNhanVien -maMongDoi @(403)
    $null=GoiApi 'Quan ly ngoai du an khong gui tin' POST 'thong-bao/gui-tin' $guiDuAn -token $tokenKhac -maMongDoi @(403)
    $noiDungDon=@{loaiDon=0;tuNgay='2027-06-15';denNgay='2027-06-16';lyDo="Nghỉ phép thử $maLanThu"}
    $don=(GoiApi 'Nop don phat su kien' POST 'don-tu/tao-moi' $noiDungDon -token $tokenNhanVien -batBuoc).DuLieu
    $noiDungViec=@{nguoiNhanViecId=$nhanVien.nhanVienId;tieuDe="Giao việc $maLanThu";moTa='Thử hộp thư';ngayBatDau='2027-06-02';ngayHanChot='2027-06-05';mucDoUuTien=1}
    $viec=(GoiApi 'Giao viec phat su kien' POST "giaoviec/tao-giao-viec/$($duAn.id)" $noiDungViec -token $tokenQuanLy -batBuoc).DuLieu
    for($i=0;$i -lt 30;$i++){
        $thuNv=(GoiApi "Doi hop thu su kien $i" GET 'thong-bao/cua-toi?soLuong=100' -token $tokenNhanVien -batBuoc).DuLieu
        $thuQl=(GoiApi "Doi hop thu nguoi duyet $i" GET 'thong-bao/cua-toi?soLuong=100' -token $tokenQuanLy -batBuoc).DuLieu
        if(@($thuNv.danhSach|Where-Object { $_.nguon -eq 'NhanSu' }).Count -gt 0 -and @($thuNv.danhSach|Where-Object taiNguyenId -eq $viec.id).Count -gt 0 -and @($thuQl.danhSach|Where-Object taiNguyenId -eq $don.id).Count -gt 0){break}
        Start-Sleep -Seconds 1
    }
    GhiKiemTra 'Tiep nhan Nhan su vao hop thu' (@($thuNv.danhSach|Where-Object nguon -eq 'NhanSu').Count -ge 1)
    GhiKiemTra 'Tiep nhan them thanh vien Du an' (@($thuNv.danhSach|Where-Object { $_.nguon -eq 'DuAn' -and $_.taiNguyenId -eq $duAn.id }).Count -ge 1)
    GhiKiemTra 'Tiep nhan Giao viec vao hop thu nguoi nhan' (@($thuNv.danhSach|Where-Object taiNguyenId -eq $viec.id).Count -eq 1)
    GhiKiemTra 'Don moi den dung nguoi duyet' (@($thuQl.danhSach|Where-Object taiNguyenId -eq $don.id).Count -eq 1)
    GhiKiemTra 'Don moi khong den nguoi nop' (@($thuNv.danhSach|Where-Object taiNguyenId -eq $don.id).Count -eq 0)
    $null=GoiApi 'Duyet don de thu ket qua thong bao' PUT "don-tu/$($don.id)/duyet" @{trangThai=1} -token $tokenQuanLy -batBuoc
    for($i=0;$i -lt 20;$i++){
        $thuNv=(GoiApi "Doi ket qua duyet don $i" GET 'thong-bao/cua-toi?soLuong=100' -token $tokenNhanVien -batBuoc).DuLieu
        if(@($thuNv.danhSach|Where-Object taiNguyenId -eq $don.id).Count -eq 1){break};Start-Sleep -Seconds 1
    }
    GhiKiemTra 'Ket qua don den nguoi nop' (@($thuNv.danhSach|Where-Object taiNguyenId -eq $don.id).Count -eq 1)
    $nhieuPhong=$gui.Clone();$nhieuPhong.tieuDe="Nhiều phòng $maLanThu";$nhieuPhong.doiTuongIds=@($phongBan.id,$phongKhac.id)
    $tinNhieu=(GoiApi 'Quan tri gui nhieu phong' POST 'thong-bao/gui-tin' $nhieuPhong -token $tokenQuanTri -batBuoc).DuLieu
    GhiKiemTra 'Nhieu phong khong lap nguoi nhan' ($tinNhieu.soNguoiNhan -eq 3)
    $loc=(GoiApi 'Loc phong thu hai cua tin nhieu pham vi' GET "thong-bao?phongBanId=$($phongKhac.id)&soLuong=100" -token $tokenKhac -batBuoc).DuLieu
    GhiKiemTra 'Luu day du pham vi khi gui nhieu phong' (@($loc.danhSach|Where-Object thongBaoId -eq $tinNhieu.id).Count -eq 1)
    $null=GoiApi 'Nhan viec phat su kien' PUT "giaoviec/cap-nhat-trang-thai/$($viec.id)" @{trangThaiMoi='DangLam'} -token $tokenNhanVien -batBuoc
    $null=GoiApi 'Nop bao cao phat su kien' PUT "giaoviec/cap-nhat-trang-thai/$($viec.id)" @{trangThaiMoi='DanhGia';baoCaoKetQua='Đã kiểm tra thông báo.'} -token $tokenNhanVien -batBuoc
    $null=GoiApi 'Duyet dong viec phat su kien' POST "giaoviec/duyet-va-dong-task/$($viec.id)" @{diemDanhGia=5;nhanXet='Đạt.'} -token $tokenQuanLy -batBuoc
    $donHuy=(GoiApi 'Tao don de thu thong bao huy' POST 'don-tu/tao-moi' $noiDungDon -token $tokenNhanVien -batBuoc).DuLieu
    $null=GoiApi 'Huy don phat su kien' PUT "don-tu/$($donHuy.id)/huy" @{} -token $tokenNhanVien -batBuoc
    for($i=0;$i -lt 20;$i++){
        $thuNv=(GoiApi "Doi thong bao luong hoan tat $i" GET 'thong-bao/cua-toi?soLuong=100' -token $tokenNhanVien -batBuoc).DuLieu
        $thuQl=(GoiApi "Doi thong bao PM $i" GET 'thong-bao/cua-toi?soLuong=100' -token $tokenQuanLy -batBuoc).DuLieu
        if(@($thuNv.danhSach|Where-Object taiNguyenId -eq $viec.id).Count -eq 3 -and @($thuNv.danhSach|Where-Object taiNguyenId -eq $donHuy.id).Count -eq 1 -and @($thuQl.danhSach|Where-Object taiNguyenId -eq $donHuy.id).Count -eq 2){break}
        Start-Sleep -Seconds 1
    }
    GhiKiemTra 'Nhan vien nhan du giao nhan va duyet dong viec' (@($thuNv.danhSach|Where-Object taiNguyenId -eq $viec.id).Count -eq 3)
    GhiKiemTra 'PM nhan bao cao cho duyet dung mot lan' (@($thuQl.danhSach|Where-Object taiNguyenId -eq $viec.id).Count -eq 1)
    GhiKiemTra 'Nguoi nop nhan xac nhan huy don' (@($thuNv.danhSach|Where-Object taiNguyenId -eq $donHuy.id).Count -eq 1)
    GhiKiemTra 'Nguoi duyet nhan ca don moi va huy' (@($thuQl.danhSach|Where-Object taiNguyenId -eq $donHuy.id).Count -eq 2)
    $null=GoiApi 'Danh dau tat ca cua toi' PUT 'thong-bao/da-doc-tat-ca' @{} -token $tokenNhanVien -batBuoc
    $dem=(GoiApi 'Dem sau doc tat ca' GET 'thong-bao/so-luong-chua-doc' -token $tokenNhanVien -batBuoc).DuLieu.unreadCount
    GhiKiemTra 'Doc tat ca con 0 tin chua doc' ($dem -eq 0)
    @{tokenNhanVien=$tokenNhanVien;tokenQuanLy=$tokenQuanLy;tokenQuanTri=$tokenQuanTri;tokenKhac=$tokenKhac;
      nhanVienId=$nhanVien.nhanVienId;quanLyId=$quanLy.nhanVienId;khacId=$nguoiKhac.nhanVienId;
      tenNhanVien=$tenNhanVien;tenQuanLy=$tenQuanLy;matKhauThu=$matKhauThu;maLanThu=$maLanThu;
      duAnId=$duAn.id;viecId=$viec.id;donTuId=$don.id;tinId=$tin.id;hopThuId=$muc.id;phongBanId=$phongBan.id;
      noiDungGui=$gui;maYeuCau=$khoa;noiDungDuAn=$noiDungDuAn;noiDungViec=$noiDungViec;noiDungDon=$noiDungDon} |
        ConvertTo-Json -Depth 8 | Set-Content (Join-Path $thuMucKetQua 'ThongBaoLocal.json')
}
finally {
    $cacKetQua|ConvertTo-Json -Depth 8|Set-Content (Join-Path $thuMucKetQua 'KetQuaThongBao.json')
    $loi=@($cacKetQua|Where-Object {-not $_.Dat}).Count
    Write-Host "Tong $($cacKetQua.Count) kiem tra, loi $loi"
}
if(@($cacKetQua|Where-Object {-not $_.Dat}).Count){throw 'Kiem tra Thong bao chua dat.'}

