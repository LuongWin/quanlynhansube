using System.Threading.Tasks;
using HRM.Application.Events;
using HRM.Application.Interfaces;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using MassTransit;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn ThanhVienDuAnMoiEventConsumer trong hệ thống HRM.
/// </summary>
namespace HRM.Api.Consumers
{
    public class ThanhVienDuAnMoiEventConsumer : IConsumer<ThanhVienDuAnMoiEvent>
    {
        private readonly IDonViCongViec _donViCongViec;

        public ThanhVienDuAnMoiEventConsumer(IDonViCongViec donViCongViec)
        {
            _donViCongViec = donViCongViec;
        }

        /// <summary>
        /// Tiếp nhận và xử lý sự kiện bất đồng bộ từ hàng đợi Message Queue (MassTransit Event Consumer)
        /// </summary>
        public async Task Consume(ConsumeContext<ThanhVienDuAnMoiEvent> context)
        {
            var eventData = context.Message;
            
            if (eventData.NhanVienIds == null || eventData.NhanVienIds.Count == 0)
                return;

            await _donViCongViec.BeginTransactionAsync();
            try
            {
                var thongBao = new ThongBao
                {
                    TieuDe = $"Thêm vào dự án mới",
                    NoiDung = $"Bạn vừa được thêm vào dự án: {eventData.TenDuAn}. Hãy kiểm tra thông tin và công việc nhé!",
                    LoaiThongBao = LoaiThongBao.HeThong,
                    NguoiTaoId = eventData.NguoiThemId,
                    DuAnId = eventData.DuAnId
                };

                await _donViCongViec.Repository<ThongBao>().AddAsync(thongBao);
                await _donViCongViec.SaveChangesAsync();

                var tbnnRepo = _donViCongViec.Repository<ThongBaoNguoiNhan>();
                
                foreach (var nvId in eventData.NhanVienIds)
                {
                    var tbnn = new ThongBaoNguoiNhan
                    {
                        ThongBaoId = thongBao.Id,
                        NhanVienId = nvId,
                        DaDoc = false
                    };
                    await tbnnRepo.AddAsync(tbnn);
                }

                await _donViCongViec.SaveChangesAsync();
                await _donViCongViec.CommitTransactionAsync();
            }
            catch
            {
                await _donViCongViec.RollbackTransactionAsync();
                throw;
            }
        }
    }
}

