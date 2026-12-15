namespace NhanSuMoi.HopDong;

public enum PhamViQuyenDuAn
{
    Khong = 0,
    DuAnThamGiaHoacCongKhai = 1,
    PhongPhuTrach = 2,
    ToanBo = 3
}

public sealed record QuyenHeThongDuAnItem(
    Guid VaiTroId,
    string MaVaiTro,
    string MaChucNang,
    int HoatDong,
    PhamViQuyenDuAn PhamVi);

public sealed record TaiKhoanQuyenDuAnItem(
    Guid TaiKhoanId,
    Guid NhanVienId,
    bool HoatDong,
    bool LaAdminGoc,
    bool LaQuanTriHeThong,
    Guid[] VaiTroIds,
    Guid? PhongBanId,
    Guid[] PhongBanPhuTrachIds);

public sealed record SnapshotQuyenDuAnResponse(
    long PhienBan,
    DateTime ThoiDiem,
    TaiKhoanQuyenDuAnItem[] TaiKhoan,
    QuyenHeThongDuAnItem[] QuyenHeThong);

// Phát qua Outbox mỗi khi quyền hệ thống Dự án, tài khoản/vai trò hoặc trưởng phòng thay đổi.
public sealed record QuyenDuAnThayDoiEvent(
    Guid MaSuKien,
    int PhienBan,
    DateTime ThoiDiemPhatSinh,
    string LyDo,
    SnapshotQuyenDuAnResponse Snapshot);

public sealed record PhongBanNoiBoResponse(
    Guid Id,
    string MaPhongBan,
    string TenPhongBan,
    Guid? TruongPhongId);
