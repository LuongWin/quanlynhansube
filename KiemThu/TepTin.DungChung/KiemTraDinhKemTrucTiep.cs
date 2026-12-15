using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using NghiPhep.Api.Mien;
using NUnit.Framework;
using TepTin.DungChung;

namespace KiemThu.TepTin;

[TestFixture, Explicit("Chạy riêng trên bốn API local với SQL Windows và ClamAV, tự dọn fixture theo GUID.")]
public class KiemTraDinhKemTrucTiep
{
    [Test]
    public async Task ThuApiVoiJwtVaDatabaseThatAsync()
    {
        var goc = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (goc != null && !Directory.Exists(Path.Combine(goc.FullName, "src", "DichVu"))) goc = goc.Parent;
        Assert.That(goc, Is.Not.Null);
        var thuMucGoc = goc!.FullName;
        IConfiguration DocCauHinh(string ten) => new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(thuMucGoc, "src", "DichVu", ten + ".Api", "appsettings.json"), true)
            .AddJsonFile(Path.Combine(thuMucGoc, "src", "DichVu", ten + ".Api", "appsettings.Development.json"), false).Build();
        var cauHinhDon = DocCauHinh("NghiPhep");
        var cauHinhTin = DocCauHinh("ThongBao");
        var ketNoiDon = cauHinhDon.GetConnectionString("DefaultConnection")!;
        var ketNoiTin = cauHinhTin.GetConnectionString("DefaultConnection")!;
        Assert.That(new SqlConnectionStringBuilder(ketNoiDon).InitialCatalog, Is.EqualTo("NhanSuMoiNghiPhep"));
        Assert.That(new SqlConnectionStringBuilder(ketNoiTin).InitialCatalog, Is.EqualTo("NhanSuMoiThongBao"));
        await using var duLieuDon = new NghiPhep.Api.DuLieuDichVu(new DbContextOptionsBuilder<NghiPhep.Api.DuLieuDichVu>().UseSqlServer(ketNoiDon).Options);
        await using var duLieuTin = new ThongBao.Api.DuLieuDichVu(new DbContextOptionsBuilder<ThongBao.Api.DuLieuDichVu>().UseSqlServer(ketNoiTin).Options);
        var chuDon = Guid.NewGuid();
        var nguoiDuyet = Guid.NewGuid();
        var quanTri = Guid.NewGuid();
        var don = new DonTu { NhanVienId = chuDon, NguoiDuyetId = nguoiDuyet, LyDo = "DK-kiem-thu-tep-" + Guid.NewGuid(), TuNgay = DateTime.Today.AddDays(2), DenNgay = DateTime.Today.AddDays(3) };
        var tin = new ThongBao.Api.Mien.ThongBao { NguoiGuiId = chuDon, TieuDe = "DK-kiem-thu-tep-" + Guid.NewGuid(), NoiDung = "Chỉ là fixture kiểm tra quyền tệp." };
        tin.NguoiNhan.Add(new() { NhanVienId = nguoiDuyet });
        using var http = new HttpClient { BaseAddress = new Uri("http://localhost:5214"), Timeout = TimeSpan.FromSeconds(30) };
        var ketQua = new List<object>();
        void DoiNguoi(Guid nhanVien, string vaiTro = "EMPLOYEE")
        {
            // Token chỉ nằm trong RAM, dùng khóa Development hiện có và hết hạn sau ba phút.
            var jwt = new JwtSecurityToken(cauHinhDon["Jwt:Issuer"], cauHinhDon["Jwt:Audience"],
                new[] { new Claim("sub", Guid.NewGuid().ToString()), new Claim("NhanVienId", nhanVien.ToString()),
                    new Claim("jti", Guid.NewGuid().ToString()), new Claim(ClaimTypes.Role, vaiTro) },
                expires: DateTime.UtcNow.AddMinutes(3), signingCredentials: new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cauHinhDon["Jwt:Key"]!)), SecurityAlgorithms.HmacSha256));
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(jwt));
        }
        void KiemTra(string ten, HttpResponseMessage traLoi, HttpStatusCode mongDoi)
        {
            ketQua.Add(new { Ten = ten, Http = (int)traLoi.StatusCode, Dat = traLoi.StatusCode == mongDoi });
            Assert.That(traLoi.StatusCode, Is.EqualTo(mongDoi), ten);
        }
        async Task<HttpResponseMessage> TaiLen(string diaChi)
        {
            using var noiDung = new MultipartFormDataContent();
            noiDung.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("Tệp sạch được quét ClamAV qua Gateway.")), "file", "kiem-tra.txt");
            return await http.PostAsync(diaChi, noiDung);
        }
        var diaChiDon = $"/api/don-tu/{don.Id}/tep-dinh-kem";
        var diaChiTin = $"/api/thong-bao/{tin.Id}/tep-dinh-kem";
        try
        {
            duLieuDon.DonTu.Add(don);
            duLieuTin.ThongBao.Add(tin);
            await duLieuDon.SaveChangesAsync();
            await duLieuTin.SaveChangesAsync();
            DoiNguoi(chuDon);
            var taiDon = await TaiLen(diaChiDon);
            KiemTra("Chu don upload", taiDon, HttpStatusCode.Created);
            var tepDon = (await taiDon.Content.ReadFromJsonAsync<TepTinResponse>())!;
            var taiTin = await TaiLen(diaChiTin);
            KiemTra("Nguoi gui upload", taiTin, HttpStatusCode.Created);
            var tepTin = (await taiTin.Content.ReadFromJsonAsync<TepTinResponse>())!;
            DoiNguoi(nguoiDuyet);
            KiemTra("Nguoi duyet tai tep don", await http.GetAsync(diaChiDon + "/" + tepDon.Id), HttpStatusCode.OK);
            KiemTra("Nguoi duyet khong upload", await TaiLen(diaChiDon), HttpStatusCode.Forbidden);
            KiemTra("Nguoi duyet khong xoa", await http.DeleteAsync(diaChiDon + "/" + tepDon.Id), HttpStatusCode.Forbidden);
            KiemTra("Nguoi nhan tai tep tin", await http.GetAsync(diaChiTin + "/" + tepTin.Id), HttpStatusCode.OK);
            KiemTra("Nguoi nhan khong upload", await TaiLen(diaChiTin), HttpStatusCode.Forbidden);
            KiemTra("Nguoi nhan khong xoa", await http.DeleteAsync(diaChiTin + "/" + tepTin.Id), HttpStatusCode.Forbidden);
            DoiNguoi(quanTri, "ADMIN");
            KiemTra("Admin doc tep don theo quyen cu", await http.GetAsync(diaChiDon + "/" + tepDon.Id), HttpStatusCode.OK);
            KiemTra("Admin khong sua tep don nguoi khac", await TaiLen(diaChiDon), HttpStatusCode.Forbidden);
            KiemTra("Admin khong doc tin ngoai hop thu", await http.GetAsync(diaChiTin + "/" + tepTin.Id), HttpStatusCode.Forbidden);
            DoiNguoi(quanTri, "MANAGER");
            KiemTra("Manager khong doc don khong duoc giao", await http.GetAsync(diaChiDon), HttpStatusCode.Forbidden);
            DoiNguoi(chuDon);
            KiemTra("Tep khong di qua pham vi khac", await http.GetAsync(diaChiTin + "/" + tepDon.Id), HttpStatusCode.NotFound);
            don.TrangThaiDon = TrangThaiDon.DaDuyet;
            await duLieuDon.SaveChangesAsync();
            KiemTra("Don da duyet van doc tep", await http.GetAsync(diaChiDon + "/" + tepDon.Id), HttpStatusCode.OK);
            KiemTra("Don da duyet khong upload", await TaiLen(diaChiDon), HttpStatusCode.Conflict);
            KiemTra("Don da duyet khong xoa", await http.DeleteAsync(diaChiDon + "/" + tepDon.Id), HttpStatusCode.Conflict);
            don.TrangThaiDon = TrangThaiDon.ChoXetDuyet;
            await duLieuDon.SaveChangesAsync();
            KiemTra("Chu don xoa tep fixture", await http.DeleteAsync(diaChiDon + "/" + tepDon.Id), HttpStatusCode.NoContent);
            KiemTra("Nguoi gui xoa tep fixture", await http.DeleteAsync(diaChiTin + "/" + tepTin.Id), HttpStatusCode.NoContent);
            http.DefaultRequestHeaders.Authorization = null;
            KiemTra("Vo danh bi chan", await http.GetAsync(diaChiDon), HttpStatusCode.Unauthorized);
        }
        finally
        {
            await duLieuDon.DonTu.Where(d => d.Id == don.Id).ExecuteDeleteAsync();
            await duLieuTin.ThongBaoNguoiNhan.Where(n => n.ThongBaoId == tin.Id).ExecuteDeleteAsync();
            await duLieuTin.ThongBao.Where(t => t.Id == tin.Id).ExecuteDeleteAsync();
            foreach (var muc in new[] { ("NghiPhep", "don-tu", don.Id), ("ThongBao", "thong-bao", tin.Id) })
            {
                var gocTep = Path.GetFullPath(Path.Combine(thuMucGoc, "src", "DichVu", muc.Item1 + ".Api", "DuLieuTep", muc.Item2));
                var dich = Path.GetFullPath(Path.Combine(gocTep, muc.Id.ToString("N")));
                if (dich.StartsWith(gocTep + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && Directory.Exists(dich)) Directory.Delete(dich, true);
            }
            var thuMucKetQua = Path.Combine(thuMucGoc, "KiemTraChay", "TepTin");
            Directory.CreateDirectory(thuMucKetQua);
            await File.WriteAllTextAsync(Path.Combine(thuMucKetQua, "HTTPNghiepVu.json"), JsonSerializer.Serialize(ketQua));
        }
    }
}
