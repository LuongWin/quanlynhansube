using System;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace HRM.Api.Controllers
{
    [ApiController]
    [Route("api/thong-ke")]
    [Authorize]
    public class ThongKeController : ControllerBase
    {
        private readonly IThongKeService _thongKeService;
        private readonly ILogger<ThongKeController> _logger;

        public ThongKeController(IThongKeService thongKeService, ILogger<ThongKeController> logger)
        {
            _thongKeService = thongKeService;
            _logger = logger;
        }

        /// <returns>Dữ liệu chỉ số thống kê tổng quan</returns>
        [HttpGet("tong-quan")]
        public async Task<IActionResult> LayThongKeTongQuan()
        {
            try
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var taiKhoanId))
                {
                    return BadRequest(new { message = "Không xác định được danh tính người dùng" });
                }

                var thongKe = await _thongKeService.LayThongKeTongQuanAsync(taiKhoanId);
                return Ok(thongKe);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thông tin thống kê tổng quan: {Message}", ex.Message);
                return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu thống kê tổng quan: " + ex.Message });
            }
        }

        [HttpGet("lich-bieu-su-kien")]
        public async Task<IActionResult> LayLichBieuVaSuKien()
        {
            try
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var taiKhoanId))
                {
                    return BadRequest(new { message = "Không xác định được danh tính người dùng" });
                }

                var data = await _thongKeService.LayLichBieuVaSuKienAsync(taiKhoanId);
                return Ok(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy dữ liệu lịch biểu & sự kiện: {Message}", ex.Message);
                return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu lịch biểu: " + ex.Message });
            }
        }
    }
}
