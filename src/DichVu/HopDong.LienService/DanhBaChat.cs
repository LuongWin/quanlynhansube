namespace NhanSuMoi.HopDong;

public sealed record TaiKhoanChatDto(Guid TaiKhoanId, Guid? NhanVienId, string HoTen, string? AnhDaiDien, Guid? PhongBanId);
public sealed record XacNhanChatRequest(Guid[] TaiKhoanIds);
public sealed record XacNhanChatResponse(TaiKhoanChatDto NguoiGoi, TaiKhoanChatDto[] TaiKhoan);
