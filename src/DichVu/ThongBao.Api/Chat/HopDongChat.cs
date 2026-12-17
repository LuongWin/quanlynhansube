using NhanSuMoi.HopDong;

namespace ThongBao.Api.Chat;

public sealed record TaoChatRieng(Guid ReceiverId);
public sealed record TaoNhomChat(string TenNhom, Guid[] ThanhVienIds, string? MieuTa);
public sealed record ThemNguoiChat(Guid[] ThanhVienIds, bool XemLichSuCu = false);
public sealed record SuaNhomChat(string TenNhom, string? MieuTa);
public sealed record DoiVaiTroChat(VaiTroChat VaiTro);
public sealed record RoiNhomChat(Guid? NguoiKeNhiemId);
public sealed record GuiChat(Guid CuocTroChuyenId, string? NoiDung, string LoaiNoiDung = "text",
    Guid? TraLoiId = null, Guid? TepId = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] Guid[]? TepIds = null);
public sealed record SuaChat(string NoiDung);
public sealed record TrangThaiNhomChat(bool Bat);
public sealed record TinChatDto(Guid Id, Guid CuocTroChuyenId, Guid NguoiGuiId, string TenNguoiGui,
    string NoiDung, string LoaiNoiDung, DateTime ThoiGianGui, bool DaThuHoi, bool DaChinhSua,
    DateTime? NgayCapNhat, bool TuyenBoCuaToi, long ThuTu, Guid? TraLoiId,
    string? TrichDan, Guid? TepId, string? FileUrl, string? FileName, long? FileSize, string? MaYeuCau = null,
    TepTinChatResponse[]? TepDinhKem = null, BieuCamChatResponse[]? BieuCam = null, bool DaGhim = false,
    bool LaChuyenTiep = false, Guid? BinhChonId = null, Guid[]? CongViecIds = null);
public sealed record ThanhVienChatDto(Guid TaiKhoanId, string HoTen, VaiTroChat VaiTro, bool XemLichSuCu, long DaDocDen = 0);
public sealed record HoiThoaiChatDto(Guid Id, int LoaiCuocTroChuyen, string TenCuocTroChuyen,
    string? MieuTa, Guid? NguoiTaoId, Guid[] ThanhVienIds, ThanhVienChatDto[] ThanhVien,
    TinChatDto? TinNhanMoiNhat, int SoTinNhanChuaDoc, VaiTroChat VaiTroCuaToi,
    bool DaLuuTru, bool ChiQuanTriNhanTin, string PhienBan, long DaDocDen = 0,
    bool DaGhim = false, bool TatThongBao = false, bool ChuaDocThuCong = false, NhanChatResponse[]? Nhan = null);
public sealed record DanhSachHoiThoaiChatResponse(HoiThoaiChatDto[] DuLieu, bool ConTiep, int BoQuaTiep);
public sealed record DongBoTinChatResponse(TinChatDto[] DuLieu, string PhienBan, bool ConTiep, long? Sau, bool ConTinCu);
public sealed record ChatThayDoiEvent(Guid MaSuKien, Guid HoiThoaiId, Guid? TinNhanId, string HanhDong, Guid[] NguoiNhanIds);

public interface IDanhBaChatClient
{
    Task<XacNhanChatResponse> XacNhanAsync(Guid[] ids, CancellationToken ct);
    Task<TaiKhoanChatDto[]> TimAsync(string? q, CancellationToken ct);
}
