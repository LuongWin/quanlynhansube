using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NghiPhep.Api.UngDung;
using NghiPhep.Api.UngDung.Interfaces;
using TepTin.DungChung;

namespace NghiPhep.Api.Controllers;

[Route("api/don-tu/{id:guid}/tep-dinh-kem")]
public sealed class TepDonTuController(IDonTuService dichVu, IKhoTepTin kho) : TepDinhKemController(kho)
{
    protected override string NhomTep => "don-tu";

    protected override Task<QuyenTepDinhKemResponse> KiemTraQuyenAsync(Guid id, bool canGhi, CancellationToken huy)
    {
        if (!Guid.TryParse(User.FindFirstValue("NhanVienId"), out var nhanVienId) || nhanVienId == Guid.Empty)
            throw new LoiNghiepVuException(403, "Tài khoản chưa gắn hồ sơ nhân viên.");
        return dichVu.KiemTraQuyenTepAsync(id, nhanVienId, User.IsInRole("ADMIN") || User.IsInRole("DIRECTOR"), canGhi, huy);
    }
}
