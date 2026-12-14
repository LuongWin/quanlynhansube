using System.Security.Claims;
using HRM.Application.DTOs.XacThuc;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ XacThucController.
/// </summary>
namespace HRM.Api.Controllers
{
    [Route("api/xac-thuc")]
    [ApiController]
    public class XacThucController : ControllerBase
    {
        private readonly IXacThucService _xacThucService;
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;
        private readonly Microsoft.Extensions.Caching.Distributed.IDistributedCache _cache;

        public XacThucController(IXacThucService xacThucService, IConfiguration configuration, IWebHostEnvironment environment, Microsoft.Extensions.Caching.Distributed.IDistributedCache cache)
        {
            _xacThucService = xacThucService;
            _configuration = configuration;
            _environment = environment;
            _cache = cache;
        }

        /// <summary>
        /// API xác thực đăng nhập
        /// </summary>
        [HttpPost("dang-nhap")]
        [AllowAnonymous]
        public async Task<IActionResult> DangNhap([FromBody] DangNhapRequest request)
        {
            try
            {
                var response = await _xacThucService.DangNhapAsync(request);

                SetTokenCookie(response.AccessToken, response.RefreshToken, request.GhiNhoDangNhap);

                return Ok(new
                {
                    response.TaiKhoanId,
                    response.NhanVienId,
                    response.HoTen,
                    response.VaiTro,
                    response.ThoiGianHetHan,
                    AccessToken = response.AccessToken,
                    RefreshToken = response.RefreshToken
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// API xác thực đăng nhập
        /// </summary>
        [HttpPost("dang-nhap-google")]
        [AllowAnonymous]
        public async Task<IActionResult> DangNhapGoogle([FromBody] GoogleLoginRequest request)
        {
            try
            {
                var response = await _xacThucService.DangNhapGoogleAsync(request);

                SetTokenCookie(response.AccessToken, response.RefreshToken, request.GhiNhoDangNhap);

                return Ok(new
                {
                    response.TaiKhoanId,
                    response.NhanVienId,
                    response.HoTen,
                    response.VaiTro,
                    response.ThoiGianHetHan,
                    AccessToken = response.AccessToken,
                    RefreshToken = response.RefreshToken
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Xử lý yêu cầu API LamMoiToken
        /// </summary>
        [HttpPost("lam-moi-token")]
        [AllowAnonymous]
        public async Task<IActionResult> LamMoiToken()
        {
            var refreshToken = Request.Cookies["RefreshToken"];
            if (string.IsNullOrEmpty(refreshToken))
            {
                return Unauthorized(new { message = "Không tìm thấy Refresh Token trong cookie." });
            }

            // Rate Limit: Khóa 2 giây để chống Concurrent Refresh
            var cacheKey = $"rt_lock_{BamhToken(refreshToken)}";
            var isLocked = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(isLocked))
            {
                return StatusCode(429, new { message = "Bạn đang yêu cầu cấp lại token quá nhanh. Vui lòng thử lại sau giây lát." });
            }
            await _cache.SetStringAsync(cacheKey, "locked", new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(2)
            });

            var response = await _xacThucService.LamMoiTokenAsync(refreshToken);

            SetTokenCookie(response.AccessToken, response.RefreshToken, true);

            return Ok(new
            {
                response.TaiKhoanId,
                response.NhanVienId,
                response.HoTen,
                response.VaiTro,
                response.ThoiGianHetHan,
                AccessToken = response.AccessToken,
                RefreshToken = response.RefreshToken
            });
        }

        /// <summary>
        /// API đăng xuất khỏi hệ thống
        /// </summary>
        [HttpPost("dang-xuat")]
        [Authorize]
        public async Task<IActionResult> DangXuat()
        {
            var token = HttpContext.Request.Headers["Authorization"].FirstOrDefault()?.Split(" ").Last();

            if (string.IsNullOrEmpty(token))
            {
                token = Request.Cookies["AccessToken"];
            }

            var refreshToken = Request.Cookies["RefreshToken"];

            if (!string.IsNullOrEmpty(token))
            {
                await _xacThucService.DangXuatAsync(token, refreshToken ?? string.Empty);
            }

            Response.Cookies.Delete("AccessToken");
            Response.Cookies.Delete("RefreshToken");

            return Ok(new { message = "Đăng xuất thành công" });
        }

        /// <summary>
        /// Xử lý yêu cầu API QuenMatKhau
        /// </summary>
        [HttpPost("quen-mat-khau")]
        [AllowAnonymous]
        public async Task<IActionResult> QuenMatKhau([FromBody] QuenMatKhauRequest request)
        {
            await _xacThucService.QuenMatKhauAsync(request);
            // Luôn trả về Ok kể cả khi email không tồn tại để tránh rò rỉ thông tin
            return Ok(new { message = "Nếu email hợp lệ, một mã xác nhận đã được gửi đến hộp thư của bạn." });
        }

        /// <summary>
        /// Xử lý yêu cầu API DatLaiMatKhau
        /// </summary>
        [HttpPost("dat-lai-mat-khau")]
        [AllowAnonymous]
        public async Task<IActionResult> DatLaiMatKhau([FromBody] DatLaiMatKhauRequest request)
        {
            try
            {
                await _xacThucService.DatLaiMatKhauAsync(request);
                return Ok(new { message = "Đặt lại mật khẩu thành công. Bạn có thể đăng nhập bằng mật khẩu mới." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Xử lý yêu cầu API DoiMatKhau
        /// </summary>
        [HttpPost("doi-mat-khau")]
        [Authorize]
        public async Task<IActionResult> DoiMatKhau([FromBody] HRM.Application.DTOs.TaiKhoan.DoiMatKhauRequest request)
        {
            var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserIdStr) || !Guid.TryParse(currentUserIdStr, out var userId))
            {
                return Unauthorized(new { message = "Không thể xác định người dùng hiện tại." });
            }

            try
            {
                await _xacThucService.DoiMatKhauAsync(userId, request);
                return Ok(new { message = "Đổi mật khẩu thành công." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: SetTokenCookie
        /// </summary>
        private void SetTokenCookie(string accessToken, string refreshToken, bool ghiNhoDangNhap)
        {
            var accessExpMins = int.Parse(_configuration["Jwt:AccessTokenExpirationMinutes"] ?? "15");
            var refreshExpDays = int.Parse(_configuration["Jwt:RefreshTokenExpirationDays"] ?? "7");

            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = !_environment.IsDevelopment(),
                SameSite = _environment.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.None,
                Expires = DateTime.UtcNow.AddMinutes(accessExpMins)
                // Domain = "..." (Đang không set)
                // Domain = ".congty.com" // Cho phép dùng chung cookie giữa tất cả các sub-domain
            };
            Response.Cookies.Append("AccessToken", accessToken, cookieOptions);

            var refreshCookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = !_environment.IsDevelopment(),
                SameSite = _environment.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.None,
                Expires = ghiNhoDangNhap
                    ? DateTime.UtcNow.AddDays(refreshExpDays)
                    : null
            };
            Response.Cookies.Append("RefreshToken", refreshToken, refreshCookieOptions);
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: BamhToken
        /// </summary>
        private string BamhToken(string token)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token));
            return Convert.ToBase64String(bytes);
        }
    }
}
