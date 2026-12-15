using DuAn.Api.Mien;
using DuAn.Api.UngDung;
using DuAn.Api.UngDung.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DuAn.Api.Controllers;

[ApiController, Authorize, Route("api/cong-viec")]
public sealed class CongViecController(IDuAnService dichVu) : ControllerBase
{
    [HttpGet("quan-ly")]
    public async Task<IActionResult> LayViecQuanLyAsync(
        CancellationToken huy,
        [FromQuery] Guid? duAnId = null,
        [FromQuery] Guid? giaiDoanId = null,
        [FromQuery] string? loaiCongViec = null,
        [FromQuery] TrangThaiViec? trangThai = null,
        [FromQuery] int trang = 1,
        [FromQuery] int soLuong = 10) =>
        Ok(await dichVu.LayViecQuanLyAsync(duAnId, giaiDoanId, loaiCongViec, trangThai, trang, soLuong, huy));

    [HttpPost("quan-ly/giao-viec")]
    public async Task<IActionResult> TaoCongViecQuanLyAsync(TaoCongViecQuanLyRequest yeuCau, CancellationToken huy) =>
        StatusCode(201, await dichVu.TaoCongViecQuanLyAsync(yeuCau, huy));

    [HttpPut("{id:guid}/chuyen-giai-doan")]
    public async Task<IActionResult> ChuyenGiaiDoanAsync(Guid id, ChuyenGiaiDoanRequest yeuCau, CancellationToken huy) =>
        Ok(await dichVu.ChuyenGiaiDoanAsync(id, yeuCau, huy));

    [HttpGet("ca-nhan")]
    public async Task<IActionResult> LayViecCaNhanAsync(
        CancellationToken huy,
        [FromQuery] Guid? duAnId = null,
        [FromQuery] Guid? giaiDoanId = null,
        [FromQuery] string? loaiCongViec = null,
        [FromQuery] TrangThaiViec? trangThai = null,
        [FromQuery] int trang = 1,
        [FromQuery] int soLuong = 10) =>
        Ok(await dichVu.LayViecCaNhanAsync(duAnId, giaiDoanId, loaiCongViec, trangThai, trang, soLuong, huy));

    [HttpPost("ca-nhan")]
    public async Task<IActionResult> TaoCongViecCaNhanAsync(TaoCongViecCaNhanRequest yeuCau, CancellationToken huy) =>
        StatusCode(201, await dichVu.TaoCongViecCaNhanAsync(yeuCau, huy));

    [HttpPost("{id:guid}/tu-hoan-tat")]
    public async Task<IActionResult> TuHoanTatAsync(Guid id, [FromBody] TuHoanTatRequest? yeuCau, CancellationToken huy) =>
        Ok(await dichVu.TuHoanTatAsync(id, yeuCau, huy));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> LayChiTietAsync(Guid id, CancellationToken huy) =>
        Ok(await dichVu.LayChiTietViecAsync(id, huy));

    [HttpPut("{id:guid}/trang-thai")]
    public async Task<IActionResult> CapNhatTrangThaiAsync(Guid id, CapNhatTrangThaiRequest yeuCau, CancellationToken huy) =>
        Ok(await dichVu.CapNhatTrangThaiAsync(id, yeuCau, huy));

    [HttpPost("{id:guid}/duyet-dong")]
    public async Task<IActionResult> DuyetDongAsync(Guid id, DuyetVaDongTaskRequest yeuCau, CancellationToken huy) =>
        Ok(await dichVu.DuyetDongAsync(id, yeuCau, huy));
}
