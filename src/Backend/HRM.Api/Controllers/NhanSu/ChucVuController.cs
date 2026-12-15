using System;
using System.Threading.Tasks;
using HRM.Application.Constants;
using HRM.Application.DTOs.ChucVu;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers
{
    [Route("api/chuc-vu")]
    [ApiController]
    [Authorize]
    public class ChucVuController : ControllerBase
    {
        private readonly IChucVuService _chucVuService;

        public ChucVuController(IChucVuService chucVuService)
        {
            _chucVuService = chucVuService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> LayDanhSach([FromQuery] int trang = 1, [FromQuery] int soLuong = 100, [FromQuery] string? tuKhoa = null)
        {
            var result = await _chucVuService.LayDanhSachChucVuAsync(trang, soLuong, tuKhoa);
            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> LayTheoId(Guid id)
        {
            var result = await _chucVuService.LayChucVuTheoIdAsync(id);
            if (result == null)
            {
                return NotFound(new { message = $"Không tìm thấy chức vụ với ID: {id}" });
            }
            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = RoleConstants.ALL_ADMIN)]
        public async Task<IActionResult> TaoMoi([FromBody] TaoChucVuRequest request)
        {
            var result = await _chucVuService.TaoChucVuAsync(request);
            return CreatedAtAction(nameof(LayTheoId), new { id = result.Id }, result);
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = RoleConstants.ALL_ADMIN)]
        public async Task<IActionResult> CapNhat(Guid id, [FromBody] CapNhatChucVuRequest request)
        {
            var result = await _chucVuService.CapNhatChucVuAsync(id, request);
            return Ok(result);
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = RoleConstants.ALL_ADMIN)]
        public async Task<IActionResult> Xoa(Guid id)
        {
            await _chucVuService.XoaChucVuAsync(id);
            return Ok(new { message = "Xóa chức vụ thành công." });
        }
    }
}

