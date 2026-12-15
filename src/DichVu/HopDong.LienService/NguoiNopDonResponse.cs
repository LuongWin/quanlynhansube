namespace NhanSuMoi.HopDong;

public sealed record NguoiNopDonResponse(Guid NhanVienId, Guid TaiKhoanId, string MaNhanVien,
    string HoTen, string TenPhongBan, string? TenChucVu, bool LaQuanLy,
    Guid NguoiDuyetId, Guid TaiKhoanIdNguoiDuyet, string TenNguoiDuyet);
