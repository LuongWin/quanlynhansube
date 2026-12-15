namespace HRM.Application.Interfaces.Services;

public interface IThuDienTuService
{
    Task GuiThuAsync(string denDiaChi, string tieuDe, string noiDungHtml);
}

public interface IEmailService : IThuDienTuService
{
    Task SendEmailAsync(string to, string subject, string htmlBody) => GuiThuAsync(to, subject, htmlBody);
}

