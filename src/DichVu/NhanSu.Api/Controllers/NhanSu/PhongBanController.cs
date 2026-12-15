using System;
using System.Threading.Tasks;
using FluentValidation;
using HRM.Api.BaoMat;
using HRM.Domain.Enums;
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

        [HttpGet("danh-muc"), Authorize(Policy = YeuCauTaiKhoan.DANG_HOAT_DONG)]
        [ProducesResponseType(typeof(DanhMucPhongBanResponse[]), 200)]
        public async Task<IActionResult> LayDanhMucAsync(CancellationToken huy) =>
            Ok(await _phongBanService.LayDanhMucAsync(huy));

        [HttpGet("ung-vien-truong-phong")]
        [ProducesResponseType(typeof(UngVienTruongPhongResponse[]), 200)]
        [YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.PhanCongTruongPhong)]
        public async Task<IActionResult> LayUngVienTruongPhongAsync([FromQuery] Guid? phongBanId, CancellationToken huy) =>
            Ok(await _phongBanService.LayUngVienTruongPhongAsync(phongBanId, huy));

        [HttpGet]
        [YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.Xem)]
        public async Task<IActionResult> LayDanhSach([FromQuery] int trang = 1, [FromQuery] int soLuong = 10, [FromQuery] string? tuKhoa = null)
        {
            var result = await _phongBanService.LayDanhSachPhongBanAsync(trang, soLuong, tuKhoa);
            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        [YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.Xem)]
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
        [YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.XemNhanSu)]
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
        [YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.Them)]
        public async Task<IActionResult> TaoMoi([FromBody] TaoPhongBanRequest request,
            [FromServices] IValidator<TaoPhongBanRequest> kiemTra)
        {
            var hopLe = await kiemTra.ValidateAsync(request, HttpContext.RequestAborted);
            if (!hopLe.IsValid) return BadRequest(new { message = hopLe.Errors[0].ErrorMessage });
            var result = await _phongBanService.TaoPhongBanAsync(request);
            return CreatedAtAction(nameof(LayTheoId), new { id = result.Id }, result);
        }

        [HttpPut("{id:guid}")]
        [YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.Sua)]
        public async Task<IActionResult> CapNhat(Guid id, [FromBody] CapNhatPhongBanRequest request,
            [FromServices] IValidator<CapNhatPhongBanRequest> kiemTra)
        {
            var hopLe = await kiemTra.ValidateAsync(request, HttpContext.RequestAborted);
            if (!hopLe.IsValid) return BadRequest(new { message = hopLe.Errors[0].ErrorMessage });
            var result = await _phongBanService.CapNhatPhongBanAsync(id, request);
            return Ok(result);
        }

        [HttpDelete("{id:guid}")]
        [YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.Xoa)]
        public async Task<IActionResult> Xoa(Guid id)
        {
            await _phongBanService.XoaPhongBanAsync(id);
            return Ok(new { message = "Xóa phòng ban thành công." });
        }

    }
}
