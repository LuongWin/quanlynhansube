using System;
using System.Threading.Tasks;
using HRM.Application.DTOs.ThongBao;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ ThongBaoChungController.
/// </summary>
namespace HRM.Api.Controllers
{
    [Route("api/thong-bao")]
    [ApiController]
    [Authorize]
    public class ThongBaoChungController : ControllerBase
    {
        private readonly IThongBaoChungService _thongBaoService;

        public ThongBaoChungController(IThongBaoChungService thongBaoService)
        {
            _thongBaoService = thongBaoService;
        }

        /// <summary>
        /// Lấy danh sách thông báo theo bộ lọc (Dự án, Phòng ban, Hệ thống)
        /// Hỗ trợ Query Parameters: ?duAnId=... hoặc ?phongBanId=...
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> LayDanhSachThongBaoTheoBoLoc(
            [FromQuery] Guid? duAnId, 
            [FromQuery] Guid? phongBanId, 
            [FromQuery] int trang = 1, 
            [FromQuery] int soLuong = 10)
        {
            try
            {
                var result = await _thongBaoService.LayDanhSachThongBaoTheoBoLocAsync(duAnId, phongBanId, trang, soLuong);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Đã xảy ra lỗi khi lấy danh sách thông báo.", error = ex.Message });
            }
        }

        /// <summary>
        /// Gửi thông báo đến danh sách người nhận (Tất cả, Phòng Ban, Dự Án, Cá Nhân)
        /// </summary>
        [HttpPost("gui-tin")]
        public async Task<IActionResult> GuiThongBao([FromBody] GuiThongBaoRequest request)
        {
            try
            {
                await _thongBaoService.GuiThongBaoAsync(request);
                return Ok(new { message = "Gửi thông báo thành công." });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (NotSupportedException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Đã xảy ra lỗi khi gửi thông báo.", error = ex.Message });
            }
        }

        /// <summary>
        /// Lấy lịch sử gửi thông báo (Các tin nhắn do chính người dùng gửi đi)
        /// </summary>
        [HttpGet("lich-su-gui")]
        public async Task<IActionResult> LayLichSuGuiThongBao([FromQuery] int trang = 1, [FromQuery] int soLuong = 10)
        {
            var result = await _thongBaoService.LayDanhSachLichSuGuiAsync(trang, soLuong);
            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách thông báo nhận được của người dùng hiện tại (Hộp thư đến)
        /// </summary>
        [HttpGet("cua-toi")]
        public async Task<IActionResult> LayDanhSachThongBaoCuaToi([FromQuery] int trang = 1, [FromQuery] int soLuong = 10)
        {
            var result = await _thongBaoService.LayDanhSachThongBaoCuaToiAsync(trang, soLuong);
            return Ok(result);
        }

        /// <summary>
        /// Lấy số lượng thông báo chưa đọc của người dùng hiện tại (để hiển thị Badge trên quả chuông)
        /// </summary>
        [HttpGet("so-luong-chua-doc")]
        public async Task<IActionResult> DemSoLuongChuaDoc()
        {
            var count = await _thongBaoService.DemSoLuongChuaDocAsync();
            return Ok(new { unreadCount = count });
        }

        /// <summary>
        /// Đánh dấu 1 thông báo cụ thể là đã đọc
        /// </summary>
        [HttpPut("{id}/da-doc")]
        public async Task<IActionResult> DanhDauDaDoc(Guid id)
        {
            var success = await _thongBaoService.DanhDauDaDocAsync(id);
            if (!success) return NotFound(new { message = "Không tìm thấy thông báo hoặc bạn không có quyền thao tác." });
            return Ok(new { message = "Đã đánh dấu thông báo là đã đọc." });
        }

        /// <summary>
        /// Đánh dấu tất cả thông báo của người dùng hiện tại là đã đọc
        /// </summary>
        [HttpPut("da-doc-tat-ca")]
        public async Task<IActionResult> DanhDauDaDocTatCa()
        {
            var count = await _thongBaoService.DanhDauDaDocTatCaAsync();
            return Ok(new { message = $"Đã đánh dấu {count} thông báo là đã đọc." });
        }
    }
}

