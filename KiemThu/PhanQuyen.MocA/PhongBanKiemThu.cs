using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace KiemThu.PhanQuyen.MocA;

public sealed partial class HttpVaHoiQuyKiemThu
{
    [TestCase("USER", false, false)]
    [TestCase("MANAGER", true, false)]
    [TestCase("DIRECTOR", true, true)]
    [TestCase("ADMIN", true, true)]
    [Category("MocC")]
    public async Task MaTranMacDinhCuaBonVaiTroAsync(string vaiTro, bool xem, bool ghi)
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        using var mayChu = TaoMayChu();
        var taiKhoan = await TaoTaiKhoanAsync(db, vaiTro);
        using var khach = TaoKhach(mayChu, taiKhoan.Id, ghi ? "USER" : "ADMIN");
        var id = (await db.PhongBan.FirstAsync()).Id;
        var url = PHONG_BAN + "/" + id;
        foreach (var diaChi in new[] { PHONG_BAN, url })
            Assert.That((await khach.GetAsync(diaChi)).StatusCode, Is.EqualTo(xem ? HttpStatusCode.OK : HttpStatusCode.Forbidden));
        Assert.That((await khach.GetAsync(UNG_VIEN)).StatusCode, Is.EqualTo(ghi ? HttpStatusCode.OK : HttpStatusCode.Forbidden));
        Assert.That((await khach.GetAsync(url + "/nhan-vien")).StatusCode, Is.EqualTo(ghi ? HttpStatusCode.OK : HttpStatusCode.Forbidden));
        var tao = await khach.PostAsJsonAsync(PHONG_BAN, new { maPhongBan = "THU", tenPhongBan = "Phòng kiểm thử" });
        Assert.That(tao.StatusCode, Is.EqualTo(ghi ? HttpStatusCode.Created : HttpStatusCode.Forbidden));
        var moi = PHONG_BAN + "/" + (ghi ? (await tao.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid() : Guid.NewGuid());
        Assert.That((await khach.PutAsJsonAsync(moi, new { tenPhongBan = "Sửa tên" })).StatusCode,
            Is.EqualTo(ghi ? HttpStatusCode.OK : HttpStatusCode.Forbidden));
        Assert.That((await khach.DeleteAsync(moi)).StatusCode, Is.EqualTo(ghi ? HttpStatusCode.OK : HttpStatusCode.Forbidden));
    }

    [Test, Category("MocC")]
    public async Task CapTungThaoTacVaThuHoiNgayTrenCungPhienAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        using var mayChu = TaoMayChu();
        using var qt = TaoKhach(mayChu, (await db.TaiKhoan.SingleAsync()).Id);
        using var nv = TaoKhach(mayChu, (await TaoTaiKhoanAsync(db, "USER")).Id);
        var id = (await db.VaiTro.SingleAsync(v => v.MaVaiTro == "USER")).Id;
        var them = new { maPhongBan = "THU", tenPhongBan = "Thử quyền" };
        var sua = new { tenPhongBan = "Thay đổi" };
        await CapAsync(qt, id, 1);
        Assert.That((await nv.GetAsync(PHONG_BAN)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await nv.PostAsJsonAsync(PHONG_BAN, them)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        await CapAsync(qt, id, 1, 2);
        var tao = await nv.PostAsJsonAsync(PHONG_BAN, them);
        Assert.That(tao.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var url = PHONG_BAN + "/" + (await tao.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.That((await nv.PutAsJsonAsync(url, sua)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        await CapAsync(qt, id, 1, 3);
        Assert.That((await nv.PutAsJsonAsync(url, sua)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await nv.DeleteAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await nv.PostAsJsonAsync(PHONG_BAN, them)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        await CapAsync(qt, id, 1, 4);
        Assert.That((await nv.DeleteAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await nv.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        await CapAsync(qt, id);
        Assert.That((await nv.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await nv.GetAsync(PHONG_BAN + "/danh-muc")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await nv.GetAsync(DANH_MUC)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test, Category("MocC")]
    public async Task ThuHoiTungNguonQuyenVaThayDoiVaiTroKhongCanDangNhapLaiAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        using var mayChu = TaoMayChu();
        var quanTri = await TaoTaiKhoanAsync(db, "ADMIN");
        var taiKhoan = await TaoTaiKhoanAsync(db, "USER", "MANAGER");
        using var qt = TaoKhach(mayChu, quanTri.Id, "ADMIN");
        using var khach = TaoKhach(mayChu, taiKhoan.Id);
        var vaiTro = await db.VaiTro.ToDictionaryAsync(v => v.MaVaiTro, v => v.Id);
        await CapAsync(qt, vaiTro["USER"], 1, 3);
        await CapAsync(qt, vaiTro["MANAGER"], 1, 3, 6);
        var cuaToi = await khach.GetFromJsonAsync<JsonElement>(CUA_TOI);
        Assert.That(cuaToi.GetProperty("quyen").GetArrayLength(), Is.EqualTo(3));
        var url = PHONG_BAN + "/" + (await db.PhongBan.FirstAsync()).Id;
        await CapAsync(qt, vaiTro["MANAGER"], 1, 6);
        Assert.That((await khach.PutAsJsonAsync(url, new { tenPhongBan = "Vẫn được sửa" })).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await CapAsync(qt, vaiTro["USER"]);
        Assert.That((await khach.PutAsJsonAsync(url, new { tenPhongBan = "Đã bị thu hồi" })).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        var maQuanTri = vaiTro["ADMIN"];
        await db.TaiKhoan_VaiTro.Where(g => g.TaiKhoanId == quanTri.Id && g.VaiTroId == maQuanTri).ExecuteDeleteAsync();
        Assert.That((await qt.GetAsync(DANH_MUC)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await LuuAsync(qt, maQuanTri, null, MaTran())).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test, Category("MocC")]
    public async Task ThemSuaKhongTuChoDoiHoacBoTruongPhongAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        var truongPhong = (await db.NhanVien.SingleAsync()).Id;
        var vaiTro = (await db.VaiTro.SingleAsync(v => v.MaVaiTro == "USER")).Id;
        using var mayChu = TaoMayChu();
        using var qt = TaoKhach(mayChu, (await db.TaiKhoan.SingleAsync()).Id);
        using var nv = TaoKhach(mayChu, (await TaoTaiKhoanAsync(db, "USER")).Id);
        var tao = new { maPhongBan = "PHANCONG", tenPhongBan = "Phân công", truongPhongId = truongPhong };
        await CapAsync(qt, vaiTro, 1, 2, 3);
        Assert.That((await nv.PostAsJsonAsync(PHONG_BAN, tao)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        await CapAsync(qt, vaiTro, 1, 2, 3, 5);
        Assert.That((await nv.GetAsync(UNG_VIEN)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var ketQua = await nv.PostAsJsonAsync(PHONG_BAN, tao);
        Assert.That(ketQua.StatusCode, Is.EqualTo(HttpStatusCode.Created), await ketQua.Content.ReadAsStringAsync());
        var id = (await ketQua.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var url = PHONG_BAN + "/" + id;
        var bo = new { tenPhongBan = "Bỏ phân công", truongPhongId = (Guid?)null };
        await CapAsync(qt, vaiTro, 1, 2, 3);
        Assert.That((await nv.PutAsJsonAsync(url, new { tenPhongBan = "Tên khác", truongPhongId = truongPhong })).StatusCode,
            Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await nv.PutAsJsonAsync(url, new { tenPhongBan = "Chỉ sửa tên" })).StatusCode,
            Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await db.PhongBan.AsNoTracking().SingleAsync(p => p.Id == id)).TruongPhongId, Is.EqualTo(truongPhong));
        Assert.That((await nv.PutAsJsonAsync(url, new { tenPhongBan = "Đổi", truongPhongId = Guid.NewGuid() })).StatusCode,
            Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await nv.PutAsJsonAsync(url, bo)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await db.PhongBan.AsNoTracking().SingleAsync(p => p.Id == id)).TruongPhongId, Is.EqualTo(truongPhong));
        await CapAsync(qt, vaiTro, 1, 3, 5);
        Assert.That((await nv.PutAsJsonAsync(url, bo)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await db.PhongBan.AsNoTracking().SingleAsync(p => p.Id == id)).TruongPhongId, Is.Null);
        Assert.That((await nv.PutAsJsonAsync(url, new { tenPhongBan = "Đổi", truongPhongId = Guid.NewGuid() })).StatusCode,
            Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test, Category("MocC")]
    public async Task XemNhanSuCanQuyenVaQuanHeQuanLyHienTaiAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        var nhanVien = await db.NhanVien.SingleAsync();
        var phong = await db.PhongBan.FirstAsync();
        var khac = await db.PhongBan.FirstAsync(p => p.Id != phong.Id);
        var quanLy = await TaoTaiKhoanAsync(db, "MANAGER");
        var truong = new NhanVien
        {
            MaNhanVien = "QL01", HoTen = "Quản lý", TaiKhoanId = quanLy.Id, ChucVuId = nhanVien.ChucVuId,
            PhongBanId = phong.Id, NgaySinh = new DateTime(1990, 1, 1), NgayVaoLam = DateTime.UtcNow
        };
        db.NhanVien.Add(truong);
        nhanVien.PhongBanId = phong.Id;
        await db.SaveChangesAsync();
        using var mayChu = TaoMayChu();
        using var qt = TaoKhach(mayChu, nhanVien.TaiKhoanId);
        using var ql = TaoKhach(mayChu, quanLy.Id, "ADMIN");
        var url = PHONG_BAN + "/" + phong.Id + "/nhan-vien";
        var urlKhac = PHONG_BAN + "/" + khac.Id + "/nhan-vien";
        Assert.That((await ql.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        phong.TruongPhongId = truong.Id;
        await db.SaveChangesAsync();
        var cuaToi = await ql.GetFromJsonAsync<JsonElement>(CUA_TOI);
        Assert.That(cuaToi.GetProperty("taiKhoanId").GetGuid(), Is.EqualTo(quanLy.Id));
        var phamVi = cuaToi.GetProperty("phamViNhanSu");
        Assert.That(phamVi.GetProperty("toanBo").GetBoolean(), Is.False);
        Assert.That(phamVi.GetProperty("phongBanIds").EnumerateArray().Select(p => p.GetGuid()), Is.EqualTo(new[] { phong.Id }));
        var ketQua = await ql.GetFromJsonAsync<JsonElement>(url + "?trang=1&soLuong=1");
        Assert.That(ketQua.GetProperty("tongSoDong").GetInt32(), Is.EqualTo(2));
        Assert.That(ketQua.GetProperty("danhSach").GetArrayLength(), Is.EqualTo(1));
        Assert.That((await ql.GetAsync(urlKhac)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await qt.GetAsync(urlKhac)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var vaiTro = (await db.VaiTro.SingleAsync(v => v.MaVaiTro == "MANAGER")).Id;
        await CapAsync(qt, vaiTro, 1);
        var daThuHoi = (await ql.GetFromJsonAsync<JsonElement>(CUA_TOI)).GetProperty("phamViNhanSu");
        Assert.That(daThuHoi.GetProperty("phongBanIds").GetArrayLength(), Is.Zero);
        Assert.That((await ql.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        await CapAsync(qt, vaiTro, 1, 6);
        Assert.That((await ql.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        phong.TruongPhongId = null;
        await db.SaveChangesAsync();
        Assert.That((await ql.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        await CapAsync(qt, (await db.VaiTro.SingleAsync(v => v.MaVaiTro == "USER")).Id, 1, 6);
        using var nv = TaoKhach(mayChu, (await TaoTaiKhoanAsync(db, "USER")).Id);
        Assert.That((await nv.GetAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test, Category("MocC")]
    public async Task RangBuocPhongBanVaUngVienAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        var nv = await db.NhanVien.SingleAsync();
        var phong = await db.PhongBan.FirstAsync();
        nv.PhongBanId = phong.Id;
        await db.SaveChangesAsync();
        using var mayChu = TaoMayChu();
        using var qt = TaoKhach(mayChu, nv.TaiKhoanId);
        Assert.That((await qt.DeleteAsync(PHONG_BAN + "/" + phong.Id)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await qt.DeleteAsync(PHONG_BAN + "/" + Guid.NewGuid())).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await qt.PostAsJsonAsync(PHONG_BAN, new { maPhongBan = " ", tenPhongBan = "Thử" })).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await qt.PostAsJsonAsync(PHONG_BAN, new { maPhongBan = "KHAC", phong.TenPhongBan })).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var url = PHONG_BAN + "/" + phong.Id;
        Assert.That((await qt.PutAsJsonAsync(url, new { tenPhongBan = " " })).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        nv.TrangThaiLamViec = TrangThaiLamViec.DaNghi;
        await db.SaveChangesAsync();
        Assert.That((await qt.GetFromJsonAsync<JsonElement>(UNG_VIEN)).GetArrayLength(), Is.Zero);
        Assert.That((await qt.PutAsJsonAsync(url, new { phong.TenPhongBan, truongPhongId = nv.Id })).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test, Category("MocC")]
    public async Task HaiPhongKhongTheCungPhanCongMotNguoiAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        var nv = await db.NhanVien.SingleAsync();
        using var mayChu = TaoMayChu();
        using var qt = TaoKhach(mayChu, nv.TaiKhoanId);
        var phong = await db.PhongBan.Take(2).ToArrayAsync();
        var ketQua = await Task.WhenAll(phong.Select(p => qt.PutAsJsonAsync(
            PHONG_BAN + "/" + p.Id, new { p.TenPhongBan, truongPhongId = nv.Id })));
        Assert.That(ketQua.Select(k => k.StatusCode), Is.EquivalentTo(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));
        Assert.That(await db.PhongBan.CountAsync(p => p.TruongPhongId == nv.Id), Is.EqualTo(1));
    }
}
