using HRM.Api.BaoMat;
using HRM.Application.DTOs.PhanQuyen;
using HRM.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers;

[ApiController, Route("api/phan-quyen/du-an")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PhanQuyenDuAnController(QuanLyQuyenDuAnService dichVu) : ControllerBase
{
    [HttpGet("cua-toi"), Authorize(Policy = YeuCauTaiKhoan.DANG_HOAT_DONG)]
    public async Task<QuyenDuAnCuaToiResponse> LayQuyenCuaToiAsync(CancellationToken huy) =>
        await dichVu.LayQuyenCuaToiAsync(huy);

    [HttpGet("danh-muc"), Authorize(Policy = YeuCauTaiKhoan.QUAN_TRI_QUYEN)]
    public async Task<DanhMucPhanQuyenDuAnResponse> LayDanhMucAsync(CancellationToken huy) =>
        await dichVu.LayDanhMucAsync(huy);

    [HttpGet("vai-tro/{id:guid}"), Authorize(Policy = YeuCauTaiKhoan.QUAN_TRI_QUYEN)]
    public async Task<QuyenVaiTroDuAnResponse> LayQuyenVaiTroAsync(Guid id, CancellationToken huy)
    {
        var (maTran, phienBan) = await dichVu.LayQuyenVaiTroAsync(id, huy);
        Response.Headers.ETag = phienBan;
        return maTran;
    }

    [HttpPut("vai-tro/{id:guid}"), Authorize(Policy = YeuCauTaiKhoan.QUAN_TRI_QUYEN)]
    public async Task<QuyenVaiTroDuAnResponse> CapNhatQuyenAsync(
        Guid id, [FromBody] CapNhatQuyenDuAnRequest yeuCau, CancellationToken huy)
    {
        var (maTran, phienBan) = await dichVu.CapNhatQuyenAsync(id, yeuCau, Request.Headers.IfMatch.ToString(), huy);
        Response.Headers.ETag = phienBan;
        return maTran;
    }
}
