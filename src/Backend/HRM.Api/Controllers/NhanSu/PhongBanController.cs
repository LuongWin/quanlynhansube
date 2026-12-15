using System;
using System.Threading.Tasks;
using HRM.Application.Constants;
using HRM.Application.DTOs.PhongBan;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers
{
    [Route("api/phong-ban")]
    [ApiController]
    [Authorize]
    public class PhongBanController : ControllerBase
    {
        private readonly IPhongBanService _phongBanService;

        public PhongBanController(IPhongBanService phongBanService)
        {
            _phongBanService = phongBanService;
        }

        [HttpGet]
        public async Task<IActionResult> LayDanhSach([FromQuery] int trang = 1, [FromQuery] int soLuong = 10, [FromQuery] string? tuKhoa = null)
        {
            var result = await _phongBanService.LayDanhSachPhongBanAsync(trang, soLuong, tuKhoa);
            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> LayTheoId(Guid id)
        {
            var result = await _phongBanService.LayPhongBanTheoIdAsync(id);
            if (result == null)
            {
                return NotFound(new { message = $"Không tìm thấy phòng ban với ID: {id}" });
            }
            return Ok(result);
        }

        [HttpGet("{id:guid}/nhan-vien")]
        public async Task<IActionResult> LayDanhSachNhanVien(Guid id, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10, [FromQuery] string? tuKhoa = null)
        {
            try
            {
                var result = await _phongBanService.LayDanhSachNhanVienCuaPhongBanAsync(id, trang, soLuong, tuKhoa);
                return Ok(result);
            }
            catch (System.Collections.Generic.KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Roles = RoleConstants.ALL_ADMIN)]
        public async Task<IActionResult> TaoMoi([FromBody] TaoPhongBanRequest request)
        {
            var result = await _phongBanService.TaoPhongBanAsync(request);
            return CreatedAtAction(nameof(LayTheoId), new { id = result.Id }, result);
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = RoleConstants.ALL_ADMIN)]
        public async Task<IActionResult> CapNhat(Guid id, [FromBody] CapNhatPhongBanRequest request)
        {
            var result = await _phongBanService.CapNhatPhongBanAsync(id, request);
            return Ok(result);
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = RoleConstants.ALL_ADMIN)]
        public async Task<IActionResult> Xoa(Guid id)
        {
            await _phongBanService.XoaPhongBanAsync(id);
            return Ok(new { message = "Xóa phòng ban thành công." });
        }

    }
}

