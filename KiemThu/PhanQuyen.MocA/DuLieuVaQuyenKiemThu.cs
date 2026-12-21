using HRM.Application.Constants;
using HRM.Application.Exceptions;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using HRM.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NUnit.Framework;

namespace KiemThu.PhanQuyen.MocA;

[TestFixture, NonParallelizable]
public sealed class DuLieuVaQuyenKiemThu : CoSoKiemThu
{
    [Test]
    public async Task DatabaseMoiDungMaTranVaKhongLechSnapshotAsync()
    {
        await KhoiTaoAsync();
        await using var duLieu = MoDuLieu();
        Assert.That(duLieu.Database.HasPendingModelChanges(), Is.False);
        Assert.That(await duLieu.ChucNang.CountAsync(), Is.EqualTo(6));
        Assert.That(await duLieu.VaiTro_Quyen.CountAsync(q => q.ChucNang.MaChucNang == DanhMucChucNang.PHONG_BAN), Is.EqualTo(14));
        Assert.That(await duLieu.VaiTro.AllAsync(v => v.PhienBanKhoiTaoQuyen == 1 && v.PhienBanKhoiTaoQuyenDuAn == 1), Is.True);
        foreach (var maVaiTro in new[] { "ADMIN", "DIRECTOR", "MANAGER", "USER" })
        {
            var quyen = await duLieu.VaiTro_Quyen
                .Where(q => q.VaiTro.MaVaiTro == maVaiTro && q.ChucNang.MaChucNang == DanhMucChucNang.PHONG_BAN)
                .Select(q => q.HoatDong).ToArrayAsync();
            Assert.That(quyen, Is.EquivalentTo(DanhMucChucNang.LayQuyenMacDinh(maVaiTro)), maVaiTro);
        }
    }

    [Test]
    public async Task NangCapDatabaseCuGiuNguyenVaiTroVaDuLieuAsync()
    {
        await using var duLieu = MoDuLieu();
        await duLieu.GetService<IMigrator>().MigrateAsync(MIGRATION_CU);
        var id = Guid.NewGuid();
        await duLieu.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO VaiTro (Id, TenVaiTro, MaVaiTro, CapVaiTro, NgayTao, DaXoa)
            VALUES ({id}, N'Quản trị viên', N'ADMIN', 4, '2026-01-01', 0);
            INSERT INTO NhatKyHoatDong (Id, TenBang, HanhDong, ThoiGian, NgayTao, DaXoa)
            VALUES (NEWID(), N'HoSoCu', N'GiuNguyen', '2026-01-01', '2026-01-01', 0);
            """);
        var truoc = await duLieu.Database.SqlQueryRaw<string>(
            "SELECT (SELECT * FROM NhatKyHoatDong ORDER BY Id FOR JSON PATH) AS [Value]").SingleAsync();
        await duLieu.Database.MigrateAsync();
        Assert.That((await duLieu.VaiTro.SingleAsync(v => v.Id == id)).PhienBanKhoiTaoQuyen, Is.Zero);
        await KhoiTaoDuLieu.SeedAsync(duLieu);
        Assert.That((await duLieu.VaiTro.SingleAsync(v => v.MaVaiTro == "ADMIN")).Id, Is.EqualTo(id));
        Assert.That(await duLieu.Database.SqlQueryRaw<string>(
            "SELECT (SELECT * FROM NhatKyHoatDong ORDER BY Id FOR JSON PATH) AS [Value]").SingleAsync(), Is.EqualTo(truoc));
        var anhChup = await DocDuLieuCuAsync(duLieu);
        await KhoiTaoDuLieu.SeedAsync(duLieu);
        Assert.That(await DocDuLieuCuAsync(duLieu), Is.EqualTo(anhChup));
    }

    [Test]
    public async Task SeedKhongHoiSinhQuyenDaThuHoiVaKhongDoiGanVaiTroAsync()
    {
        await KhoiTaoAsync();
        await using var duLieu = MoDuLieu();
        await TaoTaiKhoanAsync(duLieu, "MANAGER", "USER");
        var anhChup = await DocDuLieuCuAsync(duLieu);
        await duLieu.VaiTro_Quyen.Where(q => q.VaiTro.MaVaiTro == "ADMIN" ||
            (q.VaiTro.MaVaiTro == "DIRECTOR" && q.HoatDong == HoatDong.Xoa)).ExecuteDeleteAsync();
        var vaiTroUser = await duLieu.VaiTro.SingleAsync(v => v.MaVaiTro == "USER");
        var chucNang = await duLieu.ChucNang.SingleAsync(c => c.MaChucNang == DanhMucChucNang.PHONG_BAN);
        duLieu.VaiTro_Quyen.Add(new VaiTro_Quyen { VaiTroId = vaiTroUser.Id, ChucNangId = chucNang.Id, HoatDong = HoatDong.Xem });
        await duLieu.SaveChangesAsync();
        await KhoiTaoDuLieu.SeedAsync(duLieu);
        Assert.That(await duLieu.VaiTro_Quyen.CountAsync(q => q.VaiTro.MaVaiTro == "ADMIN"), Is.Zero);
        Assert.That(await duLieu.VaiTro_Quyen.AnyAsync(q => q.VaiTro.MaVaiTro == "DIRECTOR" && q.HoatDong == HoatDong.Xoa), Is.False);
        Assert.That(await duLieu.VaiTro_Quyen.CountAsync(q => q.VaiTroId == vaiTroUser.Id && q.ChucNangId == chucNang.Id), Is.EqualTo(1));
        Assert.That(await DocDuLieuCuAsync(duLieu), Is.EqualTo(anhChup));
    }

    [Test]
    public async Task HaiTienTrinhSeedKhongTrungGrantAsync()
    {
        await KhoiTaoAsync();
        await using (var duLieu = MoDuLieu())
        {
            await duLieu.VaiTro_Quyen.ExecuteDeleteAsync();
            await duLieu.VaiTro.ExecuteUpdateAsync(s => s.SetProperty(v => v.PhienBanKhoiTaoQuyen, 0));
        }
        await using var mot = MoDuLieu();
        await using var hai = MoDuLieu();
        await Task.WhenAll(KhoiTaoPhanQuyen.KhoiTaoAsync(mot), KhoiTaoPhanQuyen.KhoiTaoAsync(hai));
        Assert.That(await mot.VaiTro_Quyen.CountAsync(), Is.EqualTo(14));
    }

    [Test]
    public async Task SeedLoiHoanTacCaCatalogGrantVaDauMocAsync()
    {
        await using (var duLieu = MoDuLieu())
        {
            await duLieu.Database.MigrateAsync();
            duLieu.VaiTro.Add(new VaiTro { MaVaiTro = "ADMIN", TenVaiTro = "Quản trị viên", CapVaiTro = 4 });
            await duLieu.SaveChangesAsync();
        }
        await using (var loi = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(ChuoiKetNoi).AddInterceptors(new ChanLuuGrant()).Options))
            Assert.ThrowsAsync<InvalidOperationException>(async () => await KhoiTaoPhanQuyen.KhoiTaoAsync(loi));
        await using var kiemTra = MoDuLieu();
        Assert.That(await kiemTra.ChucNang.CountAsync(), Is.Zero);
        Assert.That(await kiemTra.VaiTro_Quyen.CountAsync(), Is.Zero);
        Assert.That(await kiemTra.VaiTro.AllAsync(v => v.PhienBanKhoiTaoQuyen == 0), Is.True);
        await KhoiTaoPhanQuyen.KhoiTaoAsync(kiemTra);
        Assert.That(await kiemTra.VaiTro_Quyen.CountAsync(), Is.EqualTo(6));
    }

    [Test]
    public async Task HopQuyenTuNhieuVaiTroLoaiTrungVaDocMoiSauThuHoiAsync()
    {
        await KhoiTaoAsync();
        await using var duLieu = MoDuLieu();
        var taiKhoan = await TaoTaiKhoanAsync(duLieu, "ADMIN", "MANAGER");
        var dichVu = TaoDichVu(duLieu, taiKhoan.Id);
        Assert.That((await dichVu.LayQuyenHienTaiAsync()).Count, Is.EqualTo(6));
        await duLieu.VaiTro_Quyen.Where(q => q.VaiTro.MaVaiTro == "ADMIN").ExecuteDeleteAsync();
        Assert.That(await dichVu.CoQuyenAsync(DanhMucChucNang.PHONG_BAN, HoatDong.Xoa), Is.False);
        Assert.That(await dichVu.CoQuyenAsync(DanhMucChucNang.PHONG_BAN, HoatDong.Xem), Is.True);
        Assert.That(await dichVu.LaQuanTriPhanQuyenAsync(), Is.True, "Quản trị quyền không phụ thuộc grant Phòng ban");
        await duLieu.TaiKhoan_VaiTro.Where(g => g.TaiKhoanId == taiKhoan.Id && g.VaiTro!.MaVaiTro == "MANAGER").ExecuteDeleteAsync();
        Assert.That(await dichVu.LayQuyenHienTaiAsync(), Is.Empty);
    }

    [Test]
    public async Task RoleTrongJwtKhongThayTheVaiTroTrongDatabaseAsync()
    {
        await KhoiTaoAsync();
        await using var duLieu = MoDuLieu();
        var user = await TaoTaiKhoanAsync(duLieu, "USER");
        var giaQuanTri = TaoDichVu(duLieu, user.Id, "ADMIN");
        Assert.That(await giaQuanTri.LayQuyenHienTaiAsync(), Is.Empty);
        Assert.That(await giaQuanTri.LaQuanTriPhanQuyenAsync(), Is.False);
        var quanTri = await duLieu.TaiKhoan.SingleAsync(t => t.TenDangNhap == "admin");
        Assert.That(await TaoDichVu(duLieu, quanTri.Id, "USER").LaQuanTriPhanQuyenAsync(), Is.True);
        Assert.That(await TaoDichVu(duLieu, quanTri.Id, "USER").CoQuyenAsync(DanhMucChucNang.PHONG_BAN, HoatDong.Sua), Is.True);
    }

    [Test]
    public async Task ThieuXemBiChanNhungXemTuVaiTroKhacDuocHopAsync()
    {
        await KhoiTaoAsync();
        await using var duLieu = MoDuLieu();
        var taiKhoan = await TaoTaiKhoanAsync(duLieu, "USER");
        var user = await duLieu.VaiTro.SingleAsync(v => v.MaVaiTro == "USER");
        var cn = await duLieu.ChucNang.SingleAsync(c => c.MaChucNang == DanhMucChucNang.PHONG_BAN);
        duLieu.VaiTro_Quyen.Add(new VaiTro_Quyen { VaiTroId = user.Id, ChucNangId = cn.Id, HoatDong = HoatDong.Them });
        await duLieu.SaveChangesAsync();
        var dichVu = TaoDichVu(duLieu, taiKhoan.Id);
        Assert.That(await dichVu.CoQuyenAsync(DanhMucChucNang.PHONG_BAN, HoatDong.Them), Is.False);
        var manager = await duLieu.VaiTro.SingleAsync(v => v.MaVaiTro == "MANAGER");
        duLieu.TaiKhoan_VaiTro.Add(new TaiKhoan_VaiTro { TaiKhoanId = taiKhoan.Id, VaiTroId = manager.Id });
        await duLieu.SaveChangesAsync();
        Assert.That(await dichVu.CoQuyenAsync(DanhMucChucNang.PHONG_BAN, HoatDong.Them), Is.True);
    }

    [TestCase("KhoaTaiKhoan"), TestCase("XoaTaiKhoan"), TestCase("XoaVaiTro"), TestCase("XoaChucNang")]
    public async Task DuLieuNgungHoatDongKhongConQuyenAsync(string truongHop)
    {
        await KhoiTaoAsync();
        await using var duLieu = MoDuLieu();
        var admin = await TaoTaiKhoanAsync(duLieu, "DIRECTOR");
        if (truongHop == "KhoaTaiKhoan") await duLieu.TaiKhoan.Where(t => t.Id == admin.Id).ExecuteUpdateAsync(s => s.SetProperty(t => t.TrangThai, false));
        if (truongHop == "XoaTaiKhoan") await duLieu.TaiKhoan.Where(t => t.Id == admin.Id).ExecuteUpdateAsync(s => s.SetProperty(t => t.DaXoa, true));
        if (truongHop == "XoaVaiTro") await duLieu.VaiTro.Where(v => v.MaVaiTro == "DIRECTOR").ExecuteUpdateAsync(s => s.SetProperty(t => t.DaXoa, true));
        if (truongHop == "XoaChucNang") await duLieu.ChucNang.ExecuteUpdateAsync(s => s.SetProperty(t => t.DaXoa, true));
        var dichVu = TaoDichVu(duLieu, admin.Id, "ADMIN");
        Assert.That(await dichVu.LayQuyenHienTaiAsync(), Is.Empty);
        if (truongHop != "XoaChucNang") Assert.That(await dichVu.LaQuanTriPhanQuyenAsync(), Is.False);
    }

    [Test]
    public async Task KhongDangNhapSaiDinhDanhVaQuyenLaDeuBiTuChoiAsync()
    {
        await KhoiTaoAsync();
        await using var duLieu = MoDuLieu();
        var admin = await duLieu.TaiKhoan.SingleAsync();
        Assert.That(await TaoDichVu(duLieu, admin.Id, "ADMIN", false).LayQuyenHienTaiAsync(), Is.Empty);
        Assert.That(await TaoDichVu(duLieu, Guid.NewGuid(), "ADMIN").LayQuyenHienTaiAsync(), Is.Empty);
        Assert.That(await TaoDichVu(duLieu, Guid.Empty, "ADMIN").LaQuanTriPhanQuyenAsync(), Is.False);
        Assert.That(await TaoDichVu(duLieu, admin.Id).CoQuyenAsync("CHUA_TRIEN_KHAI", HoatDong.Xem), Is.False);
        Assert.That(await TaoDichVu(duLieu, admin.Id).CoQuyenAsync(DanhMucChucNang.PHONG_BAN, (HoatDong)999), Is.False);
    }

    [Test]
    public async Task LoiNguonDuLieuKhongThanhTuChoiQuyenVaHuyDuocTruyenAsync()
    {
        await using var duLieu = MoDuLieu();
        await duLieu.GetService<IMigrator>().MigrateAsync(MIGRATION_CU);
        var dichVu = TaoDichVu(duLieu, Guid.NewGuid(), "ADMIN");
        var loi = Assert.ThrowsAsync<LoiNghiepVuException>(async () => await dichVu.LayQuyenHienTaiAsync());
        Assert.That(loi!.MaHttp, Is.EqualTo(503));
        await duLieu.Database.MigrateAsync();
        using var huy = new CancellationTokenSource();
        huy.Cancel();
        Assert.That(async () => await dichVu.LayQuyenHienTaiAsync(huy.Token), Throws.InstanceOf<OperationCanceledException>());
    }

    [TestCase("Trung"), TestCase("SaiVaiTro"), TestCase("SaiChucNang"), TestCase("SaiEnum")]
    public async Task DatabaseChanDuLieuQuyenKhongHopLeAsync(string truongHop)
    {
        await KhoiTaoAsync();
        await using var duLieu = MoDuLieu();
        var vaiTro = await duLieu.VaiTro.SingleAsync(v => v.MaVaiTro == "ADMIN");
        var cn = await duLieu.ChucNang.SingleAsync(c => c.MaChucNang == DanhMucChucNang.PHONG_BAN);
        duLieu.VaiTro_Quyen.Add(new VaiTro_Quyen
        {
            VaiTroId = truongHop == "SaiVaiTro" ? Guid.NewGuid() : vaiTro.Id,
            ChucNangId = truongHop == "SaiChucNang" ? Guid.NewGuid() : cn.Id,
            HoatDong = truongHop == "SaiEnum" ? (HoatDong)999 : HoatDong.Xem
        });
        Assert.ThrowsAsync<DbUpdateException>(async () => await duLieu.SaveChangesAsync());
    }

    private sealed class ChanLuuGrant : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData duLieu,
            InterceptionResult<int> ketQua, CancellationToken huy = default)
        {
            if (duLieu.Context!.ChangeTracker.Entries<VaiTro_Quyen>().Any())
                throw new InvalidOperationException("Giả lập lỗi lưu quyền để kiểm rollback.");
            return base.SavingChangesAsync(duLieu, ketQua, huy);
        }
    }
}
