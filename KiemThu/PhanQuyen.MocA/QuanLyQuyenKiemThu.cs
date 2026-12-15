using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using HRM.Infrastructure.Data;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace KiemThu.PhanQuyen.MocA;

public sealed partial class HttpVaHoiQuyKiemThu
{
    private const string CUA_TOI = "/api/phan-quyen/cua-toi";
    private const string DANH_MUC = "/api/phan-quyen/danh-muc";
    private const string VAI_TRO = "/api/phan-quyen/vai-tro/";
    private const string PHONG_BAN = "/api/phong-ban";
    private const string UNG_VIEN = PHONG_BAN + "/ung-vien-truong-phong";

    private static HttpClient TaoKhach(TestServer mayChu, Guid id, string vaiTro = "USER")
    {
        var khach = mayChu.CreateClient();
        khach.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TaoToken(id, vaiTro));
        return khach;
    }

    private static async Task<string> PhienBanAsync(HttpClient khach, Guid id)
    {
        using var ketQua = await khach.GetAsync(VAI_TRO + id);
        Assert.That(ketQua.StatusCode, Is.EqualTo(HttpStatusCode.OK), await ketQua.Content.ReadAsStringAsync());
        return ketQua.Headers.ETag!.ToString();
    }

    private static async Task<HttpResponseMessage> LuuAsync(HttpClient khach, Guid id, string? phienBan, object noiDung)
    {
        using var lenh = new HttpRequestMessage(HttpMethod.Put, VAI_TRO + id) { Content = JsonContent.Create(noiDung) };
        if (phienBan != null) lenh.Headers.TryAddWithoutValidation("If-Match", phienBan);
        return await khach.SendAsync(lenh);
    }

    private static object MaTran(params int[] danhSach) =>
        new { quyen = danhSach.Select(h => new { maChucNang = "PHONG_BAN", hoatDong = h }) };

    private static async Task CapAsync(HttpClient khach, Guid id, params int[] danhSach)
    {
        using var ketQua = await LuuAsync(khach, id, await PhienBanAsync(khach, id), MaTran(danhSach));
        Assert.That(ketQua.StatusCode, Is.EqualTo(HttpStatusCode.OK), await ketQua.Content.ReadAsStringAsync());
    }

    [Test, Category("MocB")]
    public async Task TaiKhoanVaQuyenQuanTriLayTuDuLieuHienTaiAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        var quanTri = await TaoTaiKhoanAsync(db, "ADMIN");
        var giamDoc = await TaoTaiKhoanAsync(db, "DIRECTOR");
        var ma = await db.VaiTro.Select(v => v.Id).FirstAsync();
        using var mayChu = TaoMayChu();
        using var khach = mayChu.CreateClient();
        foreach (var url in new[] { CUA_TOI, DANH_MUC, VAI_TRO + ma, PHONG_BAN + "/danh-muc", UNG_VIEN })
            Assert.That((await khach.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), url);
        Assert.That((await LuuAsync(khach, ma, null, MaTran())).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        using var gd = TaoKhach(mayChu, giamDoc.Id, "ADMIN");
        foreach (var url in new[] { DANH_MUC, VAI_TRO + ma })
            Assert.That((await gd.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await LuuAsync(gd, ma, null, MaTran())).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        var cuaToi = await gd.GetFromJsonAsync<JsonElement>(CUA_TOI + "?taiKhoanId=" + quanTri.Id);
        Assert.That(cuaToi.GetProperty("laQuanTriPhanQuyen").GetBoolean(), Is.False);
        Assert.That(cuaToi.GetProperty("quyen").GetArrayLength(), Is.EqualTo(6));
        Assert.That(cuaToi.GetProperty("trinhDon")[0].GetProperty("duongDan").GetString(), Is.EqualTo("/phong-ban"));
        using var qt = TaoKhach(mayChu, quanTri.Id);
        var danhMuc = await qt.GetFromJsonAsync<JsonElement>(DANH_MUC);
        Assert.That(danhMuc.GetProperty("vaiTro").GetArrayLength(), Is.EqualTo(4));
        Assert.That(danhMuc.GetProperty("chucNang")[0].GetProperty("hoatDong").GetArrayLength(), Is.EqualTo(6));
        Assert.That((await qt.GetAsync(VAI_TRO + Guid.NewGuid())).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        quanTri.TrangThai = false;
        await db.SaveChangesAsync();
        foreach (var url in new[] { CUA_TOI, DANH_MUC, VAI_TRO + ma, PHONG_BAN + "/danh-muc", UNG_VIEN })
            Assert.That((await qt.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), url);
    }

    [Test, Category("MocB")]
    public async Task ThieuPhienBanSaiMaTranKhongDuocLuuAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        using var mayChu = TaoMayChu();
        using var qt = TaoKhach(mayChu, (await db.TaiKhoan.SingleAsync()).Id);
        var id = (await db.VaiTro.SingleAsync(v => v.MaVaiTro == "ADMIN")).Id;
        var cu = await PhienBanAsync(qt, id);
        Assert.That((int)(await LuuAsync(qt, id, null, MaTran())).StatusCode, Is.EqualTo(428));
        Assert.That((await LuuAsync(qt, id, "*", MaTran())).StatusCode, Is.EqualTo(HttpStatusCode.PreconditionFailed));
        foreach (var sai in new object[] { new { }, new { quyen = (object?)null }, MaTran(1, 1), MaTran(2),
            MaTran(5), MaTran(6), MaTran(1, 99), new { quyen = new object?[] { null } },
            new { quyen = new[] { new { maChucNang = "NHAN_VIEN", hoatDong = 1 } } } })
            Assert.That((await LuuAsync(qt, id, cu, sai)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await PhienBanAsync(qt, id), Is.EqualTo(cu));
        Assert.That(await db.NhatKyHoatDong.CountAsync(), Is.Zero);
    }

    [Test, Category("MocB")]
    public async Task NhatKyThuHoiHetVaTuKhoiPhucKhongSuaChucNangKhacAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        var id = (await db.VaiTro.SingleAsync(v => v.MaVaiTro == "ADMIN")).Id;
        var nguoiSua = (await TaoTaiKhoanAsync(db, "ADMIN")).Id;
        var khac = new ChucNang { MaChucNang = "KHAC", TenChucNang = "Chưa chuyển" };
        db.VaiTro_Quyen.Add(new VaiTro_Quyen { VaiTroId = id, ChucNang = khac, HoatDong = HoatDong.Xem });
        await db.SaveChangesAsync();
        using var mayChu = TaoMayChu();
        using var qt = TaoKhach(mayChu, nguoiSua);
        var cu = await PhienBanAsync(qt, id);
        var giu = await LuuAsync(qt, id, cu, MaTran(6, 5, 4, 3, 2, 1));
        Assert.That(giu.Headers.ETag?.ToString(), Is.EqualTo(cu));
        var xoa = await LuuAsync(qt, id, cu, MaTran());
        Assert.That(xoa.Headers.ETag?.ToString(), Is.EqualTo(await PhienBanAsync(qt, id)).And.Not.EqualTo(cu));
        Assert.That((await LuuAsync(qt, id, cu, MaTran(1))).StatusCode, Is.EqualTo(HttpStatusCode.PreconditionFailed));
        await KhoiTaoPhanQuyen.KhoiTaoAsync(db);
        var hienTai = await qt.GetFromJsonAsync<JsonElement>(CUA_TOI);
        Assert.That(hienTai.GetProperty("trinhDon").GetArrayLength(), Is.Zero);
        Assert.That(hienTai.GetProperty("quyen").GetArrayLength(), Is.Zero);
        Assert.That(hienTai.GetProperty("laQuanTriPhanQuyen").GetBoolean(), Is.True);
        var nhatKy = await db.NhatKyHoatDong.SingleAsync();
        Assert.That(nhatKy.TaiKhoanId, Is.EqualTo(nguoiSua));
        Assert.That(nhatKy.ThoiGian, Is.GreaterThan(DateTime.UtcNow.AddMinutes(-2)));
        var truoc = JsonSerializer.Deserialize<JsonElement>(nhatKy.DuLieuCu!);
        Assert.That(truoc.GetProperty("VaiTroId").GetGuid(), Is.EqualTo(id));
        Assert.That(truoc.GetProperty("Quyen").GetArrayLength(), Is.EqualTo(6));
        Assert.That(JsonSerializer.Deserialize<JsonElement>(nhatKy.DuLieuMoi!).GetProperty("Quyen").GetArrayLength(), Is.Zero);
        Assert.That(await db.VaiTro_Quyen.CountAsync(q => q.VaiTroId == id && q.ChucNangId == khac.Id), Is.EqualTo(1));
        await CapAsync(qt, id, 1);
    }

    [Test, Category("MocB")]
    public async Task HaiQuanTriCungSuaVaiTroRongChiMotBenThanhCongAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        using var mayChu = TaoMayChu();
        using var mot = TaoKhach(mayChu, (await db.TaiKhoan.SingleAsync()).Id);
        using var hai = TaoKhach(mayChu, (await TaoTaiKhoanAsync(db, "ADMIN")).Id);
        var id = (await db.VaiTro.SingleAsync(v => v.MaVaiTro == "USER")).Id;
        var cu = await PhienBanAsync(mot, id);
        var ketQua = await Task.WhenAll(LuuAsync(mot, id, cu, MaTran(1, 2)), LuuAsync(hai, id, cu, MaTran(1, 3)));
        Assert.That(ketQua.Select(k => k.StatusCode), Is.EquivalentTo(new[] { HttpStatusCode.OK, HttpStatusCode.PreconditionFailed }));
        Assert.That(await db.VaiTro_Quyen.CountAsync(q => q.VaiTroId == id), Is.EqualTo(2));
        Assert.That(await db.NhatKyHoatDong.CountAsync(), Is.EqualTo(1));
    }

    [Test, Category("MocB")]
    public async Task LoiGhiNhatKyHoanTacCaQuyenAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        using var mayChu = TaoMayChu();
        using var qt = TaoKhach(mayChu, (await db.TaiKhoan.SingleAsync()).Id);
        var id = (await db.VaiTro.SingleAsync(v => v.MaVaiTro == "MANAGER")).Id;
        var cu = await PhienBanAsync(qt, id);
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE NhatKyHoatDong ADD CONSTRAINT CK_ThuLoi CHECK (HanhDong <> 'CapNhatQuyenVaiTro')");
        Assert.That((await LuuAsync(qt, id, cu, MaTran(1, 3))).StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
        Assert.That(await PhienBanAsync(qt, id), Is.EqualTo(cu));
        Assert.That(await db.NhatKyHoatDong.CountAsync(), Is.Zero);
    }

    [Test, Category("MocB")]
    public async Task DanhMucToiThieuVaUngVienTheoPhanCongAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        using var mayChu = TaoMayChu();
        using var qt = TaoKhach(mayChu, (await db.TaiKhoan.SingleAsync()).Id);
        using var nv = TaoKhach(mayChu, (await TaoTaiKhoanAsync(db, "USER")).Id);
        var danhMuc = await nv.GetFromJsonAsync<JsonElement>(PHONG_BAN + "/danh-muc");
        Assert.That(danhMuc[0].EnumerateObject().Select(p => p.Name), Is.EquivalentTo(new[] { "id", "maPhongBan", "tenPhongBan" }));
        Assert.That((await nv.GetAsync(UNG_VIEN)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        var ungVien = await qt.GetFromJsonAsync<JsonElement>(UNG_VIEN);
        Assert.That(ungVien[0].EnumerateObject().Select(p => p.Name), Is.EquivalentTo(new[] { "id", "maNhanVien", "hoTen" }));
        var pb = await db.PhongBan.FirstAsync();
        pb.TruongPhongId = ungVien[0].GetProperty("id").GetGuid();
        await db.SaveChangesAsync();
        Assert.That((await qt.GetFromJsonAsync<JsonElement>(UNG_VIEN)).GetArrayLength(), Is.Zero);
        Assert.That((await qt.GetFromJsonAsync<JsonElement>(UNG_VIEN + "?phongBanId=" + pb.Id)).GetArrayLength(), Is.EqualTo(1));
    }
}
