namespace NhanSuMoi.HopDong;

/// <summary>Yêu cầu service sở hữu dữ liệu xác nhận phạm vi người nhận thông báo.</summary>
public sealed record PhanGiaiThongBaoRequest(int LoaiDoiTuong, Guid[] DoiTuongIds);
/// <summary>Danh tính người gửi và danh sách người nhận đã kiểm tra quyền tại nguồn.</summary>
public sealed record NguoiNhanThongBaoResponse(Guid NguoiGuiId, string TenNguoiGui, Guid[] NguoiNhanIds);
/// <summary>Sự kiện nhân sự phiên bản 1, không chứa mật khẩu, email hoặc thông tin hồ sơ riêng tư.</summary>
public sealed record NhanSuThayDoiEvent(Guid MaSuKien, int PhienBan, DateTime ThoiDiemPhatSinh,
    Guid NhanVienId, string HanhDong, Guid[] NguoiNhanIds, string MaLienKet);
