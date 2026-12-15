using System.Text.Json.Serialization;
using HRM.Domain.Enums;

namespace HRM.Application.DTOs.PhanQuyen;

public sealed record MucTrinhDonResponse(Guid Id, string MaChucNang, string TenChucNang,
    Guid? ChucNangChaId, string? DuongDan, string? BieuTuong, int ThuTu);
public sealed record PhamViNhanSuResponse(bool ToanBo, Guid[] PhongBanIds);
public sealed record QuyenCuaToiResponse(IReadOnlyList<QuyenHieuLuc> Quyen,
    IReadOnlyList<MucTrinhDonResponse> TrinhDon, bool LaQuanTriPhanQuyen,
    Guid TaiKhoanId, PhamViNhanSuResponse PhamViNhanSu);
public sealed record VaiTroPhanQuyenResponse(Guid Id, string MaVaiTro, string TenVaiTro);
public sealed record HoatDongResponse(HoatDong Id, string MaHoatDong);
public sealed record ChucNangPhanQuyenResponse(MucTrinhDonResponse ChucNang, IReadOnlyList<HoatDongResponse> HoatDong);
public sealed record DanhMucPhanQuyenResponse(IReadOnlyList<VaiTroPhanQuyenResponse> VaiTro,
    IReadOnlyList<ChucNangPhanQuyenResponse> ChucNang);
public sealed record QuyenVaiTroResponse(Guid VaiTroId, IReadOnlyList<QuyenHieuLuc> Quyen);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CapNhatQuyenRequest(IReadOnlyList<QuyenHieuLuc>? Quyen);
