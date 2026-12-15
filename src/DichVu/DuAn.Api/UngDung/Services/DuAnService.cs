using DuAn.Api.UngDung.Interfaces;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MassTransit;
using DuAn.Api.Mien;
using NhanSuMoi.HopDong;
namespace DuAn.Api.UngDung;

// Quản lý dự án trên DB riêng, dữ liệu/lịch sử/outbox được lưu nguyên tử.
public sealed partial class DuAnService(IDuAnRepository khoDuAn, IDonViCongViec donViCongViec, INhanSuClient nhanSu, IPublishEndpoint phatSuKien, IHttpContextAccessor nguCanh) : IDuAnService
{
    private ClaimsPrincipal NguoiDung => nguCanh.HttpContext!.User;
    private Guid NhanVienId => Guid.TryParse(NguoiDung.FindFirstValue("NhanVienId"), out var id) && id != Guid.Empty
        ? id : throw new LoiNghiepVuException(403, "Tài khoản chưa có hồ sơ nhân viên.");
    private bool LaQuanTri => NguoiDung.IsInRole("ADMIN") || NguoiDung.IsInRole("DIRECTOR");
    private string? PhienBanGui => nguCanh.HttpContext!.Request.Headers.IfMatch.FirstOrDefault()?.Trim('"');
    private string? MaYeuCau => nguCanh.HttpContext!.Request.Headers["Idempotency-Key"].FirstOrDefault();

    public async Task<object> LayDanhSachAsync(CancellationToken huy)
    {
        var nhanVienId = NhanVienId;
        var danhSach = await khoDuAn.LayDanhSachAsync(nhanVienId, LaQuanTri, huy);
        return danhSach.Select(ChuyenDuAn).ToArray();
    }

    public async Task<object> LayChiTietAsync(Guid id, CancellationToken huy) => ChuyenDuAn(await LayDuAnAsync(id, false, huy));

    public async Task<object> TaoAsync(TaoDuAnRequest yeuCau, CancellationToken huy)
    {
        KiemTraDuAn(yeuCau);
        var nhanVienId = NhanVienId;
        var khoa = MaYeuCau;
        var bam = BamYeuCau(yeuCau, khoa);
        if (khoa != null)
        {
            var cu = await khoDuAn.LayTheoYeuCauAsync(nhanVienId, khoa, huy);
            if (cu != null) { KiemTraRetry(cu.DauVanTay, bam, cu.DaXoa); return ChuyenDuAn(cu); }
        }
        var nguoiTao = (await nhanSu.TraCuuAsync([nhanVienId], huy)).Single();
        var duAn = new Mien.DuAn { NguoiTaoId = nhanVienId, TenNguoiTao = nguoiTao.HoTen,
            TenDuAn = yeuCau.TenDuAn.Trim(), MoTa = yeuCau.MoTa?.Trim() ?? "", NgayBatDau = yeuCau.NgayBatDau,
            NgayKetThucDuKien = yeuCau.NgayKetThucDuKien, TrangThaiDuAn = yeuCau.TrangThaiDuAn,
            LoaiDuAn = yeuCau.LoaiDuAn, MaYeuCau = khoa, DauVanTay = bam };
        duAn.DanhSachThanhVien.Add(TaoThanhVien(duAn.Id, nguoiTao, VaiTroDuAn.PM));
        khoDuAn.Them(duAn);
        await GhiNhanAsync(duAn, null, "TaoDuAn", [nhanVienId], huy);
        try { await donViCongViec.LuuAsync(huy); }
        catch (LoiTrungDuLieuException) when (khoa != null)
        {
            donViCongViec.XoaTheoDoi();
            var cu = await khoDuAn.LayTheoYeuCauAsync(nhanVienId, khoa, huy);
            if (cu == null) throw;
            KiemTraRetry(cu.DauVanTay, bam, cu.DaXoa); return ChuyenDuAn(cu);
        }
        return ChuyenDuAn(duAn);
    }

    public async Task<object> CapNhatAsync(Guid id, CapNhatDuAnRequest yeuCau, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(id, true, huy);
        KiemTraDuAn(yeuCau); KiemTraPhienBan(duAn.PhienBan);
        if (yeuCau.NgayKetThucThucTe < yeuCau.NgayBatDau) throw new LoiNghiepVuException(400, "Ngày kết thúc thực tế trước ngày bắt đầu.");
        duAn.TenDuAn = yeuCau.TenDuAn.Trim(); duAn.MoTa = yeuCau.MoTa?.Trim() ?? "";
        duAn.NgayBatDau = yeuCau.NgayBatDau; duAn.NgayKetThucDuKien = yeuCau.NgayKetThucDuKien;
        duAn.NgayKetThucThucTe = yeuCau.NgayKetThucThucTe; duAn.TrangThaiDuAn = yeuCau.TrangThaiDuAn; duAn.LoaiDuAn = yeuCau.LoaiDuAn;
        await GhiNhanAsync(duAn, null, "CapNhatDuAn", LayNguoiNhan(duAn), huy);
        await donViCongViec.LuuAsync(huy); return ChuyenDuAn(duAn);
    }

    public async Task XoaAsync(Guid id, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(id, true, huy); KiemTraPhienBan(duAn.PhienBan);
        duAn.DaXoa = true;
        await GhiNhanAsync(duAn, null, "XoaDuAn", LayNguoiNhan(duAn), huy); await donViCongViec.LuuAsync(huy);
    }

    public async Task<object> LayThanhVienAsync(Guid id, CancellationToken huy) =>
        (await LayDuAnAsync(id, false, huy)).DanhSachThanhVien.Where(t => !t.DaXoa).Select(ChuyenThanhVien).ToArray();

    public async Task ThemThanhVienAsync(Guid id, ThemThanhVienRequest yeuCau, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(id, true, huy); KiemTraPhienBan(duAn.PhienBan);
        if (!Enum.IsDefined(yeuCau.VaiTroDuAn) || yeuCau.NhanVienIds.Contains(Guid.Empty) ||
            yeuCau.NhanVienIds.Distinct().Count() != yeuCau.NhanVienIds.Length)
            throw new LoiNghiepVuException(400, "Danh sách nhân viên hoặc vai trò không hợp lệ.");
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
            else { cu.DaXoa = false; cu.VaiTro = yeuCau.VaiTroDuAn; cu.HoTen = nhanVien.HoTen;
                cu.MaNhanVien = nhanVien.MaNhanVien; cu.TenChucVu = nhanVien.TenChucVu; cu.TenPhongBan = nhanVien.TenPhongBan; cu.NgayThamGia = DateTime.UtcNow; }
        }
        await GhiNhanAsync(duAn, null, "ThemThanhVien", yeuCau.NhanVienIds, huy); await donViCongViec.LuuAsync(huy);
    }

    public async Task XoaThanhVienAsync(Guid id, Guid nhanVienId, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(id, true, huy); KiemTraPhienBan(duAn.PhienBan);
        if (nhanVienId == duAn.NguoiTaoId) throw new LoiNghiepVuException(409, "Không thể gỡ người tạo dự án.");
        var thanhVien = duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == nhanVienId)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy thành viên.");
        if (await khoDuAn.ConViecChuaDongAsync(id, nhanVienId, huy))
            throw new LoiNghiepVuException(409, "Thành viên còn công việc chưa đóng.");
        thanhVien.DaXoa = true;
        await GhiNhanAsync(duAn, null, "XoaThanhVien", [nhanVienId], huy); await donViCongViec.LuuAsync(huy);
    }

    public async Task DoiVaiTroAsync(Guid id, Guid nhanVienId, CapNhatVaiTroRequest yeuCau, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(id, true, huy); KiemTraPhienBan(duAn.PhienBan);
        if (!Enum.IsDefined(yeuCau.VaiTroDuAn)) throw new LoiNghiepVuException(400, "Vai trò không hợp lệ.");
        if (nhanVienId == duAn.NguoiTaoId && yeuCau.VaiTroDuAn != VaiTroDuAn.PM) throw new LoiNghiepVuException(409, "Người tạo cần giữ vai trò PM.");
        var thanhVien = duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == nhanVienId)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy thành viên.");
        thanhVien.VaiTro = yeuCau.VaiTroDuAn;
        await GhiNhanAsync(duAn, null, "DoiVaiTro", [nhanVienId], huy); await donViCongViec.LuuAsync(huy);
    }

    public async Task<object> TimNhanVienAsync(Guid id, string? tuKhoa, int trang, int soLuong, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(id, true, huy); KiemTraPhanTrang(trang, soLuong);
        return await nhanSu.TimKiemAsync(new(tuKhoa, trang, soLuong, LayNguoiNhan(duAn)), huy);
    }

    public async Task<object> LayLichSuAsync(Guid id, CancellationToken huy)
    {
        await LayDuAnAsync(id, false, huy);
        return await khoDuAn.LayLichSuAsync(id, huy);
    }

    private async Task<Mien.DuAn> LayDuAnAsync(Guid id, bool canQuanLy, CancellationToken huy)
    {
        var duAn = await khoDuAn.LayAsync(id, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy dự án.");
        var vaiTro = duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == NhanVienId)?.VaiTro;
        var quanLy = CoQuyenQuanLy(duAn);
        if (canQuanLy ? !quanLy : !(quanLy || vaiTro.HasValue || duAn.LoaiDuAn == LoaiDuAn.CongKhai))
            throw new LoiNghiepVuException(403, "Bạn không có quyền truy cập dự án này.");
        return duAn;
    }

    private bool CoQuyenQuanLy(Mien.DuAn duAn) => LaQuanTri || duAn.NguoiTaoId == NhanVienId ||
        duAn.DanhSachThanhVien.Any(t => !t.DaXoa && t.NhanVienId == NhanVienId && t.VaiTro is VaiTroDuAn.PM or VaiTroDuAn.TeamLead);

    // Thêm lịch sử và sự kiện vào cùng transaction dữ liệu, không gọi broker trực tiếp.
    private async Task GhiNhanAsync(Mien.DuAn duAn, GiaoViec? giaoViec, string hanhDong, Guid[] nguoiNhanIds, CancellationToken huy)
    {
        duAn.NgayCapNhat = DateTime.UtcNow;
        var trangThai = giaoViec?.TrangThaiViec.ToString() ?? duAn.TrangThaiDuAn.ToString();
        khoDuAn.ThemLichSu(new() { DuAnId = duAn.Id, GiaoViecId = giaoViec?.Id, NguoiThucHienId = NhanVienId,
            HanhDong = hanhDong, TrangThai = trangThai });
        await phatSuKien.Publish(new DuAnThayDoiEvent(Guid.NewGuid(), 1, DateTime.UtcNow, duAn.Id, giaoViec?.Id,
            hanhDong, NhanVienId, nguoiNhanIds.Distinct().ToArray(), trangThai, giaoViec?.MaYeuCau ?? duAn.MaYeuCau ?? duAn.Id.ToString()), huy);
    }

    private static ThanhVienDuAn TaoThanhVien(Guid duAnId, NhanSuDuAnResponse nhanVien, VaiTroDuAn vaiTro) =>
        new() { DuAnId = duAnId, NhanVienId = nhanVien.Id, HoTen = nhanVien.HoTen, MaNhanVien = nhanVien.MaNhanVien,
            TenChucVu = nhanVien.TenChucVu, TenPhongBan = nhanVien.TenPhongBan, VaiTro = vaiTro };

    private object ChuyenDuAn(Mien.DuAn duAn) => new { duAn.Id, duAn.TenDuAn, duAn.MoTa, duAn.NgayBatDau,
        duAn.NgayKetThucDuKien, duAn.NgayKetThucThucTe, duAn.TrangThaiDuAn, duAn.LoaiDuAn, duAn.NguoiTaoId, duAn.TenNguoiTao,
        PhienBan = Convert.ToBase64String(duAn.PhienBan),
        CurrentUserRole = CoQuyenQuanLy(duAn) ? "PM" : duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == NhanVienId)?.VaiTro.ToString() ?? "Viewer",
        DanhSachThanhVien = duAn.DanhSachThanhVien.Where(t => !t.DaXoa).Select(ChuyenThanhVien).ToArray() };

    private static object ChuyenThanhVien(ThanhVienDuAn t) => new { t.Id, t.DuAnId, t.NhanVienId, t.MaNhanVien, t.HoTen,
        t.TenChucVu, t.TenPhongBan, VaiTro = (int)t.VaiTro, VaiTroDuAn = (int)t.VaiTro, t.NgayThamGia };

    private static Guid[] LayNguoiNhan(Mien.DuAn d) => d.DanhSachThanhVien.Where(t => !t.DaXoa).Select(t => t.NhanVienId).ToArray();

    private static void KiemTraDuAn(TaoDuAnRequest y)
    {
        if (string.IsNullOrWhiteSpace(y.TenDuAn) || y.NgayBatDau == default || y.NgayKetThucDuKien < y.NgayBatDau ||
            !Enum.IsDefined(y.TrangThaiDuAn) || !Enum.IsDefined(y.LoaiDuAn))
            throw new LoiNghiepVuException(400, "Tên, khoảng ngày hoặc trạng thái dự án không hợp lệ.");
    }

    private void KiemTraPhienBan(byte[] phienBan)
    {
        if (PhienBanGui != null && PhienBanGui != Convert.ToBase64String(phienBan))
            throw new LoiNghiepVuException(409, "Dữ liệu vừa thay đổi. Hãy tải lại trước khi xử lý.");
    }

    private static void KiemTraPhanTrang(int trang, int soLuong)
    {
        if (trang < 1 || trang > 10000 || soLuong is < 1 or > 100) throw new LoiNghiepVuException(400, "Phân trang không hợp lệ.");
    }

    private static string BamYeuCau(object yeuCau, string? khoa)
    {
        if (khoa != null && (khoa.Length > 128 || string.IsNullOrWhiteSpace(khoa))) throw new LoiNghiepVuException(400, "Idempotency-Key phải có từ 1 đến 128 ký tự.");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(yeuCau))));
    }

    private static void KiemTraRetry(string cu, string moi, bool daXoa = false)
    {
        if (cu != moi || daXoa) throw new LoiNghiepVuException(409, "Khóa retry đã được dùng cho nội dung khác hoặc tài nguyên đã xóa.");
    }
}
