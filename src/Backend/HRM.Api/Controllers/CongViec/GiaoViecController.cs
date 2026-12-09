using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.DTOs.GiaoViec;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ GiaoViecController.
/// </summary>
namespace HRM.Api.Controllers
{
    [ApiController]
    [Route("api/giaoviec")]
    [Authorize]
    public class GiaoViecController : ControllerBase
    {
        private readonly IGiaoViecService _giaoViecService;

        public GiaoViecController(IGiaoViecService giaoViecService)
        {
            _giaoViecService = giaoViecService;
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: GetCurrentNhanVienId
        /// </summary>
        private Guid GetCurrentNhanVienId()
        {
            var nhanVienId = User.FindFirst("NhanVienId")?.Value ?? Guid.Empty.ToString();
            return Guid.Parse(nhanVienId);
        }

        /// <summary>
        /// Tạo task mới cho dự án (chỉ PM mới có thể giao)
        /// </summary>
        [HttpPost("tao-giao-viec/{duAnId}")]
        public async Task<IActionResult> TaoGiaoViec(Guid duAnId, [FromBody] TaoGiaoViecRequest request)
        {
            try
            {
                var nhanVienId = GetCurrentNhanVienId();
                var result = await _giaoViecService.TaoGiaoViecAsync(duAnId, nhanVienId, request);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Có lỗi xảy ra khi tạo task.",
                    detail = ex.Message
                });
            }
        }

        /// <summary>
        /// Lấy danh sách task của tôi (người nhận)
        /// </summary>
        [HttpGet("danh-sach-cua-toi")]
        public async Task<IActionResult> LayDanhSachCuaToi([FromQuery] int trang = 1, [FromQuery] int soLuong = 10)
        {
            try
            {
                var nhanVienId = GetCurrentNhanVienId();
                var result = await _giaoViecService.LayDanhSachGiaoViecCuaToiAsync(nhanVienId, trang, soLuong);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Có lỗi xảy ra.", detail = ex.Message });
            }
        }

        /// <summary>
        /// Lấy danh sách task của dự án (cho PM xem)
        /// </summary>
        [HttpGet("danh-sach-du-an/{duAnId}")]
        public async Task<IActionResult> LayDanhSachDuAn(Guid duAnId, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10)
        {
            try
            {
                var result = await _giaoViecService.LayDanhSachGiaoViecDuAnAsync(duAnId, trang, soLuong);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Có lỗi xảy ra.", detail = ex.Message });
            }
        }

        /// <summary>
        /// Lấy chi tiết 1 Task cụ thể kèm nội dung Báo cáo kết quả công việc đã giải nén (On-Demand Fetching)
        /// </summary>
        [HttpGet("{giaoViecId}/chi-tiet")]
        public async Task<IActionResult> LayChiTietTask(Guid giaoViecId)
        {
            try
            {
                var result = await _giaoViecService.LayChiTietGiaoViecAsync(giaoViecId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Có lỗi xảy ra khi lấy chi tiết task.", detail = ex.Message });
            }
        }

        /// <summary>
        /// Thay đổi trạng thái task (ChuaNhan -> DangLam -> DanhGia -> HoanThanh)
        /// </summary>
        [HttpPut("cap-nhat-trang-thai/{giaoViecId}")]
        public async Task<IActionResult> CapNhatTrangThai(Guid giaoViecId, [FromBody] CapNhatTrangThaiRequest request)
        {
            try
            {
                var nhanVienId = GetCurrentNhanVienId();
                var result = await _giaoViecService.CapNhatTrangThaiAsync(giaoViecId, nhanVienId, request);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Có lỗi xảy ra.", detail = ex.Message });
            }
        }

        /// <summary>
        /// PM duyệt và đóng task (chỉ PM mới có thể)
        /// </summary>
        [HttpPost("duyet-va-dong-task/{giaoViecId}")]
        public async Task<IActionResult> DuyetVaDongTask(Guid giaoViecId, [FromBody] DuyetVaDongTaskRequest request)
        {
            try
            {
                var pmId = GetCurrentNhanVienId();
                var result = await _giaoViecService.DuyetVaDongTaskAsync(giaoViecId, pmId, request);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Có lỗi xảy ra.", detail = ex.Message });
            }
        }
    }
}

