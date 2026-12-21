namespace NhanSuMoi.HopDong;

public sealed record NhanSuDuAnResponse(Guid Id, string MaNhanVien, string HoTen, string TenChucVu, string TenPhongBan, string? AnhDaiDien);
public sealed record TimNhanSuDuAnRequest(string? TuKhoa, int Trang, int SoLuong, Guid[] LoaiTruIds);
public sealed record TimNhanSuDuAnResponse(int TongSoDong, int TrangHienTai, int SoDongTrenTrang, int TongSoTrang, NhanSuDuAnResponse[] DanhSach);
public sealed record DuAnThayDoiEvent(Guid MaSuKien, int PhienBan, DateTime ThoiDiemPhatSinh, Guid DuAnId,
    Guid? GiaoViecId, string HanhDong, Guid NguoiThucHienId, Guid[] NguoiNhanIds, string TrangThai, string MaLienKet,
    string? TenDuAn = null, string? TenCongViec = null);
