using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MassTransit;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NghiPhep.Api.Mien;
using NhanSuMoi.HopDong;
namespace NghiPhep.Api.UngDung;

/// <summary>Thực thi nghỉ phép trên DB riêng, lưu lịch sử và sự kiện cùng một lần SaveChanges.</summary>
public sealed class DonTuService(DuLieuDichVu duLieu, NhanSuClient nhanSu, IPublishEndpoint phatSuKien)
{
    /// <summary>Nộp đơn; khóa retry chỉ có hiệu lực với cùng người nộp và cùng nội dung.</summary>
    public async Task<DonTuResponse> TaoAsync(Guid nhanVienId, TaoDonTuRequest yeuCau, string? maYeuCau, CancellationToken huy)
    {
        if (!Enum.IsDefined(yeuCau.LoaiDon) || yeuCau.TuNgay == default || yeuCau.DenNgay == default ||
            yeuCau.DenNgay.Date < yeuCau.TuNgay.Date || string.IsNullOrWhiteSpace(yeuCau.LyDo))
            throw new LoiNghiepVuException(400, "Loại đơn, khoảng ngày hoặc lý do không hợp lệ.");
        if (maYeuCau != null && (maYeuCau.Length > 128 || string.IsNullOrWhiteSpace(maYeuCau)))
            throw new LoiNghiepVuException(400, "Idempotency-Key phải có từ 1 đến 128 ký tự.");
        var dauVanTay = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(
            new { yeuCau.LoaiDon, TuNgay = yeuCau.TuNgay.Date, DenNgay = yeuCau.DenNgay.Date, LyDo = yeuCau.LyDo.Trim() }))));
        if (maYeuCau != null)
        {
            var daCo = await duLieu.DonTu.AsNoTracking().SingleOrDefaultAsync(d => d.NhanVienId == nhanVienId && d.MaYeuCau == maYeuCau, huy);
            if (daCo != null) return KiemTraRetry(daCo, dauVanTay);
        }
        var nguoiNop = await nhanSu.LayNguoiNopAsync(huy);
        if (nguoiNop.NhanVienId != nhanVienId || nguoiNop.NguoiDuyetId == nhanVienId)
            throw new LoiNghiepVuException(422, "Danh tính hoặc người duyệt không hợp lệ.");
        var don = new DonTu
        {
            NhanVienId = nhanVienId, NguoiDuyetId = nguoiNop.NguoiDuyetId,
            TenNhanVien = nguoiNop.HoTen, MaNhanVien = nguoiNop.MaNhanVien,
            TenPhongBan = nguoiNop.TenPhongBan, TenChucVu = nguoiNop.TenChucVu, LaQuanLy = nguoiNop.LaQuanLy,
            TenNguoiDuyet = nguoiNop.TenNguoiDuyet, LoaiDon = yeuCau.LoaiDon,
            TuNgay = yeuCau.TuNgay.Date, DenNgay = yeuCau.DenNgay.Date, LyDo = yeuCau.LyDo.Trim(),
            MaYeuCau = maYeuCau, DauVanTay = dauVanTay
        };
        duLieu.DonTu.Add(don);
        await GhiNhanAsync(don, nhanVienId, "Tao", null, huy);
        try { await duLieu.SaveChangesAsync(huy); }
        catch (DbUpdateException loi) when (maYeuCau != null && loi.InnerException is SqlException { Number: 2601 or 2627 })
        {
            duLieu.ChangeTracker.Clear();
            var daCo = await duLieu.DonTu.AsNoTracking().SingleOrDefaultAsync(d => d.NhanVienId == nhanVienId && d.MaYeuCau == maYeuCau, huy);
            if (daCo == null) throw;
            return KiemTraRetry(daCo, dauVanTay);
        }
        return ChuyenResponse(don);
    }

    /// <summary>Danh sách đơn của chính người đăng nhập, chỉ đọc DB Nghỉ phép.</summary>
    public async Task<object> LayCuaToiAsync(Guid nhanVienId, int trang, int soLuong, CancellationToken huy) =>
        await LayDanhSachAsync(duLieu.DonTu.Where(d => d.NhanVienId == nhanVienId), trang, soLuong, huy);

    /// <summary>Chỉ liệt kê đơn đang chờ thuộc trách nhiệm duyệt; admin/giám đốc có phạm vi công ty.</summary>
    public async Task<object> LayChoDuyetAsync(Guid nhanVienId, bool laQuanTri, int trang, int soLuong, CancellationToken huy) =>
        await LayDanhSachAsync(duLieu.DonTu.Where(d => d.TrangThaiDon == TrangThaiDon.ChoXetDuyet &&
            (laQuanTri || d.NguoiDuyetId == nhanVienId)), trang, soLuong, huy);

    /// <summary>Phê duyệt/từ chối đơn đang chờ, ngăn tự duyệt và ghi đè quyết định đồng thời.</summary>
    public async Task<DonTuResponse> DuyetAsync(Guid id, Guid nguoiDuyetId, bool laQuanTri, DuyetDonTuRequest yeuCau,
        string? phienBan, CancellationToken huy)
    {
        var don = await LayDonAsync(id, huy);
        if (don.NhanVienId == nguoiDuyetId || (!laQuanTri && don.NguoiDuyetId != nguoiDuyetId))
            throw new LoiNghiepVuException(403, "Bạn không có quyền duyệt đơn này.");
        if (yeuCau.TrangThai is not (TrangThaiDon.DaDuyet or TrangThaiDon.TuChoi))
            throw new LoiNghiepVuException(400, "Quyết định chỉ được là Duyệt hoặc Từ chối.");
        KiemTraPhienBan(don, phienBan);
        if (don.TrangThaiDon != TrangThaiDon.ChoXetDuyet)
            throw new LoiNghiepVuException(409, "Đơn đã được xử lý hoặc hủy.");
        don.TrangThaiDon = yeuCau.TrangThai;
        don.NgayDuyet = DateTime.UtcNow;
        don.GhiChuCuaNguoiDuyet = yeuCau.GhiChu?.Trim();
        await GhiNhanAsync(don, nguoiDuyetId, yeuCau.TrangThai == TrangThaiDon.DaDuyet ? "Duyet" : "TuChoi", yeuCau.GhiChu, huy);
        await duLieu.SaveChangesAsync(huy);
        return ChuyenResponse(don);
    }

    /// <summary>Chỉ người nộp được hủy đơn đang chờ; hủy cũng có lịch sử và sự kiện.</summary>
    public async Task HuyAsync(Guid id, Guid nhanVienId, string? phienBan, CancellationToken huy)
    {
        var don = await LayDonAsync(id, huy);
        if (don.NhanVienId != nhanVienId) throw new LoiNghiepVuException(403, "Chỉ người nộp được hủy đơn.");
        KiemTraPhienBan(don, phienBan);
        if (don.TrangThaiDon != TrangThaiDon.ChoXetDuyet) throw new LoiNghiepVuException(409, "Chỉ hủy được đơn đang chờ.");
        don.TrangThaiDon = TrangThaiDon.DaHuy;
        await GhiNhanAsync(don, nhanVienId, "Huy", null, huy);
        await duLieu.SaveChangesAsync(huy);
    }

    /// <summary>Lịch sử chỉ mở cho người nộp, người được phân duyệt hoặc quản trị/giám đốc.</summary>
    public async Task<object> LayLichSuAsync(Guid id, Guid nhanVienId, bool laQuanTri, CancellationToken huy)
    {
        var don = await LayDonAsync(id, huy);
        if (!laQuanTri && don.NhanVienId != nhanVienId && don.NguoiDuyetId != nhanVienId)
            throw new LoiNghiepVuException(403, "Bạn không có quyền xem lịch sử đơn này.");
        return await duLieu.LichSuDonTu.AsNoTracking().Where(l => l.DonTuId == id).OrderBy(l => l.ThoiDiem)
            .Select(l => new { l.Id, l.NguoiThucHienId, l.HanhDong, TrangThai = l.TrangThai.ToString(), l.GhiChu, l.ThoiDiem }).ToListAsync(huy);
    }

    /// <summary>Thêm lịch sử và enqueue outbox, không gọi trực tiếp broker trong transaction.</summary>
    private async Task GhiNhanAsync(DonTu don, Guid nguoiThucHienId, string hanhDong, string? ghiChu, CancellationToken huy)
    {
        duLieu.LichSuDonTu.Add(new LichSuDonTu { DonTuId = don.Id, NguoiThucHienId = nguoiThucHienId,
            HanhDong = hanhDong, TrangThai = don.TrangThaiDon, GhiChu = ghiChu?.Trim() });
        var suKien = new DonTuThayDoiEvent(Guid.NewGuid(), 1, DateTime.UtcNow, don.Id, hanhDong,
            don.NhanVienId, don.NguoiDuyetId, nguoiThucHienId,
            hanhDong == "Huy" ? new[] { don.NguoiDuyetId, don.NhanVienId }.Distinct().ToArray()
                : [hanhDong == "Tao" ? don.NguoiDuyetId : don.NhanVienId],
            don.TrangThaiDon.ToString(), don.MaYeuCau ?? don.Id.ToString());
        duLieu.TienTrinhThongBaoDonTu.Add(new()
        {
            MaSuKien = suKien.MaSuKien, DonTuId = don.Id, HanhDong = hanhDong,
            NgayTao = suKien.ThoiDiemPhatSinh, LanGuiCuoi = suKien.ThoiDiemPhatSinh,
            NoiDungSuKien = JsonSerializer.Serialize(suKien)
        });
        await phatSuKien.Publish(suKien, huy);
    }

    /// <summary>Phân trang có giới hạn và thứ tự ổn định.</summary>
    private static async Task<object> LayDanhSachAsync(IQueryable<DonTu> truyVan, int trang, int soLuong, CancellationToken huy)
    {
        if (trang < 1 || trang > 100000 || soLuong < 1 || soLuong > 100) throw new LoiNghiepVuException(400, "Phân trang không hợp lệ (1–100 dòng).");
        var tong = await truyVan.CountAsync(huy);
        var danhSach = await truyVan.AsNoTracking().OrderByDescending(d => d.NgayTao).ThenBy(d => d.Id)
            .Skip((trang - 1) * soLuong).Take(soLuong).ToListAsync(huy);
        return new { danhSach = danhSach.Select(ChuyenResponse), trangHienTai = trang, soDongTrenTrang = soLuong, tongSoDong = tong };
    }

    /// <summary>Tìm đơn cục bộ; trả 404 nếu không tồn tại.</summary>
    private async Task<DonTu> LayDonAsync(Guid id, CancellationToken huy) =>
        await duLieu.DonTu.SingleOrDefaultAsync(d => d.Id == id, huy) ?? throw new LoiNghiepVuException(404, "Không tìm thấy đơn.");

    /// <summary>Kiểm tra If-Match nếu client gửi và bảo vệ thao tác từ phiên bản cũ.</summary>
    private static void KiemTraPhienBan(DonTu don, string? phienBan)
    {
        if (phienBan != null && phienBan.Trim('"') != Convert.ToBase64String(don.PhienBan))
            throw new LoiNghiepVuException(409, "Đơn đã thay đổi. Hãy tải lại trước khi xử lý.");
    }

    /// <summary>Cùng khóa nhưng khác nội dung là xung đột, không tự tạo hoặc sửa đơn.</summary>
    private static DonTuResponse KiemTraRetry(DonTu don, string dauVanTay) => don.DauVanTay == dauVanTay
        ? ChuyenResponse(don) : throw new LoiNghiepVuException(409, "Idempotency-Key đã dùng cho nội dung khác.");

    /// <summary>Chuyển snapshot sang DTO; không lộ khóa retry hoặc dữ liệu xác thực.</summary>
    private static DonTuResponse ChuyenResponse(DonTu d) => new(d.Id, d.NhanVienId, d.TenNhanVien, d.MaNhanVien,
        d.TenPhongBan, d.TenChucVu, d.LaQuanLy, d.NguoiDuyetId, d.TenNguoiDuyet, d.LoaiDon.ToString(),
        d.TuNgay, d.DenNgay, (d.DenNgay - d.TuNgay).TotalDays + 1, d.LyDo, d.TrangThaiDon.ToString(),
        d.NgayDuyet, d.GhiChuCuaNguoiDuyet, d.NgayTao, Convert.ToBase64String(d.PhienBan));
}
