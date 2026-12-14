using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MassTransit;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using DuAn.Api.Mien;
using NhanSuMoi.HopDong;
namespace DuAn.Api.UngDung;

/// <summary>Quản lý dự án trên DB riêng, dữ liệu/lịch sử/outbox được lưu nguyên tử.</summary>
public sealed partial class DuAnService(DuLieuDichVu duLieu, NhanSuClient nhanSu, IPublishEndpoint phatSuKien, IHttpContextAccessor nguCanh)
{
    private ClaimsPrincipal NguoiDung => nguCanh.HttpContext!.User;
    private Guid NhanVienId => Guid.TryParse(NguoiDung.FindFirstValue("NhanVienId"), out var id) && id != Guid.Empty
        ? id : throw new LoiNghiepVuException(403, "Tài khoản chưa có hồ sơ nhân viên.");
    private bool LaQuanTri => NguoiDung.IsInRole("ADMIN") || NguoiDung.IsInRole("DIRECTOR");
    private string? PhienBanGui => nguCanh.HttpContext!.Request.Headers.IfMatch.FirstOrDefault()?.Trim('"');
    private string? MaYeuCau => nguCanh.HttpContext!.Request.Headers["Idempotency-Key"].FirstOrDefault();

    /// <summary>Danh sách theo quyền thành viên, người tạo hoặc dự án công khai.</summary>
    public async Task<object> LayDanhSachAsync(CancellationToken huy)
    {
        var nhanVienId = NhanVienId;
        var danhSach = await duLieu.DuAn.AsNoTracking().Include(d => d.DanhSachThanhVien)
            .Where(d => !d.DaXoa && (LaQuanTri || d.NguoiTaoId == nhanVienId || d.LoaiDuAn == LoaiDuAn.CongKhai ||
                d.DanhSachThanhVien.Any(t => !t.DaXoa && t.NhanVienId == nhanVienId)))
            .OrderByDescending(d => d.NgayTao).ThenBy(d => d.Id).ToListAsync(huy);
        return danhSach.Select(ChuyenDuAn).ToArray();
    }

    /// <summary>Chi tiết được kiểm tra quyền ở service kể cả khi truy cập API trực tiếp.</summary>
    public async Task<object> LayChiTietAsync(Guid id, CancellationToken huy) => ChuyenDuAn(await LayDuAnAsync(id, false, huy));

    /// <summary>Tạo dự án, người tạo luôn là PM; retry cùng khóa chỉ tạo một dự án.</summary>
    public async Task<object> TaoAsync(TaoDuAnRequest yeuCau, CancellationToken huy)
    {
        KiemTraDuAn(yeuCau);
        var nhanVienId = NhanVienId;
        var khoa = MaYeuCau;
        var bam = BamYeuCau(yeuCau, khoa);
        if (khoa != null)
        {
            var cu = await duLieu.DuAn.Include(d => d.DanhSachThanhVien)
                .SingleOrDefaultAsync(d => d.NguoiTaoId == nhanVienId && d.MaYeuCau == khoa, huy);
            if (cu != null) { KiemTraRetry(cu.DauVanTay, bam, cu.DaXoa); return ChuyenDuAn(cu); }
        }
        var nguoiTao = (await nhanSu.TraCuuAsync([nhanVienId], huy)).Single();
        var duAn = new Mien.DuAn { NguoiTaoId = nhanVienId, TenNguoiTao = nguoiTao.HoTen,
            TenDuAn = yeuCau.TenDuAn.Trim(), MoTa = yeuCau.MoTa?.Trim() ?? "", NgayBatDau = yeuCau.NgayBatDau,
            NgayKetThucDuKien = yeuCau.NgayKetThucDuKien, TrangThaiDuAn = yeuCau.TrangThaiDuAn,
            LoaiDuAn = yeuCau.LoaiDuAn, MaYeuCau = khoa, DauVanTay = bam };
        duAn.DanhSachThanhVien.Add(TaoThanhVien(duAn.Id, nguoiTao, VaiTroDuAn.PM));
        duLieu.DuAn.Add(duAn);
        await GhiNhanAsync(duAn, null, "TaoDuAn", [nhanVienId], huy);
        try { await duLieu.SaveChangesAsync(huy); }
        catch (DbUpdateException loi) when (khoa != null && loi.InnerException is SqlException { Number: 2601 or 2627 })
        {
            duLieu.ChangeTracker.Clear();
            var cu = await duLieu.DuAn.Include(d => d.DanhSachThanhVien).SingleOrDefaultAsync(d => d.NguoiTaoId == nhanVienId && d.MaYeuCau == khoa, huy);
            if (cu == null) throw;
            KiemTraRetry(cu.DauVanTay, bam, cu.DaXoa); return ChuyenDuAn(cu);
        }
        return ChuyenDuAn(duAn);
    }

    /// <summary>Cập nhật thông tin và trạng thái với phiên bản chống ghi đè.</summary>
    public async Task<object> CapNhatAsync(Guid id, CapNhatDuAnRequest yeuCau, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(id, true, huy);
        KiemTraDuAn(yeuCau); KiemTraPhienBan(duAn.PhienBan);
        if (yeuCau.NgayKetThucThucTe < yeuCau.NgayBatDau) throw new LoiNghiepVuException(400, "Ngày kết thúc thực tế trước ngày bắt đầu.");
        duAn.TenDuAn = yeuCau.TenDuAn.Trim(); duAn.MoTa = yeuCau.MoTa?.Trim() ?? "";
        duAn.NgayBatDau = yeuCau.NgayBatDau; duAn.NgayKetThucDuKien = yeuCau.NgayKetThucDuKien;
        duAn.NgayKetThucThucTe = yeuCau.NgayKetThucThucTe; duAn.TrangThaiDuAn = yeuCau.TrangThaiDuAn; duAn.LoaiDuAn = yeuCau.LoaiDuAn;
        await GhiNhanAsync(duAn, null, "CapNhatDuAn", LayNguoiNhan(duAn), huy);
        await duLieu.SaveChangesAsync(huy); return ChuyenDuAn(duAn);
    }

    /// <summary>Xóa mềm dự án, giữ lịch sử và ẩn toàn bộ công việc liên quan.</summary>
    public async Task XoaAsync(Guid id, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(id, true, huy); KiemTraPhienBan(duAn.PhienBan);
        duAn.DaXoa = true;
        await GhiNhanAsync(duAn, null, "XoaDuAn", LayNguoiNhan(duAn), huy); await duLieu.SaveChangesAsync(huy);
    }

    /// <summary>Chỉ người được xem dự án mới được đọc danh sách thành viên.</summary>
    public async Task<object> LayThanhVienAsync(Guid id, CancellationToken huy) =>
        (await LayDuAnAsync(id, false, huy)).DanhSachThanhVien.Where(t => !t.DaXoa).Select(ChuyenThanhVien).ToArray();

    /// <summary>Thêm hoặc khôi phục thành viên, xác minh hồ sơ tại Nhân sự trước khi ghi.</summary>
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
                duLieu.ThanhVienDuAn.Add(thanhVien);
            }
            else { cu.DaXoa = false; cu.VaiTro = yeuCau.VaiTroDuAn; cu.HoTen = nhanVien.HoTen;
                cu.MaNhanVien = nhanVien.MaNhanVien; cu.TenChucVu = nhanVien.TenChucVu; cu.TenPhongBan = nhanVien.TenPhongBan; cu.NgayThamGia = DateTime.UtcNow; }
        }
        await GhiNhanAsync(duAn, null, "ThemThanhVien", yeuCau.NhanVienIds, huy); await duLieu.SaveChangesAsync(huy);
    }

    /// <summary>Không gỡ người tạo hoặc thành viên còn công việc chưa đóng.</summary>
    public async Task XoaThanhVienAsync(Guid id, Guid nhanVienId, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(id, true, huy); KiemTraPhienBan(duAn.PhienBan);
        if (nhanVienId == duAn.NguoiTaoId) throw new LoiNghiepVuException(409, "Không thể gỡ người tạo dự án.");
        var thanhVien = duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == nhanVienId)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy thành viên.");
        if (await duLieu.GiaoViec.AnyAsync(g => g.DuAnId == id && g.NguoiNhanViecId == nhanVienId && g.TrangThaiViec != TrangThaiViec.DaDong, huy))
            throw new LoiNghiepVuException(409, "Thành viên còn công việc chưa đóng.");
        thanhVien.DaXoa = true;
        await GhiNhanAsync(duAn, null, "XoaThanhVien", [nhanVienId], huy); await duLieu.SaveChangesAsync(huy);
    }

    /// <summary>Đổi vai trò nội bộ dự án, giữ người tạo ở vai trò PM.</summary>
    public async Task DoiVaiTroAsync(Guid id, Guid nhanVienId, CapNhatVaiTroRequest yeuCau, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(id, true, huy); KiemTraPhienBan(duAn.PhienBan);
        if (!Enum.IsDefined(yeuCau.VaiTroDuAn)) throw new LoiNghiepVuException(400, "Vai trò không hợp lệ.");
        if (nhanVienId == duAn.NguoiTaoId && yeuCau.VaiTroDuAn != VaiTroDuAn.PM) throw new LoiNghiepVuException(409, "Người tạo cần giữ vai trò PM.");
        var thanhVien = duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == nhanVienId)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy thành viên.");
        thanhVien.VaiTro = yeuCau.VaiTroDuAn;
        await GhiNhanAsync(duAn, null, "DoiVaiTro", [nhanVienId], huy); await duLieu.SaveChangesAsync(huy);
    }

    /// <summary>Chỉ quản lý dự án được tìm nhân viên để thêm vào dự án.</summary>
    public async Task<object> TimNhanVienAsync(Guid id, string? tuKhoa, int trang, int soLuong, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(id, true, huy); KiemTraPhanTrang(trang, soLuong);
        return await nhanSu.TimKiemAsync(new(tuKhoa, trang, soLuong, LayNguoiNhan(duAn)), huy);
    }

    /// <summary>Lịch sử cùng phạm vi quyền với chi tiết dự án.</summary>
    public async Task<object> LayLichSuAsync(Guid id, CancellationToken huy)
    {
        await LayDuAnAsync(id, false, huy);
        return await duLieu.LichSuDuAn.AsNoTracking().Where(l => l.DuAnId == id)
            .OrderBy(l => l.ThoiDiem).ThenBy(l => l.Id).ToListAsync(huy);
    }

    /// <summary>Nạp dự án và kiểm tra quyền đọc hoặc quản lý dự án.</summary>
    private async Task<Mien.DuAn> LayDuAnAsync(Guid id, bool canQuanLy, CancellationToken huy)
    {
        var duAn = await duLieu.DuAn.Include(d => d.DanhSachThanhVien).SingleOrDefaultAsync(d => d.Id == id && !d.DaXoa, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy dự án.");
        var vaiTro = duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == NhanVienId)?.VaiTro;
        var quanLy = CoQuyenQuanLy(duAn);
        if (canQuanLy ? !quanLy : !(quanLy || vaiTro.HasValue || duAn.LoaiDuAn == LoaiDuAn.CongKhai))
            throw new LoiNghiepVuException(403, "Bạn không có quyền truy cập dự án này.");
        return duAn;
    }

    /// <summary>Quyền quản lý lấy từ dữ liệu dự án, không dựa vai trò do FE gửi.</summary>
    private bool CoQuyenQuanLy(Mien.DuAn duAn) => LaQuanTri || duAn.NguoiTaoId == NhanVienId ||
        duAn.DanhSachThanhVien.Any(t => !t.DaXoa && t.NhanVienId == NhanVienId && t.VaiTro is VaiTroDuAn.PM or VaiTroDuAn.TeamLead);

    /// <summary>Thêm lịch sử và sự kiện vào cùng transaction dữ liệu, không gọi broker trực tiếp.</summary>
    private async Task GhiNhanAsync(Mien.DuAn duAn, GiaoViec? giaoViec, string hanhDong, Guid[] nguoiNhanIds, CancellationToken huy)
    {
        duAn.NgayCapNhat = DateTime.UtcNow;
        var trangThai = giaoViec?.TrangThaiViec.ToString() ?? duAn.TrangThaiDuAn.ToString();
        duLieu.LichSuDuAn.Add(new() { DuAnId = duAn.Id, GiaoViecId = giaoViec?.Id, NguoiThucHienId = NhanVienId,
            HanhDong = hanhDong, TrangThai = trangThai });
        await phatSuKien.Publish(new DuAnThayDoiEvent(Guid.NewGuid(), 1, DateTime.UtcNow, duAn.Id, giaoViec?.Id,
            hanhDong, NhanVienId, nguoiNhanIds.Distinct().ToArray(), trangThai, giaoViec?.MaYeuCau ?? duAn.MaYeuCau ?? duAn.Id.ToString()), huy);
    }

    /// <summary>Snapshot thành viên đã được Nhân sự xác nhận.</summary>
    private static ThanhVienDuAn TaoThanhVien(Guid duAnId, NhanSuDuAnResponse nhanVien, VaiTroDuAn vaiTro) =>
        new() { DuAnId = duAnId, NhanVienId = nhanVien.Id, HoTen = nhanVien.HoTen, MaNhanVien = nhanVien.MaNhanVien,
            TenChucVu = nhanVien.TenChucVu, TenPhongBan = nhanVien.TenPhongBan, VaiTro = vaiTro };

    /// <summary>Định dạng dữ liệu tương thích giao diện hiện có.</summary>
    private object ChuyenDuAn(Mien.DuAn duAn) => new { duAn.Id, duAn.TenDuAn, duAn.MoTa, duAn.NgayBatDau,
        duAn.NgayKetThucDuKien, duAn.NgayKetThucThucTe, duAn.TrangThaiDuAn, duAn.LoaiDuAn, duAn.NguoiTaoId, duAn.TenNguoiTao,
        PhienBan = Convert.ToBase64String(duAn.PhienBan),
        CurrentUserRole = CoQuyenQuanLy(duAn) ? "PM" : duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == NhanVienId)?.VaiTro.ToString() ?? "Viewer",
        DanhSachThanhVien = duAn.DanhSachThanhVien.Where(t => !t.DaXoa).Select(ChuyenThanhVien).ToArray() };

    /// <summary>Chỉ xuất dữ liệu thành viên cần cho giao diện dự án.</summary>
    private static object ChuyenThanhVien(ThanhVienDuAn t) => new { t.Id, t.DuAnId, t.NhanVienId, t.MaNhanVien, t.HoTen,
        t.TenChucVu, t.TenPhongBan, VaiTro = (int)t.VaiTro, VaiTroDuAn = (int)t.VaiTro, t.NgayThamGia };

    /// <summary>Lấy người nhận sự kiện từ các thành viên đang tham gia.</summary>
    private static Guid[] LayNguoiNhan(Mien.DuAn d) => d.DanhSachThanhVien.Where(t => !t.DaXoa).Select(t => t.NhanVienId).ToArray();

    /// <summary>Kiểm tra khoảng ngày và giá trị enum dự án.</summary>
    private static void KiemTraDuAn(TaoDuAnRequest y)
    {
        if (string.IsNullOrWhiteSpace(y.TenDuAn) || y.NgayBatDau == default || y.NgayKetThucDuKien < y.NgayBatDau ||
            !Enum.IsDefined(y.TrangThaiDuAn) || !Enum.IsDefined(y.LoaiDuAn))
            throw new LoiNghiepVuException(400, "Tên, khoảng ngày hoặc trạng thái dự án không hợp lệ.");
    }

    /// <summary>Chặn ghi đè khi người dùng gửi phiên bản cũ.</summary>
    private void KiemTraPhienBan(byte[] phienBan)
    {
        if (PhienBanGui != null && PhienBanGui != Convert.ToBase64String(phienBan))
            throw new LoiNghiepVuException(409, "Dữ liệu vừa thay đổi. Hãy tải lại trước khi xử lý.");
    }

    /// <summary>Giới hạn phân trang để không đọc dữ liệu không giới hạn.</summary>
    private static void KiemTraPhanTrang(int trang, int soLuong)
    {
        if (trang < 1 || trang > 10000 || soLuong is < 1 or > 100) throw new LoiNghiepVuException(400, "Phân trang không hợp lệ.");
    }

    /// <summary>Tính dấu vân tay payload cho retry thao tác tạo.</summary>
    private static string BamYeuCau(object yeuCau, string? khoa)
    {
        if (khoa != null && (khoa.Length > 128 || string.IsNullOrWhiteSpace(khoa))) throw new LoiNghiepVuException(400, "Idempotency-Key phải có từ 1 đến 128 ký tự.");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(yeuCau))));
    }

    /// <summary>Không cho tái sử dụng khóa với payload khác hoặc tài nguyên đã xóa.</summary>
    private static void KiemTraRetry(string cu, string moi, bool daXoa = false)
    {
        if (cu != moi || daXoa) throw new LoiNghiepVuException(409, "Khóa retry đã được dùng cho nội dung khác hoặc tài nguyên đã xóa.");
    }
}
