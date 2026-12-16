using System.Security.Claims;
using BoNhoDem.DungChung;
using DuAn.Api.Mien;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using ThongBao.Api.UngDung;
using ThongBao.Api.UngDung.Interfaces;
using ThongBao.Api.TiepNhan;
using MassTransit;

namespace KiemThu.Redis;

[TestFixture]
public class NghiepVuCacheKiemThu
{
    [Test]
    public async Task ThongKeDuAnVaGiaiDoanDuocVoHieuSauKhiLuuCongViec()
    {
        using var db = new DuAn.Api.DuLieuDichVu(new DbContextOptionsBuilder<DuAn.Api.DuLieuDichVu>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var da = Guid.NewGuid(); var gd = Guid.NewGuid();
        var viec = new GiaoViec { DuAnId = da, GiaiDoanId = gd };
        db.GiaoViec.Add(viec); await db.SaveChangesAsync();
        var cache = new CacheThu().Tao();
        var kho = new DuAn.Api.HaTang.Repositories.DuAnRepository(db, cache);
        var uow = new DuAn.Api.HaTang.DonViCongViec(db, cache);
        var banDau = (await kho.LayThongKeDuAnAsync([da], default))[da];
        var gdBanDau = (await kho.LayThongKeGiaiDoanAsync([gd], default))[gd];
        viec.TrangThaiViec = TrangThaiViec.DaDong;
        await uow.LuuAsync(default);
        var sau = (await kho.LayThongKeDuAnAsync([da], default))[da];
        var gdSau = (await kho.LayThongKeGiaiDoanAsync([gd], default))[gd];
        Assert.That(sau, Is.Not.EqualTo(banDau)); Assert.That(gdSau, Is.Not.EqualTo(gdBanDau));
    }

    [Test]
    public async Task ThongKeVanDocDuocSqlKhiRedisLoiVaDuAnRongTraVeKhong()
    {
        using var db = new DuAn.Api.DuLieuDichVu(new DbContextOptionsBuilder<DuAn.Api.DuLieuDichVu>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var id = Guid.NewGuid();
        var kho = new DuAn.Api.HaTang.Repositories.DuAnRepository(db, new CacheThu { Loi = true }.Tao());
        var ds = await kho.LayThongKeDuAnAsync([id], default);
        Assert.That(ds[id], Is.EqualTo(new DuAn.Api.UngDung.Interfaces.ThongKeTienDoDto(0, 0, 0)));
    }

    [Test]
    public async Task CacheChuaDocTheoNguoiDungVaVoHieuKhiDocMotHoacTatCa()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        var soLuong = new Dictionary<Guid, int> { [a] = 3, [b] = 8 }; var lanDem = 0;
        var kho = ProxyThu.Tao<IThongBaoRepository>((m, args) => m.Name switch
        {
            "DemChuaDocAsync" => Dem((Guid)args![0]!),
            "CoHopThuAsync" => Task.FromResult(true),
            "DanhDauAsync" => Doc((Guid)args![1]!, args[0] == null),
            _ => throw new NotSupportedException(m.Name)
        });
        Task<int> Dem(Guid id) { lanDem++; return Task.FromResult(soLuong[id]); }
        Task<int> Doc(Guid id, bool tatCa) { var cu = soLuong[id]; soLuong[id] = tatCa ? 0 : cu - 1; return Task.FromResult(cu - soLuong[id]); }
        var cache = new CacheThu().Tao();
        var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        void DoiNguoi(Guid id) => http.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("NhanVienId", id.ToString())], "thu"));
        var service = new ThongBaoService(kho, null!, null!, null!, http, cache);
        DoiNguoi(a);
        Assert.That(await service.DemChuaDocAsync(default), Is.EqualTo(3));
        Assert.That(await service.DemChuaDocAsync(default), Is.EqualTo(3));
        Assert.That(lanDem, Is.EqualTo(1));
        DoiNguoi(b); Assert.That(await service.DemChuaDocAsync(default), Is.EqualTo(8));
        DoiNguoi(a);
        await service.DanhDauAsync(Guid.NewGuid(), default);
        Assert.That(await service.DemChuaDocAsync(default), Is.EqualTo(2));
        await service.DanhDauTatCaAsync(default);
        Assert.That(await service.DemChuaDocAsync(default), Is.Zero);
        DoiNguoi(b); Assert.That(await service.DemChuaDocAsync(default), Is.EqualTo(8));
        Assert.That(lanDem, Is.EqualTo(4));
    }

    [Test]
    public async Task SuKienThongBaoVoHieuCaNguoiNhanOffline()
    {
        var id = Guid.NewGuid(); var cacheRedis = new CacheThu(); var cache = cacheRedis.Tao();
        var nhom = "ThongBao:chua-doc:" + id.ToString("N");
        await cache.LayAsync(nhom, "so-luong", () => Task.FromResult(0), default);
        var kho = ProxyThu.Tao<IThongBaoRepository>((m, _) => m.Name == "LayNguoiNhanAsync"
            ? Task.FromResult(new[] { id }) : throw new NotSupportedException(m.Name));
        var context = ProxyThu.Tao<ConsumeContext<ThongBaoDaLuuEvent>>((m, _) => m.Name switch
        {
            "get_Message" => new ThongBaoDaLuuEvent(Guid.NewGuid()),
            "get_CancellationToken" => CancellationToken.None,
            _ => throw new NotSupportedException(m.Name)
        });
        var consumer = new HienThiThongBaoConsumer(kho, null!, new BangKetNoiThongBao(), cacheRedis, cache);
        await consumer.Consume(context);
        Assert.That(await cache.LayAsync(nhom, "so-luong", () => Task.FromResult(1), default), Is.EqualTo(1));
    }
}
