using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.Constants;
using HRM.Application.DTOs.NhanVien;
using HRM.Application.Exceptions;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;


namespace HRM.Api.Controllers
{
    [ApiController]
    [Route("api/nhan-vien")]
    [Authorize]  // Require authentication
    public class NhanVienController : ControllerBase
    {
        private readonly INhanVienService _nhanVienService;
        private readonly ITaiKhoanService _taiKhoanService;
        private readonly ILogger<NhanVienController> _logger;

        public NhanVienController(
            INhanVienService nhanVienService,
            ITaiKhoanService taiKhoanService,
            ILogger<NhanVienController> logger)
        {
            _nhanVienService = nhanVienService;
            _taiKhoanService = taiKhoanService;
            _logger = logger;
        }


        [HttpGet("danh-sach-tai-khoan")]
        [Authorize(Roles = RoleConstants.ALL_MANAGERS)]  // DÀNH CHO QUẢN LÝ (ADMIN, DIRECTOR, MANAGER)
        public async Task<IActionResult> LayDanhSachTaiKhoan(
            [FromQuery] int trang = 1,
            [FromQuery] int soLuong = 10,
            [FromQuery] string? tuKhoa = null,
            [FromQuery] Guid? phongBanId = null,
            [FromQuery] Guid? chucVuId = null,
            [FromQuery] bool? trangThai = null,
            [FromQuery] bool? chiLayQuanTriVien = null)
        {
            try
            {
                // Extract PhongBanId from JWT claim for department managers
                Guid? currentPhongBanId = null;
                var phongBanClaim = User.FindFirstValue("PhongBanId");
                if (!User.IsInRole("ADMIN") && !User.IsInRole("DIRECTOR") &&
                    !string.IsNullOrEmpty(phongBanClaim) && Guid.TryParse(phongBanClaim, out var pbId))
                {
                    currentPhongBanId = pbId;
                }

                var result = await _nhanVienService.LayDanhSachTaiKhoanAsync(trang, soLuong, tuKhoa, phongBanId, currentPhongBanId, chucVuId, trangThai, chiLayQuanTriVien);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading employee account list: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
        }


        [HttpGet("danh-sach")]
        [Authorize(Roles = $"{RoleConstants.ADMIN},{RoleConstants.DIRECTOR},{RoleConstants.MANAGER}")]  // ADMIN, DIRECTOR VÀ MANAGER ĐƯỢC PHÉP XEM
        public async Task<IActionResult> LayDanhSachNhanVien()
        {
            var result = await _nhanVienService.LayDanhSachNhanVienAsync();
            return Ok(result);
        }


        [HttpGet("danh-sach-de-nhan-tin")]
        [Authorize]
        public async Task<IActionResult> LayDanhSachNhanVienDeNhanTin([FromQuery] Guid? phongBanId = null, [FromQuery] string? searchQuery = null)
        {
            try
            {
                var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(currentUserId) || !Guid.TryParse(currentUserId, out var currentUserGuid))
                {
                    return BadRequest(new { message = "Không xác định được user hiện tại" });
                }

                var isDirectorOrAdmin = User.Claims.Any(c => c.Type == ClaimTypes.Role &&
                    (c.Value.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                     c.Value.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) ||
                     c.Value.Equals("Director", StringComparison.OrdinalIgnoreCase) ||
                     c.Value.Equals("DIRECTOR", StringComparison.OrdinalIgnoreCase) ||
                     c.Value.Contains("Quản trị", StringComparison.OrdinalIgnoreCase) ||
                     c.Value.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase)));

                var contacts = await _nhanVienService.LayDanhSachNhanVienDeNhanTinAsync(
                    currentUserGuid, phongBanId, searchQuery, isDirectorOrAdmin);

                return Ok(contacts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading chat contacts list: {Message}", ex.Message);
                return StatusCode(500, new { message = "Lỗi khi tải danh sách tài khoản: " + ex.Message });
            }
        }


        private Task<bool> KiemTraQuyenTruyCapHoSoAsync(Guid mucTieuId)
        {
            var laQuanTri = User.IsInRole("ADMIN") || User.IsInRole("DIRECTOR");
            var laQuanLy = User.IsInRole("MANAGER");
            Guid? nhanVienId = Guid.TryParse(User.FindFirstValue("NhanVienId"), out var nvId) ? nvId : null;
            Guid? taiKhoanId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var tkId) ? tkId : null;
            Guid? phongBanId = Guid.TryParse(User.FindFirstValue("PhongBanId"), out var pbId) ? pbId : null;
            return _nhanVienService.CoQuyenTruyCapHoSoAsync(mucTieuId, nhanVienId, taiKhoanId, laQuanTri, laQuanLy, phongBanId);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> LayChiTietNhanVien(Guid id)
        {
            if (!await KiemTraQuyenTruyCapHoSoAsync(id))
                return Forbid();
            var result = await _nhanVienService.LayChiTietNhanVienAsync(id);
            return Ok(result);
        }


        [HttpGet("ho-so-cua-toi")]
        public async Task<IActionResult> LayHoSoCuaToi()
        {
            var nhanVienIdClaim = User.FindFirst("NhanVienId")?.Value;
            var currentUserIdStr = !string.IsNullOrEmpty(nhanVienIdClaim)
                ? nhanVienIdClaim
                : User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(currentUserIdStr) || !Guid.TryParse(currentUserIdStr, out var userId))
            {
                return Unauthorized(new { message = "Không thể xác định người dùng hiện tại." });
            }

            var result = await _nhanVienService.LayChiTietNhanVienAsync(userId);
            return Ok(result);
        }


        [HttpPut("ho-so-cua-toi")]
        public async Task<IActionResult> CapNhatHoSoCuaToi([FromBody] CapNhatHoSoCaNhanRequest request)
        {
            try
            {
                var nhanVienIdClaim = User.FindFirst("NhanVienId")?.Value;
                var currentUserIdStr = !string.IsNullOrEmpty(nhanVienIdClaim)
                    ? nhanVienIdClaim
                    : User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (string.IsNullOrEmpty(currentUserIdStr) || !Guid.TryParse(currentUserIdStr, out var userId))
                {
                    return Unauthorized(new { message = "Không thể xác định người dùng hiện tại." });
                }

                var result = await _nhanVienService.CapNhatHoSoCaNhanAsync(userId, request);
                return Ok(result);
            }
            catch (LoiNghiepVuException ex)
            {
                return StatusCode(ex.MaHttp, new { message = ex.Message });
            }
            catch (Exception ex)
            {
                var detailedError = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Lỗi cập nhật hồ sơ cá nhân: {Message}", ex.Message);
                return BadRequest(new { message = detailedError });
            }
        }

        [HttpPut("{id}/ho-so")]
        public async Task<IActionResult> CapNhatHoSoCaNhan(Guid id, [FromBody] CapNhatHoSoCaNhanRequest request)
        {
            if (!await KiemTraQuyenTruyCapHoSoAsync(id))
                return Forbid();
            var result = await _nhanVienService.CapNhatHoSoCaNhanAsync(id, request);
            return Ok(result);
        }

        [HttpPut("{id}/anh-the")]
        public async Task<IActionResult> CapNhatAnhThe(Guid id, [FromBody] CapNhatAnhTheRequest request)
        {
            if (!await KiemTraQuyenTruyCapHoSoAsync(id))
                return Forbid();
            var result = await _nhanVienService.CapNhatAnhTheAsync(id, request.DuongDanAnh);
            return Ok(result);
        }

        [HttpPut("{id}/anh-dai-dien")]
        public async Task<IActionResult> CapNhatAnhDaiDien(Guid id, [FromBody] CapNhatAnhDaiDienRequest request)
        {
            if (!await KiemTraQuyenTruyCapHoSoAsync(id))
                return Forbid();
            var result = await _nhanVienService.CapNhatAnhDaiDienAsync(id, request.DuongDanAnh);
            return Ok(result);
        }

        [HttpPost("tao-moi")]
        [Authorize(Roles = RoleConstants.ALL_MANAGERS)]  // DÀNH CHO QUẢN LÝ (ADMIN, DIRECTOR, MANAGER)
        public async Task<IActionResult> TaoNhanVienMoi([FromBody] TaoNhanVienRequest request)
        {
            try
            {
                var currentUserRole = User.IsInRole("ADMIN") ? "ADMIN"
                    : User.IsInRole("DIRECTOR") ? "DIRECTOR"
                    : User.FindFirstValue(ClaimTypes.Role) ?? "";

                Guid? currentPhongBanId = null;
                var phongBanClaim = User.FindFirstValue("PhongBanId");
                if (!User.IsInRole("ADMIN") && !User.IsInRole("DIRECTOR") &&
                    !string.IsNullOrEmpty(phongBanClaim) && Guid.TryParse(phongBanClaim, out var pbId))
                {
                    currentPhongBanId = pbId;
                }

                var result = await _nhanVienService.TaoNhanVienAsync(request, currentUserRole, currentPhongBanId);
                return Ok(result);
            }
            catch (LoiNghiepVuException ex)
            {
                return StatusCode(ex.MaHttp, new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, "Unauthorized access to create account: {Message}", ex.Message);
                return StatusCode(403, new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating account for {TenDangNhap}: {Message}", request?.TenDangNhap, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("phong-ban/{phongBanId}/quan-ly")]
        [Authorize(Roles = $"{RoleConstants.ADMIN},{RoleConstants.DIRECTOR}")]
        public async Task<IActionResult> LayDanhSachQuanLyByPhongBan(Guid phongBanId)
        {
            try
            {
                var result = await _nhanVienService.LayDanhSachQuanLyByPhongBanAsync(phongBanId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading managers for department {PhongBanId}: {Message}", phongBanId, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        [Authorize]  // Cho phép Manager/Admin và Nhân viên tự sửa hồ sơ của chính mình
        public async Task<IActionResult> CapNhatNhanVien(Guid id, [FromBody] CapNhatNhanVienRequest request)
        {
            try
            {
                // 1. Lấy thông tin Role và UserId của người dùng hiện tại
                var currentUserRole = User.FindFirstValue(ClaimTypes.Role) ?? "";

                var currentUserIdStr = User.FindFirst("NhanVienId")?.Value
                    ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
                Guid? currentUserId = null;
                if (!string.IsNullOrEmpty(currentUserIdStr) && Guid.TryParse(currentUserIdStr, out var uId))
                {
                    currentUserId = uId;
                }

                // Extract PhongBanId from JWT claim for department managers
                Guid? currentPhongBanId = null;
                var phongBanClaim = User.FindFirstValue("PhongBanId");
                if (!string.IsNullOrEmpty(phongBanClaim) && Guid.TryParse(phongBanClaim, out var pbId))
                {
                    currentPhongBanId = pbId;
                }

                var result = await _nhanVienService.CapNhatNhanVienAsync(id, request, currentUserRole, currentPhongBanId, currentUserId);
                return Ok(result);
            }
            catch (LoiNghiepVuException ex)
            {
                return StatusCode(ex.MaHttp, new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, "Unauthorized access to update account {Id}: {Message}", id, ex.Message);
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                var detailedError = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error updating account {Id}: {Message}. Inner: {Inner}", id, ex.Message, detailedError);
                return BadRequest(new { message = detailedError });
            }
        }

        [HttpGet("xuat-excel")]
        [Authorize(Roles = RoleConstants.ALL_MANAGERS)]
        public async Task<IActionResult> XuatExcel(
            [FromQuery] Guid? phongBanId = null,
            [FromQuery] Guid? chucVuId = null,
            [FromQuery] bool? trangThai = null,
            [FromQuery] string? tuKhoa = null)
        {
            try
            {
                var bytes = await _nhanVienService.XuatExcelDanhSachNhanVienAsync(phongBanId, chucVuId, trangThai, tuKhoa);
                var tenFile = $"DanhSach_NhanVien_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", tenFile);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xuất danh sách nhân viên ra Excel: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("mau-nhap-excel")]
        [Authorize(Roles = RoleConstants.ALL_MANAGERS)]
        public async Task<IActionResult> TaiFileMauExcel()
        {
            try
            {
                var bytes = await _nhanVienService.TaoFileMauNhapNhanVienExcelAsync();
                var tenFile = "Mau_Nhap_Nhan_Vien_HRM.xlsx";
                return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", tenFile);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải file mẫu Excel: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("nhap-excel")]
        [Authorize(Roles = RoleConstants.ALL_MANAGERS)]
        public async Task<IActionResult> NhapExcel(Microsoft.AspNetCore.Http.IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return BadRequest(new { message = "Vui lòng chọn file Excel để tải lên." });
                }

                if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) &&
                    !file.FileName.EndsWith(".xls", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new { message = "Chỉ chấp nhận file định dạng Excel (.xlsx hoặc .xls)." });
                }

                var currentUserRole = User.FindFirstValue(ClaimTypes.Role) ?? "";
                Guid? currentPhongBanId = null;
                var phongBanClaim = User.FindFirstValue("PhongBanId");
                if (!string.IsNullOrEmpty(phongBanClaim) && Guid.TryParse(phongBanClaim, out var pbId))
                {
                    currentPhongBanId = pbId;
                }

                using var stream = file.OpenReadStream();
                var ketQua = await _nhanVienService.NhapNhanVienTuExcelAsync(stream, currentUserRole, currentPhongBanId);

                return Ok(ketQua);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi nhập Excel nhân viên: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
