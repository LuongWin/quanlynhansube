using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using TepTin.DungChung;

namespace KiemThu.TepTin;

[TestFixture]
public class KiemTraTaiLen
{
    private WebApplication ungDung = null!;
    private HttpClient http = null!;
    private string thuMuc = "";
    private readonly Guid nguoiA = Guid.NewGuid();
    private readonly Guid nguoiB = Guid.NewGuid();
    private BoQuetThu boQuet = null!;
    private static readonly byte[] AnhPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aN1UAAAAASUVORK5CYII=");

    [SetUp]
    public async Task KhoiTaoAsync()
    {
        thuMuc = Path.Combine(TestContext.CurrentContext.WorkDirectory, "tep-thu-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(thuMuc, "wwwroot"));
        var tao = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = thuMuc, WebRootPath = Path.Combine(thuMuc, "wwwroot") });
        tao.WebHost.UseTestServer();
        tao.Logging.ClearProviders();
        tao.Services.ThemTepTinDungChung();
        tao.Services.AddControllers().AddApplicationPart(typeof(HRM.Api.Controllers.FileUploadController).Assembly);
        boQuet = new BoQuetThu();
        tao.Services.AddSingleton<IQuetTepTin>(boQuet);
        tao.Services.AddAuthentication("Thu").AddScheme<AuthenticationSchemeOptions, NguoiDungThu>("Thu", _ => { });
        tao.Services.AddAuthorization();
        ungDung = tao.Build();
        ungDung.UseAuthentication();
        ungDung.UseAuthorization();
        ungDung.MapControllers();
        await ungDung.StartAsync();
        http = ungDung.GetTestClient();
        http.DefaultRequestHeaders.Add("Authorization", nguoiA.ToString());
    }

    [TearDown]
    public async Task DonDepAsync()
    {
        http.Dispose();
        await ungDung.DisposeAsync();
        var goc = Path.GetFullPath(TestContext.CurrentContext.WorkDirectory) + Path.DirectorySeparatorChar;
        var dich = Path.GetFullPath(thuMuc);
        if (!dich.StartsWith(goc, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(dich).StartsWith("tep-thu-"))
            throw new InvalidOperationException("Không được xóa thư mục ngoài phạm vi kiểm thử.");
        Directory.Delete(dich, true);
    }

    private async Task<HttpResponseMessage> TaiLenAsync(string ten, byte[] noiDung, string diaChi = "/api/tep-tin")
    {
        using var duLieu = new MultipartFormDataContent();
        duLieu.Add(new ByteArrayContent(noiDung), "file", ten);
        return await http.PostAsync(diaChi, duLieu);
    }

    [Test]
    public async Task TaiLenDocLaiTaiXuongVaXoaAsync()
    {
        var traLoi = await TaiLenAsync("ghi-chu.txt", Encoding.UTF8.GetBytes("Tài liệu người dùng"));
        Assert.That(traLoi.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var tep = (await traLoi.Content.ReadFromJsonAsync<TepTinResponse>())!;
        Assert.That((await http.GetFromJsonAsync<TepTinResponse[]>("/api/tep-tin"))!.Length, Is.EqualTo(1));
        var taiVe = await http.GetAsync("/api/tep-tin/" + tep.Id);
        Assert.That(await taiVe.Content.ReadAsStringAsync(), Is.EqualTo("Tài liệu người dùng"));
        Assert.That(taiVe.Headers.GetValues("X-Content-Type-Options"), Contains.Item("nosniff"));
        Assert.That(taiVe.Content.Headers.ContentDisposition!.DispositionType, Is.EqualTo("attachment"));
        Assert.That((await http.DeleteAsync("/api/tep-tin/" + tep.Id)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await http.GetAsync("/api/tep-tin/" + tep.Id)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task KhongDocHoacXoaTepNguoiKhacAsync()
    {
        var tep = (await (await TaiLenAsync("a.txt", "du lieu"u8.ToArray())).Content.ReadFromJsonAsync<TepTinResponse>())!;
        http.DefaultRequestHeaders.Remove("Authorization");
        http.DefaultRequestHeaders.Add("Authorization", nguoiB.ToString());
        Assert.That((await http.GetFromJsonAsync<TepTinResponse[]>("/api/tep-tin"))!, Is.Empty);
        Assert.That((await http.GetAsync("/api/tep-tin/" + tep.Id)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await http.DeleteAsync("/api/tep-tin/" + tep.Id)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task ChuaDangNhapBiChanAsync()
    {
        http.DefaultRequestHeaders.Remove("Authorization");
        Assert.That((await TaiLenAsync("a.txt", "abc"u8.ToArray())).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCase("a.exe")]
    [TestCase("a.svg")]
    [TestCase("a.html")]
    [TestCase("a.docm")]
    [TestCase("a.zip")]
    public async Task ChanDinhDangNgoaiDanhSachAsync(string ten)
    {
        Assert.That((await TaiLenAsync(ten, "abc"u8.ToArray())).StatusCode, Is.EqualTo(HttpStatusCode.UnsupportedMediaType));
    }

    [TestCase("../a.txt")]
    [TestCase("C:\\a.txt")]
    [TestCase("a.txt:abc")]
    public void ChanTenTepNguyHiem(string ten)
    {
        Assert.That(Assert.Throws<LoiTepTinException>(() => KiemTraTepTin.KiemTraTenVaDungLuong(ten, 20, false))!.MaHttp, Is.EqualTo(400));
    }

    [Test]
    public async Task AnhDungDuoiDuocNhanVaAnhDoiDuoiBiChanAsync()
    {
        Assert.That((await TaiLenAsync("a.png", AnhPng)).StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That((await TaiLenAsync("a.jpg", AnhPng)).StatusCode, Is.EqualTo(HttpStatusCode.UnsupportedMediaType));
        Assert.That((await TaiLenAsync("a.png", "khong phai anh"u8.ToArray())).StatusCode, Is.EqualTo(HttpStatusCode.UnsupportedMediaType));
    }

    [TestCase(true, 5242881)]
    [TestCase(false, 26214401)]
    public void ChanVuotDungLuong(bool laAnh, long dungLuong)
    {
        Assert.That(Assert.Throws<LoiTepTinException>(() => KiemTraTepTin.KiemTraTenVaDungLuong(laAnh ? "a.png" : "a.pdf", dungLuong, laAnh))!.MaHttp, Is.EqualTo(413));
    }

    [Test]
    public async Task FileRongVaVanBanNhiPhanBiChanAsync()
    {
        Assert.That((await TaiLenAsync("a.txt", [])).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await TaiLenAsync("a.txt", new byte[] { 0, 255, 1, 0 })).StatusCode, Is.EqualTo(HttpStatusCode.UnsupportedMediaType));
    }

    [TestCase("", HttpStatusCode.Created)]
    [TestCase("word/vbaProject.bin", HttpStatusCode.UnsupportedMediaType)]
    [TestCase("../a.txt", HttpStatusCode.UnsupportedMediaType)]
    public async Task KiemTraOfficeVaChanMacroAsync(string tepThem, HttpStatusCode mongDoi)
    {
        using var noiDung = new MemoryStream();
        using (var goi = new ZipArchive(noiDung, ZipArchiveMode.Create, true))
        {
            foreach (var ten in new[] { "[Content_Types].xml", "word/document.xml", tepThem }.Where(t => t.Length > 0))
            {
                using var ghi = new StreamWriter(goi.CreateEntry(ten).Open());
                ghi.Write("<root />");
            }
        }
        Assert.That((await TaiLenAsync("a.docx", noiDung.ToArray())).StatusCode, Is.EqualTo(mongDoi));
    }

    [TestCase(422)]
    [TestCase(503)]
    public async Task QuetTuChoiHoacMatBoQuetKhongLuuFileAsync(int maHttp)
    {
        boQuet.MaLoi = maHttp;
        Assert.That((int)(await TaiLenAsync("a.txt", "abc"u8.ToArray())).StatusCode, Is.EqualTo(maHttp));
        Assert.That(Directory.EnumerateFiles(thuMuc, "*", SearchOption.AllDirectories), Is.Empty);
    }

    [Test]
    public async Task AnhHoSoGiuDuongDanCuVaQuaBoQuetAsync()
    {
        var traLoi = await TaiLenAsync("avatar.png", AnhPng, "/api/file/upload-anh-dai-dien");
        Assert.That(traLoi.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var noiDung = await traLoi.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var duongDan = noiDung.GetProperty("filePath").GetString()!;
        Assert.That(duongDan, Does.StartWith("/uploads/employee-avatars/"));
        Assert.That(File.Exists(Path.Combine(thuMuc, "wwwroot", duongDan.TrimStart('/'))), Is.True);
        Assert.That(boQuet.SoLan, Is.EqualTo(1));
        Assert.That(Directory.EnumerateFiles(Path.Combine(thuMuc, "DuLieuTep"), "*", SearchOption.AllDirectories), Is.Empty);
    }

    [Test]
    public async Task KhoiTaoLaiKhoVanDocDuocVaXoaKiemTraChuSoHuuAsync()
    {
        var kho = ungDung.Services.GetRequiredService<IKhoTepTin>();
        var phamVi = new PhamViTepTin("cong-viec", Guid.NewGuid());
        using var noiDung = new MemoryStream("du lieu"u8.ToArray());
        var tep = await kho.LuuAsync(phamVi, nguoiA, noiDung, "a.txt", noiDung.Length, false, CancellationToken.None);
        var khoMoi = new KhoTepTin(ungDung.Environment, new ConfigurationBuilder().Build(), boQuet);
        var docLai = await khoMoi.MoAsync(phamVi, tep.Id, CancellationToken.None);
        await docLai.NoiDung.DisposeAsync();
        Assert.That(docLai.ThongTin.TenTep, Is.EqualTo("a.txt"));
        Assert.That(Assert.ThrowsAsync<LoiTepTinException>(() => khoMoi.XoaAsync(phamVi, tep.Id, nguoiB, false, CancellationToken.None))!.MaHttp, Is.EqualTo(403));
        await khoMoi.XoaAsync(phamVi, tep.Id, nguoiB, true, CancellationToken.None);
        Assert.That(await khoMoi.LayDanhSachAsync(phamVi, CancellationToken.None), Is.Empty);
    }

    [Test]
    public async Task TepTaiLenThieuNoiDungKhongDeLaiFileAsync()
    {
        var kho = ungDung.Services.GetRequiredService<IKhoTepTin>();
        using var noiDung = new MemoryStream("abc"u8.ToArray());
        Assert.That(Assert.ThrowsAsync<LoiTepTinException>(() => kho.LuuAsync(new("ca-nhan", nguoiA), nguoiA, noiDung, "a.txt", 20, false, CancellationToken.None))!.MaHttp, Is.EqualTo(400));
        Assert.That(Directory.EnumerateFiles(thuMuc, "*", SearchOption.AllDirectories), Is.Empty);
    }

    [Test]
    public async Task ClamAvThatNhanTepSachVaChanMauThuMaDocAsync()
    {
        var cauHinh = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["TepTin:ClamAv:Cong"] = "13310" }).Build();
        var quet = new QuetTepTin(cauHinh);
        using var sach = new MemoryStream("Tai lieu kiem thu sach"u8.ToArray());
        await quet.QuetAsync(sach, CancellationToken.None);
        // Ghép mẫu kiểm tra EICAR trong RAM, không lưu mẫu ra đĩa Windows.
        var mau = string.Concat(new[] { "X5O!P%@AP[4\\PZX54(P^)7CC)7}", "$EICAR-STANDARD-ANTIVIRUS-TEST-FILE!$H+H*" });
        using var noiDung = new MemoryStream(Encoding.ASCII.GetBytes(mau));
        var loi = Assert.ThrowsAsync<LoiTepTinException>(() => quet.QuetAsync(noiDung, CancellationToken.None));
        Assert.That(loi!.MaHttp, Is.EqualTo(422));
    }
}

public sealed class BoQuetThu : IQuetTepTin
{
    public int MaLoi { get; set; }
    public int SoLan { get; private set; }
    public Task QuetAsync(Stream noiDung, CancellationToken huy)
    {
        SoLan++;
        if (MaLoi != 0) throw new LoiTepTinException(MaLoi, "Lỗi mô phỏng để kiểm chứng không lưu tệp.");
        return Task.CompletedTask;
    }
}

public sealed class NguoiDungThu(IOptionsMonitor<AuthenticationSchemeOptions> cauHinh, ILoggerFactory nhatKy, UrlEncoder maHoa)
    : AuthenticationHandler<AuthenticationSchemeOptions>(cauHinh, nhatKy, maHoa)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Guid.TryParse(Request.Headers.Authorization, out var id)) return Task.FromResult(AuthenticateResult.NoResult());
        var cacClaim = new List<Claim> { new(ClaimTypes.NameIdentifier, id.ToString()),
            new("NhanVienId", Request.Headers["X-NhanVien"].FirstOrDefault() ?? id.ToString()) };
        var vaiTro = Request.Headers["X-VaiTro"].FirstOrDefault();
        if (vaiTro != null) cacClaim.Add(new(ClaimTypes.Role, vaiTro));
        var danhTinh = new ClaimsIdentity(cacClaim, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(danhTinh), Scheme.Name)));
    }
}
