using Microsoft.AspNetCore.Mvc;
using ThongBao.Api.UngDung.Interfaces;
using TepTin.DungChung;

namespace ThongBao.Api.Controllers;

[Route("api/thong-bao/{id:guid}/tep-dinh-kem")]
public sealed class TepThongBaoController(IThongBaoService dichVu, IKhoTepTin kho) : TepDinhKemController(kho)
{
    protected override string NhomTep => "thong-bao";

    protected override Task<QuyenTepDinhKemResponse> KiemTraQuyenAsync(Guid id, bool canGhi, CancellationToken huy) =>
        dichVu.KiemTraQuyenTepAsync(id, canGhi, huy);
}
