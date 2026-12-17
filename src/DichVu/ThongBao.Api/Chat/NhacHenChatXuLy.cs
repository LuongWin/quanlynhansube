using Microsoft.EntityFrameworkCore;
using ThongBao.Api.UngDung.Interfaces;

namespace ThongBao.Api.Chat;

public sealed class NhacHenChatXuLy(DuLieuDichVu db,ILuuThongBaoSuKien luu)
{
    public async Task XuLyAsync(CancellationToken ct)
    {
        var ds=await db.Set<NhacHenChat>().Where(n=>!n.DaGui&&!n.DaHuy&&n.GioNhac<=DateTime.UtcNow).OrderBy(n=>n.GioNhac).Take(50).ToArrayAsync(ct);
        foreach(var nhac in ds)
        {
            var conQuyen=await db.Set<HoiThoaiChat>().AnyAsync(h=>h.Id==nhac.HoiThoaiId&&!h.GiaiTan&&h.ThanhVien.Any(tv=>tv.TaiKhoanId==nhac.TaiKhoanId&&tv.HoatDong),ct);
            if(!conQuyen){nhac.DaHuy=true;await db.SaveChangesAsync(ct);continue;}
            // Dấu gửi và inbox/outbox dùng cùng DbContext, rowversion chống hai worker xử lý trùng.
            // Thông báo chỉ chứa lời nhắc chung, không sao chép nội dung chat ra bảng thông báo.
            nhac.DaGui=true;
            await luu.LuuAsync(nhac.Id,1,DateTime.UtcNow,"ChatNhacHen",nhac.HoiThoaiId,null,[nhac.NhanVienId],
                "Nhắc hẹn trò chuyện","Bạn có nhắc hẹn đã đến hạn. Mở Nhắn tin nội bộ → Nhắc hẹn để xem nội dung.",ct);
        }
    }
}
public sealed class NhacHenChatNen(IServiceScopeFactory phamVi,ILogger<NhacHenChatNen> nhatKy):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var hen=new PeriodicTimer(TimeSpan.FromSeconds(15));
        do
        {
            try{using var vung=phamVi.CreateScope();await vung.ServiceProvider.GetRequiredService<NhacHenChatXuLy>().XuLyAsync(stoppingToken);}
            catch(OperationCanceledException)when(stoppingToken.IsCancellationRequested){break;}
            catch(Exception loi){nhatKy.LogWarning("Không xử lý được nhắc hẹn chat: {LoaiLoi}",loi.GetType().Name);}
        }while(await hen.WaitForNextTickAsync(stoppingToken));
    }
}
