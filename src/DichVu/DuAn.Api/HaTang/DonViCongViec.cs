using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using DuAn.Api.UngDung;
using DuAn.Api.UngDung.Interfaces;

namespace DuAn.Api.HaTang;
// Cùng DbContext scoped với repository và MassTransit outbox; repository không tự commit.
public sealed class DonViCongViec(DuLieuDichVu duLieu, BoNhoDem.DungChung.CacheSoLieu cache) : IDonViCongViec
{
    public async Task<int> LuuAsync(CancellationToken huy)
    {
        try
        {
            duLieu.ChangeTracker.DetectChanges();
            var doiTienDo = duLieu.ChangeTracker.Entries().Any(e =>
                (e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted) &&
                (e.Entity is DuAn.Api.Mien.GiaoViec or DuAn.Api.Mien.GiaiDoanDuAn or DuAn.Api.Mien.DuAn));
            var soDong = await duLieu.SaveChangesAsync(huy);
            if (doiTienDo)
            {
                await cache.VoHieuAsync("DuAn:tien-do:du-an", CancellationToken.None);
                await cache.VoHieuAsync("DuAn:tien-do:giai-doan", CancellationToken.None);
            }
            return soDong;
        }
        catch (DbUpdateConcurrencyException loi)
        {
            throw new LoiXungDotDuLieuException(loi);
        }
        catch (DbUpdateException loi) when (loi.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new LoiTrungDuLieuException(loi);
        }
    }

    public void XoaTheoDoi() => duLieu.ChangeTracker.Clear();
}
