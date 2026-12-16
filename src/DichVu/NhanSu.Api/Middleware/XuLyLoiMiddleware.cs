using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using HRM.Application.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRM.Api.Middleware
{
    public class XuLyLoiMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<XuLyLoiMiddleware> _logger;

        public XuLyLoiMiddleware(RequestDelegate next, ILogger<XuLyLoiMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                if (ex is not LoiNghiepVuException && ex is not UnauthorizedAccessException)
                    _logger.LogError(ex, "Đã xảy ra lỗi khi xử lý yêu cầu Nhân sự.");
                await HandleExceptionAsync(context, ex);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            int statusCode = (int)HttpStatusCode.InternalServerError;
            string message = "Đã xảy ra lỗi máy chủ. Vui lòng thử lại sau.";

            switch (exception)
            {
                case StackExchange.Redis.RedisException:
                    statusCode = 503;
                    message = "Không xác nhận được trạng thái phiên đăng nhập. Vui lòng thử lại.";
                    break;
                case SqlException sql when sql.Number == 51001:
                case DbUpdateException { InnerException: SqlException { Number: 51001 } }:
                    statusCode = 409;
                    message = "Không được khóa, xóa hoặc hạ quyền Admin gốc.";
                    break;
                case LoiNghiepVuException loiNghiepVu:
                    statusCode = loiNghiepVu.MaHttp;
                    message = loiNghiepVu.Message;
                    break;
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
                case DbUpdateException loiLuu when loiLuu.InnerException is SqlException loiSql && loiSql.Number is 2601 or 2627:
                    statusCode = (int)HttpStatusCode.Conflict;
                    message = "Dữ liệu bị trùng lặp với bản ghi đã tồn tại.";
                    break;
            }

            context.Response.StatusCode = statusCode;
            return context.Response.WriteAsJsonAsync(new
            {
                statusCode,
                message
            });
        }
    }

    public class XuLyLoi : XuLyLoiMiddleware
    {
        public XuLyLoi(RequestDelegate next, ILogger<XuLyLoiMiddleware> logger) : base(next, logger) { }
    }
}
