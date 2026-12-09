using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

/// <summary>
/// Nhiệm vụ: Bộ lọc Middleware can thiệp vào đường ống xử lý HTTP Request cho XuLyLoiMiddleware.
/// </summary>
namespace HRM.Api.Middleware
{
    /// <summary>
    /// Middleware xử lý lỗi tập trung toàn hệ thống
    /// </summary>
    public class XuLyLoiMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<XuLyLoiMiddleware> _logger;

        public XuLyLoiMiddleware(RequestDelegate next, ILogger<XuLyLoiMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        /// <summary>
        /// Xử lý và điều hướng gói tin HTTP Request qua lớp lọc Middleware
        /// </summary>
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Đã xảy ra lỗi không xác định.");
                await HandleExceptionAsync(context, ex);
            }
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: HandleExceptionAsync
        /// </summary>
        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";

            int statusCode = (int)HttpStatusCode.InternalServerError;
            string message = "Đã xảy ra lỗi máy chủ. Vui lòng thử lại sau.";

            switch (exception)
            {
                case UnauthorizedAccessException:
                    statusCode = (int)HttpStatusCode.Forbidden;
                    message = exception.Message;
                    break;
                case KeyNotFoundException:
                    statusCode = (int)HttpStatusCode.NotFound;
                    message = exception.Message;
                    break;
                case ArgumentException or InvalidOperationException:
                    statusCode = (int)HttpStatusCode.BadRequest;
                    message = exception.Message;
                    break;
                default:
                    message = exception.Message;
                    break;
            }

            context.Response.StatusCode = statusCode;

            var result = JsonSerializer.Serialize(new
            {
                StatusCode = statusCode,
                Message = message,
                Detailed = exception.Message
            });

            return context.Response.WriteAsync(result);
        }
    }

    /// <summary>
    /// Alias tương thích ngược cho XuLyLoi
    /// </summary>
    public class XuLyLoi : XuLyLoiMiddleware
    {
        public XuLyLoi(RequestDelegate next, ILogger<XuLyLoiMiddleware> logger) : base(next, logger) { }
    }
}

