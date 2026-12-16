using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NghiPhep.Api.Mien;
using NghiPhep.Api.UngDung;
using NghiPhep.Api.UngDung.Interfaces;
using NUnit.Framework;
using TepTin.DungChung;
using ThongBao.Api.UngDung;
using ThongBao.Api.UngDung.Interfaces;

namespace KiemThu.TepTin;

[TestFixture]
public class KiemTraDinhKemNghiepVu
{
    private WebApplication ungDung = null!;
    private HttpClient http = null!;
    private string thuMuc = "";
    private readonly Guid chuDon = Guid.NewGuid();
    private readonly Guid nguoiDuyet = Guid.NewGuid();
    private readonly Guid nguoiNgoai = Guid.NewGuid();
    private DonTu don = null!;
    private ThongBao.Api.Mien.ThongBao tin = null!;
    private BoQuetDoiTrangThai boQuet = null!;
    private string DiaChiDon => $"/api/don-tu/{don.Id}/tep-dinh-kem";
    private string DiaChiTin => $"/api/thong-bao/{tin.Id}/tep-dinh-kem";

    [SetUp]
    public async Task KhoiTaoAsync()
    {
        thuMuc = Path.Combine(TestContext.CurrentContext.WorkDirectory, "nghiep-vu-thu-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(thuMuc);
        don = new DonTu { NhanVienId = chuDon, NguoiDuyetId = nguoiDuyet };
        tin = new ThongBao.Api.Mien.ThongBao { NguoiGuiId = chuDon };
        var tao = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = thuMuc });
        tao.WebHost.UseTestServer();
        tao.Logging.ClearProviders();
        tao.Services.ThemTepTinDungChung();
        tao.Services.AddControllers().AddApplicationPart(typeof(NghiPhep.Api.Controllers.TepDonTuController).Assembly)
            .AddApplicationPart(typeof(ThongBao.Api.Controllers.TepThongBaoController).Assembly);
        tao.Services.AddHttpContextAccessor();
        var khoDon = DispatchProxy.Create<IDonTuRepository, KhoNghiepVuThu>();
        var khoTin = DispatchProxy.Create<IThongBaoRepository, KhoNghiepVuThu>();
        foreach (var kho in new object[] { khoDon, khoTin })
        {
            var giaLap = (KhoNghiepVuThu)kho;
            giaLap.Don = don;
            giaLap.Tin = tin;
            giaLap.NguoiNhanId = nguoiDuyet;
        }
        tao.Services.AddScoped<IDonTuService>(_ => new DonTuService(khoDon, null!, null!, null!));
        tao.Services.AddScoped<IThongBaoService>(phamVi => new ThongBaoService(khoTin, null!, null!, null!, phamVi.GetRequiredService<IHttpContextAccessor>(), null!));
        boQuet = new BoQuetDoiTrangThai();
        tao.Services.AddSingleton<IQuetTepTin>(boQuet);
        tao.Services.AddAuthentication("Thu").AddScheme<AuthenticationSchemeOptions, NguoiDungThu>("Thu", _ => { });
        tao.Services.AddAuthorization();
        ungDung = tao.Build();
        ungDung.Use(async (nguCanh, tiepTheo) =>
        {
            try { await tiepTheo(); }
            catch (NghiPhep.Api.UngDung.LoiNghiepVuException loi) { nguCanh.Response.StatusCode = loi.MaHttp; }
            catch (ThongBao.Api.UngDung.LoiNghiepVuException loi) { nguCanh.Response.StatusCode = loi.MaHttp; }
        });
        ungDung.UseAuthentication();
        ungDung.UseAuthorization();
        ungDung.MapControllers();
        await ungDung.StartAsync();
        http = ungDung.GetTestClient();
        DoiNguoi(chuDon);
    }

    [TearDown]
    public async Task DonDepAsync()
    {
        http.Dispose();
        await ungDung.DisposeAsync();
        var dich = Path.GetFullPath(thuMuc);
        var goc = Path.GetFullPath(TestContext.CurrentContext.WorkDirectory) + Path.DirectorySeparatorChar;
        if (!dich.StartsWith(goc, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(dich).StartsWith("nghiep-vu-thu-"))
            throw new InvalidOperationException("Thư mục dọn không thuộc fixture.");
        Directory.Delete(dich, true);
    }

    private void DoiNguoi(Guid nhanVienId, string? vaiTro = null)
    {
        http.DefaultRequestHeaders.Clear();
        http.DefaultRequestHeaders.Add("Authorization", Guid.NewGuid().ToString());
        http.DefaultRequestHeaders.Add("X-NhanVien", nhanVienId.ToString());
        if (vaiTro != null) http.DefaultRequestHeaders.Add("X-VaiTro", vaiTro);
    }

    private async Task<HttpResponseMessage> TaiLenAsync(string diaChi)
    {
        using var duLieu = new MultipartFormDataContent();
        duLieu.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("Tệp của bản ghi nghiệp vụ")), "file", "ho-so.txt");
        return await http.PostAsync(diaChi, duLieu);
    }

    private async Task<Guid> TaoTepAsync(string diaChi)
    {
        var traLoi = await TaiLenAsync(diaChi);
        Assert.That(traLoi.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        return (await traLoi.Content.ReadFromJsonAsync<TepTinResponse>())!.Id;
    }

    [Test]
    public async Task ChuDonTaoDocXoaTepChoDuyetAsync()
    {
        var quyen = await http.GetFromJsonAsync<QuyenTepDinhKemResponse>(DiaChiDon + "/quyen");
        Assert.That(quyen!.CoQuyenTaiLen && quyen.CoQuyenXoa, Is.True);
        var tepId = await TaoTepAsync(DiaChiDon);
        Assert.That((await http.GetAsync(DiaChiDon + "/" + tepId)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await http.DeleteAsync(DiaChiDon + "/" + tepId)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    [TestCase(null)]
    [TestCase("ADMIN")]
    [TestCase("DIRECTOR")]
    public async Task NguoiDuyetVaQuanTriChiDocTepDonAsync(string? vaiTro)
    {
        var tepId = await TaoTepAsync(DiaChiDon);
        DoiNguoi(vaiTro == null ? nguoiDuyet : nguoiNgoai, vaiTro);
        var quyen = await http.GetFromJsonAsync<QuyenTepDinhKemResponse>(DiaChiDon + "/quyen");
        Assert.That(quyen!.CoQuyenTaiLen || quyen.CoQuyenXoa, Is.False);
        Assert.That((await http.GetAsync(DiaChiDon + "/" + tepId)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await TaiLenAsync(DiaChiDon)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await http.DeleteAsync(DiaChiDon + "/" + tepId)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task NguoiNgoaiKhongDocDuocDonDuBietIdAsync()
    {
        var tepId = await TaoTepAsync(DiaChiDon);
        DoiNguoi(nguoiNgoai, "MANAGER");
        foreach (var duoi in new[] { "", "/quyen", "/" + tepId })
            Assert.That((await http.GetAsync(DiaChiDon + duoi)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [TestCase(TrangThaiDon.DaDuyet)]
    [TestCase(TrangThaiDon.TuChoi)]
    [TestCase(TrangThaiDon.DaHuy)]
    public async Task DonDaXuLyVanDocNhungKhongGhiAsync(TrangThaiDon trangThai)
    {
        var tepId = await TaoTepAsync(DiaChiDon);
        don.TrangThaiDon = trangThai;
        Assert.That((await http.GetAsync(DiaChiDon + "/" + tepId)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await TaiLenAsync(DiaChiDon)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await http.DeleteAsync(DiaChiDon + "/" + tepId)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task DonDoiTrangThaiTrongLucQuetKhongCongBoTepAsync()
    {
        boQuet.SauQuet = () => don.TrangThaiDon = TrangThaiDon.DaDuyet;
        Assert.That((await TaiLenAsync(DiaChiDon)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(Directory.EnumerateFiles(thuMuc, "*", SearchOption.AllDirectories), Is.Empty);
    }

    [Test]
    public async Task NguoiGuiThuCongQuanLyTepAsync()
    {
        var tepId = await TaoTepAsync(DiaChiTin);
        Assert.That((await http.GetFromJsonAsync<QuyenTepDinhKemResponse>(DiaChiTin + "/quyen"))!.CoQuyenXoa, Is.True);
        Assert.That((await http.DeleteAsync(DiaChiTin + "/" + tepId)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    [TestCase(null)]
    [TestCase("ADMIN")]
    public async Task NguoiNhanThongBaoKhongThemXoaTepAsync(string? vaiTro)
    {
        var tepId = await TaoTepAsync(DiaChiTin);
        DoiNguoi(nguoiDuyet, vaiTro);
        Assert.That((await http.GetAsync(DiaChiTin + "/" + tepId)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await http.GetFromJsonAsync<QuyenTepDinhKemResponse>(DiaChiTin + "/quyen"))!.CoQuyenTaiLen, Is.False);
        Assert.That((await TaiLenAsync(DiaChiTin)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await http.DeleteAsync(DiaChiTin + "/" + tepId)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [TestCase("ADMIN")]
    [TestCase("DIRECTOR")]
    [TestCase("MANAGER")]
    public async Task RoleChungKhongMoDuocTinNgoaiPhamViAsync(string vaiTro)
    {
        var tepId = await TaoTepAsync(DiaChiTin);
        DoiNguoi(nguoiNgoai, vaiTro);
        foreach (var duoi in new[] { "", "/quyen", "/" + tepId })
            Assert.That((await http.GetAsync(DiaChiTin + duoi)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task TinHeThongKhongChoNguoiThucHienThemTepAsync()
    {
        tin.Nguon = "NghiPhep";
        Assert.That((await TaiLenAsync(DiaChiTin)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        DoiNguoi(nguoiDuyet);
        Assert.That((await http.GetAsync(DiaChiTin)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await TaiLenAsync(DiaChiTin)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task KhongDungIdHopThuLamIdThongBaoAsync()
    {
        DoiNguoi(nguoiDuyet);
        Assert.That((await http.GetAsync($"/api/thong-bao/{Guid.NewGuid()}/tep-dinh-kem")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task KhongLayTepDonQuaRouteThongBaoAsync()
    {
        var tepId = await TaoTepAsync(DiaChiDon);
        Assert.That((await http.GetAsync(DiaChiTin + "/" + tepId)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task HaiNghiepVuChanVoDanhAsync()
    {
        http.DefaultRequestHeaders.Clear();
        foreach (var diaChi in new[] { DiaChiDon, DiaChiTin })
            Assert.That((await http.GetAsync(diaChi)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}

public class KhoNghiepVuThu : DispatchProxy
{
    public DonTu Don { get; set; } = null!;
    public ThongBao.Api.Mien.ThongBao Tin { get; set; } = null!;
    public Guid NguoiNhanId { get; set; }
    protected override object? Invoke(MethodInfo? ham, object?[]? thamSo)
    {
        if (ham?.Name == "LayDeKiemTraQuyenTepAsync")
            return ham.DeclaringType == typeof(IDonTuRepository)
                ? Task.FromResult<DonTu?>((Guid)thamSo![0]! == Don.Id ? Don : null)
                : Task.FromResult<ThongBao.Api.Mien.ThongBao?>((Guid)thamSo![0]! == Tin.Id ? Tin : null);
        if (ham?.Name == "CoNguoiNhanThongBaoAsync")
            return Task.FromResult((Guid)thamSo![0]! == Tin.Id && (Guid)thamSo[1]! == NguoiNhanId);
        throw new InvalidOperationException("Bộ thử quyền không được thực thi tác vụ nghiệp vụ khác.");
    }
}

public sealed class BoQuetDoiTrangThai : IQuetTepTin
{
    public Action? SauQuet { get; set; }
    public Task QuetAsync(Stream noiDung, CancellationToken huy) { SauQuet?.Invoke(); return Task.CompletedTask; }
}
