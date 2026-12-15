using HRM.Application.Constants;
using HRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HRM.Infrastructure.Data;

public static class KhoiTaoPhanQuyen
{
    public static async Task KhoiTaoAsync(ApplicationDbContext duLieu, CancellationToken huy = default)
    {
        await using var giaoDich = await duLieu.Database.BeginTransactionAsync(huy);
        // Khóa theo transaction để hai tiến trình seed không cùng cấp lại một bộ quyền.
        await duLieu.Database.ExecuteSqlRawAsync("""
            DECLARE @ketQua int;
            EXEC @ketQua = sys.sp_getapplock @Resource = N'NhanSu_KhoiTaoPhanQuyen',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @ketQua < 0 THROW 50001, N'Không lấy được khóa khởi tạo quyền.', 1;
            """, huy);

        var phongBan = await duLieu.ChucNang.SingleOrDefaultAsync(
            c => c.MaChucNang == DanhMucChucNang.PHONG_BAN, huy);
        if (phongBan == null)
        {
            phongBan = new ChucNang
            {
                Id = Guid.Parse("1c1a9630-8b0e-4b3f-b134-76e77b0b5dc0"),
                MaChucNang = DanhMucChucNang.PHONG_BAN,
                TenChucNang = "Phòng ban",
                DuongDan = "/phong-ban",
                BieuTuong = "corporate_fare",
                ThuTu = 30
            };
            duLieu.ChucNang.Add(phongBan);
            await duLieu.SaveChangesAsync(huy);
        }

        var cacMaVaiTro = new[] { HangSoVaiTro.ADMIN, HangSoVaiTro.DIRECTOR, HangSoVaiTro.MANAGER, HangSoVaiTro.USER };
        var cacVaiTro = await duLieu.VaiTro.Where(v => !v.DaXoa && cacMaVaiTro.Contains(v.MaVaiTro) &&
            v.PhienBanKhoiTaoQuyen < DanhMucChucNang.PHIEN_BAN_KHOI_TAO).ToListAsync(huy);
        foreach (var vaiTro in cacVaiTro)
        {
            var daCo = await duLieu.VaiTro_Quyen.Where(q => q.VaiTroId == vaiTro.Id &&
                q.ChucNangId == phongBan.Id).Select(q => q.HoatDong).ToListAsync(huy);
            foreach (var hoatDong in DanhMucChucNang.LayQuyenMacDinh(vaiTro.MaVaiTro).Except(daCo))
                duLieu.VaiTro_Quyen.Add(new VaiTro_Quyen
                {
                    VaiTroId = vaiTro.Id, ChucNangId = phongBan.Id, HoatDong = hoatDong
                });

            // Dấu mốc vẫn tồn tại khi quản trị thu hồi hết quyền; seed không hồi sinh grant.
            vaiTro.PhienBanKhoiTaoQuyen = DanhMucChucNang.PHIEN_BAN_KHOI_TAO;
        }

        await duLieu.SaveChangesAsync(huy);
        await giaoDich.CommitAsync(huy);
    }
}
