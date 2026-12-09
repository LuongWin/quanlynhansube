using System.Net;
using Microsoft.Extensions.Caching.Distributed;

/// <summary>
/// Nhiệm vụ: Bộ lọc Middleware can thiệp vào đường ống xử lý HTTP Request cho ChanTokenMiddleware.
/// </summary>
namespace HRM.Api.Middleware
{
    public class ChanTokenMiddleware
    {
        private readonly RequestDelegate _next;

        public ChanTokenMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        /// <summary>
        /// Thực thi phương thức: Invoke
        /// </summary>
        public async Task Invoke(HttpContext context, IDistributedCache cache)
        {
            var token = context.Request.Headers["Authorization"].FirstOrDefault()?.Split(" ").Last();

            if (string.IsNullOrEmpty(token))
            {
                token = context.Request.Cookies["AccessToken"];
            }

            if (!string.IsNullOrEmpty(token))
            {
                var hashedToken = BamhToken(token);
                var isBlacklisted = await cache.GetStringAsync($"blacklist_{hashedToken}");
                if (!string.IsNullOrEmpty(isBlacklisted))
                {
                    context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                    await context.Response.WriteAsync("Token đã bị thu hồi.");
                    return;
                }
            }

            await _next(context);
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: BamhToken
        /// </summary>
        private string BamhToken(string token)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var hash = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token));
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }
    }

    /// <summary>
    /// Alias tương thích ngược cho TokenBlacklistMiddleware
    /// </summary>
    public class TokenBlacklistMiddleware : ChanTokenMiddleware
    {
        public TokenBlacklistMiddleware(RequestDelegate next) : base(next) { }
    }
}

