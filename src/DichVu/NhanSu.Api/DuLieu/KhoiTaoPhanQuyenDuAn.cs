using HRM.Application.Constants;
using HRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HRM.Infrastructure.Data;

public static class KhoiTaoPhanQuyenDuAn
{
    private static readonly Guid IdDuAn = Guid.Parse("2a9d3110-1f45-4c88-8b20-000000000001");
    private static readonly Guid IdGiaiDoan = Guid.Parse("2a9d3110-1f45-4c88-8b20-000000000002");
    private static readonly Guid IdQuanLyCongViec = Guid.Parse("2a9d3110-1f45-4c88-8b20-000000000003");
    private static readonly Guid IdCongViecQuanLy = Guid.Parse("2a9d3110-1f45-4c88-8b20-000000000004");
    private static readonly Guid IdCongViecCaNhan = Guid.Parse("2a9d3110-1f45-4c88-8b20-000000000005");

    public static async Task KhoiTaoAsync(ApplicationDbContext duLieu, CancellationToken huy = default)
    {
        await using var giaoDich = await duLieu.Database.BeginTransactionAsync(huy);
        await duLieu.Database.ExecuteSqlRawAsync("""
            DECLARE @ketQua int;
            EXEC @ketQua = sys.sp_getapplock @Resource = N'NhanSu_KhoiTaoPhanQuyenDuAn',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @ketQua < 0 THROW 50001, N'Không lấy được khóa khởi tạo quyền Dự án.', 1;
            """, huy);

        var chucNangDuAn = await DamBaoChucNangAsync(duLieu, IdDuAn, DanhMucChucNang.DU_AN,
            "Dự án", null, "/du-an", "folder_special", 40, huy);
        var chucNangGiaiDoan = await DamBaoChucNangAsync(duLieu, IdGiaiDoan, DanhMucChucNang.GIAI_DOAN_DU_AN,
            "Giai đoạn dự án", chucNangDuAn.Id, "/du-an", "view_timeline", 41, huy);
        var chucNangCongViecCha = await DamBaoChucNangAsync(duLieu, IdQuanLyCongViec, DanhMucChucNang.QUAN_LY_CONG_VIEC,
            "Quản lý công việc", null, null, "assignment", 50, huy);
        var chucNangCongViecQuanLy = await DamBaoChucNangAsync(duLieu, IdCongViecQuanLy, DanhMucChucNang.CONG_VIEC_QUAN_LY,
            "Quản lý & Giao việc", chucNangCongViecCha.Id, "/cong-viec/quan-ly", "assignment_ind", 51, huy);
        var chucNangCongViecCaNhan = await DamBaoChucNangAsync(duLieu, IdCongViecCaNhan, DanhMucChucNang.CONG_VIEC_CA_NHAN,
            "Công việc cá nhân", chucNangCongViecCha.Id, "/cong-viec/ca-nhan", "task_alt", 52, huy);

        var mapChucNang = new Dictionary<string, Guid>
        {
            [DanhMucChucNang.DU_AN] = chucNangDuAn.Id,
            [DanhMucChucNang.GIAI_DOAN_DU_AN] = chucNangGiaiDoan.Id,
            [DanhMucChucNang.CONG_VIEC_QUAN_LY] = chucNangCongViecQuanLy.Id,
            [DanhMucChucNang.CONG_VIEC_CA_NHAN] = chucNangCongViecCaNhan.Id
        };

        var cacMaVaiTro = new[] { HangSoVaiTro.ADMIN, HangSoVaiTro.DIRECTOR, HangSoVaiTro.MANAGER, HangSoVaiTro.USER };
        var cacVaiTro = await duLieu.VaiTro.Where(v => !v.DaXoa && cacMaVaiTro.Contains(v.MaVaiTro) &&
            v.PhienBanKhoiTaoQuyenDuAn < DanhMucChucNang.PHIEN_BAN_KHOI_TAO_DU_AN).ToListAsync(huy);

        foreach (var vaiTro in cacVaiTro)
        {
            var idCacChucNang = mapChucNang.Values.ToArray();
            var daCo = await duLieu.VaiTro_Quyen
                .Where(q => q.VaiTroId == vaiTro.Id && idCacChucNang.Contains(q.ChucNangId))
                .Select(q => new { q.ChucNangId, q.HoatDong })
                .ToListAsync(huy);
            var tapDaCo = daCo.Select(x => (x.ChucNangId, x.HoatDong)).ToHashSet();

            foreach (var (maChucNang, hoatDong, phamVi) in DanhMucChucNang.LayQuyenMacDinhDuAn(vaiTro.MaVaiTro))
            {
                var chucNangId = mapChucNang[maChucNang];
                if (!tapDaCo.Add((chucNangId, hoatDong))) continue;
                duLieu.VaiTro_Quyen.Add(new VaiTro_Quyen
                {
                    VaiTroId = vaiTro.Id, ChucNangId = chucNangId, HoatDong = hoatDong
                });
                duLieu.PhamViVaiTroQuyenDuAn.Add(new PhamViVaiTroQuyenDuAn
                {
                    VaiTroId = vaiTro.Id, ChucNangId = chucNangId, HoatDong = hoatDong, PhamVi = phamVi
                });
            }

            // Dấu mốc riêng của phân hệ Dự án; không chạm vào PhienBanKhoiTaoQuyen của Phòng ban.
            vaiTro.PhienBanKhoiTaoQuyenDuAn = DanhMucChucNang.PHIEN_BAN_KHOI_TAO_DU_AN;
        }

        await duLieu.SaveChangesAsync(huy);
        await giaoDich.CommitAsync(huy);
    }

    private static async Task<ChucNang> DamBaoChucNangAsync(
        ApplicationDbContext duLieu, Guid id, string ma, string ten, Guid? chaId,
        string? duongDan, string bieuTuong, int thuTu, CancellationToken huy)
    {
        var tonTai = await duLieu.ChucNang.SingleOrDefaultAsync(c => c.MaChucNang == ma, huy);
        if (tonTai != null) return tonTai;
        var moi = new ChucNang
        {
            Id = id, MaChucNang = ma, TenChucNang = ten, ChucNangChaId = chaId,
            DuongDan = duongDan, BieuTuong = bieuTuong, ThuTu = thuTu
        };
        duLieu.ChucNang.Add(moi);
        await duLieu.SaveChangesAsync(huy);
        return moi;
    }
}
