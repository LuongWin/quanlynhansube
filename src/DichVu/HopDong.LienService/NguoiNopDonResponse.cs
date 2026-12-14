namespace NhanSuMoi.HopDong;

/// <summary>Thông tin tối thiểu xác nhận người nộp và người duyệt, không chuyển hồ sơ nhạy cảm.</summary>
public sealed record NguoiNopDonResponse(Guid NhanVienId, Guid TaiKhoanId, string MaNhanVien,
    string HoTen, string TenPhongBan, string? TenChucVu, bool LaQuanLy,
    Guid NguoiDuyetId, Guid TaiKhoanIdNguoiDuyet, string TenNguoiDuyet);
