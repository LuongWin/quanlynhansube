using System.Net;
using Microsoft.Extensions.Caching.Distributed;

namespace HRM.Api.Middleware
{
    public class ChanTokenMiddleware
    {
        private readonly RequestDelegate _next;

        public ChanTokenMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context, IDistributedCache cache)
        {
            // Endpoint vẫn có [Authorize]; cho bước thu hồi SQL chạy dù Redis lỗi.
            if (HttpMethods.IsPost(context.Request.Method) &&
                context.Request.Path.Equals(new PathString("/api/xac-thuc/dang-xuat")))
            {
                await _next(context);
                return;
            }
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
                    await context.Response.WriteAsJsonAsync(new { message = "Phiên đăng nhập đã hết hạn hoặc bị thu hồi." });
                    return;
                }
            }

            await _next(context);
        }

        private string BamhToken(string token)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var hash = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token));
            return Convert.ToBase64String(hash);
        }
    }

    public class TokenBlacklistMiddleware : ChanTokenMiddleware
    {
        public TokenBlacklistMiddleware(RequestDelegate next) : base(next) { }
    }
}
