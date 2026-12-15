using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ThongBao.Api.UngDung;
using ThongBao.Api.UngDung.Interfaces;

namespace ThongBao.Api.HaTang;
// Cùng DbContext scoped với repository và MassTransit outbox; repository không tự commit.
public sealed class DonViCongViec(DuLieuDichVu duLieu) : IDonViCongViec
{
    public async Task<int> LuuAsync(CancellationToken huy)
    {
        try
        {
            return await duLieu.SaveChangesAsync(huy);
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
