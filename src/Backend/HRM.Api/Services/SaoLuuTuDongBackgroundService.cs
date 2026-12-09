using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using HRM.Application.Interfaces.Services;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ SaoLuuTuDongBackgroundService.
/// </summary>
namespace HRM.Api.Services
{
    /// <summary>
    /// Dịch vụ chạy ngầm tự động sao lưu cơ sở dữ liệu định kỳ theo tuần
    /// </summary>
    public class SaoLuuTuDongBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;
        private readonly ILogger<SaoLuuTuDongBackgroundService> _logger;
        private DateTime _lanSaoLuuCuoiCung = DateTime.MinValue;

        public SaoLuuTuDongBackgroundService(
            IServiceProvider serviceProvider,
            IConfiguration configuration,
            ILogger<SaoLuuTuDongBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation(" SaoLuuTuDongBackgroundService đã được khởi động.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var kichHoat = _configuration.GetValue<bool>("CauHinhSaoLuu:KichHoatTuDong", true);
                    if (kichHoat)
                    {
                        var ngayTrongTuanStr = _configuration.GetValue<string>("CauHinhSaoLuu:NgayTrongTuan") ?? "Sunday";
                        var gioChayStr = _configuration.GetValue<string>("CauHinhSaoLuu:GioChay") ?? "01:00";
                        var soTuanLuuTru = _configuration.GetValue<int>("CauHinhSaoLuu:SoTuanLuuTru", 4);

                        if (Enum.TryParse<DayOfWeek>(ngayTrongTuanStr, true, out var ngayQuyDinh) &&
                            TimeSpan.TryParse(gioChayStr, out var gioQuyDinh))
                        {
                            var now = DateTime.Now;
                            var homNay = now.DayOfWeek;
                            var thoiGianHienTai = now.TimeOfDay;

                            // Kiểm tra: Nếu đúng ngày trong tuần, giờ hiện tại >= giờ quy định, và chưa chạy trong vòng 6 ngày qua
                            bool dungNgay = (homNay == ngayQuyDinh);
                            bool dungGio = (thoiGianHienTai >= gioQuyDinh && thoiGianHienTai < gioQuyDinh.Add(TimeSpan.FromHours(1)));
                            bool chuaChayTuanNay = (now - _lanSaoLuuCuoiCung).TotalDays >= 6;

                            if (dungNgay && dungGio && chuaChayTuanNay)
                            {
                                _logger.LogInformation("⏰ Đến lịch sao lưu CSDL tự động hàng tuần ({DayOfWeek} {Time})", homNay, gioQuyDinh);

                                using (var scope = _serviceProvider.CreateScope())
                                {
                                    var saoLuuService = scope.ServiceProvider.GetRequiredService<ISaoLuuService>();
                                    
                                    // 1. Tạo bản sao lưu tự động
                                    var ketQua = await saoLuuService.TaoBanSaoLuuAsync(laTuDong: true, "Tự động sao lưu định kỳ hàng tuần");
                                    if (ketQua.ThanhCong)
                                    {
                                        _lanSaoLuuCuoiCung = now;
                                        _logger.LogInformation(" Tự động sao lưu tuần thành công: {TenFile}", ketQua.ThongTinSaoLuu?.TenFile);

                                        // 2. Dọn dẹp các bản sao lưu cũ
                                        var soFileDaXoa = await saoLuuService.DonDepBanSaoLuuCuAsync(soTuanLuuTru);
                                        _logger.LogInformation(" Đã dọn dẹp {Count} bản sao lưu cũ quá {SoTuan} tuần.", soFileDaXoa, soTuanLuuTru);
                                    }
                                    else
                                    {
                                        _logger.LogError(" Tự động sao lưu tuần thất bại: {Message}", ketQua.ThongDiep);
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, " Lỗi trong tiến trình kiểm tra sao lưu tự động: {Message}", ex.Message);
                }

                // Kiểm tra lại sau mỗi 15 phút
                await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
            }
        }
    }
}



