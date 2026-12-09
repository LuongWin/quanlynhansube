using System.Net;
using System.Net.Mail;
using HRM.Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ ThuDienTuService.
/// </summary>
namespace HRM.Infrastructure.Services;

public class ThuDienTuService : IThuDienTuService, IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<ThuDienTuService> _logger;

    public ThuDienTuService(IConfiguration configuration, ILogger<ThuDienTuService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Thực thi phương thức: GuiThuAsync
    /// </summary>
    public async Task GuiThuAsync(string denDiaChi, string tieuDe, string noiDungHtml)
    {
        try
        {
            var host = _configuration["Smtp:Host"] ?? "smtp.gmail.com";
            var portStr = _configuration["Smtp:Port"] ?? "587";
            var port = int.TryParse(portStr, out var p) ? p : 587;
            var username = _configuration["Smtp:Username"];
            var password = _configuration["Smtp:Password"];
            var enableSsl = bool.Parse(_configuration["Smtp:EnableSsl"] ?? "true");
            var from = _configuration["Smtp:From"] ?? username ?? "noreply@hrm.com";

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                _logger.LogWarning("Chua cau hinh day du thong tin SMTP (Username/Password). Gia lap gui thu thanh cong den {To}: {Subject}", denDiaChi, tieuDe);
                return;
            }

            using var client = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(username, password),
                EnableSsl = enableSsl
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(from, "He Thong HRM"),
                Subject = tieuDe,
                Body = noiDungHtml,
                IsBodyHtml = true
            };
            mailMessage.To.Add(denDiaChi);

            await client.SendMailAsync(mailMessage);
            _logger.LogInformation("Da gui thu thanh cong toi {To}", denDiaChi);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Loi khi gui thu toi {To}: {Message}", denDiaChi, ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Thực thi phương thức: SendEmailAsync
    /// </summary>
    public Task SendEmailAsync(string to, string subject, string htmlBody) => GuiThuAsync(to, subject, htmlBody);
}

public class EmailService : ThuDienTuService
{
    public EmailService(IConfiguration configuration, ILogger<ThuDienTuService> logger) : base(configuration, logger) { }
}

