using System.Text.Json.Serialization;
using HRM.Domain.Enums;
using NhanSuMoi.HopDong;

namespace HRM.Application.DTOs.PhanQuyen;

public sealed record QuyenDuAnItemDto(
    string MaChucNang,
    HoatDong HoatDong,
    PhamViQuyenDuAn PhamVi);

public sealed record MucTrinhDonCongViecResponse(
    MucTrinhDonResponse Cha,
    IReadOnlyList<MucTrinhDonResponse> Con);

public sealed record QuyenDuAnCuaToiResponse(
    IReadOnlyList<QuyenDuAnItemDto> Quyen,
    IReadOnlyList<MucTrinhDonResponse> TrinhDonDuAn,
    MucTrinhDonCongViecResponse? TrinhDonCongViec,
    bool LaAdminGoc,
    bool LaQuanTriPhanQuyen,
    Guid TaiKhoanId,
    Guid[] PhongBanPhuTrachIds);

public sealed record DanhMucPhanQuyenDuAnResponse(
    IReadOnlyList<VaiTroPhanQuyenResponse> VaiTro,
    IReadOnlyList<ChucNangPhanQuyenResponse> ChucNang,
    IReadOnlyList<PhamViOptionResponse> PhamVi);

public sealed record PhamViOptionResponse(PhamViQuyenDuAn Id, string MaPhamVi);

public sealed record QuyenVaiTroDuAnResponse(Guid VaiTroId, IReadOnlyList<QuyenDuAnItemDto> Quyen);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CapNhatQuyenDuAnRequest(IReadOnlyList<QuyenDuAnItemDto>? Quyen);
