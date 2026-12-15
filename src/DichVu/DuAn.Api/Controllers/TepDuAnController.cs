using DuAn.Api.UngDung.Interfaces;
using Microsoft.AspNetCore.Mvc;
using TepTin.DungChung;

namespace DuAn.Api.Controllers;

[Route("api/du-an/{id:guid}/tep-dinh-kem")]
public sealed class TepDuAnController(IDuAnService dichVu, IKhoTepTin kho) : TepDinhKemController(kho)
{
    protected override string NhomTep => "du-an";

    protected override Task<QuyenTepDinhKemResponse> KiemTraQuyenAsync(Guid id, bool canGhi, CancellationToken huy) =>
        dichVu.KiemTraQuyenTepDuAnAsync(id, canGhi, huy);
}
