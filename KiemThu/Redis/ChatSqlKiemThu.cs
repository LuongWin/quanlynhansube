using System.Security.Claims;
using KiemThu.Redis;
using MassTransit;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NhanSuMoi.HopDong;
using NUnit.Framework;
using TepTin.DungChung;
using ThongBao.Api.Chat;
using ThongBao.Api.UngDung;

namespace KiemThu.Chat;

[TestFixture, NonParallelizable]
public partial class ChatSqlKiemThu
{
    private DbContextOptions<ThongBao.Api.DuLieuDichVu> options = null!;
    private readonly Guid owner = Guid.NewGuid(), deputy = Guid.NewGuid(), member = Guid.NewGuid(), outsider = Guid.NewGuid();
    private readonly IDataProtectionProvider protector = new EphemeralDataProtectionProvider();
    private readonly List<ChatThayDoiEvent> events = new();
    private readonly HashSet<Guid> disabled = new();

    [OneTimeSetUp]
    public async Task TaoDb()
    {
        var conn = Environment.GetEnvironmentVariable("CHAT_SQL_KIEM_THU");
        if (string.IsNullOrEmpty(conn)) Assert.Ignore("Đặt CHAT_SQL_KIEM_THU trỏ database ChatKiemThu riêng.");
        if (!new SqlConnectionStringBuilder(conn!).InitialCatalog.StartsWith("ChatKiemThu", StringComparison.Ordinal))
            throw new InvalidOperationException("Chỉ được dùng database kiểm thử có tiền tố ChatKiemThu.");
        options = new DbContextOptionsBuilder<ThongBao.Api.DuLieuDichVu>().UseSqlServer(conn).Options;
        await using var db = new ThongBao.Api.DuLieuDichVu(options);
        await db.Database.MigrateAsync();
    }
    [OneTimeTearDown]
    public async Task XoaDb()
    {
        if (options == null) return;
        await using var db = new ThongBao.Api.DuLieuDichVu(options); await db.Database.EnsureDeletedAsync();
    }
    [SetUp]
    public void Reset() { events.Clear(); disabled.Clear(); }

    private sealed class NguCanhThu : IHttpContextAccessor { public HttpContext? HttpContext { get; set; } }
    private ChatService Service(ThongBao.Api.DuLieuDichVu db, Guid user, IPublishEndpoint? realPublish = null, IKhoTepTin? realFiles = null)
    {
        var http = new NguCanhThu { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.ToString())], "thu")) } };
        var publish = ProxyThu.Tao<IPublishEndpoint>((m, a) =>
        {
            if (a?.FirstOrDefault() is ChatThayDoiEvent evt) events.Add(evt);
            return Task.CompletedTask;
        });
        var files = ProxyThu.Tao<IKhoTepTin>((_, _) => throw new AssertionException("Không được truy cập tệp trong kiểm thử này."));
        return new ChatService(db, new ThongBao.Api.HaTang.DonViCongViec(db), new DanhBaThu(user, disabled), realPublish ?? publish, http, protector, realFiles ?? files);
    }
    private sealed class DanhBaThu(Guid user, HashSet<Guid> disabled) : IDanhBaChatClient
    {
        public Task<XacNhanChatResponse> XacNhanAsync(Guid[] ids, CancellationToken ct)
        {
            if (ids.Append(user).Any(disabled.Contains)) throw new LoiNghiepVuException(422, "Tài khoản ngừng hoạt động.");
            TaiKhoanChatDto Profile(Guid id) => new(id, id, "Người " + id.ToString("N")[..4], null, null);
            return Task.FromResult(new XacNhanChatResponse(Profile(user), ids.Append(user).Distinct().Select(Profile).ToArray()));
        }
        public Task<TaiKhoanChatDto[]> TimAsync(string? q, CancellationToken ct) => Task.FromResult(Array.Empty<TaiKhoanChatDto>());
    }
    private async Task<HoiThoaiChatDto> Tao(ThongBao.Api.DuLieuDichVu db) =>
        await Service(db, owner).TaoNhomAsync(new("Nhóm kiểm thử", [deputy, member], "Mô tả"), default);

    [Test]
    public async Task GioTinSauDocSqlVanLaUtcVaKhongMatQuyenSuaTrongMuoiLamPhut()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var nhom = await Tao(db);
        var gui = await Service(db, owner).GuiAsync(new(nhom.Id, "Giờ UTC"), null, default);
        db.ChangeTracker.Clear();
        var doc = await Service(db, owner).LayTinAsync(gui.Id, default);
        Assert.That(doc.ThoiGianGui.Kind, Is.EqualTo(DateTimeKind.Utc));
        Assert.That(doc.ThoiGianGui, Is.EqualTo(gui.ThoiGianGui));
        Assert.That(JsonSystem(doc), Does.Contain("Z\""));
        await Service(db, owner).SuaAsync(gui.Id, "Đọc lại vẫn sửa được", false, default);
        db.ChangeTracker.Clear();
        var sua = await Service(db, owner).LayTinAsync(gui.Id, default);
        Assert.That(sua.NgayCapNhat!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
        Assert.That(DateTime.UtcNow - sua.ThoiGianGui, Is.LessThan(TimeSpan.FromMinutes(15)));
    }

    [Test]
    public async Task DongBoDocDuNhieuTrangVaCapNhatTinCu()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var nhom = await Tao(db);
        var baoVe = protector.CreateProtector("TruyenThong.Chat.NoiDung.v1");
        db.Set<TinNhanChat>().AddRange(Enumerable.Range(1, 151).Select(so => new TinNhanChat {
            HoiThoaiId = nhom.Id, NguoiGuiId = owner, TenNguoiGui = "Kiểm thử", NoiDungBaoVe = baoVe.Protect("Tin " + so) }));
        await db.SaveChangesAsync();
        var dichVu = Service(db, owner);
        var lichSu = await dichVu.LichSuAsync(nhom.Id, 0, 100, null, default);
        var dau = await db.Set<TinNhanChat>().Where(t => t.HoiThoaiId == nhom.Id).OrderBy(t => t.ThuTu).FirstAsync();
        await dichVu.SuaAsync(dau.Id, null, true, default);
        var chiTiet = await dichVu.ChiTietAsync(nhom.Id, default);
        var trangDau = await dichVu.DongBoAsync(nhom.Id, dau.ThuTu, null, chiTiet.PhienBan, 100, default);
        var trangTiep = await dichVu.DongBoAsync(nhom.Id, dau.ThuTu, trangDau.Sau, trangDau.PhienBan, 100, default);
        Assert.That(lichSu.Length, Is.EqualTo(100)); Assert.That(trangDau.ConTiep, Is.True);
        Assert.That(trangDau.DuLieu[0].DaThuHoi, Is.True); Assert.That(trangDau.DuLieu[0].NoiDung, Is.EqualTo("Tin nhắn đã thu hồi"));
        Assert.That(trangDau.DuLieu.Concat(trangTiep.DuLieu).Select(t => t.Id).Distinct().Count(), Is.EqualTo(151));
        Assert.That(trangTiep.ConTiep, Is.False); Assert.That(trangTiep.ConTinCu, Is.False);
    }

    [Test]
    public async Task DongBoTuChoiPhienBanCuVaNguoiBiXoa()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var nhom = await Tao(db); var dichVu = Service(db, owner);
        var tin = await dichVu.GuiAsync(new(nhom.Id, "Trước khi sửa"), null, default);
        var chiTiet = await dichVu.ChiTietAsync(nhom.Id, default);
        await dichVu.SuaAsync(tin.Id, "Sau khi sửa", false, default);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(() => dichVu.DongBoAsync(nhom.Id, tin.ThuTu, null, chiTiet.PhienBan, 100, default))!.MaHttp, Is.EqualTo(409));
        await dichVu.XoaAsync(nhom.Id, member, default);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(() => Service(db, member).DongBoAsync(nhom.Id, null, null, null, 100, default))!.MaHttp, Is.EqualTo(403));
    }

    [Test]
    public async Task DongBoTonTrongMocThamGiaVaKhoaGuiChiTraChoNguoiGui()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var nhom = await Tao(db); var dichVu = Service(db, owner);
        var cu = await dichVu.GuiAsync(new(nhom.Id, "Tin cũ"), "khoa-rieng-" + Guid.NewGuid(), default);
        await dichVu.ThemAsync(nhom.Id, new([outsider], false), default);
        var moi = await dichVu.GuiAsync(new(nhom.Id, "Tin mới", TraLoiId: cu.Id), Guid.NewGuid().ToString(), default);
        var trang = await Service(db, outsider).DongBoAsync(nhom.Id, null, null, null, 100, default);
        Assert.That(trang.DuLieu.Select(t => t.Id), Is.EquivalentTo(new[] { moi.Id }));
        Assert.That(trang.DuLieu[0].TrichDan, Is.EqualTo("Tin nhắn trước khi bạn tham gia"));
        Assert.That(trang.DuLieu[0].MaYeuCau, Is.Null); Assert.That(trang.ConTinCu, Is.False);
        Assert.That((await dichVu.LayTinAsync(moi.Id, default)).MaYeuCau, Is.Not.Null);
    }

    [Test]
    public async Task PhanTrangHoiThoaiVuotMotTramVaKhongTraNhomNguoiKhac()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var tuKhoa = "KT_DongBo_" + Guid.NewGuid().ToString("N");
        db.Set<HoiThoaiChat>().AddRange(Enumerable.Range(1, 105).Select(so => {
            var nhom = new HoiThoaiChat { LaNhom = true, Ten = tuKhoa + so };
            nhom.ThanhVien.Add(new ThanhVienChat { HoiThoaiId = nhom.Id, TaiKhoanId = owner, HoTen = "Kiểm thử" }); return nhom;
        }));
        await db.SaveChangesAsync(); var dichVu = Service(db, owner);
        var dau = await dichVu.DanhSachTrangAsync(0, 100, tuKhoa, default);
        var tiep = await dichVu.DanhSachTrangAsync(dau.BoQuaTiep, 100, tuKhoa, default);
        Assert.That(dau.DuLieu.Length, Is.EqualTo(100)); Assert.That(dau.ConTiep, Is.True);
        Assert.That(tiep.DuLieu.Length, Is.EqualTo(5)); Assert.That(tiep.ConTiep, Is.False);
        Assert.That((await Service(db, outsider).DanhSachTrangAsync(0, 100, tuKhoa, default)).DuLieu, Is.Empty);
    }

    [Test]
    public async Task GuiRetrySuaThuHoiVaNoiDungKhongLuuRo()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var h = await Tao(db); var service = Service(db, owner);
        var request = new GuiChat(h.Id, "Nội dung riêng tư"); var key = Guid.NewGuid().ToString();
        var a = await service.GuiAsync(request, key, default); var b = await service.GuiAsync(request, key, default);
        Assert.That(b.Id, Is.EqualTo(a.Id)); Assert.That(await db.Set<TinNhanChat>().CountAsync(t => t.HoiThoaiId == h.Id), Is.EqualTo(1));
        Assert.That((await db.Set<TinNhanChat>().SingleAsync(t => t.Id == a.Id)).NoiDungBaoVe, Does.Not.Contain("Nội dung riêng tư"));
        Assert.ThrowsAsync<LoiNghiepVuException>(() => service.GuiAsync(request with { NoiDung = "Khác" }, key, default));
        var edit = await service.SuaAsync(a.Id, "Đã sửa", false, default); Assert.That(edit.NoiDung, Is.EqualTo("Đã sửa"));
        var recall = await service.SuaAsync(a.Id, null, true, default); Assert.That(recall.DaThuHoi, Is.True);
        Assert.That(JsonSystem(events), Does.Not.Contain("Nội dung riêng tư"));
    }
    private static string JsonSystem(object o) => System.Text.Json.JsonSerializer.Serialize(o);

    [Test]
    public async Task NguoiNgoaiVaNguoiBiXoaKhongDocGuiHoacJoin()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var h = await Tao(db);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(() => Service(db, outsider).LichSuAsync(h.Id, 0, 50, null, default))!.MaHttp, Is.EqualTo(403));
        await Service(db, owner).XoaAsync(h.Id, member, default);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(() => Service(db, member).GuiAsync(new(h.Id, "Không được gửi"), null, default))!.MaHttp, Is.EqualTo(403));
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(() => Service(db, member).LayAsync(h.Id, default))!.MaHttp, Is.EqualTo(403));
        var hub = new ChatHub(db, new KetNoiChat(), new CacheThu())
        { Context = new ChatRealtimeKiemThu.ContextThu("bi-xoa", member) };
        Assert.ThrowsAsync<Microsoft.AspNetCore.SignalR.HubException>(() => hub.JoinChat(h.Id));
    }

    [Test]
    public async Task ChuyenTruongNhomVaRoiNhomTuChonPhoNhom()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var h = await Tao(db);
        await Service(db, owner).DoiVaiTroAsync(h.Id, deputy, VaiTroChat.PhoNhom, default);
        await Service(db, owner).RoiAsync(h.Id, null, default);
        var detail = await Service(db, deputy).ChiTietAsync(h.Id, default);
        Assert.That(detail.VaiTroCuaToi, Is.EqualTo(VaiTroChat.TruongNhom));
        Assert.That(detail.ThanhVien.Count(t => t.VaiTro == VaiTroChat.TruongNhom), Is.EqualTo(1));
        Assert.That(detail.ThanhVienIds, Does.Not.Contain(owner));
        await Service(db, deputy).DoiVaiTroAsync(h.Id, member, VaiTroChat.TruongNhom, default);
        Assert.That((await Service(db, deputy).ChiTietAsync(h.Id, default)).VaiTroCuaToi, Is.EqualTo(VaiTroChat.ThanhVien));
    }

    [Test]
    public async Task LuuTruChiQuanTriVaGioiHanLichSu()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var h = await Tao(db); var s = Service(db, owner);
        var cu = await s.GuiAsync(new(h.Id, "Tin trước khi tham gia"), null, default);
        await s.ThemAsync(h.Id, new([outsider], false), default);
        Assert.That(await Service(db, outsider).LichSuAsync(h.Id, 0, 50, null, default), Is.Empty);
        Assert.ThrowsAsync<LoiNghiepVuException>(() => Service(db, outsider).GuiAsync(new(h.Id, "Trả lời", TraLoiId: cu.Id), null, default));
        await s.CaiDatAsync(h.Id, "chi-quan-tri", true, default);
        Assert.ThrowsAsync<LoiNghiepVuException>(() => Service(db, member).GuiAsync(new(h.Id, "Bị chặn"), null, default));
        await s.CaiDatAsync(h.Id, "luu-tru", true, default);
        Assert.ThrowsAsync<LoiNghiepVuException>(() => s.GuiAsync(new(h.Id, "Đã lưu trữ"), null, default));
        await s.CaiDatAsync(h.Id, "luu-tru", false, default);
        Assert.That((await s.GuiAsync(new(h.Id, "Đã mở lại"), null, default)).NoiDung, Is.EqualTo("Đã mở lại"));
    }

    [Test]
    public async Task DaDocDenKhongLuiVaKhongDanhDauTinDenSau()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var h = await Tao(db); var s = Service(db, owner);
        var a = await s.GuiAsync(new(h.Id, "Một"), null, default); var b = await s.GuiAsync(new(h.Id, "Hai"), null, default);
        var r = Service(db, member); await r.DaDocAsync(h.Id, a.ThuTu, default);
        Assert.That((await r.ChiTietAsync(h.Id, default)).SoTinNhanChuaDoc, Is.EqualTo(1));
        await r.DaDocAsync(h.Id, b.ThuTu, default); await r.DaDocAsync(h.Id, a.ThuTu, default);
        Assert.That((await r.ChiTietAsync(h.Id, default)).SoTinNhanChuaDoc, Is.Zero);
    }

    [Test]
    public async Task HaiThaoTacDongThoiKhongGhiDeQuyen()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var h = await Tao(db);
        await using var db2 = new ThongBao.Api.DuLieuDichVu(options);
        await Service(db2, owner).LayAsync(h.Id, default); // giữ rowversion cũ
        await Service(db, owner).DoiVaiTroAsync(h.Id, deputy, VaiTroChat.TruongNhom, default);
        Assert.ThrowsAsync<LoiXungDotDuLieuException>(() => Service(db2, owner).DoiVaiTroAsync(h.Id, member, VaiTroChat.TruongNhom, default));
        db.ChangeTracker.Clear();
        var detail = await Service(db, deputy).ChiTietAsync(h.Id, default);
        Assert.That(detail.ThanhVien.Count(t => t.VaiTro == VaiTroChat.TruongNhom), Is.EqualTo(1));
    }

    [Test]
    public async Task TinNhanVaOutboxLuuCungGiaoDichKhongGuiNoiDungRo()
    {
        var services = new ServiceCollection(); services.AddLogging();
        services.AddDbContext<ThongBao.Api.DuLieuDichVu>(o => o.UseSqlServer(Environment.GetEnvironmentVariable("CHAT_SQL_KIEM_THU")));
        services.AddMassTransit(x =>
        {
            x.AddEntityFrameworkOutbox<ThongBao.Api.DuLieuDichVu>(o => { o.UseSqlServer(); o.UseBusOutbox(); });
            x.UsingInMemory((_, _) => { });
        });
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ThongBao.Api.DuLieuDichVu>();
        var service = Service(db, owner, scope.ServiceProvider.GetRequiredService<IPublishEndpoint>());
        var h = await service.TaoNhomAsync(new("Nhóm outbox", [member], null), default);
        var tin = await service.GuiAsync(new(h.Id, "Bí mật không được đưa vào broker"), Guid.NewGuid().ToString(), default);
        Assert.That(await db.Set<TinNhanChat>().AnyAsync(t => t.Id == tin.Id), Is.True);
        var rows = await db.Set<MassTransit.EntityFrameworkCoreIntegration.OutboxMessage>().Where(m => m.MessageType.Contains(nameof(ChatThayDoiEvent))).ToArrayAsync();
        Assert.That(rows.Length, Is.GreaterThanOrEqualTo(2));
        Assert.That(rows.Any(m => m.Body.Contains(tin.Id.ToString(), StringComparison.OrdinalIgnoreCase)), Is.True);
        Assert.That(rows.Any(m => m.Body.Contains("Bí mật")), Is.False);
        Assert.That(rows.Any(m => m.Body.Contains("noiDung", StringComparison.OrdinalIgnoreCase)), Is.False);
    }

    [Test]
    public async Task TepChiChoThanhVienDocVaKhongTaiSauThuHoi()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var h = await Tao(db);
        var meta = new TepTinResponse(Guid.NewGuid(), "kiemthu.pdf", "application/pdf", 10, DateTime.UtcNow, owner);
        var soLanMo = 0;
        var kho = ProxyThu.Tao<IKhoTepTin>((m, args) =>
        {
            Assert.That(((PhamViTepTin)args![0]!).DoiTuongId, Is.EqualTo(h.Id));
            if (m.Name == "LayDanhSachAsync") return Task.FromResult(new[] { meta });
            if (m.Name == "MoAsync") { soLanMo++; return Task.FromResult(new NoiDungTepTin(new MemoryStream([1, 2]), meta)); }
            throw new NotSupportedException(m.Name);
        });
        var ownerService = Service(db, owner, realFiles: kho);
        Assert.ThrowsAsync<LoiNghiepVuException>(() => Service(db, member, realFiles: kho).GuiAsync(new(h.Id, "Mạo nhận tệp", "file", TepId: meta.Id), null, default));
        var tin = await ownerService.GuiAsync(new(h.Id, "Tệp đã quét", "file", TepId: meta.Id), null, default);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(() => ownerService.GuiAsync(new(h.Id, "Dùng lại tệp", "file", TepId: meta.Id), null, default))!.MaHttp, Is.EqualTo(409));
        TepChatController Controller(Guid user) => new(Service(db, user, realFiles: kho), db, kho)
        { ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext { HttpContext = new DefaultHttpContext() } };
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(() => Controller(outsider).TaiXuong(h.Id, meta.Id, default))!.MaHttp, Is.EqualTo(403));
        var result = (Microsoft.AspNetCore.Mvc.FileStreamResult)await Controller(member).TaiXuong(h.Id, meta.Id, default);
        result.FileStream.Dispose(); Assert.That(soLanMo, Is.EqualTo(1));
        await ownerService.XoaAsync(h.Id, member, default);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(() => Controller(member).TaiXuong(h.Id, meta.Id, default))!.MaHttp, Is.EqualTo(403));
        await ownerService.SuaAsync(tin.Id, null, true, default);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(() => Controller(deputy).TaiXuong(h.Id, meta.Id, default))!.MaHttp, Is.EqualTo(404));
        Assert.That(soLanMo, Is.EqualTo(1));
    }

    [Test]
    public async Task NguoiKeNhiemBoQuaTaiKhoanDaNgungHoatDong()
    {
        await using var db = new ThongBao.Api.DuLieuDichVu(options); var h = await Tao(db);
        await Service(db, owner).DoiVaiTroAsync(h.Id, deputy, VaiTroChat.PhoNhom, default);
        disabled.Add(deputy);
        await Service(db, owner).RoiAsync(h.Id, null, default);
        Assert.That((await Service(db, member).ChiTietAsync(h.Id, default)).VaiTroCuaToi, Is.EqualTo(VaiTroChat.TruongNhom));
    }

    [Test]
    public async Task HaiYeuCauMoChatRiengChiTaoMotHoiThoai()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        await using var db1 = new ThongBao.Api.DuLieuDichVu(options);
        await using var db2 = new ThongBao.Api.DuLieuDichVu(options);
        var results = await Task.WhenAll(Service(db1, a).TrucTiepAsync(b, default), Service(db2, b).TrucTiepAsync(a, default));
        Assert.That(results[0].Id, Is.EqualTo(results[1].Id));
    }
}
