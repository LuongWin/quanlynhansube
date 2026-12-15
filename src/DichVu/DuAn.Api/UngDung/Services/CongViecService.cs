using System.IO.Compression;
using System.Text;
using DuAn.Api.Mien;
using NhanSuMoi.HopDong;

namespace DuAn.Api.UngDung;

public sealed partial class DuAnService
{
    public async Task<object> TaoGiaoViecAsync(Guid duAnId, TaoGiaoViecRequest yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        if (!yeuCau.GiaiDoanId.HasValue || yeuCau.GiaiDoanId == Guid.Empty)
            throw new LoiNghiepVuException(400, "Công việc dự án bắt buộc phải chọn giai đoạn hợp lệ.");
        var tuTao = yeuCau.NguoiNhanViecId == bo.NhanVienId;
        return await TaoViecTrongDuAnAsync(
            bo, duAnId, yeuCau.GiaiDoanId.Value, yeuCau.NguoiNhanViecId,
            yeuCau.TieuDe, yeuCau.MoTa, yeuCau.NgayBatDau, yeuCau.NgayHanChot, yeuCau.MucDoUuTien,
            tuTao, huy);
    }

    public async Task<object> LayViecCuaToiAsync(int trang, int soLuong, CancellationToken huy)
    {
        KiemTraPhanTrang(trang, soLuong);
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var danhSach = await khoDuAn.LayViecCuaToiAsync(bo.NhanVienId, trang, soLuong, huy);
        return danhSach.Select(g => ChuyenGiaoViec(g, false, false)).ToArray();
    }

    public async Task<object> LayViecDuAnAsync(Guid duAnId, Guid? giaiDoanId, int trang, int soLuong, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(duAnId, bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Xem, huy);
        KiemTraPhanTrang(trang, soLuong);
        var laViewer = BoKiemQuyenDuAn.LaViewer(bo, duAn);
        var danhSach = await khoDuAn.LayViecDuAnAsync(duAnId, giaiDoanId, trang, soLuong, huy);
        return danhSach.Select(g => ChuyenGiaoViec(g, false, laViewer)).ToArray();
    }

    public async Task<object> LayViecQuanLyAsync(
        Guid? duAnId, Guid? giaiDoanId, string? loaiCongViec, TrangThaiViec? trangThai,
        int trang, int soLuong, CancellationToken huy)
    {
        KiemTraPhanTrang(trang, soLuong);
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var pv = BoKiemQuyenDuAn.LayPhamViHeThong(bo, MaChucNangDuAn.CONG_VIEC_QUAN_LY, MaHoatDongDuAn.Xem);
        var toanBo = bo.LaAdminGoc || pv == PhamViQuyenDuAn.ToanBo;
        var phongPhuTrach = pv == PhamViQuyenDuAn.PhongPhuTrach ? bo.PhongBanPhuTrachIds : [];

        var tatCaDuAn = await khoDuAn.LayTatCaHoatDongAsync(huy);
        var duAnQuanLyIds = tatCaDuAn
            .Where(d => BoKiemQuyenDuAn.CoQuyenVaiTroDuAn(bo, BoKiemQuyenDuAn.LayVaiTroTrongDuAn(bo, d),
                MaChucNangDuAn.CONG_VIEC_QUAN_LY, MaHoatDongDuAn.Xem))
            .Select(d => d.Id)
            .ToArray();

        if (!toanBo && phongPhuTrach.Length == 0 && duAnQuanLyIds.Length == 0)
            throw new LoiNghiepVuException(403, "Bạn không có quyền truy cập danh sách Quản lý & Giao việc.");

        var (danhSach, tong) = await khoDuAn.LayViecQuanLyAsync(
            bo.NhanVienId, toanBo, phongPhuTrach, duAnQuanLyIds,
            duAnId, giaiDoanId, loaiCongViec, trangThai, trang, soLuong, huy);

        return new
        {
            DanhSach = danhSach.Select(g => ChuyenGiaoViec(g, false, false)).ToArray(),
            TrangHienTai = trang,
            SoDongTrenTrang = soLuong,
            TongSoDong = tong,
            TongSoTrang = (int)Math.Ceiling((double)tong / soLuong)
        };
    }

    public async Task<object> LayViecCaNhanAsync(
        Guid? duAnId, Guid? giaiDoanId, string? loaiCongViec, TrangThaiViec? trangThai,
        int trang, int soLuong, CancellationToken huy)
    {
        KiemTraPhanTrang(trang, soLuong);
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        if (!bo.LaAdminGoc &&
            BoKiemQuyenDuAn.LayPhamViHeThong(bo, MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.Xem) == PhamViQuyenDuAn.Khong)
            throw new LoiNghiepVuException(403, "Bạn không có quyền xem Công việc cá nhân.");

        var (danhSach, tong) = await khoDuAn.LayViecCaNhanAsync(
            bo.NhanVienId, duAnId, giaiDoanId, loaiCongViec, trangThai, trang, soLuong, huy);

        return new
        {
            DanhSach = danhSach.Select(g => ChuyenGiaoViec(g, false, false)).ToArray(),
            TrangHienTai = trang,
            SoDongTrenTrang = soLuong,
            TongSoDong = tong,
            TongSoTrang = (int)Math.Ceiling((double)tong / soLuong)
        };
    }

    public async Task<object> TaoCongViecQuanLyAsync(TaoCongViecQuanLyRequest yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        if (yeuCau.DuAnId.HasValue)
        {
            if (!yeuCau.GiaiDoanId.HasValue || yeuCau.GiaiDoanId == Guid.Empty)
                throw new LoiNghiepVuException(400, "Công việc dự án bắt buộc phải chọn giai đoạn.");
            return await TaoViecTrongDuAnAsync(
                bo, yeuCau.DuAnId.Value, yeuCau.GiaiDoanId.Value, yeuCau.NguoiNhanViecId,
                yeuCau.TieuDe, yeuCau.MoTa, yeuCau.NgayBatDau, yeuCau.NgayHanChot, yeuCau.MucDoUuTien,
                choPhepTuTao: false, huy);
        }

        if (yeuCau.GiaiDoanId.HasValue)
            throw new LoiNghiepVuException(400, "Công việc ngoài dự án không được gắn giai đoạn.");

        // Công việc giao ngoài dự án: chỉ dành cho cấp lãnh đạo/Trưởng phòng có phạm vi hệ thống.
        var pvGiao = BoKiemQuyenDuAn.LayPhamViHeThong(bo, MaChucNangDuAn.CONG_VIEC_QUAN_LY, MaHoatDongDuAn.GiaoViec);
        if (!bo.LaAdminGoc && pvGiao is not (PhamViQuyenDuAn.ToanBo or PhamViQuyenDuAn.PhongPhuTrach))
            throw new LoiNghiepVuException(403, "Chỉ lãnh đạo hoặc trưởng phòng có phạm vi mới được giao việc ngoài dự án.");

        KiemTraNoiDungViec(yeuCau.TieuDe, yeuCau.NgayBatDau, yeuCau.NgayHanChot, yeuCau.MucDoUuTien);
        var tkNhan = await khoDuAn.LayTaiKhoanTheoNhanVienAsync(yeuCau.NguoiNhanViecId, huy);
        if (tkNhan == null || !tkNhan.HoatDong)
            throw new LoiNghiepVuException(422, "Người nhận việc không tồn tại hoặc đã ngừng hoạt động.");
        if (!bo.LaAdminGoc && pvGiao == PhamViQuyenDuAn.PhongPhuTrach &&
            (!tkNhan.PhongBanId.HasValue || !bo.PhongBanPhuTrachIds.Contains(tkNhan.PhongBanId.Value)))
            throw new LoiNghiepVuException(403, "Trưởng phòng chỉ được giao việc ngoài dự án cho nhân viên thuộc phòng mình phụ trách.");

        return await TaoViecNgoaiDuAnAsync(
            bo, yeuCau.NguoiNhanViecId, tkNhan.PhongBanId, tuHoanTat: false,
            yeuCau.TieuDe, yeuCau.MoTa, yeuCau.NgayBatDau, yeuCau.NgayHanChot, yeuCau.MucDoUuTien, huy);
    }

    public async Task<object> TaoCongViecCaNhanAsync(TaoCongViecCaNhanRequest yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        if (yeuCau.DuAnId.HasValue)
        {
            if (!yeuCau.GiaiDoanId.HasValue || yeuCau.GiaiDoanId == Guid.Empty)
                throw new LoiNghiepVuException(400, "Công việc dự án bắt buộc phải chọn giai đoạn.");
            return await TaoViecTrongDuAnAsync(
                bo, yeuCau.DuAnId.Value, yeuCau.GiaiDoanId.Value, bo.NhanVienId,
                yeuCau.TieuDe, yeuCau.MoTa, yeuCau.NgayBatDau, yeuCau.NgayHanChot, yeuCau.MucDoUuTien,
                choPhepTuTao: true, huy);
        }

        if (yeuCau.GiaiDoanId.HasValue)
            throw new LoiNghiepVuException(400, "Công việc ngoài dự án không được gắn giai đoạn.");
        if (!bo.LaAdminGoc &&
            BoKiemQuyenDuAn.LayPhamViHeThong(bo, MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.TuTao) == PhamViQuyenDuAn.Khong)
            throw new LoiNghiepVuException(403, "Bạn không có quyền tự tạo công việc cá nhân.");

        KiemTraNoiDungViec(yeuCau.TieuDe, yeuCau.NgayBatDau, yeuCau.NgayHanChot, yeuCau.MucDoUuTien);
        return await TaoViecNgoaiDuAnAsync(
            bo, bo.NhanVienId, bo.PhongBanId, tuHoanTat: true,
            yeuCau.TieuDe, yeuCau.MoTa, yeuCau.NgayBatDau, yeuCau.NgayHanChot, yeuCau.MucDoUuTien, huy);
    }

    private async Task<object> TaoViecTrongDuAnAsync(
        BoQuyenNguoiDung bo, Guid duAnId, Guid giaiDoanId, Guid nguoiNhanViecId,
        string tieuDe, string? moTa, DateTime ngayBatDau, DateTime ngayHanChot, MucDoUuTien mucDoUuTien,
        bool choPhepTuTao, CancellationToken huy)
    {
        var duAn = await khoDuAn.LayAsync(duAnId, huy) ?? throw new LoiNghiepVuException(404, "Không tìm thấy dự án.");
        var coQuyenGiao = BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.CONG_VIEC_QUAN_LY, MaHoatDongDuAn.GiaoViec);
        var laThanhVien = BoKiemQuyenDuAn.LayVaiTroTrongDuAn(bo, duAn).HasValue;
        var coQuyenTuTao = choPhepTuTao && nguoiNhanViecId == bo.NhanVienId && laThanhVien &&
            BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.TuTao);

        if (!coQuyenGiao && !coQuyenTuTao)
            throw new LoiNghiepVuException(403, "Bạn không có quyền giao hoặc tự tạo công việc trong dự án này.");

        var nguoiNhan = duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == nguoiNhanViecId)
            ?? throw new LoiNghiepVuException(422, "Người nhận chưa tham gia dự án.");

        KiemTraNoiDungViec(tieuDe, ngayBatDau, ngayHanChot, mucDoUuTien);
        KiemTraDuAnDangMo(duAn);

        var giaiDoan = await khoDuAn.LayGiaiDoanAsync(duAnId, giaiDoanId, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy giai đoạn thuộc dự án này.");
        if (giaiDoan.TrangThai != TrangThaiGiaiDoan.Mo)
            throw new LoiNghiepVuException(409, "Giai đoạn đang tạm dừng hoặc đã đóng, không thể thêm công việc mới.");
        if (ngayBatDau.Date < giaiDoan.NgayBatDau.Date || ngayHanChot.Date > giaiDoan.NgayHanChot.Date)
            throw new LoiNghiepVuException(400, "Thời hạn công việc phải nằm trong khung thời gian của giai đoạn.");

        var khoa = MaYeuCau;
        var bam = BamYeuCau(new { duAnId, giaiDoanId, nguoiNhanViecId, tieuDe = tieuDe.Trim(), moTa = moTa?.Trim() ?? "", ngayBatDau, ngayHanChot, mucDoUuTien }, khoa);
        if (khoa != null)
        {
            var cu = await khoDuAn.LayViecTheoYeuCauAsync(bo.NhanVienId, khoa, huy);
            if (cu != null)
            {
                KiemTraRetry(cu.DauVanTay, bam, cu.DuAn?.DaXoa ?? false);
                return ChuyenGiaoViec(cu, true, false);
            }
        }

        var hoSo = await nhanSu.TraCuuAsync(new[] { bo.NhanVienId, nguoiNhanViecId }.Distinct().ToArray(), huy);
        var giaoViec = new GiaoViec
        {
            DuAnId = duAnId,
            DuAn = duAn,
            GiaiDoanId = giaiDoanId,
            GiaiDoan = giaiDoan,
            PhongBanId = duAn.PhongBanChuTriId,
            TuHoanTat = false,
            NguoiGiaoViecId = bo.NhanVienId,
            TenNguoiGiaoViec = hoSo.Single(n => n.Id == bo.NhanVienId).HoTen,
            NguoiNhanViecId = nguoiNhan.NhanVienId,
            TenNguoiNhanViec = hoSo.Single(n => n.Id == nguoiNhan.NhanVienId).HoTen,
            TieuDe = tieuDe.Trim(),
            MoTa = moTa?.Trim() ?? "",
            NgayBatDau = ngayBatDau,
            NgayHanChot = ngayHanChot,
            MucDoUuTien = mucDoUuTien,
            MaYeuCau = khoa,
            DauVanTay = bam
        };

        khoDuAn.ThemViec(giaoViec);
        await GhiNhanAsync(duAn, giaiDoan, giaoViec, "GiaoViec", bo.NhanVienId, [nguoiNhan.NhanVienId], null, huy);
        try { await donViCongViec.LuuAsync(huy); }
        catch (Exception loi) when (khoa != null && loi is LoiTrungDuLieuException or LoiXungDotDuLieuException)
        {
            donViCongViec.XoaTheoDoi();
            var cu = await khoDuAn.LayViecTheoYeuCauAsync(bo.NhanVienId, khoa, huy);
            if (cu == null) throw;
            KiemTraRetry(cu.DauVanTay, bam, cu.DuAn?.DaXoa ?? false);
            return ChuyenGiaoViec(cu, true, false);
        }

        return ChuyenGiaoViec(giaoViec, true, false);
    }

    private async Task<object> TaoViecNgoaiDuAnAsync(
        BoQuyenNguoiDung bo, Guid nguoiNhanViecId, Guid? phongBanId, bool tuHoanTat,
        string tieuDe, string? moTa, DateTime ngayBatDau, DateTime ngayHanChot, MucDoUuTien mucDoUuTien,
        CancellationToken huy)
    {
        var khoa = MaYeuCau;
        var bam = BamYeuCau(new { ngoaiDuAn = true, nguoiNhanViecId, tuHoanTat, tieuDe = tieuDe.Trim(), moTa = moTa?.Trim() ?? "", ngayBatDau, ngayHanChot, mucDoUuTien }, khoa);
        if (khoa != null)
        {
            var cu = await khoDuAn.LayViecTheoYeuCauAsync(bo.NhanVienId, khoa, huy);
            if (cu != null)
            {
                KiemTraRetry(cu.DauVanTay, bam, false);
                return ChuyenGiaoViec(cu, true, false);
            }
        }

        var hoSo = await nhanSu.TraCuuAsync(new[] { bo.NhanVienId, nguoiNhanViecId }.Distinct().ToArray(), huy);
        var giaoViec = new GiaoViec
        {
            DuAnId = null,
            GiaiDoanId = null,
            PhongBanId = phongBanId,
            TuHoanTat = tuHoanTat,
            NguoiGiaoViecId = bo.NhanVienId,
            TenNguoiGiaoViec = hoSo.Single(n => n.Id == bo.NhanVienId).HoTen,
            NguoiNhanViecId = nguoiNhanViecId,
            TenNguoiNhanViec = hoSo.Single(n => n.Id == nguoiNhanViecId).HoTen,
            TieuDe = tieuDe.Trim(),
            MoTa = moTa?.Trim() ?? "",
            NgayBatDau = ngayBatDau,
            NgayHanChot = ngayHanChot,
            MucDoUuTien = mucDoUuTien,
            MaYeuCau = khoa,
            DauVanTay = bam
        };

        khoDuAn.ThemViec(giaoViec);
        await GhiNhanAsync(null, null, giaoViec, "GiaoViec", bo.NhanVienId,
            tuHoanTat ? [] : [nguoiNhanViecId], null, huy, phatSuKienThongBao: !tuHoanTat);
        try { await donViCongViec.LuuAsync(huy); }
        catch (Exception loi) when (khoa != null && loi is LoiTrungDuLieuException or LoiXungDotDuLieuException)
        {
            donViCongViec.XoaTheoDoi();
            var cu = await khoDuAn.LayViecTheoYeuCauAsync(bo.NhanVienId, khoa, huy);
            if (cu == null) throw;
            KiemTraRetry(cu.DauVanTay, bam, false);
            return ChuyenGiaoViec(cu, true, false);
        }

        return ChuyenGiaoViec(giaoViec, true, false);
    }

    public async Task<object> ChuyenGiaiDoanAsync(Guid giaoViecId, ChuyenGiaiDoanRequest yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var (viec, duAn, _) = await LayViecVaKiemTraDocAsync(giaoViecId, bo, huy);
        if (duAn == null || !viec.GiaiDoanId.HasValue)
            throw new LoiNghiepVuException(400, "Chỉ công việc thuộc dự án mới có thể chuyển giai đoạn.");
        if (!BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.CONG_VIEC_QUAN_LY, MaHoatDongDuAn.ChuyenGiaiDoan))
            throw new LoiNghiepVuException(403, "Bạn không có quyền chuyển giai đoạn cho công việc này.");
        KiemTraPhienBan(viec.PhienBan, batBuoc: true);
        KiemTraDuAnDangMo(duAn);
        if (viec.TrangThaiViec == TrangThaiViec.DaDong)
            throw new LoiNghiepVuException(409, "Không thể chuyển giai đoạn cho công việc đã đóng.");

        var giaiDoanMoi = await khoDuAn.LayGiaiDoanAsync(duAn.Id, yeuCau.GiaiDoanMoiId, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy giai đoạn đích trong cùng dự án.");
        if (giaiDoanMoi.TrangThai != TrangThaiGiaiDoan.Mo)
            throw new LoiNghiepVuException(409, "Giai đoạn đích đang tạm dừng hoặc đã đóng.");

        viec.GiaiDoanId = giaiDoanMoi.Id;
        viec.GiaiDoan = giaiDoanMoi;
        viec.NgayCapNhat = DateTime.UtcNow;
        await GhiNhanAsync(duAn, giaiDoanMoi, viec, "ChuyenGiaiDoan", bo.NhanVienId, [], null, huy, phatSuKienThongBao: false);
        await donViCongViec.LuuAsync(huy);
        return ChuyenGiaoViec(viec, true, false);
    }

    // Chỉ áp dụng cho Công việc cá nhân tự tạo ngoài dự án (ADR-0003).
    public async Task<object> TuHoanTatAsync(Guid giaoViecId, TuHoanTatRequest? yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var (viec, _, _) = await LayViecVaKiemTraDocAsync(giaoViecId, bo, huy);
        if (!viec.TuHoanTat || viec.DuAnId.HasValue || viec.NguoiNhanViecId != bo.NhanVienId)
            throw new LoiNghiepVuException(403, "Chỉ công việc cá nhân tự tạo ngoài dự án mới được tự hoàn tất.");
        if (!bo.LaAdminGoc &&
            BoKiemQuyenDuAn.LayPhamViHeThong(bo, MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.NopBaoCao) == PhamViQuyenDuAn.Khong)
            throw new LoiNghiepVuException(403, "Bạn không có quyền hoàn tất công việc cá nhân.");
        KiemTraPhienBan(viec.PhienBan);
        if (viec.TrangThaiViec == TrangThaiViec.DaDong)
            throw new LoiNghiepVuException(409, "Công việc đã được đóng trước đó.");

        if (!string.IsNullOrWhiteSpace(yeuCau?.BaoCaoKetQua))
            viec.BaoCaoKetQuaNen = NenBaoCao(yeuCau.BaoCaoKetQua.Trim());
        viec.TrangThaiViec = TrangThaiViec.DaDong;
        viec.NgayHoanThanh = DateTime.UtcNow;
        viec.NgayCapNhat = DateTime.UtcNow;
        await GhiNhanAsync(null, null, viec, "TuHoanTat", bo.NhanVienId, [], null, huy, phatSuKienThongBao: false);
        await donViCongViec.LuuAsync(huy);
        return ChuyenGiaoViec(viec, true, false);
    }

    public async Task<object> LayChiTietViecAsync(Guid id, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var (viec, _, laViewer) = await LayViecVaKiemTraDocAsync(id, bo, huy);
        return ChuyenGiaoViec(viec, !laViewer, laViewer);
    }

    public async Task<object> CapNhatTrangThaiAsync(Guid id, CapNhatTrangThaiRequest yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var (giaoViec, duAn, _) = await LayViecVaKiemTraDocAsync(id, bo, huy);
        var laNguoiNhan = giaoViec.NguoiNhanViecId == bo.NhanVienId;
        var coQuyenTraViec = CoQuyenQuanLyTrenViec(bo, giaoViec, duAn, MaHoatDongDuAn.TraViec);

        if (!laNguoiNhan && !coQuyenTraViec)
            throw new LoiNghiepVuException(403, "Bạn không được xử lý công việc này.");
        KiemTraPhienBan(giaoViec.PhienBan);
        if (duAn != null) KiemTraDuAnDangMo(duAn);
        if (!Enum.IsDefined(yeuCau.TrangThaiMoi))
            throw new LoiNghiepVuException(400, "Trạng thái công việc không hợp lệ.");
        if (yeuCau.TrangThaiMoi is TrangThaiViec.HoanThanh or TrangThaiViec.DaDong)
            throw new LoiNghiepVuException(403, "Hãy dùng chức năng duyệt và đóng công việc với điểm đánh giá (hoặc tự hoàn tất đối với việc cá nhân tự tạo).");

        // Khi giai đoạn tạm dừng: vẫn cho phép trả lại công việc đã nộp báo cáo (Q10), chặn nhận/nộp mới.
        if (giaoViec.GiaiDoan != null)
        {
            if (giaoViec.GiaiDoan.TrangThai == TrangThaiGiaiDoan.DaDong)
                throw new LoiNghiepVuException(409, "Giai đoạn đã đóng.");
            if (giaoViec.GiaiDoan.TrangThai == TrangThaiGiaiDoan.TamDung &&
                !(giaoViec.TrangThaiViec == TrangThaiViec.DanhGia && yeuCau.TrangThaiMoi == TrangThaiViec.DangLam))
                throw new LoiNghiepVuException(409, "Giai đoạn đang tạm dừng, chỉ cho phép duyệt đóng hoặc trả lại công việc chờ đánh giá.");
        }

        if (yeuCau.TrangThaiMoi == TrangThaiViec.DangLam && giaoViec.TrangThaiViec == TrangThaiViec.ChuaNhan)
        {
            if (!laNguoiNhan || (!bo.LaAdminGoc &&
                (duAn != null
                    ? !BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.NhanViec)
                    : BoKiemQuyenDuAn.LayPhamViHeThong(bo, MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.NhanViec) == PhamViQuyenDuAn.Khong)))
                throw new LoiNghiepVuException(403, "Chỉ người được giao có quyền nhận việc mới được nhận công việc này.");
        }
        else if (yeuCau.TrangThaiMoi == TrangThaiViec.DanhGia && giaoViec.TrangThaiViec == TrangThaiViec.DangLam)
        {
            if (!laNguoiNhan || (!bo.LaAdminGoc &&
                (duAn != null
                    ? !BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.NopBaoCao)
                    : BoKiemQuyenDuAn.LayPhamViHeThong(bo, MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.NopBaoCao) == PhamViQuyenDuAn.Khong)))
                throw new LoiNghiepVuException(403, "Chỉ người thực hiện có quyền nộp báo cáo mới được gửi duyệt.");
        }
        else if (yeuCau.TrangThaiMoi == TrangThaiViec.DangLam && giaoViec.TrangThaiViec == TrangThaiViec.DanhGia)
        {
            if (!coQuyenTraViec)
                throw new LoiNghiepVuException(403, "Bạn không có quyền trả lại công việc.");
        }
        else
        {
            throw new LoiNghiepVuException(409, "Không thể chuyển trạng thái từ bước hiện tại.");
        }

        if (yeuCau.TrangThaiMoi == TrangThaiViec.DanhGia && string.IsNullOrWhiteSpace(yeuCau.BaoCaoKetQua))
            throw new LoiNghiepVuException(400, "Cần báo cáo kết quả trước khi gửi duyệt.");

        giaoViec.TrangThaiViec = yeuCau.TrangThaiMoi;
        giaoViec.NgayCapNhat = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(yeuCau.BaoCaoKetQua))
            giaoViec.BaoCaoKetQuaNen = NenBaoCao(yeuCau.BaoCaoKetQua.Trim());

        Guid[] nguoiNhanThongBao;
        if (yeuCau.TrangThaiMoi == TrangThaiViec.DanhGia)
        {
            nguoiNhanThongBao = duAn != null
                ? duAn.DanhSachThanhVien.Where(t => !t.DaXoa && t.VaiTro is VaiTroDuAn.PM or VaiTroDuAn.TeamLead)
                    .Select(t => t.NhanVienId).ToArray()
                : (giaoViec.NguoiGiaoViecId != giaoViec.NguoiNhanViecId ? [giaoViec.NguoiGiaoViecId] : []);
        }
        else
        {
            nguoiNhanThongBao = [giaoViec.NguoiNhanViecId];
        }

        await GhiNhanAsync(
            duAn, giaoViec.GiaiDoan, giaoViec,
            yeuCau.TrangThaiMoi == TrangThaiViec.DanhGia ? "NopBaoCao" : "NhanHoacTraViec",
            bo.NhanVienId, nguoiNhanThongBao, null, huy);
        await donViCongViec.LuuAsync(huy);
        return ChuyenGiaoViec(giaoViec, true, false);
    }

    public async Task<object> DuyetDongAsync(Guid id, DuyetVaDongTaskRequest yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var (giaoViec, duAn, _) = await LayViecVaKiemTraDocAsync(id, bo, huy);
        if (giaoViec.TuHoanTat)
            throw new LoiNghiepVuException(409, "Công việc cá nhân tự tạo dùng chức năng tự hoàn tất.");
        if (!CoQuyenQuanLyTrenViec(bo, giaoViec, duAn, MaHoatDongDuAn.DuyetDong) || giaoViec.NguoiNhanViecId == bo.NhanVienId)
            throw new LoiNghiepVuException(403, "Cần quản lý khác có quyền duyệt đóng và chấm điểm công việc.");
        KiemTraPhienBan(giaoViec.PhienBan);
        if (duAn != null) KiemTraDuAnDangMo(duAn);
        if (giaoViec.GiaiDoan != null && giaoViec.GiaiDoan.TrangThai == TrangThaiGiaiDoan.DaDong)
            throw new LoiNghiepVuException(409, "Giai đoạn đã đóng.");
        if (giaoViec.TrangThaiViec != TrangThaiViec.DanhGia || giaoViec.BaoCaoKetQuaNen == null)
            throw new LoiNghiepVuException(409, "Chỉ duyệt công việc đang chờ đánh giá.");

        giaoViec.TrangThaiViec = TrangThaiViec.DaDong;
        giaoViec.DiemDanhGia = yeuCau.DiemDanhGia;
        giaoViec.NhanXetPM = yeuCau.NhanXet?.Trim();
        giaoViec.NgayHoanThanh = DateTime.UtcNow;
        giaoViec.NgayCapNhat = DateTime.UtcNow;
        await GhiNhanAsync(duAn, giaoViec.GiaiDoan, giaoViec, "DuyetDongViec", bo.NhanVienId, [giaoViec.NguoiNhanViecId], null, huy);
        await donViCongViec.LuuAsync(huy);
        return ChuyenGiaoViec(giaoViec, true, false);
    }

    private async Task<(GiaoViec Viec, Mien.DuAn? DuAn, bool LaViewer)> LayViecVaKiemTraDocAsync(
        Guid id, BoQuyenNguoiDung bo, CancellationToken huy)
    {
        var viec = await khoDuAn.LayViecAsync(id, huy) ?? throw new LoiNghiepVuException(404, "Không tìm thấy công việc.");
        if (viec.DuAnId.HasValue)
        {
            var duAn = await LayDuAnTheoQuyenAsync(viec.DuAnId.Value, bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Xem, huy);
            viec.DuAn = duAn;
            return (viec, duAn, BoKiemQuyenDuAn.LaViewer(bo, duAn));
        }

        // Công việc ngoài dự án: bảo vệ quyền riêng tư việc cá nhân tự tạo.
        if (viec.TuHoanTat)
        {
            if (viec.NguoiNhanViecId != bo.NhanVienId && !bo.LaAdminGoc)
                throw new LoiNghiepVuException(403, "Bạn không có quyền xem công việc cá nhân của người khác.");
            return (viec, null, false);
        }

        var duocXem = bo.LaAdminGoc
            || viec.NguoiNhanViecId == bo.NhanVienId
            || viec.NguoiGiaoViecId == bo.NhanVienId
            || BoKiemQuyenDuAn.CoQuyenHeThongTrenPhong(bo, MaChucNangDuAn.CONG_VIEC_QUAN_LY, MaHoatDongDuAn.Xem, viec.PhongBanId);
        if (!duocXem)
            throw new LoiNghiepVuException(403, "Bạn không có quyền truy cập công việc này.");
        return (viec, null, false);
    }

    private static bool CoQuyenQuanLyTrenViec(BoQuyenNguoiDung bo, GiaoViec viec, Mien.DuAn? duAn, int hoatDong)
    {
        if (bo.LaAdminGoc) return true;
        if (duAn != null)
            return BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.CONG_VIEC_QUAN_LY, hoatDong);
        if (viec.TuHoanTat) return false;
        if (viec.NguoiGiaoViecId == bo.NhanVienId &&
            BoKiemQuyenDuAn.LayPhamViHeThong(bo, MaChucNangDuAn.CONG_VIEC_QUAN_LY, hoatDong) != PhamViQuyenDuAn.Khong)
            return true;
        return BoKiemQuyenDuAn.CoQuyenHeThongTrenPhong(bo, MaChucNangDuAn.CONG_VIEC_QUAN_LY, hoatDong, viec.PhongBanId);
    }

    private static object ChuyenGiaoViec(GiaoViec g, bool baoGomBaoCao, bool laViewer) => new
    {
        g.Id,
        g.DuAnId,
        TenDuAn = g.DuAn?.TenDuAn,
        g.GiaiDoanId,
        TenGiaiDoan = g.GiaiDoan?.TenGiaiDoan,
        g.PhongBanId,
        LaCongViecNgoaiDuAn = !g.DuAnId.HasValue,
        g.TuHoanTat,
        g.NguoiGiaoViecId,
        g.TenNguoiGiaoViec,
        g.NguoiNhanViecId,
        g.TenNguoiNhanViec,
        g.TieuDe,
        g.MoTa,
        g.NgayBatDau,
        g.NgayHanChot,
        g.NgayHoanThanh,
        TrangThaiViec = g.TrangThaiViec.ToString(),
        MucDoUuTien = g.MucDoUuTien.ToString(),
        // Viewer trên dự án công khai không được xem điểm, nhận xét hay nội dung báo cáo chi tiết (Q11).
        DiemDanhGia = laViewer ? null : g.DiemDanhGia,
        NhanXetPM = laViewer ? null : g.NhanXetPM,
        g.NgayTao,
        g.NgayCapNhat,
        CoBaoCao = !laViewer && g.BaoCaoKetQuaNen != null,
        BaoCaoKetQua = !laViewer && baoGomBaoCao ? GiaiNenBaoCao(g.BaoCaoKetQuaNen) : null,
        PhienBan = Convert.ToBase64String(g.PhienBan)
    };

    private static void KiemTraNoiDungViec(string tieuDe, DateTime ngayBatDau, DateTime ngayHanChot, MucDoUuTien mucDoUuTien)
    {
        if (string.IsNullOrWhiteSpace(tieuDe) || ngayBatDau == default || ngayHanChot == default ||
            ngayHanChot < ngayBatDau || !Enum.IsDefined(mucDoUuTien))
            throw new LoiNghiepVuException(400, "Tiêu đề, khoảng ngày hoặc mức ưu tiên không hợp lệ.");
    }

    private static void KiemTraDuAnDangMo(Mien.DuAn d)
    {
        if (d.TrangThaiDuAn is not (TrangThaiDuAn.KhoiTao or TrangThaiDuAn.DangThucHien))
            throw new LoiNghiepVuException(409, "Dự án đang tạm dừng hoặc đã kết thúc.");
    }

    private static byte[] NenBaoCao(string baoCao)
    {
        using var boNho = new MemoryStream();
        using (var nen = new GZipStream(boNho, CompressionLevel.Optimal, true))
            nen.Write(Encoding.UTF8.GetBytes(baoCao));
        return boNho.ToArray();
    }

    private static string? GiaiNenBaoCao(byte[]? baoCao)
    {
        if (baoCao == null) return null;
        using var boNho = new MemoryStream(baoCao);
        using var nen = new GZipStream(boNho, CompressionMode.Decompress);
        using var doc = new StreamReader(nen, Encoding.UTF8);
        return doc.ReadToEnd();
    }
}
