using System.Security.Claims;
using HRM.Application.DTOs.XacThuc;
using HRM.Application.Exceptions;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;

namespace HRM.Api.Controllers
{
    [Route("api/xac-thuc")]
    [ApiController]
    public class XacThucController : ControllerBase
    {
        private readonly IXacThucService _xacThucService;
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;
        private readonly StackExchange.Redis.IConnectionMultiplexer _redis;

        public XacThucController(IXacThucService xacThucService, IConfiguration configuration, IWebHostEnvironment environment, StackExchange.Redis.IConnectionMultiplexer redis)
        {
            _xacThucService = xacThucService;
            _configuration = configuration;
            _environment = environment;
            _redis = redis;
        }

        [HttpPost("dang-ky")]
        [AllowAnonymous]
        public async Task<IActionResult> DangKy([FromBody] DangKyRequest request)
        {
            try
            {
                var response = await _xacThucService.DangKyAsync(request);
                return StatusCode(StatusCodes.Status201Created, response);
            }
            catch (LoiNghiepVuException ex)
            {
                return StatusCode(ex.MaHttp, new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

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
            catch (StackExchange.Redis.RedisException) { throw; }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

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
            catch (StackExchange.Redis.RedisException) { throw; }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("lam-moi-token")]
        [AllowAnonymous]
        public async Task<IActionResult> LamMoiToken()
        {
            var refreshToken = Request.Cookies["RefreshToken"];
            if (string.IsNullOrEmpty(refreshToken))
            {
                return Unauthorized(new { message = "Không tìm thấy Refresh Token trong cookie." });
            }

            // Chỉ giảm request trùng; SQL vẫn quyết định token được sử dụng một lần.
            var cacheKey = $"BonService_NhanSu_rt_lock_{BamhToken(refreshToken)}";
            var daDat = await _redis.GetDatabase().StringSetAsync(cacheKey, "locked",
                TimeSpan.FromSeconds(2), StackExchange.Redis.When.NotExists);
            if (!daDat)
                return StatusCode(429, new { message = "Bạn đang yêu cầu cấp lại token quá nhanh. Vui lòng thử lại sau giây lát." });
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

        [HttpPost("quen-mat-khau")]
        [AllowAnonymous]
        public async Task<IActionResult> QuenMatKhau([FromBody] QuenMatKhauRequest request)
        {
            await _xacThucService.QuenMatKhauAsync(request);
            // Luôn trả về Ok kể cả khi email không tồn tại để tránh rò rỉ thông tin
            return Ok(new { message = "Nếu email hợp lệ, một mã xác nhận đã được gửi đến hộp thư của bạn." });
        }

        [HttpPost("dat-lai-mat-khau")]
        [AllowAnonymous]
        public async Task<IActionResult> DatLaiMatKhau([FromBody] DatLaiMatKhauRequest request)
        {
            try
            {
                await _xacThucService.DatLaiMatKhauAsync(request);
                return Ok(new { message = "Đặt lại mật khẩu thành công. Bạn có thể đăng nhập bằng mật khẩu mới." });
            }
            catch (StackExchange.Redis.RedisException) { throw; }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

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
            catch (StackExchange.Redis.RedisException) { throw; }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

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

        private string BamhToken(string token)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token));
            return Convert.ToBase64String(bytes);
        }
    }
}
