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
    $noiDungDon=@{loaiDon=0;tuNgay='2027-04-10T00:00:00';denNgay='2027-04-11T00:00:00';lyDo="Thử Nghỉ phép $maLanThu"}
    $maYeuCau=[guid]::NewGuid().ToString()
    $don=(GoiApi 'Nộp đơn qua Gateway' POST 'don-tu/tao-moi' $noiDungDon -token $tokenNhanVien -headers @{'Idempotency-Key'=$maYeuCau} -batBuoc).DuLieu
    GhiKiemTra 'Đơn gắn đúng người nộp và người duyệt' ($don.nhanVienId -eq $nhanVien.nhanVienId -and $don.nguoiDuyetId -eq $quanLy.nhanVienId -and $don.trangThaiDon -eq 'ChoXetDuyet')
    GhiKiemTra 'Tính số ngày hiển thị đúng' ($don.soNgayNghi -eq 2)
    $lap=(GoiApi 'Retry cùng yêu cầu' POST 'don-tu/tao-moi' $noiDungDon -token $tokenNhanVien -headers @{'Idempotency-Key'=$maYeuCau} -batBuoc).DuLieu
    GhiKiemTra 'Retry trả cùng ID đơn' ($lap.id -eq $don.id)
    $khacNoiDung=$noiDungDon.Clone();$khacNoiDung.lyDo='Nội dung khác'
    $null=GoiApi 'Cùng khóa khác nội dung bị chặn' POST 'don-tu/tao-moi' $khacNoiDung -token $tokenNhanVien -headers @{'Idempotency-Key'=$maYeuCau} -maMongDoi @(409)
    $saiNgay=$noiDungDon.Clone();$saiNgay.denNgay='2027-04-09';$null=GoiApi 'Ngày kết thúc trước ngày bắt đầu' POST 'don-tu/tao-moi' $saiNgay -token $tokenNhanVien -maMongDoi @(400)
    $saiLoai=$noiDungDon.Clone();$saiLoai.loaiDon=99;$null=GoiApi 'Loại đơn ngoài danh mục' POST 'don-tu/tao-moi' $saiLoai -token $tokenNhanVien -maMongDoi @(400)
    $rongLyDo=$noiDungDon.Clone();$rongLyDo.lyDo=' ';$null=GoiApi 'Lý do rỗng bị chặn' POST 'don-tu/tao-moi' $rongLyDo -token $tokenNhanVien -maMongDoi @(400)
    $null=GoiApi 'Không có người duyệt hợp lệ' POST 'don-tu/tao-moi' $noiDungDon -token $tokenKhac -maMongDoi @(422)
    $cho=@(LayDanhSach (GoiApi 'Quản lý xem đơn chờ' GET 'don-tu/cho-duyet?soLuong=100' -token $tokenQuanLy -batBuoc).DuLieu)
    GhiKiemTra 'Đơn tới đúng người duyệt' (@($cho|Where-Object id -eq $don.id).Count -eq 1)
    $ngoai=@(LayDanhSach (GoiApi 'Quản lý khác xem hàng chờ riêng' GET 'don-tu/cho-duyet?soLuong=100' -token $tokenKhac -batBuoc).DuLieu)
    GhiKiemTra 'Quản lý khác không thấy đơn' (@($ngoai|Where-Object id -eq $don.id).Count -eq 0)
    $null=GoiApi 'Quản lý khác không duyệt hộ' PUT "don-tu/$($don.id)/duyet" @{trangThai=1} -token $tokenKhac -maMongDoi @(403)
    $null=GoiApi 'Không tự duyệt đơn của mình' PUT "don-tu/$($don.id)/duyet" @{trangThai=1} -token $tokenNhanVien -maMongDoi @(403)
    $null=GoiApi 'Không hủy đơn người khác' PUT "don-tu/$($don.id)/huy" -token $tokenKhac -maMongDoi @(403)
    $null=GoiApi 'Không đọc lịch sử ngoài phạm vi' GET "don-tu/$($don.id)/lich-su" -token $tokenKhac -maMongDoi @(403)
    $null=GoiApi 'Không duyệt thành trạng thái hủy' PUT "don-tu/$($don.id)/duyet" @{trangThai=3} -token $tokenQuanLy -maMongDoi @(400)
    $null=GoiApi 'Không duyệt enum 99' PUT "don-tu/$($don.id)/duyet" @{trangThai=99} -token $tokenQuanLy -maMongDoi @(400)
    $null=GoiApi 'Phiên bản màn hình cũ bị chặn' PUT "don-tu/$($don.id)/duyet" @{trangThai=1} -token $tokenQuanLy -headers @{'If-Match'='"sai-phien-ban"'} -maMongDoi @(409)
    $null=GoiApi 'Duyệt đơn hợp lệ' PUT "don-tu/$($don.id)/duyet" @{trangThai=1;ghiChu='Đồng ý'} -token $tokenQuanLy -headers @{'If-Match'='"'+$don.phienBan+'"'} -batBuoc
    $choSau=@(LayDanhSach (GoiApi 'Đọc hàng chờ sau duyệt' GET 'don-tu/cho-duyet?soLuong=100' -token $tokenQuanLy -batBuoc).DuLieu)
    GhiKiemTra 'Hàng chờ không chứa đơn đã duyệt' (@($choSau|Where-Object id -eq $don.id).Count -eq 0)
    $null=GoiApi 'Không duyệt lại đơn kết thúc' PUT "don-tu/$($don.id)/duyet" @{trangThai=2} -token $tokenQuanLy -maMongDoi @(409)
    $null=GoiApi 'Không hủy đơn đã duyệt' PUT "don-tu/$($don.id)/huy" -token $tokenNhanVien -maMongDoi @(409)
    $lichSu=@((GoiApi 'Đọc lịch sử đơn' GET "don-tu/$($don.id)/lich-su" -token $tokenNhanVien -batBuoc).DuLieu)
    GhiKiemTra 'Một lần nộp và một lần duyệt trong lịch sử' ($lichSu.Count -eq 2 -and @($lichSu|Where-Object hanhDong -eq 'Tao').Count -eq 1)
    $tuChoi=(GoiApi 'Nộp đơn để từ chối' POST 'don-tu/tao-moi' $noiDungDon -token $tokenNhanVien -batBuoc).DuLieu
    $null=GoiApi 'Quản trị từ chối theo phạm vi công ty' PUT "don-tu/$($tuChoi.id)/duyet" @{trangThai=2;ghiChu='Không phù hợp'} -token $tokenQuanTri -batBuoc
    $huy=(GoiApi 'Nộp đơn để hủy' POST 'don-tu/tao-moi' $noiDungDon -token $tokenNhanVien -batBuoc).DuLieu
    $null=GoiApi 'Người nộp hủy đơn chờ' PUT "don-tu/$($huy.id)/huy" -token $tokenNhanVien -batBuoc
    $lichSuHuy=@((GoiApi 'Đọc lịch sử hủy' GET "don-tu/$($huy.id)/lich-su" -token $tokenNhanVien -batBuoc).DuLieu)
    GhiKiemTra 'Lịch sử hủy được lưu' (@($lichSuHuy|Where-Object hanhDong -eq 'Huy').Count -eq 1)
    $null=GoiApi 'Phân trang âm bị chặn' GET 'don-tu/cua-toi?trang=0' -token $tokenNhanVien -maMongDoi @(400)
    $null=GoiApi 'Giới hạn phân trang' GET 'don-tu/cua-toi?soLuong=1000' -token $tokenNhanVien -maMongDoi @(400)
    $noiBo=Invoke-WebRequest 'http://localhost:5214/noi-bo/nghi-phep/nguoi-nop' -Headers @{Authorization="Bearer $tokenNhanVien"} -SkipHttpErrorCheck -TimeoutSec 10
    GhiKiemTra 'API nội bộ không mở qua Gateway' ($noiBo.StatusCode -eq 404)
    $maSongSong=[guid]::NewGuid().ToString();$bodySongSong=$noiDungDon|ConvertTo-Json -Compress
    $ketQua=1..2|ForEach-Object -Parallel {
        $r=Invoke-WebRequest "$using:diaChiApi/don-tu/tao-moi" -Method Post -ContentType 'application/json' -Body ([Text.Encoding]::UTF8.GetBytes($using:bodySongSong)) -Headers @{Authorization="Bearer $using:tokenNhanVien";'Idempotency-Key'=$using:maSongSong} -SkipHttpErrorCheck -TimeoutSec 25
        @{Ma=[int]$r.StatusCode;DuLieu=($r.Content|ConvertFrom-Json)}
    } -ThrottleLimit 2
    GhiKiemTra 'Nộp đồng thời cùng khóa chỉ có một đơn' (@($ketQua|Where-Object Ma -eq 200).Count -eq 2 -and $ketQua[0].DuLieu.id -eq $ketQua[1].DuLieu.id)
    $idSongSong=$ketQua[0].DuLieu.id
    $lichSuLap=@((GoiApi 'Đọc lịch sử nộp đồng thời' GET "don-tu/$idSongSong/lich-su" -token $tokenNhanVien -batBuoc).DuLieu)
    GhiKiemTra 'Nộp đồng thời không tạo lịch sử trùng' ($lichSuLap.Count -eq 1)
    $ketQuaDuyet=1..2|ForEach-Object -Parallel {
        $r=Invoke-WebRequest "$using:diaChiApi/don-tu/$using:idSongSong/duyet" -Method Put -ContentType 'application/json' -Body '{"trangThai":1}' -Headers @{Authorization="Bearer $using:tokenQuanLy"} -SkipHttpErrorCheck -TimeoutSec 25
        [int]$r.StatusCode
    } -ThrottleLimit 2
    GhiKiemTra 'Hai người xử lý đồng thời chỉ một quyết định thắng' (@($ketQuaDuyet|Where-Object {$_ -eq 200}).Count -eq 1 -and @($ketQuaDuyet|Where-Object {$_ -eq 409}).Count -eq 1)
    $lichSuSongSong=@((GoiApi 'Lịch sử sau xử lý đồng thời' GET "don-tu/$idSongSong/lich-su" -token $tokenNhanVien -batBuoc).DuLieu)
    GhiKiemTra 'Quyết định thua không lưu lịch sử thừa' ($lichSuSongSong.Count -eq 2)
    $donGiaMao=$noiDungDon.Clone();$donGiaMao.nhanVienId=$nguoiKhac.nhanVienId;$donGiaMao.nguoiDuyetId=$nguoiKhac.nhanVienId
    $that=(GoiApi 'Body không ghi đè danh tính' POST 'don-tu/tao-moi' $donGiaMao -token $tokenNhanVien -batBuoc).DuLieu
    GhiKiemTra 'Máy chủ xác định người nộp và người duyệt' ($that.nhanVienId -eq $nhanVien.nhanVienId -and $that.nguoiDuyetId -eq $quanLy.nhanVienId)
    $tam=$tokenNhanVien.Split('.');$tam[2]=$(if($tam[2][0] -eq 'a'){'b'}else{'a'})+$tam[2].Substring(1)
    $null=GoiApi 'Token sửa chữ ký bị từ chối' GET 'don-tu/cua-toi' -token ($tam -join '.') -maMongDoi @(401)
    $null=GoiApi 'Đăng xuất tại Nhân sự' POST 'xac-thuc/dang-xuat' -token $tokenNhanVien -batBuoc
    $null=GoiApi 'Nghỉ phép từ chối token đã thu hồi' GET 'don-tu/cua-toi' -token $tokenNhanVien -maMongDoi @(401)
    $nhanVienMoi=(GoiApi 'Đăng nhập lại để thử phụ thuộc' POST 'xac-thuc/dang-nhap' @{tenDangNhap=$tenNhanVien;matKhau=$matKhauThu} -batBuoc).DuLieu
    @{MaLanThu=$maLanThu;NhanVien=$tenNhanVien;QuanLy=$tenQuanLy;MatKhau=$matKhauThu;TokenNhanVien=$nhanVienMoi.accessToken;TokenQuanLy=$tokenQuanLy;DonTuId=$that.id;NoiDungDon=$noiDungDon} | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $thuMucKetQua 'NghiPhepLocal.json')
}
finally {
    $cacKetQua|ConvertTo-Json -Depth 8|Set-Content (Join-Path $thuMucKetQua 'KetQuaKiemTraNghiPhep.json')
    $soLoi=@($cacKetQua|Where-Object {-not $_.Dat}).Count
    Write-Host ("Tổng kết: {0} đạt, {1} lỗi." -f ($cacKetQua.Count-$soLoi),$soLoi)
}
if(@($cacKetQua|Where-Object {-not $_.Dat}).Count){throw 'Kiểm tra Nghỉ phép chưa đạt.'}
