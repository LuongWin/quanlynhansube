using System.Text.Json;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using NghiPhep.Api.Mien;
using NhanSuMoi.HopDong;

namespace NghiPhep.Api.UngDung;

/// <summary>Tra cứu và phát lại đúng sự kiện gốc khi chưa biết kết quả liên service; không nộp lại đơn.</summary>
public sealed class TienTrinhThongBaoService(DuLieuDichVu duLieu, IPublishEndpoint phatSuKien)
{
    /// <summary>Chỉ người nộp, người duyệt hoặc quản trị được đọc tiến trình; không trả payload nội bộ.</summary>
    public async Task<TienTrinhThongBaoResponse[]> LayAsync(Guid donTuId, Guid nhanVienId, bool laQuanTri, CancellationToken huy)
    {
        await KiemTraQuyenAsync(donTuId, nhanVienId, laQuanTri, huy);
        var ds = await duLieu.TienTrinhThongBaoDonTu.AsNoTracking().Where(t => t.DonTuId == donTuId)
            .OrderBy(t => t.NgayTao).ThenBy(t => t.MaSuKien).ToArrayAsync(huy);
        return ds.Select(ChuyenResponse).ToArray();
    }

    /// <summary>Phát lại cùng mã và snapshot qua outbox; kết quả chưa xác nhận luôn giữ PENDING.</summary>
    public async Task<TienTrinhThongBaoResponse> ThuLaiAsync(Guid donTuId, Guid maSuKien, Guid nhanVienId,
        bool laQuanTri, CancellationToken huy)
    {
        await KiemTraQuyenAsync(donTuId, nhanVienId, laQuanTri, huy);
        var t = await duLieu.TienTrinhThongBaoDonTu.SingleOrDefaultAsync(t => t.DonTuId == donTuId && t.MaSuKien == maSuKien, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy tiến trình thông báo của đơn.");
        if (t.TrangThai == "COMPLETED") return ChuyenResponse(t);
        if (DateTime.UtcNow - t.LanGuiCuoi < TimeSpan.FromSeconds(5))
            throw new LoiNghiepVuException(409, "Thông báo đang được xử lý. Đợi ít nhất 5 giây rồi kiểm tra hoặc thử lại.");
        var suKien = JsonSerializer.Deserialize<DonTuThayDoiEvent>(t.NoiDungSuKien)
            ?? throw new InvalidOperationException("Thiếu snapshot sự kiện đơn từ.");
        t.LanGuiCuoi = DateTime.UtcNow;
        t.SoLanGui++;
        await phatSuKien.Publish(suKien, huy);
        await duLieu.SaveChangesAsync(huy);
        return ChuyenResponse(t);
    }

    /// <summary>Kiểm soát quyền theo đơn gốc trong DB Nghỉ phép, không phụ thuộc service nguồn đang online.</summary>
    private async Task KiemTraQuyenAsync(Guid donTuId, Guid nhanVienId, bool laQuanTri, CancellationToken huy)
    {
        var don = await duLieu.DonTu.AsNoTracking().SingleOrDefaultAsync(d => d.Id == donTuId, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy đơn.");
        if (!laQuanTri && don.NhanVienId != nhanVienId && don.NguoiDuyetId != nhanVienId)
            throw new LoiNghiepVuException(403, "Bạn không có quyền xem hoặc thử lại thông báo của đơn này.");
    }

    /// <summary>Xuất UTC rõ ràng; trạng thái thông báo độc lập với quyết định xét duyệt đơn.</summary>
    private static TienTrinhThongBaoResponse ChuyenResponse(TienTrinhThongBaoDonTu t) => new(t.MaSuKien,
        t.DonTuId, t.HanhDong, t.TrangThai, t.SoLanGui, DateTime.SpecifyKind(t.NgayTao, DateTimeKind.Utc),
        DateTime.SpecifyKind(t.LanGuiCuoi, DateTimeKind.Utc), t.ThongBaoId,
        t.NgayHoanTat.HasValue ? DateTime.SpecifyKind(t.NgayHoanTat.Value, DateTimeKind.Utc) : null);
}

/// <summary>Kết quả luồng gửi thông báo để người dùng tra cứu sau lỗi hoặc mất phản hồi HTTP.</summary>
public sealed record TienTrinhThongBaoResponse(Guid MaSuKien, Guid DonTuId, string HanhDong, string TrangThai,
    int SoLanGui, DateTime NgayTao, DateTime LanGuiCuoi, Guid? ThongBaoId, DateTime? NgayHoanTat);
