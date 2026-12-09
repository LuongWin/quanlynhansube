using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using HRM.Application.Constants;
using HRM.Application.Interfaces.Services;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ SaoLuuController.
/// </summary>
namespace HRM.Api.Controllers
{
    /// <summary>
    /// API Quản lý Sao lưu và Phục hồi cơ sở dữ liệu (Dành riêng cho Quản trị viên)
    /// </summary>
    [ApiController]
    [Route("api/sao-luu")]
    [Authorize(Roles = $"{RoleConstants.ADMIN},{RoleConstants.DIRECTOR}")]
    public class SaoLuuController : ControllerBase
    {
        private readonly ISaoLuuService _saoLuuService;
        private readonly ILogger<SaoLuuController> _logger;

        public SaoLuuController(
            ISaoLuuService saoLuuService,
            ILogger<SaoLuuController> logger)
        {
            _saoLuuService = saoLuuService;
            _logger = logger;
        }

        /// <summary>
        /// Tạo bản sao lưu CSDL ngay lập tức (Sao lưu thủ công)
        /// </summary>
        [HttpPost("tao-ban-sao-luu")]
        public async Task<IActionResult> TaoBanSaoLuu([FromQuery] string? ghiChu = null)
        {
            try
            {
                var ketQua = await _saoLuuService.TaoBanSaoLuuAsync(laTuDong: false, ghiChu);
                if (!ketQua.ThanhCong)
                {
                    return BadRequest(new { message = ketQua.ThongDiep });
                }

                return Ok(ketQua);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi kích hoạt sao lưu thủ công: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Lấy danh sách toàn bộ các bản sao lưu đã có
        /// </summary>
        [HttpGet("danh-sach")]
        public async Task<IActionResult> LayDanhSach()
        {
            try
            {
                var danhSach = await _saoLuuService.LayDanhSachBanSaoLuuAsync();
                return Ok(danhSach);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách sao lưu: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Tải file sao lưu (.bak) về máy tính
        /// </summary>
        [HttpGet("tai-ve/{tenFile}")]
        public async Task<IActionResult> TaiVe(string tenFile)
        {
            try
            {
                var ketQua = await _saoLuuService.TaiBanSaoLuuAsync(tenFile);
                if (ketQua == null)
                {
                    return NotFound(new { message = $"Không tìm thấy file sao lưu '{tenFile}'" });
                }

                return File(ketQua.Value.DuLieu, "application/octet-stream", ketQua.Value.TenFile);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải file sao lưu: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Xóa một file sao lưu khỏi hệ thống
        /// </summary>
        [HttpDelete("{tenFile}")]
        public async Task<IActionResult> Xoa(string tenFile)
        {
            try
            {
                var thanhCong = await _saoLuuService.XoaBanSaoLuuAsync(tenFile);
                if (!thanhCong)
                {
                    return BadRequest(new { message = $"Không thể xóa file sao lưu '{tenFile}'" });
                }

                return Ok(new { message = "Đã xóa bản sao lưu thành công." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa file sao lưu: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}

