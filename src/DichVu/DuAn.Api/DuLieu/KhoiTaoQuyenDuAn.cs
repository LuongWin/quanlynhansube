using DuAn.Api.Mien;
using Microsoft.EntityFrameworkCore;

namespace DuAn.Api.DuLieu;

public static class KhoiTaoQuyenDuAn
{
    public const int PHIEN_BAN_MAC_DINH = 1;

    public static async Task KhoiTaoAsync(DuLieuDichVu duLieu, CancellationToken huy = default)
    {
        await using var giaoDich = await duLieu.Database.BeginTransactionAsync(huy);
        await duLieu.Database.ExecuteSqlRawAsync("""
            DECLARE @ketQua int;
            EXEC @ketQua = sys.sp_getapplock @Resource = N'DuAn_KhoiTaoQuyenVaiTro',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @ketQua < 0 THROW 50001, N'Không lấy được khóa khởi tạo quyền vai trò Dự án.', 1;
            """, huy);

        var trangThai = await duLieu.TrangThaiDongBoQuyen.SingleOrDefaultAsync(t => t.Id == 1, huy);
        if (trangThai == null)
        {
            trangThai = new TrangThaiDongBoQuyen { Id = 1, PhienBanCuoi = 0, PhienBanQuyenVaiTroDuAn = 0 };
            duLieu.TrangThaiDongBoQuyen.Add(trangThai);
            await duLieu.SaveChangesAsync(huy);
        }

        if (trangThai.PhienBanQuyenVaiTroDuAn < PHIEN_BAN_MAC_DINH)
        {
            var daCo = await duLieu.QuyenVaiTroDuAn
                .Select(q => new { q.VaiTroDuAn, q.MaChucNang, q.HoatDong })
                .ToListAsync(huy);
            var tap = daCo.Select(x => (x.VaiTroDuAn, x.MaChucNang, x.HoatDong)).ToHashSet();

            foreach (var vaiTro in Enum.GetValues<VaiTroDuAn>())
            {
                foreach (var (maChucNang, hoatDong) in MaHoatDongDuAn.MacDinhVaiTroDuAn(vaiTro))
                {
                    if (!tap.Add((vaiTro, maChucNang, hoatDong))) continue;
                    duLieu.QuyenVaiTroDuAn.Add(new QuyenVaiTroDuAn
                    {
                        VaiTroDuAn = vaiTro,
                        MaChucNang = maChucNang,
                        HoatDong = hoatDong
                    });
                }
            }

            trangThai.PhienBanQuyenVaiTroDuAn = PHIEN_BAN_MAC_DINH;
            await duLieu.SaveChangesAsync(huy);
        }

        await giaoDich.CommitAsync(huy);
    }
}
