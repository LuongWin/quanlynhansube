namespace NhanSuMoi.HopDong;

/// <summary>Xác nhận hộp thư đã commit; giữ mã sự kiện gốc để Nghỉ phép đối chiếu kết quả khi nhận lặp.</summary>
public sealed record ThongBaoDonTuDaLuuEvent(Guid MaSuKien, int PhienBan, Guid DonTuId,
    Guid ThongBaoId, DateTime ThoiDiemDaLuu);
