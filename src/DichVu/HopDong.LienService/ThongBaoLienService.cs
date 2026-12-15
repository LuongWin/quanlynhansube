namespace NhanSuMoi.HopDong;

public sealed record PhanGiaiThongBaoRequest(int LoaiDoiTuong, Guid[] DoiTuongIds);
public sealed record NguoiNhanThongBaoResponse(Guid NguoiGuiId, string TenNguoiGui, Guid[] NguoiNhanIds);
// Sự kiện nhân sự phiên bản 1, không chứa mật khẩu, email hoặc thông tin hồ sơ riêng tư.
public sealed record NhanSuThayDoiEvent(Guid MaSuKien, int PhienBan, DateTime ThoiDiemPhatSinh,
    Guid NhanVienId, string HanhDong, Guid[] NguoiNhanIds, string MaLienKet);
