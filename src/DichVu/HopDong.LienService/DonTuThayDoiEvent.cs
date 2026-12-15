namespace NhanSuMoi.HopDong;

// Hợp đồng sự kiện nghỉ phép phiên bản 1; consumer dùng MaSuKien để chống xử lý trùng.
public sealed record DonTuThayDoiEvent(Guid MaSuKien, int PhienBan, DateTime ThoiDiemPhatSinh,
    Guid DonTuId, string HanhDong, Guid NhanVienId, Guid NguoiDuyetId,
    Guid NguoiThucHienId, Guid[] NguoiNhanIds, string TrangThai, string MaLienKet);
