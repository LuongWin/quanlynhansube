using DuAn.Api.UngDung.Interfaces;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MassTransit;
using DuAn.Api.Mien;
using NhanSuMoi.HopDong;
namespace DuAn.Api.UngDung;

public sealed partial class DuAnService(
    IDuAnRepository khoDuAn,
    IDonViCongViec donViCongViec,
    INhanSuClient nhanSu,
    IPublishEndpoint phatSuKien,
    IHttpContextAccessor nguCanh,
    BoKiemQuyenDuAn kiemQuyen) : IDuAnService
{
    private string? PhienBanGui => nguCanh.HttpContext!.Request.Headers.IfMatch.FirstOrDefault()?.Trim('"');
    private string? MaYeuCau => nguCanh.HttpContext!.Request.Headers["Idempotency-Key"].FirstOrDefault();

    public async Task<object> LayDanhSachAsync(CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var tatCa = await khoDuAn.LayTatCaHoatDongAsync(huy);
        var duocXem = tatCa
            .Where(d => BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, d, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Xem))
            .ToArray();
        var thongKe = await khoDuAn.LayThongKeDuAnAsync(duocXem.Select(d => d.Id).ToArray(), huy);
        return duocXem.Select(d => ChuyenDuAn(d, bo, thongKe.GetValueOrDefault(d.Id))).ToArray();
    }

    public async Task<object> LayChiTietAsync(Guid id, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(id, bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Xem, huy);
        var thongKe = await khoDuAn.LayThongKeDuAnAsync([duAn.Id], huy);
        return ChuyenDuAn(duAn, bo, thongKe.GetValueOrDefault(duAn.Id));
    }

    public async Task<object> TaoAsync(TaoDuAnRequest yeuCau, CancellationToken huy)
    {
        KiemTraDuAn(yeuCau);
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var pvTao = BoKiemQuyenDuAn.LayPhamViHeThong(bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Them);
        if (!bo.LaAdminGoc && pvTao is not (PhamViQuyenDuAn.ToanBo or PhamViQuyenDuAn.PhongPhuTrach))
            throw new LoiNghiepVuException(403, "Bạn không có quyền tạo dự án.");

        string? tenPhongChuTri = null;
        if (yeuCau.PhongBanChuTriId.HasValue)
        {
            if (yeuCau.PhongBanChuTriId.Value == Guid.Empty)
                throw new LoiNghiepVuException(400, "Phòng ban chủ trì không hợp lệ.");
            if (!bo.LaAdminGoc && pvTao == PhamViQuyenDuAn.PhongPhuTrach &&
                !bo.PhongBanPhuTrachIds.Contains(yeuCau.PhongBanChuTriId.Value))
                throw new LoiNghiepVuException(403, "Trưởng phòng chỉ được tạo dự án thuộc phòng mình phụ trách.");
            var pb = await nhanSu.LayPhongBanAsync(yeuCau.PhongBanChuTriId.Value, huy);
            tenPhongChuTri = pb.TenPhongBan;
        }
        else if (!bo.LaAdminGoc && pvTao != PhamViQuyenDuAn.ToanBo)
        {
            throw new LoiNghiepVuException(400, "Trưởng phòng phải chọn phòng ban chủ trì khi tạo dự án.");
        }

        // Xác định danh sách PM ban đầu: tách người tạo và PM khi chỉ định PmIds.
        Guid[] pmIds;
        if (yeuCau.PmIds != null && yeuCau.PmIds.Length > 0)
        {
            if (yeuCau.PmIds.Contains(Guid.Empty) || yeuCau.PmIds.Distinct().Count() != yeuCau.PmIds.Length)
                throw new LoiNghiepVuException(400, "Danh sách PM chỉ định không hợp lệ.");
            if (!bo.LaAdminGoc && !BoKiemQuyenDuAn.CoQuyenHeThongTrenPhong(bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.ChiDinhPM, yeuCau.PhongBanChuTriId))
                throw new LoiNghiepVuException(403, "Bạn không có quyền chỉ định PM cho dự án này.");
            pmIds = yeuCau.PmIds;
        }
        else
        {
            pmIds = [bo.NhanVienId];
        }

        var khoa = MaYeuCau;
        var bam = BamYeuCau(yeuCau, khoa);
        if (khoa != null)
        {
            var cu = await khoDuAn.LayTheoYeuCauAsync(bo.NhanVienId, khoa, huy);
            if (cu != null)
            {
                KiemTraRetry(cu.DauVanTay, bam, cu.DaXoa);
                return ChuyenDuAn(cu, bo, null);
            }
        }

        var idsCanTra = pmIds.Append(bo.NhanVienId).Distinct().ToArray();
        var hoSo = await nhanSu.TraCuuAsync(idsCanTra, huy);
        var nguoiTao = hoSo.Single(n => n.Id == bo.NhanVienId);

        var duAn = new Mien.DuAn
        {
            NguoiTaoId = bo.NhanVienId,
            TenNguoiTao = nguoiTao.HoTen,
            PhongBanChuTriId = yeuCau.PhongBanChuTriId,
            TenPhongBanChuTri = tenPhongChuTri,
            TenDuAn = yeuCau.TenDuAn.Trim(),
            MoTa = yeuCau.MoTa?.Trim() ?? "",
            NgayBatDau = yeuCau.NgayBatDau,
            NgayKetThucDuKien = yeuCau.NgayKetThucDuKien,
            TrangThaiDuAn = yeuCau.TrangThaiDuAn,
            LoaiDuAn = yeuCau.LoaiDuAn,
            MaYeuCau = khoa,
            DauVanTay = bam
        };

        foreach (var pmId in pmIds)
        {
            var hsPm = hoSo.Single(n => n.Id == pmId);
            duAn.DanhSachThanhVien.Add(TaoThanhVien(duAn.Id, hsPm, VaiTroDuAn.PM));
        }

        khoDuAn.Them(duAn);
        await GhiNhanAsync(duAn, null, null, "TaoDuAn", bo.NhanVienId, pmIds, null, huy);
        try { await donViCongViec.LuuAsync(huy); }
        catch (LoiTrungDuLieuException) when (khoa != null)
        {
            donViCongViec.XoaTheoDoi();
            var cu = await khoDuAn.LayTheoYeuCauAsync(bo.NhanVienId, khoa, huy);
            if (cu == null) throw;
            KiemTraRetry(cu.DauVanTay, bam, cu.DaXoa);
            return ChuyenDuAn(cu, bo, null);
        }
        return ChuyenDuAn(duAn, bo, null);
    }

    public async Task<object> CapNhatAsync(Guid id, CapNhatDuAnRequest yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(id, bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Sua, huy);
        KiemTraDuAn(yeuCau);
        KiemTraPhienBan(duAn.PhienBan);
        if (yeuCau.NgayKetThucThucTe < yeuCau.NgayBatDau)
            throw new LoiNghiepVuException(400, "Ngày kết thúc thực tế trước ngày bắt đầu.");

        if (yeuCau.PhongBanChuTriId != duAn.PhongBanChuTriId)
        {
            var pvSua = BoKiemQuyenDuAn.LayPhamViHeThong(bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Sua);
            if (!bo.LaAdminGoc && pvSua != PhamViQuyenDuAn.ToanBo)
                throw new LoiNghiepVuException(403, "Chỉ cấp toàn đơn vị mới được thay đổi phòng ban chủ trì của dự án.");
            if (yeuCau.PhongBanChuTriId.HasValue)
            {
                var pb = await nhanSu.LayPhongBanAsync(yeuCau.PhongBanChuTriId.Value, huy);
                duAn.PhongBanChuTriId = pb.Id;
                duAn.TenPhongBanChuTri = pb.TenPhongBan;
            }
            else
            {
                duAn.PhongBanChuTriId = null;
                duAn.TenPhongBanChuTri = null;
            }
        }

        duAn.TenDuAn = yeuCau.TenDuAn.Trim();
        duAn.MoTa = yeuCau.MoTa?.Trim() ?? "";
        duAn.NgayBatDau = yeuCau.NgayBatDau;
        duAn.NgayKetThucDuKien = yeuCau.NgayKetThucDuKien;
        duAn.NgayKetThucThucTe = yeuCau.NgayKetThucThucTe;
        duAn.TrangThaiDuAn = yeuCau.TrangThaiDuAn;
        duAn.LoaiDuAn = yeuCau.LoaiDuAn;
        await GhiNhanAsync(duAn, null, null, "CapNhatDuAn", bo.NhanVienId, LayNguoiNhan(duAn), null, huy);
        await donViCongViec.LuuAsync(huy);
        var thongKe = await khoDuAn.LayThongKeDuAnAsync([duAn.Id], huy);
        return ChuyenDuAn(duAn, bo, thongKe.GetValueOrDefault(duAn.Id));
    }

    public async Task XoaAsync(Guid id, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(id, bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Xoa, huy);
        KiemTraPhienBan(duAn.PhienBan);
        duAn.DaXoa = true;
        await GhiNhanAsync(duAn, null, null, "XoaDuAn", bo.NhanVienId, LayNguoiNhan(duAn), null, huy);
        await donViCongViec.LuuAsync(huy);
    }

    public async Task<object> LayThanhVienAsync(Guid id, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(id, bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Xem, huy);
        return duAn.DanhSachThanhVien.Where(t => !t.DaXoa).Select(ChuyenThanhVien).ToArray();
    }

    public async Task ThemThanhVienAsync(Guid id, ThemThanhVienRequest yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(id, bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.QuanLyThanhVien, huy);
        KiemTraPhienBan(duAn.PhienBan);
        if (!Enum.IsDefined(yeuCau.VaiTroDuAn) ||
            yeuCau.NhanVienIds.Contains(Guid.Empty) ||
            yeuCau.NhanVienIds.Distinct().Count() != yeuCau.NhanVienIds.Length)
            throw new LoiNghiepVuException(400, "Danh sách nhân viên hoặc vai trò không hợp lệ.");
        if (yeuCau.VaiTroDuAn == VaiTroDuAn.PM &&
            !BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.ChiDinhPM))
            throw new LoiNghiepVuException(403, "Bạn không có quyền chỉ định vai trò PM.");
        if (duAn.DanhSachThanhVien.Count(t => !t.DaXoa) + yeuCau.NhanVienIds.Length > 1000)
            throw new LoiNghiepVuException(400, "Dự án hỗ trợ tối đa 1000 thành viên.");
        if (duAn.DanhSachThanhVien.Any(t => !t.DaXoa && yeuCau.NhanVienIds.Contains(t.NhanVienId)))
            throw new LoiNghiepVuException(409, "Có nhân viên đã tham gia dự án.");

        var hoSo = await nhanSu.TraCuuAsync(yeuCau.NhanVienIds, huy);
        foreach (var nhanVien in hoSo)
        {
            var cu = duAn.DanhSachThanhVien.SingleOrDefault(t => t.NhanVienId == nhanVien.Id);
            if (cu == null)
            {
                var thanhVien = TaoThanhVien(id, nhanVien, yeuCau.VaiTroDuAn);
                duAn.DanhSachThanhVien.Add(thanhVien);
                khoDuAn.ThemThanhVien(thanhVien);
            }
            else
            {
                cu.DaXoa = false;
                cu.VaiTro = yeuCau.VaiTroDuAn;
                cu.HoTen = nhanVien.HoTen;
                cu.MaNhanVien = nhanVien.MaNhanVien;
                cu.TenChucVu = nhanVien.TenChucVu;
                cu.TenPhongBan = nhanVien.TenPhongBan;
                cu.NgayThamGia = DateTime.UtcNow;
            }
        }

        await GhiNhanAsync(duAn, null, null, "ThemThanhVien", bo.NhanVienId, yeuCau.NhanVienIds, null, huy);
        await donViCongViec.LuuAsync(huy);
    }

    public async Task XoaThanhVienAsync(Guid id, Guid nhanVienId, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(id, bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.QuanLyThanhVien, huy);
        KiemTraPhienBan(duAn.PhienBan);
        var thanhVien = duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == nhanVienId)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy thành viên.");
        if (thanhVien.VaiTro == VaiTroDuAn.PM)
        {
            if (!BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.ChiDinhPM))
                throw new LoiNghiepVuException(403, "Bạn không có quyền gỡ PM của dự án.");
            if (duAn.DanhSachThanhVien.Count(t => !t.DaXoa && t.VaiTro == VaiTroDuAn.PM) <= 1)
                throw new LoiNghiepVuException(409, "Dự án phải có ít nhất một PM đang hoạt động.");
        }
        if (await khoDuAn.ConViecChuaDongAsync(id, nhanVienId, huy))
            throw new LoiNghiepVuException(409, "Thành viên còn công việc chưa đóng.");
        thanhVien.DaXoa = true;
        await GhiNhanAsync(duAn, null, null, "XoaThanhVien", bo.NhanVienId, [nhanVienId], null, huy);
        await donViCongViec.LuuAsync(huy);
    }

    public async Task DoiVaiTroAsync(Guid id, Guid nhanVienId, CapNhatVaiTroRequest yeuCau, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(id, bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.QuanLyThanhVien, huy);
        KiemTraPhienBan(duAn.PhienBan);
        if (!Enum.IsDefined(yeuCau.VaiTroDuAn))
            throw new LoiNghiepVuException(400, "Vai trò không hợp lệ.");
        var thanhVien = duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == nhanVienId)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy thành viên.");

        var lienQuanPm = thanhVien.VaiTro == VaiTroDuAn.PM || yeuCau.VaiTroDuAn == VaiTroDuAn.PM;
        if (lienQuanPm && !BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.ChiDinhPM))
            throw new LoiNghiepVuException(403, "Bạn không có quyền thay đổi vai trò PM.");
        if (thanhVien.VaiTro == VaiTroDuAn.PM && yeuCau.VaiTroDuAn != VaiTroDuAn.PM &&
            duAn.DanhSachThanhVien.Count(t => !t.DaXoa && t.VaiTro == VaiTroDuAn.PM) <= 1)
            throw new LoiNghiepVuException(409, "Dự án phải có ít nhất một PM đang hoạt động.");

        thanhVien.VaiTro = yeuCau.VaiTroDuAn;
        await GhiNhanAsync(duAn, null, null, "DoiVaiTro", bo.NhanVienId, [nhanVienId], null, huy);
        await donViCongViec.LuuAsync(huy);
    }

    public async Task<object> TimNhanVienAsync(Guid id, string? tuKhoa, int trang, int soLuong, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await LayDuAnTheoQuyenAsync(id, bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.QuanLyThanhVien, huy);
        KiemTraPhanTrang(trang, soLuong);
        return await nhanSu.TimKiemAsync(new(tuKhoa, trang, soLuong, LayNguoiNhan(duAn)), huy);
    }

    public async Task<object> LayLichSuAsync(Guid id, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        await LayDuAnTheoQuyenAsync(id, bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.XemLichSu, huy);
        return await khoDuAn.LayLichSuAsync(id, huy);
    }

    private async Task<Mien.DuAn> LayDuAnTheoQuyenAsync(
        Guid id, BoQuyenNguoiDung bo, string maChucNang, int hoatDong, CancellationToken huy)
    {
        var duAn = await khoDuAn.LayAsync(id, huy) ?? throw new LoiNghiepVuException(404, "Không tìm thấy dự án.");
        if (!BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, maChucNang, hoatDong))
            throw new LoiNghiepVuException(403, "Bạn không có quyền thực hiện thao tác trên dự án này.");
        return duAn;
    }

    // Lưu lịch sử và đẩy sự kiện vào Outbox trong cùng transaction; chỉ phát sự kiện dự án/công việc (không phát sự kiện giai đoạn).
    private async Task GhiNhanAsync(
        Mien.DuAn? duAn,
        GiaiDoanDuAn? giaiDoan,
        GiaoViec? giaoViec,
        string hanhDong,
        Guid nguoiThucHienId,
        Guid[] nguoiNhanIds,
        string? ghiChu,
        CancellationToken huy,
        bool phatSuKienThongBao = true)
    {
        if (duAn != null) duAn.NgayCapNhat = DateTime.UtcNow;
        var trangThai = giaoViec?.TrangThaiViec.ToString()
            ?? giaiDoan?.TrangThai.ToString()
            ?? duAn?.TrangThaiDuAn.ToString()
            ?? "";
        khoDuAn.ThemLichSu(new()
        {
            DuAnId = duAn?.Id,
            GiaiDoanId = giaiDoan?.Id,
            GiaoViecId = giaoViec?.Id,
            NguoiThucHienId = nguoiThucHienId,
            HanhDong = hanhDong,
            TrangThai = trangThai,
            GhiChu = ghiChu?.Trim()
        });

        var dsNhan = nguoiNhanIds.Where(i => i != Guid.Empty).Distinct().ToArray();
        if (!phatSuKienThongBao || dsNhan.Length == 0) return;

        await phatSuKien.Publish(new DuAnThayDoiEvent(
            Guid.NewGuid(), 1, DateTime.UtcNow,
            duAn?.Id ?? giaoViec?.Id ?? Guid.NewGuid(),
            giaoViec?.Id, hanhDong, nguoiThucHienId, dsNhan,
            trangThai, giaoViec?.MaYeuCau ?? duAn?.MaYeuCau ?? (giaoViec?.Id ?? duAn?.Id ?? Guid.NewGuid()).ToString(),
            duAn?.TenDuAn, giaoViec?.TieuDe), huy);
    }

    private static int TinhPhanTramTienDo(ThongKeTienDoDto? tk)
    {
        if (tk == null || tk.TongSoViec <= 0) return 0;
        if (tk.SoViecDaDong >= tk.TongSoViec) return 100;
        return Math.Min(99, (int)Math.Floor(tk.SoViecDaDong * 100.0 / tk.TongSoViec));
    }

    private static object ChuyenDuAn(Mien.DuAn d, BoQuyenNguoiDung bo, ThongKeTienDoDto? tk)
    {
        var quyen = BoKiemQuyenDuAn.TinhQuyenThaoTac(bo, d);
        var vaiTroHienThi = quyen.VaiTroDuAnThucTe
            ?? (quyen.CoTheSuaDuAn ? "PM" : "Viewer");
        return new
        {
            d.Id,
            d.TenDuAn,
            d.MoTa,
            d.PhongBanChuTriId,
            d.TenPhongBanChuTri,
            LaDuAnCapCongTy = !d.PhongBanChuTriId.HasValue,
            d.NgayBatDau,
            d.NgayKetThucDuKien,
            d.NgayKetThucThucTe,
            TrangThaiDuAn = (int)d.TrangThaiDuAn,
            LoaiDuAn = (int)d.LoaiDuAn,
            d.NguoiTaoId,
            d.TenNguoiTao,
            SoLuongThanhVien = d.DanhSachThanhVien.Count(t => !t.DaXoa),
            TongSoViec = tk?.TongSoViec ?? 0,
            SoViecDaDong = tk?.SoViecDaDong ?? 0,
            SoViecChoDuyet = tk?.SoViecChoDuyet ?? 0,
            PhanTramTienDo = TinhPhanTramTienDo(tk),
            d.NgayTao,
            CurrentUserRole = vaiTroHienThi,
            quyen.VaiTroDuAnThucTe,
            QuyenThaoTac = quyen,
            PhienBan = Convert.ToBase64String(d.PhienBan)
        };
    }

    private static object ChuyenThanhVien(ThanhVienDuAn t) => new
    {
        t.Id, t.NhanVienId, t.MaNhanVien, t.HoTen, t.TenChucVu, t.TenPhongBan,
        VaiTro = t.VaiTro.ToString(), t.NgayThamGia
    };

    private static ThanhVienDuAn TaoThanhVien(Guid duAnId, NhanSuDuAnResponse n, VaiTroDuAn v) => new()
    {
        DuAnId = duAnId, NhanVienId = n.Id, MaNhanVien = n.MaNhanVien, HoTen = n.HoTen,
        TenChucVu = n.TenChucVu, TenPhongBan = n.TenPhongBan, VaiTro = v
    };

    private static Guid[] LayNguoiNhan(Mien.DuAn d) =>
        d.DanhSachThanhVien.Where(t => !t.DaXoa).Select(t => t.NhanVienId).Distinct().ToArray();

    private void KiemTraPhienBan(byte[] hienTai, bool batBuoc = false)
    {
        if (batBuoc && string.IsNullOrWhiteSpace(PhienBanGui))
            throw new LoiNghiepVuException(428, "Cần gửi header If-Match với phiên bản dữ liệu hiện tại.");
        if (PhienBanGui != null && PhienBanGui != Convert.ToBase64String(hienTai))
            throw new LoiNghiepVuException(412, "Dữ liệu đã thay đổi. Hãy tải lại trước khi xử lý.");
    }

    private static void KiemTraDuAn(TaoDuAnRequest y)
    {
        if (string.IsNullOrWhiteSpace(y.TenDuAn))
            throw new LoiNghiepVuException(400, "Tên dự án không được để trống.");
        if (y.NgayBatDau == default)
            throw new LoiNghiepVuException(400, "Ngày bắt đầu dự án không hợp lệ.");
        if (!Enum.IsDefined(y.TrangThaiDuAn))
            throw new LoiNghiepVuException(400, "Trạng thái dự án không hợp lệ.");
        if (!Enum.IsDefined(y.LoaiDuAn))
            throw new LoiNghiepVuException(400, "Loại dự án không hợp lệ.");
        if (y.NgayKetThucDuKien.HasValue && y.NgayKetThucDuKien < y.NgayBatDau)
            throw new LoiNghiepVuException(400, "Ngày kết thúc dự kiến phải lớn hơn hoặc bằng ngày bắt đầu.");
    }

    private static string BamYeuCau(object duLieu, string? khoa)
    {
        if (khoa != null && (khoa.Length > 128 || string.IsNullOrWhiteSpace(khoa)))
            throw new LoiNghiepVuException(400, "Idempotency-Key phải có từ 1 đến 128 ký tự.");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(duLieu))));
    }

    private static void KiemTraRetry(string dauVanTayCu, string dauVanTayMoi, bool daXoa)
    {
        if (dauVanTayCu != dauVanTayMoi || daXoa)
            throw new LoiNghiepVuException(409, "Idempotency-Key đã dùng cho dữ liệu khác.");
    }

    private static void KiemTraPhanTrang(int trang, int soLuong)
    {
        if (trang < 1 || trang > 10000 || soLuong is < 1 or > 200)
            throw new LoiNghiepVuException(400, "Phân trang không hợp lệ.");
    }
}
