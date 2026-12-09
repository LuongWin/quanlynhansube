using System;
using System.Threading.Tasks;
using HRM.Application.Constants;
using HRM.Application.DTOs.ChucVu;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ ChucVuController.
/// </summary>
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

        /// <summary>
        /// Lấy danh sách chức vụ có phân trang và tìm kiếm theo từ khóa
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> LayDanhSach([FromQuery] int trang = 1, [FromQuery] int soLuong = 100, [FromQuery] string? tuKhoa = null)
        {
            var result = await _chucVuService.LayDanhSachChucVuAsync(trang, soLuong, tuKhoa);
            return Ok(result);
        }

        /// <summary>
        /// Lấy thông tin chi tiết chức vụ theo ID
        /// </summary>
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

        /// <summary>
        /// Tạo mới chức vụ (Yêu cầu quyền Admin hoặc Giám đốc)
        /// </summary>
        [HttpPost]
        [Authorize(Roles = RoleConstants.ALL_ADMIN)]
        public async Task<IActionResult> TaoMoi([FromBody] TaoChucVuRequest request)
        {
            var result = await _chucVuService.TaoChucVuAsync(request);
            return CreatedAtAction(nameof(LayTheoId), new { id = result.Id }, result);
        }

        /// <summary>
        /// Cập nhật thông tin chức vụ (Yêu cầu quyền Admin hoặc Giám đốc)
        /// </summary>
        [HttpPut("{id:guid}")]
        [Authorize(Roles = RoleConstants.ALL_ADMIN)]
        public async Task<IActionResult> CapNhat(Guid id, [FromBody] CapNhatChucVuRequest request)
        {
            var result = await _chucVuService.CapNhatChucVuAsync(id, request);
            return Ok(result);
        }

        /// <summary>
        /// Xóa chức vụ (Kiểm tra ràng buộc nhân viên giữ chức vụ)
        /// </summary>
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = RoleConstants.ALL_ADMIN)]
        public async Task<IActionResult> Xoa(Guid id)
        {
            await _chucVuService.XoaChucVuAsync(id);
            return Ok(new { message = "Xóa chức vụ thành công." });
        }
    }
}

