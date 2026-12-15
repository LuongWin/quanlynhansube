using DuAn.Api.UngDung.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DuAn.Api.UngDung;
namespace DuAn.Api.Controllers;

[ApiController, Authorize, Route("api/du-an")]
public sealed class DuAnController(IDuAnService dichVu) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> LayDanhSachAsync(CancellationToken huy) => Ok(await dichVu.LayDanhSachAsync(huy));
    [HttpGet("{id:guid}")] public async Task<IActionResult> LayChiTietAsync(Guid id, CancellationToken huy) => Ok(await dichVu.LayChiTietAsync(id, huy));
    [HttpPost] public async Task<IActionResult> TaoAsync(TaoDuAnRequest yeuCau, CancellationToken huy) => StatusCode(201, await dichVu.TaoAsync(yeuCau, huy));
    [HttpPut("{id:guid}")] public async Task<IActionResult> CapNhatAsync(Guid id, CapNhatDuAnRequest yeuCau, CancellationToken huy) => Ok(await dichVu.CapNhatAsync(id, yeuCau, huy));
    [HttpDelete("{id:guid}")] public async Task<IActionResult> XoaAsync(Guid id, CancellationToken huy) { await dichVu.XoaAsync(id, huy); return NoContent(); }
    [HttpGet("{id:guid}/thanh-vien")] public async Task<IActionResult> LayThanhVienAsync(Guid id, CancellationToken huy) => Ok(await dichVu.LayThanhVienAsync(id, huy));
    [HttpPost("{id:guid}/thanh-vien")] public async Task<IActionResult> ThemThanhVienAsync(Guid id, ThemThanhVienRequest yeuCau, CancellationToken huy) { await dichVu.ThemThanhVienAsync(id, yeuCau, huy); return Ok(new { message = "Đã thêm thành viên." }); }
    [HttpDelete("{id:guid}/thanh-vien/{nhanVienId:guid}")] public async Task<IActionResult> XoaThanhVienAsync(Guid id, Guid nhanVienId, CancellationToken huy) { await dichVu.XoaThanhVienAsync(id, nhanVienId, huy); return NoContent(); }
    [HttpPatch("{id:guid}/thanh-vien/{nhanVienId:guid}/vai-tro")] public async Task<IActionResult> DoiVaiTroAsync(Guid id, Guid nhanVienId, CapNhatVaiTroRequest yeuCau, CancellationToken huy) { await dichVu.DoiVaiTroAsync(id, nhanVienId, yeuCau, huy); return Ok(new { message = "Đã đổi vai trò." }); }
    [HttpGet("{id:guid}/nhan-vien-co-the-them")] public async Task<IActionResult> TimNhanVienAsync(Guid id, [FromQuery(Name = "search")] string? tuKhoa, CancellationToken huy, [FromQuery(Name = "page")] int trang = 1, [FromQuery(Name = "pageSize")] int soLuong = 20) => Ok(await dichVu.TimNhanVienAsync(id, tuKhoa, trang, soLuong, huy));
    [HttpGet("{id:guid}/lich-su")] public async Task<IActionResult> LayLichSuAsync(Guid id, CancellationToken huy) => Ok(await dichVu.LayLichSuAsync(id, huy));
}

[ApiController, Authorize, Route("api/giaoviec")]
public sealed class GiaoViecController(IDuAnService dichVu) : ControllerBase
{
    [HttpPost("tao-giao-viec/{duAnId:guid}")] public async Task<IActionResult> TaoAsync(Guid duAnId, TaoGiaoViecRequest yeuCau, CancellationToken huy) => Ok(await dichVu.TaoGiaoViecAsync(duAnId, yeuCau, huy));
    [HttpGet("danh-sach-cua-toi")] public async Task<IActionResult> LayCuaToiAsync(CancellationToken huy, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10) => Ok(await dichVu.LayViecCuaToiAsync(trang, soLuong, huy));
    [HttpGet("danh-sach-du-an/{duAnId:guid}")] public async Task<IActionResult> LayDuAnAsync(Guid duAnId, CancellationToken huy, [FromQuery] Guid? giaiDoanId = null, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10) => Ok(await dichVu.LayViecDuAnAsync(duAnId, giaiDoanId, trang, soLuong, huy));
    [HttpGet("{id:guid}/chi-tiet")] public async Task<IActionResult> LayChiTietAsync(Guid id, CancellationToken huy) => Ok(await dichVu.LayChiTietViecAsync(id, huy));
    [HttpPut("cap-nhat-trang-thai/{id:guid}")] public async Task<IActionResult> DoiTrangThaiAsync(Guid id, CapNhatTrangThaiRequest yeuCau, CancellationToken huy) => Ok(await dichVu.CapNhatTrangThaiAsync(id, yeuCau, huy));
    [HttpPost("duyet-va-dong-task/{id:guid}")] public async Task<IActionResult> DuyetDongAsync(Guid id, DuyetVaDongTaskRequest yeuCau, CancellationToken huy) => Ok(await dichVu.DuyetDongAsync(id, yeuCau, huy));
}
