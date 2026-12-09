using System;
using System.Threading.Tasks;
using HRM.Application.Events;
using HRM.Application.Interfaces.Services;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn TaiKhoanMoiDuocTaoEventConsumer trong hệ thống HRM.
/// </summary>
namespace HRM.Api.Consumers
{
    /// <summary>
    /// Xử lý sự kiện tài khoản mới được tạo: Gửi email thông báo chào mừng cho nhân viên.
    /// Dùng IServiceScopeFactory để tạo scope thủ công, tránh lỗi "Cannot resolve Scoped from Singleton".
    /// </summary>
    public class TaiKhoanMoiDuocTaoEventConsumer : IConsumer<TaiKhoanMoiDuocTaoEvent>
    {
        private readonly ILogger<TaiKhoanMoiDuocTaoEventConsumer> _logger;
        private readonly IServiceScopeFactory _scopeFactory;

        public TaiKhoanMoiDuocTaoEventConsumer(
            ILogger<TaiKhoanMoiDuocTaoEventConsumer> logger,
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        /// <summary>
        /// Tiếp nhận và xử lý sự kiện bất đồng bộ từ hàng đợi Message Queue (MassTransit Event Consumer)
        /// </summary>
        public async Task Consume(ConsumeContext<TaiKhoanMoiDuocTaoEvent> context)
        {
            var data = context.Message;

            _logger.LogInformation(
                "Đang gửi email chào mừng tới {Email} cho nhân viên {HoTen}...",
                data.Email, data.HoTen);

            // Tạo scope mới để resolve IEmailService an toàn trong Background Consumer
            using var scope = _scopeFactory.CreateScope();
            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

            var subject = "Chào mừng bạn gia nhập công ty - HRM System";
            var body = $@"<h2>Xin chào <b>{data.HoTen}</b>,</h2>
<p>Tài khoản của bạn đã được tạo thành công trên Hệ thống Quản lý Nhân sự <b>HRM</b>.</p>
<table border='1' cellpadding='10' cellspacing='0' style='border-collapse:collapse; font-family:Arial;'>
    <tr style='background:#f2f2f2;'>
        <td><b>Tên đăng nhập</b></td>
        <td><b>{data.TenDangNhap}</b></td>
    </tr>
    <tr>
        <td><b>Mật khẩu tạm thời</b></td>
        <td><b>{data.MatKhau}</b></td>
    </tr>
</table>
<br/>
<p style='color:red;'><b> Lưu ý quan trọng:</b> Vui lòng đăng nhập và <u>đổi mật khẩu ngay</u> trong lần đầu tiên để đảm bảo bảo mật tài khoản.</p>
<br/>
<p>Trân trọng,<br/><b>HRM System</b></p>";

            try
            {
                await emailService.SendEmailAsync(data.Email, subject, body);
                _logger.LogInformation(" Gửi email thành công tới {Email}.", data.Email);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, " Lỗi khi gửi email chào mừng tới {Email}", data.Email);
                throw; // Để MassTransit tự Retry
            }
        }
    }
}



