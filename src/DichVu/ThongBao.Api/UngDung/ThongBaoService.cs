using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MassTransit;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ThongBao.Api.Mien;
namespace ThongBao.Api.UngDung;

/// <summary>Gửi tin và đọc hộp thư trong DB Thông báo, quyền tài nguyên dựa người gửi/người nhận đã lưu.</summary>
public sealed class ThongBaoService(DuLieuDichVu duLieu, NguoiNhanClient nguoiNhan, IPublishEndpoint phatSuKien,
    IHttpContextAccessor nguCanh)
{
    private Guid NhanVienId => Guid.TryParse(nguCanh.HttpContext!.User.FindFirstValue("NhanVienId"), out var id) && id != Guid.Empty
        ? id : throw new LoiNghiepVuException(403, "Tài khoản chưa có hồ sơ nhân viên.");

    /// <summary>Gửi một tin và toàn bộ hộp thư cùng outbox trong một transaction; retry không nhân đôi.</summary>
    public async Task<object> GuiAsync(GuiThongBaoRequest yeuCau, CancellationToken huy)
    {
        if (string.IsNullOrWhiteSpace(yeuCau.TieuDe) || string.IsNullOrWhiteSpace(yeuCau.NoiDung) ||
            yeuCau.DoiTuongIds.Contains(Guid.Empty) || yeuCau.DoiTuongIds.Distinct().Count() != yeuCau.DoiTuongIds.Length ||
            (yeuCau.LoaiDoiTuong == 1 ? yeuCau.DoiTuongIds.Length != 0 : yeuCau.DoiTuongIds.Length == 0))
            throw new LoiNghiepVuException(400, "Tiêu đề, nội dung hoặc đối tượng nhận không hợp lệ.");
        var nhanVienId = NhanVienId;
        var khoa = nguCanh.HttpContext!.Request.Headers["Idempotency-Key"].FirstOrDefault();
        if (khoa != null && (khoa.Length > 128 || string.IsNullOrWhiteSpace(khoa))) throw new LoiNghiepVuException(400, "Khóa retry phải có từ 1 đến 128 ký tự.");
        var bam = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new {
            TieuDe=yeuCau.TieuDe.Trim(), NoiDung=yeuCau.NoiDung.Trim(), yeuCau.LoaiDoiTuong, Ids=yeuCau.DoiTuongIds.Order().ToArray() }))));
        if (khoa != null)
        {
            var cu = await duLieu.ThongBao.Include(t => t.NguoiNhan).SingleOrDefaultAsync(t => t.NguoiGuiId == nhanVienId && t.MaYeuCau == khoa, huy);
            if (cu != null) return KiemTraRetry(cu, bam);
        }
        var phanGiai = await nguoiNhan.PhanGiaiAsync(yeuCau.LoaiDoiTuong, yeuCau.DoiTuongIds, huy);
        if (phanGiai.NguoiGuiId != nhanVienId || phanGiai.NguoiNhanIds.Length is < 1 or > 10000 || phanGiai.NguoiNhanIds.Contains(Guid.Empty))
            throw new LoiNghiepVuException(422, "Chưa xác định được danh sách người nhận hợp lệ.");
        var tin = new Mien.ThongBao { NguoiGuiId = nhanVienId, TenNguoiGui = phanGiai.TenNguoiGui,
            TieuDe = yeuCau.TieuDe.Trim(), NoiDung = yeuCau.NoiDung.Trim(), MaYeuCau = khoa, DauVanTay = bam,
            LoaiThongBao = yeuCau.LoaiDoiTuong == 3 ? 3 : yeuCau.LoaiDoiTuong == 2 ? 2 : 1,
            DuAnId = yeuCau.LoaiDoiTuong == 3 && yeuCau.DoiTuongIds.Length == 1 ? yeuCau.DoiTuongIds[0] : null,
            PhongBanId = yeuCau.LoaiDoiTuong == 2 && yeuCau.DoiTuongIds.Length == 1 ? yeuCau.DoiTuongIds[0] : null };
        foreach (var id in phanGiai.NguoiNhanIds.Distinct()) tin.NguoiNhan.Add(new() { NhanVienId = id });
        foreach (var id in yeuCau.DoiTuongIds) tin.PhamVi.Add(new() { LoaiDoiTuong = yeuCau.LoaiDoiTuong, DoiTuongId = id });
        duLieu.ThongBao.Add(tin);
        await phatSuKien.Publish(new ThongBaoDaLuuEvent(tin.Id), huy);
        try { await duLieu.SaveChangesAsync(huy); }
        catch (DbUpdateException loi) when (khoa != null && loi.InnerException is SqlException { Number: 2601 or 2627 })
        {
            duLieu.ChangeTracker.Clear();
            var cu = await duLieu.ThongBao.Include(t => t.NguoiNhan).SingleOrDefaultAsync(t => t.NguoiGuiId == nhanVienId && t.MaYeuCau == khoa, huy);
            if (cu == null) throw;
            return KiemTraRetry(cu, bam);
        }
        return ChuyenKetQua(tin);
    }

    /// <summary>Hộp thư chỉ của người đăng nhập; đọc được ngay cả khi Nhân sự/Dự án tạm ngắt.</summary>
    public async Task<object> LayCuaToiAsync(int trang, int soLuong, CancellationToken huy)
    {
        var id = NhanVienId; KiemTraPhanTrang(trang, soLuong);
        var danhSach = duLieu.ThongBaoNguoiNhan.AsNoTracking().Where(n => n.NhanVienId == id);
        var tong = await danhSach.CountAsync(huy);
        var tin = await danhSach.Include(n => n.ThongBao).OrderByDescending(n => n.ThongBao.NgayTao).ThenBy(n => n.Id)
            .Skip((trang - 1) * soLuong).Take(soLuong).ToListAsync(huy);
        return PhanTrang(tin.Select(n => ChuyenTin(n.ThongBao, n)).ToArray(), tong, trang, soLuong);
    }

    /// <summary>Timeline chỉ gồm tin mình đã nhận hoặc tự gửi; bộ lọc không mở rộng quyền xem.</summary>
    public async Task<object> LayTheoBoLocAsync(Guid? duAnId, Guid? phongBanId, int trang, int soLuong, CancellationToken huy)
    {
        if (duAnId.HasValue && phongBanId.HasValue) throw new LoiNghiepVuException(400, "Chỉ lọc theo dự án hoặc phòng ban.");
        var id = NhanVienId; KiemTraPhanTrang(trang, soLuong);
        var danhSach = duLieu.ThongBao.AsNoTracking().Where(t => t.NguoiGuiId == id || t.NguoiNhan.Any(n => n.NhanVienId == id));
        if (duAnId.HasValue) danhSach = danhSach.Where(t => t.DuAnId == duAnId || t.PhamVi.Any(p => p.LoaiDoiTuong == 3 && p.DoiTuongId == duAnId));
        if (phongBanId.HasValue) danhSach = danhSach.Where(t => t.PhongBanId == phongBanId || t.PhamVi.Any(p => p.LoaiDoiTuong == 2 && p.DoiTuongId == phongBanId));
        var tong = await danhSach.CountAsync(huy);
        var tin = await danhSach.Include(t => t.NguoiNhan.Where(n => n.NhanVienId == id)).OrderByDescending(t => t.NgayTao).ThenBy(t => t.Id)
            .Skip((trang - 1) * soLuong).Take(soLuong).ToListAsync(huy);
        return PhanTrang(tin.Select(t => ChuyenTin(t, t.NguoiNhan.SingleOrDefault())).ToArray(), tong, trang, soLuong);
    }

    /// <summary>Lịch sử gửi chỉ đọc tin thủ công do chính người dùng phát hành.</summary>
    public async Task<object> LayLichSuAsync(int trang, int soLuong, CancellationToken huy)
    {
        var id = NhanVienId; KiemTraPhanTrang(trang, soLuong);
        var danhSach = duLieu.ThongBao.AsNoTracking().Where(t => t.NguoiGuiId == id && t.Nguon == "ThuCong");
        var tong = await danhSach.CountAsync(huy);
        var tin = await danhSach.OrderByDescending(t => t.NgayTao).ThenBy(t => t.Id).Skip((trang - 1) * soLuong).Take(soLuong)
            .Select(t => new { t.Id, t.TieuDe, t.NoiDung, ThoiGianGui = DateTime.SpecifyKind(t.NgayTao, DateTimeKind.Utc), SoNguoiNhan = t.NguoiNhan.Count }).ToArrayAsync(huy);
        return PhanTrang(tin, tong, trang, soLuong);
    }

    /// <summary>Đếm từ dữ liệu hộp thư, không tăng đếm theo số lần nhận SignalR.</summary>
    public Task<int> DemChuaDocAsync(CancellationToken huy)
    {
        var id = NhanVienId;
        return duLieu.ThongBaoNguoiNhan.CountAsync(n => n.NhanVienId == id && !n.DaDoc, huy);
    }

    /// <summary>Chỉ chủ hộp thư được đánh dấu đọc; gọi lặp giữ nguyên ngày đọc đầu tiên.</summary>
    public async Task DanhDauAsync(Guid id, CancellationToken huy)
    {
        var nhanVienId = NhanVienId;
        var tin = duLieu.ThongBaoNguoiNhan.Where(n => n.Id == id && n.NhanVienId == nhanVienId);
        if (!await tin.AnyAsync(huy)) throw new LoiNghiepVuException(404, "Không tìm thấy thông báo trong hộp thư của bạn.");
        await tin.Where(n => !n.DaDoc).ExecuteUpdateAsync(n => n.SetProperty(t => t.DaDoc, true).SetProperty(t => t.NgayDoc, DateTime.UtcNow), huy);
    }

    /// <summary>Đánh dấu toàn bộ tin của chính người dùng bằng một câu lệnh SQL.</summary>
    public Task<int> DanhDauTatCaAsync(CancellationToken huy)
    {
        var id = NhanVienId;
        return duLieu.ThongBaoNguoiNhan.Where(n => n.NhanVienId == id && !n.DaDoc)
            .ExecuteUpdateAsync(n => n.SetProperty(t => t.DaDoc, true).SetProperty(t => t.NgayDoc, DateTime.UtcNow), huy);
    }

    /// <summary>Kiểm tra khóa retry không bị dùng lại với nội dung khác.</summary>
    private static object KiemTraRetry(Mien.ThongBao tin, string bam)
    {
        if (tin.DauVanTay != bam) throw new LoiNghiepVuException(409, "Khóa retry đã dùng cho nội dung khác.");
        return ChuyenKetQua(tin);
    }
    /// <summary>Kết quả gửi kèm ID và số hộp thư đã lưu.</summary>
    private static object ChuyenKetQua(Mien.ThongBao tin) => new { tin.Id, SoNguoiNhan = tin.NguoiNhan.Count, Message = "Đã lưu thông báo." };
    /// <summary>Định dạng tương thích FE, ID đánh dấu đọc luôn là ID hộp thư riêng.</summary>
    private static object ChuyenTin(Mien.ThongBao t, ThongBaoNguoiNhan? n) => new { Id = n?.Id ?? t.Id, ThongBaoId = t.Id,
        t.TieuDe, t.NoiDung, NgayTao = DateTime.SpecifyKind(t.NgayTao, DateTimeKind.Utc), DaDoc = n?.DaDoc ?? true,
        NgayDoc = n?.NgayDoc is DateTime ngayDoc ? DateTime.SpecifyKind(ngayDoc, DateTimeKind.Utc) : (DateTime?)null,
        t.TenNguoiGui, t.LoaiThongBao,
        t.DuAnId, t.PhongBanId, t.TaiNguyenId, t.Nguon };
    /// <summary>Đóng gói phân trang thống nhất cho FE.</summary>
    private static object PhanTrang(object danhSach, int tong, int trang, int soLuong) => new {
        DanhSach = danhSach, TongSoDong = tong, TrangHienTai = trang, SoDongTrenTrang = soLuong, TongSoTrang = (int)Math.Ceiling((double)tong / soLuong) };
    /// <summary>Giới hạn số dòng và tránh phép tính offset tràn.</summary>
    private static void KiemTraPhanTrang(int trang, int soLuong)
    {
        if (trang < 1 || trang > 10000 || soLuong is < 1 or > 100) throw new LoiNghiepVuException(400, "Phân trang không hợp lệ.");
    }
}
