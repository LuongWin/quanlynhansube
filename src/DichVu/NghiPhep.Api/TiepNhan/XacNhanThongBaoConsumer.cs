using MassTransit;
using Microsoft.EntityFrameworkCore;
using NhanSuMoi.HopDong;

namespace NghiPhep.Api.TiepNhan;

/// <summary>Hoàn tất tiến trình chỉ khi có xác nhận bền từ Thông báo, nhận lặp không thay đổi kết quả.</summary>
public sealed class XacNhanThongBaoConsumer(DuLieuDichVu duLieu) : IConsumer<ThongBaoDonTuDaLuuEvent>
{
    /// <summary>Đối chiếu mã sự kiện và đơn, không suy đoán thành công từ việc đã phát ra broker.</summary>
    public async Task Consume(ConsumeContext<ThongBaoDonTuDaLuuEvent> nguCanh)
    {
        var s = nguCanh.Message;
        if (s.PhienBan != 1 || s.MaSuKien == Guid.Empty || s.DonTuId == Guid.Empty ||
            s.ThongBaoId == Guid.Empty || s.ThoiDiemDaLuu == default)
            throw new ArgumentException("Xác nhận thông báo không hợp lệ.");
        var t = await duLieu.TienTrinhThongBaoDonTu.SingleOrDefaultAsync(t => t.MaSuKien == s.MaSuKien, nguCanh.CancellationToken);
        // Sự kiện trước ngày triển khai không có tiến trình; không dựng trạng thái giả từ ACK cũ.
        if (t == null) return;
        if (t.DonTuId != s.DonTuId || (t.ThongBaoId.HasValue && t.ThongBaoId != s.ThongBaoId))
            throw new ArgumentException("Xác nhận không khớp tiến trình gốc.");
        if (t.TrangThai == "COMPLETED") return;
        t.TrangThai = "COMPLETED";
        t.ThongBaoId = s.ThongBaoId;
        t.ThoiDiemDaLuu = s.ThoiDiemDaLuu;
        t.NgayHoanTat = DateTime.UtcNow;
        await duLieu.SaveChangesAsync(nguCanh.CancellationToken);
    }
}
