namespace NhanSuMoi.HopDong;

/// <summary>Thông tin công việc tối thiểu được Nhân sự xác nhận cho Dự án.</summary>
public sealed record NhanSuDuAnResponse(Guid Id, string MaNhanVien, string HoTen, string TenChucVu, string TenPhongBan, string? AnhDaiDien);
/// <summary>Tra cứu nhân viên đang hoạt động, có loại trừ thành viên đã tham gia.</summary>
public sealed record TimNhanSuDuAnRequest(string? TuKhoa, int Trang, int SoLuong, Guid[] LoaiTruIds);
/// <summary>Kết quả tra cứu phân trang, không mang dữ liệu tài khoản hoặc lương.</summary>
public sealed record TimNhanSuDuAnResponse(int TongSoDong, int TrangHienTai, int SoDongTrenTrang, int TongSoTrang, NhanSuDuAnResponse[] DanhSach);
/// <summary>Sự kiện dự án/công việc cho service Thông báo; không chứa nội dung báo cáo hay thông tin đăng nhập.</summary>
public sealed record DuAnThayDoiEvent(Guid MaSuKien, int PhienBan, DateTime ThoiDiemPhatSinh, Guid DuAnId,
    Guid? GiaoViecId, string HanhDong, Guid NguoiThucHienId, Guid[] NguoiNhanIds, string TrangThai, string MaLienKet);
