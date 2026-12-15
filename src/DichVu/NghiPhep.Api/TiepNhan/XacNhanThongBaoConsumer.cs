using NghiPhep.Api.UngDung.Interfaces;
using MassTransit;
using NhanSuMoi.HopDong;

namespace NghiPhep.Api.TiepNhan;

public sealed class XacNhanThongBaoConsumer(IDonTuRepository khoDonTu, IDonViCongViec donViCongViec) : IConsumer<ThongBaoDonTuDaLuuEvent>
{
    public async Task Consume(ConsumeContext<ThongBaoDonTuDaLuuEvent> nguCanh)
    {
        var s = nguCanh.Message;
        if (s.PhienBan != 1 || s.MaSuKien == Guid.Empty || s.DonTuId == Guid.Empty ||
            s.ThongBaoId == Guid.Empty || s.ThoiDiemDaLuu == default)
            throw new ArgumentException("Xác nhận thông báo không hợp lệ.");
        var t = await khoDonTu.LayBuocAsync(s.MaSuKien, null, nguCanh.CancellationToken);
        // Sự kiện trước ngày triển khai không có tiến trình; không dựng trạng thái giả từ ACK cũ.
        if (t == null) return;
        if (t.DonTuId != s.DonTuId || (t.ThongBaoId.HasValue && t.ThongBaoId != s.ThongBaoId))
            throw new ArgumentException("Xác nhận không khớp tiến trình gốc.");
        if (t.TrangThai == "COMPLETED") return;
        t.TrangThai = "COMPLETED";
        t.ThongBaoId = s.ThongBaoId;
        t.ThoiDiemDaLuu = s.ThoiDiemDaLuu;
        t.NgayHoanTat = DateTime.UtcNow;
        await donViCongViec.LuuAsync(nguCanh.CancellationToken);
    }
}
