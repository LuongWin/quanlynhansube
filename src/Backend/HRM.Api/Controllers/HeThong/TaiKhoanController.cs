using System;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.Constants;
using HRM.Application.DTOs.TaiKhoan;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ TaiKhoanController.
/// </summary>
namespace HRM.Api.Controllers
{
    [Route("api/tai-khoan")]
    [ApiController]
    [Authorize]  // Require authentication, but no role at class level
    public class TaiKhoanController : ControllerBase
    {
        private readonly ITaiKhoanService _taiKhoanService;

        public TaiKhoanController(ITaiKhoanService taiKhoanService)
        {
            _taiKhoanService = taiKhoanService;
        }

        /// <summary>
        /// Tạo tài khoản mới
        /// </summary>
        [HttpPost("tao-moi")]
        [Authorize(Roles = RoleConstants.ADMIN)]  // CHỈ DÀNH CHO ADMIN
        public async Task<IActionResult> TaoTaiKhoan([FromBody] TaoTaiKhoanRequest request)
        {
            var currentUserRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var response = await _taiKhoanService.TaoTaiKhoanAsync(request, currentUserRole);
            
            return CreatedAtAction(nameof(LayChiTietTaiKhoan), new { id = response.Id }, response);
        }

        /// <summary>
        /// Lấy danh sách tất cả tài khoản
        /// </summary>
        [HttpGet("danh-sach")]
        [Authorize(Roles = RoleConstants.ADMIN)]  // CHỈ DÀNH CHO ADMIN
        public async Task<IActionResult> LayDanhSachTaiKhoan()
        {
            var result = await _taiKhoanService.LayDanhSachTaiKhoanAsync();
            return Ok(result);
        }

        /// <summary>
        /// Lấy chi tiết tài khoản theo ID
        /// </summary>
        [HttpGet("{id}")]
        [Authorize(Roles = RoleConstants.ADMIN)]  // CHỈ DÀNH CHO ADMIN - prevent data leakage
        public async Task<IActionResult> LayChiTietTaiKhoan(Guid id)
        {
            var result = await _taiKhoanService.LayChiTietTaiKhoanAsync(id);
            return Ok(result);
        }

        /// <summary>
        /// Sửa thông tin tài khoản
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Roles = RoleConstants.ADMIN)]  // CHỈ DÀNH CHO ADMIN
        public async Task<IActionResult> SuaTaiKhoan(Guid id, [FromBody] SuaTaiKhoanRequest request)
        {
            var currentUserRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var result = await _taiKhoanService.SuaTaiKhoanAsync(id, request, currentUserRole);
            return Ok(result);
        }

        /// <summary>
        /// Xóa tài khoản (soft delete)
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = RoleConstants.ADMIN)]  // CHỈ DÀNH CHO ADMIN
        public async Task<IActionResult> XoaTaiKhoan(Guid id)
        {
            var currentUserRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var result = await _taiKhoanService.XoaTaiKhoanAsync(id, currentUserRole);
            return Ok(result);
        }

        /// <summary>
        /// Đổi mật khẩu (người dùng đăng nhập đổi mật khẩu của chính mình)
        /// </summary>
        [HttpPost("{id}/doi-mat-khau")]
        [Authorize]
        public async Task<IActionResult> DoiMatKhau(Guid id, [FromBody] DoiMatKhauRequest request)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (currentUserId == null || !Guid.TryParse(currentUserId, out var userId))
            {
                return Unauthorized("Không thể xác định người dùng hiện tại.");
            }

            // Người dùng chỉ được đổi mật khẩu của chính mình
            if (userId != id)
            {
                var currentUserRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
                bool isAdmin = currentUserRole.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                              currentUserRole.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) ||
                              currentUserRole.Equals("Quản trị viên", StringComparison.OrdinalIgnoreCase);
                if (!isAdmin)
                {
                    return Forbid("Bạn chỉ có thể đổi mật khẩu của chính mình.");
                }
            }

            var result = await _taiKhoanService.DoiMatKhauAsync(id, request);
            return Ok(result);
        }

        /// <summary>
        /// Reset mật khẩu (Admin/HR reset cho tài khoản khác)
        /// </summary>
        [HttpPost("{id}/reset-mat-khau")]
        [Authorize(Roles = $"{RoleConstants.ADMIN},{RoleConstants.DIRECTOR}")]  // CHỈ DÀNH CHO ADMIN VÀ DIRECTOR
        public async Task<IActionResult> ResetMatKhau(Guid id, [FromBody] string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            {
                return BadRequest("Mật khẩu mới phải dài ít nhất 6 ký tự.");
            }

            var currentUserRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var result = await _taiKhoanService.ResetMatKhauAsync(id, newPassword, currentUserRole);
            return Ok(result);
        }
    }
}


