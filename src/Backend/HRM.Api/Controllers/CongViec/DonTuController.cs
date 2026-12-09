using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HRM.Application.DTOs.DonTu;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ DonTuController.
/// </summary>
namespace HRM.Api.Controllers
{
    [Route("api/don-tu")]
    [ApiController]
    [Authorize]
    public class DonTuController : ControllerBase
    {
        private readonly IDonTuService _donTuService;
        private readonly IDonViCongViec _donViCongViec;

        public DonTuController(IDonTuService donTuService, IDonViCongViec donViCongViec)
        {
            _donTuService = donTuService;
            _donViCongViec = donViCongViec;
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: GetCurrentNhanVienIdAsync
        /// </summary>
        private async Task<Guid> GetCurrentNhanVienIdAsync()
        {
            var nhanVienIdStr = User.FindFirst("NhanVienId")?.Value;
            if (!string.IsNullOrEmpty(nhanVienIdStr) && Guid.TryParse(nhanVienIdStr, out var nvId))
            {
                return nvId;
            }

            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userIdStr) && Guid.TryParse(userIdStr, out var taiKhoanId))
            {
                var nvList = await _donViCongViec.Repository<NhanVien>().GetAsync(nv => nv.TaiKhoanId == taiKhoanId && !nv.DaXoa);
                var nv = nvList.FirstOrDefault();
                if (nv != null) return nv.Id;
            }

            throw new UnauthorizedAccessException("Tài khoản chưa được liên kết với nhân viên nào.");
        }

        /// <summary>
        /// API thêm mới dữ liệu: TaoDonTu
        /// </summary>
        [HttpPost("tao-moi")]
        public async Task<IActionResult> TaoDonTu([FromBody] TaoDonTuRequest request)
        {
            var nhanVienId = await GetCurrentNhanVienIdAsync();
            var result = await _donTuService.TaoDonTuAsync(nhanVienId, request);
            return Ok(result);
        }

        /// <summary>
        /// API lấy dữ liệu: LayDanhSachCuaToi
        /// </summary>
        [HttpGet("cua-toi")]
        public async Task<IActionResult> LayDanhSachCuaToi([FromQuery] int trang = 1, [FromQuery] int soLuong = 10)
        {
            var nhanVienId = await GetCurrentNhanVienIdAsync();
            var result = await _donTuService.LayDanhSachCuaToiAsync(nhanVienId, trang, soLuong);
            return Ok(new { danhSach = result, trangHienTai = trang, soDongTrenTrang = soLuong });
        }

        /// <summary>
        /// API lấy dữ liệu: LayDanhSachChoDuyet
        /// </summary>
        [HttpGet("cho-duyet")]
        public async Task<IActionResult> LayDanhSachChoDuyet([FromQuery] int trang = 1, [FromQuery] int soLuong = 10)
        {
            var nguoiDuyetId = await GetCurrentNhanVienIdAsync(); // Người duyệt cũng chính là Nhân viên
            var result = await _donTuService.LayDanhSachChoToiDuyetAsync(nguoiDuyetId, trang, soLuong);
            return Ok(new { danhSach = result, trangHienTai = trang, soDongTrenTrang = soLuong });
        }

        /// <summary>
        /// API phê duyệt đơn từ / công việc
        /// </summary>
        [HttpPut("{id}/duyet")]
        public async Task<IActionResult> DuyetDonTu(Guid id, [FromBody] DuyetDonTuRequest request)
        {
            var nguoiDuyetId = await GetCurrentNhanVienIdAsync();
            var result = await _donTuService.DuyetDonTuAsync(id, nguoiDuyetId, request);
            return Ok(result);
        }

        /// <summary>
        /// Xử lý yêu cầu API HuyDonTu
        /// </summary>
        [HttpPut("{id}/huy")]
        public async Task<IActionResult> HuyDonTu(Guid id)
        {
            var nhanVienId = await GetCurrentNhanVienIdAsync();
            await _donTuService.HuyDonTuAsync(id, nhanVienId);
            return Ok(new { message = "Hủy đơn thành công" });
        }
    }
}

