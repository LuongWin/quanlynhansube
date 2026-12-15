using DuAn.Api.Mien;
using DuAn.Api.UngDung.Interfaces;

namespace DuAn.Api.UngDung;

public sealed partial class DuAnService
{
    public async Task<object> LayDanhSachGiaiDoanAsync(Guid duAnId, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        await LayDuAnTheoQuyenAsync(duAnId, bo, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.Xem, huy);
        var ds = await khoDuAn.LayGiaiDoanTheoDuAnAsync(duAnId, huy);
        var thongKe = await khoDuAn.LayThongKeGiaiDoanAsync(ds.Select(g => g.Id).ToArray(), huy);
        return ds.Select(g => ChuyenGiaiDoan(g, thongKe.GetValueOrDefault(g.Id))).ToArray();
    }

    public async Task<object> LayChiTietGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        await LayDuAnTheoQuyenAsync(duAnId, bo, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.Xem, huy);
        var gd = await khoDuAn.LayGiaiDoanAsync(duAnId, giaiDoanId, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy giai đoạn.");
        var thongKe = await khoDuAn.LayThongKeGiaiDoanAsync([gd.Id], huy);
        return ChuyenGiaiDoan(gd, thongKe.GetValueOrDefault(gd.Id));
    }

    public async Task<object> TaoGiaiDoanAsync(Guid duAnId, TaoGiaiDoanRequest yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(duAnId, bo, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.Them, huy);
        KiemTraDuAnDangMo(duAn);
        KiemTraNgayGiaiDoan(duAn, yeuCau.TenGiaiDoan, yeuCau.ThuTu, yeuCau.NgayBatDau, yeuCau.NgayHanChot);
        if (await khoDuAn.TrungThuTuGiaiDoanAsync(duAnId, yeuCau.ThuTu, null, huy))
            throw new LoiNghiepVuException(409, $"Thứ tự giai đoạn {yeuCau.ThuTu} đã tồn tại trong dự án.");

        var gd = new GiaiDoanDuAn
        {
            DuAnId = duAnId,
            TenGiaiDoan = yeuCau.TenGiaiDoan.Trim(),
            MoTa = yeuCau.MoTa?.Trim() ?? "",
            ThuTu = yeuCau.ThuTu,
            NgayBatDau = yeuCau.NgayBatDau,
            NgayHanChot = yeuCau.NgayHanChot,
            TrangThai = TrangThaiGiaiDoan.Mo,
            NguoiTaoId = bo.NhanVienId
        };
        khoDuAn.ThemGiaiDoan(gd);
        await GhiNhanAsync(duAn, gd, null, "TaoGiaiDoan", bo.NhanVienId, [], null, huy, phatSuKienThongBao: false);
        await donViCongViec.LuuAsync(huy);
        return ChuyenGiaiDoan(gd, null);
    }

    public async Task<object> CapNhatGiaiDoanAsync(
        Guid duAnId, Guid giaiDoanId, CapNhatGiaiDoanRequest yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(duAnId, bo, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.Sua, huy);
        var gd = await khoDuAn.LayGiaiDoanAsync(duAnId, giaiDoanId, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy giai đoạn.");
        KiemTraPhienBan(gd.PhienBan, batBuoc: true);
        if (gd.TrangThai == TrangThaiGiaiDoan.DaDong)
            throw new LoiNghiepVuException(409, "Giai đoạn đã đóng, hãy mở lại trước khi chỉnh sửa.");
        KiemTraNgayGiaiDoan(duAn, yeuCau.TenGiaiDoan, yeuCau.ThuTu, yeuCau.NgayBatDau, yeuCau.NgayHanChot);
        if (await khoDuAn.TrungThuTuGiaiDoanAsync(duAnId, yeuCau.ThuTu, giaiDoanId, huy))
            throw new LoiNghiepVuException(409, $"Thứ tự giai đoạn {yeuCau.ThuTu} đã tồn tại trong dự án.");

        gd.TenGiaiDoan = yeuCau.TenGiaiDoan.Trim();
        gd.MoTa = yeuCau.MoTa?.Trim() ?? "";
        gd.ThuTu = yeuCau.ThuTu;
        gd.NgayBatDau = yeuCau.NgayBatDau;
        gd.NgayHanChot = yeuCau.NgayHanChot;
        gd.NgayCapNhat = DateTime.UtcNow;
        await GhiNhanAsync(duAn, gd, null, "CapNhatGiaiDoan", bo.NhanVienId, [], null, huy, phatSuKienThongBao: false);
        await donViCongViec.LuuAsync(huy);
        var tk = await khoDuAn.LayThongKeGiaiDoanAsync([gd.Id], huy);
        return ChuyenGiaiDoan(gd, tk.GetValueOrDefault(gd.Id));
    }

    public async Task<object> TamDungGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(duAnId, bo, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.Sua, huy);
        var gd = await khoDuAn.LayGiaiDoanAsync(duAnId, giaiDoanId, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy giai đoạn.");
        KiemTraPhienBan(gd.PhienBan, batBuoc: true);
        if (gd.TrangThai != TrangThaiGiaiDoan.Mo)
            throw new LoiNghiepVuException(409, "Chỉ có thể tạm dừng giai đoạn đang mở.");

        gd.TrangThai = TrangThaiGiaiDoan.TamDung;
        gd.NgayCapNhat = DateTime.UtcNow;
        await GhiNhanAsync(duAn, gd, null, "TamDungGiaiDoan", bo.NhanVienId, [], null, huy, phatSuKienThongBao: false);
        await donViCongViec.LuuAsync(huy);
        var tk = await khoDuAn.LayThongKeGiaiDoanAsync([gd.Id], huy);
        return ChuyenGiaiDoan(gd, tk.GetValueOrDefault(gd.Id));
    }

    public async Task<object> DongGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(duAnId, bo, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.DongGiaiDoan, huy);
        var gd = await khoDuAn.LayGiaiDoanAsync(duAnId, giaiDoanId, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy giai đoạn.");
        KiemTraPhienBan(gd.PhienBan, batBuoc: true);
        if (gd.TrangThai == TrangThaiGiaiDoan.DaDong)
            throw new LoiNghiepVuException(409, "Giai đoạn đã được đóng trước đó.");

        var tongViec = await khoDuAn.DemViecTrongGiaiDoanAsync(giaiDoanId, false, huy);
        if (tongViec == 0)
            throw new LoiNghiepVuException(409, "Không thể đóng giai đoạn chưa có công việc nào.");
        var viecChuaDong = await khoDuAn.DemViecTrongGiaiDoanAsync(giaiDoanId, true, huy);
        if (viecChuaDong > 0)
            throw new LoiNghiepVuException(409, $"Giai đoạn còn {viecChuaDong} công việc chưa đóng.");

        gd.TrangThai = TrangThaiGiaiDoan.DaDong;
        gd.NgayCapNhat = DateTime.UtcNow;
        await GhiNhanAsync(duAn, gd, null, "DongGiaiDoan", bo.NhanVienId, [], null, huy, phatSuKienThongBao: false);
        await donViCongViec.LuuAsync(huy);
        var tk = await khoDuAn.LayThongKeGiaiDoanAsync([gd.Id], huy);
        return ChuyenGiaiDoan(gd, tk.GetValueOrDefault(gd.Id));
    }

    public async Task<object> MoLaiGiaiDoanAsync(
        Guid duAnId, Guid giaiDoanId, MoLaiGiaiDoanRequest yeuCau, CancellationToken huy)
    {
        if (string.IsNullOrWhiteSpace(yeuCau.LyDo))
            throw new LoiNghiepVuException(400, "Cần nhập lý do khi mở lại giai đoạn.");
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(duAnId, bo, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.MoLaiGiaiDoan, huy);
        KiemTraDuAnDangMo(duAn);
        var gd = await khoDuAn.LayGiaiDoanAsync(duAnId, giaiDoanId, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy giai đoạn.");
        KiemTraPhienBan(gd.PhienBan, batBuoc: true);
        if (gd.TrangThai == TrangThaiGiaiDoan.Mo)
            throw new LoiNghiepVuException(409, "Giai đoạn hiện đang mở.");

        gd.TrangThai = TrangThaiGiaiDoan.Mo;
        gd.LyDoMoLai = yeuCau.LyDo.Trim();
        gd.NgayCapNhat = DateTime.UtcNow;
        await GhiNhanAsync(duAn, gd, null, "MoLaiGiaiDoan", bo.NhanVienId, [], yeuCau.LyDo, huy, phatSuKienThongBao: false);
        await donViCongViec.LuuAsync(huy);
        var tk = await khoDuAn.LayThongKeGiaiDoanAsync([gd.Id], huy);
        return ChuyenGiaiDoan(gd, tk.GetValueOrDefault(gd.Id));
    }

    public async Task XoaGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(duAnId, bo, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.Xoa, huy);
        var gd = await khoDuAn.LayGiaiDoanAsync(duAnId, giaiDoanId, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy giai đoạn.");
        KiemTraPhienBan(gd.PhienBan, batBuoc: true);
        if (await khoDuAn.DemViecTrongGiaiDoanAsync(giaiDoanId, false, huy) > 0)
            throw new LoiNghiepVuException(409, "Không thể xóa giai đoạn đã có công việc.");

        gd.DaXoa = true;
        gd.NgayCapNhat = DateTime.UtcNow;
        await GhiNhanAsync(duAn, gd, null, "XoaGiaiDoan", bo.NhanVienId, [], null, huy, phatSuKienThongBao: false);
        await donViCongViec.LuuAsync(huy);
    }

    private static void KiemTraNgayGiaiDoan(
        Mien.DuAn duAn, string ten, int thuTu, DateTime ngayBatDau, DateTime ngayHanChot)
    {
        if (string.IsNullOrWhiteSpace(ten) || thuTu < 1 || ngayBatDau == default || ngayHanChot == default || ngayHanChot < ngayBatDau)
            throw new LoiNghiepVuException(400, "Tên giai đoạn, thứ tự hoặc khoảng ngày không hợp lệ.");
        if (ngayBatDau.Date < duAn.NgayBatDau.Date ||
            (duAn.NgayKetThucDuKien.HasValue && ngayHanChot.Date > duAn.NgayKetThucDuKien.Value.Date))
            throw new LoiNghiepVuException(400, "Khoảng thời gian giai đoạn phải nằm trong khung thời gian dự án.");
    }

    private static object ChuyenGiaiDoan(GiaiDoanDuAn g, ThongKeTienDoDto? tk) => new
    {
        g.Id,
        g.DuAnId,
        g.TenGiaiDoan,
        g.MoTa,
        g.ThuTu,
        g.NgayBatDau,
        g.NgayHanChot,
        TrangThai = g.TrangThai.ToString(),
        g.LyDoMoLai,
        g.NguoiTaoId,
        g.NgayTao,
        g.NgayCapNhat,
        TongSoViec = tk?.TongSoViec ?? 0,
        SoViecDaDong = tk?.SoViecDaDong ?? 0,
        SoViecChoDuyet = tk?.SoViecChoDuyet ?? 0,
        PhanTramTienDo = TinhPhanTramTienDo(tk),
        PhienBan = Convert.ToBase64String(g.PhienBan)
    };
}
