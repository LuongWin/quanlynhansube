using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using HRM.Application.Constants;
using HRM.Application.Interfaces.Services;

namespace HRM.Api.Controllers
{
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

