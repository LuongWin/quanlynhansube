using System;
using System.Threading.Tasks;
using HRM.Application.DTOs.DuAn;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ DuAnController.
/// </summary>
namespace HRM.Api.Controllers
{
    [Route("api/du-an")]
    [ApiController]
    [Authorize]
    public class DuAnController : ControllerBase
    {
        private readonly IDuAnService _duAnService;
        private readonly IAuthorizationService _authorizationService;

        public DuAnController(IDuAnService duAnService, IAuthorizationService authorizationService)
        {
            _duAnService = duAnService;
            _authorizationService = authorizationService;
        }

        /// <summary>
        /// API lấy dữ liệu: LayDanhSach
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> LayDanhSach()
        {
            var projects = await _duAnService.LayDanhSachDuAnAsync(User);
            return Ok(projects);
        }

        /// <summary>
        /// API lấy dữ liệu: LayChiTiet
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> LayChiTiet(Guid id)
        {
            var project = await _duAnService.LayChiTietDuAnAsync(id, User);
            return Ok(project);
        }

        /// <summary>
        /// API thêm mới dữ liệu: TaoDuAn
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> TaoDuAn([FromBody] TaoDuAnRequest request)
        {
            var project = await _duAnService.TaoDuAnAsync(request, User);
            return CreatedAtAction(nameof(LayChiTiet), new { id = project.Id }, project);
        }

        /// <summary>
        /// API cập nhật dữ liệu: CapNhatDuAn
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> CapNhatDuAn(Guid id, [FromBody] CapNhatDuAnRequest request)
        {
            var authResult = await _authorizationService.AuthorizeAsync(User, id, "RequireProjectManager");
            if (!authResult.Succeeded) return Forbid();

            var project = await _duAnService.CapNhatDuAnAsync(id, request, User);
            return Ok(project);
        }

        /// <summary>
        /// API xóa dữ liệu: XoaDuAn
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> XoaDuAn(Guid id)
        {
            var authResult = await _authorizationService.AuthorizeAsync(User, id, "RequireProjectManager");
            if (!authResult.Succeeded) return Forbid();

            await _duAnService.XoaDuAnAsync(id, User);
            return NoContent();
        }

        /// <summary>
        /// API lấy dữ liệu: LayDanhSachThanhVien
        /// </summary>
        [HttpGet("{id}/thanh-vien")]
        public async Task<IActionResult> LayDanhSachThanhVien(Guid id)
        {
            var members = await _duAnService.LayDanhSachThanhVienAsync(id);
            return Ok(members);
        }

        /// <summary>
        /// API thêm mới dữ liệu: ThemThanhVien
        /// </summary>
        [HttpPost("{id}/thanh-vien")]
        public async Task<IActionResult> ThemThanhVien(Guid id, [FromBody] ThemThanhVienRequest request)
        {
            var authResult = await _authorizationService.AuthorizeAsync(User, id, "RequireProjectManager");
            if (!authResult.Succeeded) return Forbid();

            await _duAnService.ThemThanhVienAsync(id, request, User);
            return Ok(new { message = "Thêm thành viên thành công." });
        }

        /// <summary>
        /// API xóa dữ liệu: XoaThanhVien
        /// </summary>
        [HttpDelete("{id}/thanh-vien/{nhanVienId}")]
        public async Task<IActionResult> XoaThanhVien(Guid id, Guid nhanVienId)
        {
            var authResult = await _authorizationService.AuthorizeAsync(User, id, "RequireProjectManager");
            if (!authResult.Succeeded) return Forbid();

            await _duAnService.XoaThanhVienAsync(id, nhanVienId, User);
            return NoContent();
        }

        /// <summary>
        /// API lấy dữ liệu: LayDanhSachNhanVienCoTheThem
        /// </summary>
        [HttpGet("{id}/nhan-vien-co-the-them")]
        public async Task<IActionResult> LayDanhSachNhanVienCoTheThem(Guid id, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var result = await _duAnService.LayDanhSachNhanVienCoTheThemAsync(id, search, page, pageSize);
            return Ok(result);
        }

        /// <summary>
        /// API cập nhật dữ liệu: CapNhatVaiTroThanhVien
        /// </summary>
        [HttpPatch("{id}/thanh-vien/{nhanVienId}/vai-tro")]
        public async Task<IActionResult> CapNhatVaiTroThanhVien(Guid id, Guid nhanVienId, [FromBody] CapNhatVaiTroRequest request)
        {
            var authResult = await _authorizationService.AuthorizeAsync(User, id, "RequireProjectManager");
            if (!authResult.Succeeded) return Forbid();

            await _duAnService.CapNhatVaiTroThanhVienAsync(id, nhanVienId, request.VaiTroDuAn, User);
            return Ok(new { message = "Cập nhật vai trò thành công." });
        }
    }
}

