using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HRM.Application.Interfaces;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn NhiemVuNenWorker trong hệ thống HRM.
/// </summary>
namespace HRM.Worker;

/// <summary>
/// Dịch vụ thực thi các tác vụ nền tự động định kỳ (Background Worker)
/// </summary>
public class NhiemVuNenWorker : BackgroundService
{
    private readonly ILogger<NhiemVuNenWorker> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public NhiemVuNenWorker(ILogger<NhiemVuNenWorker> logger, IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("HRM Background Worker da bat dau khoi chay luc: {time}", DateTimeOffset.Now);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Thực thi tác vụ dọn dẹp định kỳ
                await DonDepDuLieuHetHanAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi ngoai le khi thuc thi tac vu nen trong Background Worker.");
            }

            // Chờ 1 giờ trước khi quét chu kỳ tiếp theo
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }

        _logger.LogInformation("HRM Background Worker da dung hoat dong luc: {time}", DateTimeOffset.Now);
    }

    /// <summary>
    /// Quét và dọn dẹp các RefreshToken đã hết hạn hoặc bị thu hồi quá hạn
    /// </summary>
    private async Task DonDepDuLieuHetHanAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetService<ApplicationDbContext>();

        if (dbContext == null)
        {
            return;
        }

        var hanHetHan = DateTime.UtcNow.AddDays(-30);
        var danhSachTokenCu = await dbContext.RefreshToken
            .Where(t => t.NgayThuHoi.HasValue || t.NgayHetHan < hanHetHan || t.DaXoa)
            .ToListAsync();

        if (danhSachTokenCu.Any())
        {
            dbContext.RefreshToken.RemoveRange(danhSachTokenCu);
            var soLuongXoa = await dbContext.SaveChangesAsync();
            _logger.LogInformation("[NhiemVuNen] Da don dep tu dong {Count} RefreshToken het han/thu hoi.", soLuongXoa);
        }
    }
}

/// <summary>
/// Alias tương thích ngược cho Worker
/// </summary>
public class Worker : NhiemVuNenWorker
{
    public Worker(ILogger<NhiemVuNenWorker> logger, IServiceScopeFactory scopeFactory) : base(logger, scopeFactory) { }
}

