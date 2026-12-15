using DuAn.Api.TiepNhan;
using DuAn.Api.UngDung.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DuAn.Api.HaTang;

// Kéo snapshot khởi tạo một lần nếu Read-Model quyền đang trống; sau đó cập nhật tăng dần qua RabbitMQ.
public sealed class KhoiTaoDongBoQuyenService(
    IServiceScopeFactory taoPhamVi,
    ILogger<KhoiTaoDongBoQuyenService> nhatKy) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken huy)
    {
        for (var lan = 0; lan < 20 && !huy.IsCancellationRequested; lan++)
        {
            try
            {
                using var phamVi = taoPhamVi.CreateScope();
                var duLieu = phamVi.ServiceProvider.GetRequiredService<DuLieuDichVu>();
                var trangThai = await duLieu.TrangThaiDongBoQuyen.AsNoTracking()
                    .SingleOrDefaultAsync(t => t.Id == 1, huy);
                if (trangThai != null && trangThai.PhienBanCuoi > 0)
                    return;

                var nhanSu = phamVi.ServiceProvider.GetRequiredService<INhanSuClient>();
                var apDung = phamVi.ServiceProvider.GetRequiredService<BoApDungSnapshotQuyen>();
                var snapshot = await nhanSu.LaySnapshotQuyenAsync(huy);
                await apDung.ApDungAsync(snapshot, true, huy);
                nhatKy.LogInformation("Đã đồng bộ snapshot quyền Dự án khởi tạo (phiên bản {PhienBan}, {SoTk} tài khoản).",
                    snapshot.PhienBan, snapshot.TaiKhoan.Length);
                return;
            }
            catch (OperationCanceledException) when (huy.IsCancellationRequested)
            {
                return;
            }
            catch (Exception loi)
            {
                nhatKy.LogWarning(loi, "Chưa tải được snapshot quyền Dự án từ Nhân sự (lần {Lan}); sẽ thử lại.", lan + 1);
                await Task.Delay(TimeSpan.FromSeconds(Math.Min(10, 2 + lan)), huy);
            }
        }
    }
}
