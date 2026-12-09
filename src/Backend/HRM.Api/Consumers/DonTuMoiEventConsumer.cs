using System;
using System.Threading.Tasks;
using HRM.Api.Hubs;
using HRM.Domain.Events;
using MassTransit;
using Microsoft.AspNetCore.SignalR;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn DonTuMoiEventConsumer trong hệ thống HRM.
/// </summary>
namespace HRM.Api.Consumers
{
    public class DonTuMoiEventConsumer : IConsumer<DonTuMoiEvent>
    {
        private readonly IHubContext<ThongBaoHub> _hubContext;

        public DonTuMoiEventConsumer(IHubContext<ThongBaoHub> hubContext)
        {
            _hubContext = hubContext;
        }

        /// <summary>
        /// Tiếp nhận và xử lý sự kiện bất đồng bộ từ hàng đợi Message Queue (MassTransit Event Consumer)
        /// </summary>
        public async Task Consume(ConsumeContext<DonTuMoiEvent> context)
        {
            var donTu = context.Message;

            Console.WriteLine($"[DonTuMoiEventConsumer] Nhận event: DonTuId={donTu.DonTuId}, NguoiDuyetId={donTu.NguoiDuyetId}");

            // Gửi SignalR notification tới người duyệt (Trưởng phòng / Direct Manager)
            if (donTu.TaiKhoanIdNguoiDuyet.HasValue)
            {
                try
                {
                    Console.WriteLine($"[DonTuMoiEventConsumer] Gửi SignalR tới TaiKhoanId: {donTu.TaiKhoanIdNguoiDuyet}");
                    
                    await _hubContext.Clients.User(donTu.TaiKhoanIdNguoiDuyet.ToString()!).SendAsync("NhanDonTuMoi", new
                    {
                        donTuId = donTu.DonTuId,
                        nhanVienId = donTu.NhanVienId,
                        tenNhanVien = donTu.TenNhanVien,
                        maNhanVien = donTu.MaNhanVien,
                        loaiDon = donTu.LoaiDon,
                        tuNgay = donTu.TuNgay,
                        denNgay = donTu.DenNgay,
                        lyDo = donTu.LyDo,
                        trangThai = donTu.TrangThai,
                        ngayTao = donTu.NgayTao
                    });
                    
                    Console.WriteLine($"[DonTuMoiEventConsumer]  Đã gửi SignalR notification thành công!");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[DonTuMoiEventConsumer]  Lỗi khi gửi SignalR: {ex.Message}");
                }
            }
            else
            {
                Console.WriteLine($"[DonTuMoiEventConsumer]  TaiKhoanIdNguoiDuyet là NULL!");
            }
        }
    }
}



