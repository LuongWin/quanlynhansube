namespace NhanSuMoi.HopDong;

public sealed record ThongBaoDonTuDaLuuEvent(Guid MaSuKien, int PhienBan, Guid DonTuId,
    Guid ThongBaoId, DateTime ThoiDiemDaLuu);
