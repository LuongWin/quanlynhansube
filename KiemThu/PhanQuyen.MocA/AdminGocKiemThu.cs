using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NUnit.Framework;
namespace KiemThu.PhanQuyen.MocA;
public sealed partial class HttpVaHoiQuyKiemThu
{
    [Test]
    public async Task AdminGocDuQuyenSauThuHoiNhungAdminThuongBiChanAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        var goc = await db.TaiKhoan.SingleAsync();
        Assert.That(goc.LaAdminGoc, Is.True);
        var thuong = await TaoTaiKhoanAsync(db, "ADMIN");
        using var mayChu = TaoMayChu();
        using var qt = TaoKhach(mayChu, goc.Id, "ADMIN");
        using var khach = TaoKhach(mayChu, thuong.Id, "ADMIN");
        var id = (await db.VaiTro.SingleAsync(v => v.MaVaiTro == "ADMIN")).Id;
        await CapAsync(qt, id);
        Assert.That((await khach.GetAsync(PHONG_BAN)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        var kq = await qt.GetFromJsonAsync<JsonElement>(CUA_TOI);
        Assert.That(kq.GetProperty("quyen").GetArrayLength(), Is.EqualTo(6));
        Assert.That(kq.GetProperty("phamViNhanSu").GetProperty("toanBo").GetBoolean(), Is.True);
        Assert.That((await qt.GetAsync(UNG_VIEN)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var tao = await qt.PostAsJsonAsync(PHONG_BAN, new {maPhongBan="GOC",tenPhongBan="Thử Admin gốc"});
        Assert.That(tao.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        await HRM.Infrastructure.Data.KhoiTaoDuLieu.SeedAsync(db);
        Assert.That(await db.TaiKhoan.CountAsync(t => t.LaAdminGoc), Is.EqualTo(1));
        Assert.That(await db.VaiTro_Quyen.CountAsync(q => q.VaiTroId == id && q.ChucNang.MaChucNang == HRM.Application.Constants.DanhMucChucNang.PHONG_BAN), Is.Zero);
    }

    [Test]
    public async Task ApiBaoVeGocVaVanChoPhepQuanLyTaiKhoanThuongAsync()
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        var goc = await db.TaiKhoan.SingleAsync();
        var admin = await TaoTaiKhoanAsync(db, "ADMIN");
        var userId = (await db.VaiTro.SingleAsync(v => v.MaVaiTro == "USER")).Id;
        using var mayChu = TaoMayChu();
        using var khach = TaoKhach(mayChu, admin.Id, "ADMIN");
        var url = "/api/tai-khoan/" + goc.Id;
        Assert.That((await khach.DeleteAsync(url)).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await khach.PutAsJsonAsync(url, new {goc.Email,trangThai=false})).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await khach.PutAsJsonAsync(url, new {goc.Email,trangThai=true,vaiTroIds=new[]{userId}})).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var adminId=(await db.VaiTro.SingleAsync(v=>v.MaVaiTro=="ADMIN")).Id;
        Assert.That((await khach.PutAsJsonAsync(url,new {goc.Email,trangThai=true,vaiTroIds=new[]{adminId}})).StatusCode,Is.EqualTo(HttpStatusCode.OK));
        var tk = await TaoTaiKhoanAsync(db,"USER");
        Assert.That((await khach.PutAsJsonAsync("/api/tai-khoan/"+tk.Id, new {tk.Email,trangThai=false})).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await khach.DeleteAsync("/api/tai-khoan/"+tk.Id)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase("UPDATE TaiKhoan SET TrangThai = 0 WHERE LaAdminGoc = 1")]
    [TestCase("UPDATE TaiKhoan SET DaXoa = 1 WHERE LaAdminGoc = 1")]
    [TestCase("UPDATE TaiKhoan SET LaAdminGoc = 0 WHERE LaAdminGoc = 1")]
    [TestCase("UPDATE TaiKhoan SET TenDangNhap = 'khac' WHERE LaAdminGoc = 1")]
    [TestCase("UPDATE TaiKhoan SET ThoiGianKhoa = GETUTCDATE() WHERE LaAdminGoc = 1")]
    [TestCase("DELETE FROM TaiKhoan_VaiTro WHERE TaiKhoanId IN (SELECT Id FROM TaiKhoan WHERE LaAdminGoc = 1)")]
    [TestCase("UPDATE VaiTro SET DaXoa = 1 WHERE MaVaiTro = 'ADMIN'")]
    [TestCase("UPDATE VaiTro SET MaVaiTro = 'USER_KHAC' WHERE MaVaiTro = 'ADMIN'")]
    [TestCase("DELETE FROM TaiKhoan WHERE LaAdminGoc = 1")]
    [TestCase("DELETE FROM VaiTro WHERE MaVaiTro = 'ADMIN'")]
    public async Task SqlKhongVuotDuocBaoVeGocAsync(string sql)
    {
        await KhoiTaoAsync();
        await using var db = MoDuLieu();
        Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(async () => await db.Database.ExecuteSqlRawAsync(sql));
        Assert.That(await db.TaiKhoan.AnyAsync(t=>t.LaAdminGoc && t.TrangThai && !t.DaXoa),Is.True);
    }

    [Test]
    public async Task DangNhapSaiKhongKhoaGocVaVanKhoaNguoiThuongAsync()
    {
        await KhoiTaoAsync();
        using var mayChu = TaoMayChu();
        using var khach = mayChu.CreateClient();
        await using (var duLieu = MoDuLieu())
        {
            var goc=await duLieu.TaiKhoan.SingleAsync();
            var boNho=Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<HRM.Application.Interfaces.Caching.ICacheService>(mayChu.Services);
            await boNho.DatAsync("login_lock:admin","1",TimeSpan.FromMinutes(15));
            await boNho.DatAsync("auth_account:admin",new HRM.Application.DTOs.HeThong.TaiKhoanXacThucCacheDto {
                TaiKhoanId=goc.Id,TenDangNhap=goc.TenDangNhap,Email=goc.Email,MatKhauHash=goc.MatKhauHash,
                TrangThai=false,ThoiGianKhoa=DateTime.UtcNow.AddMinutes(15),RoleStr="ADMIN"
            },TimeSpan.FromMinutes(15));
        }
        for(var lan=0;lan<6;lan++)
            Assert.That((await khach.PostAsJsonAsync("/api/xac-thuc/dang-nhap",
                new {tenDangNhap="admin",matKhau="SaiMatKhau"})).IsSuccessStatusCode,Is.False);
        Assert.That((await khach.PostAsJsonAsync("/api/xac-thuc/dang-nhap",
            new {tenDangNhap="admin",matKhau="Admin@123"})).StatusCode,Is.EqualTo(HttpStatusCode.OK));
        await using var db = MoDuLieu();
        Assert.That((await db.TaiKhoan.SingleAsync()).ThoiGianKhoa,Is.Null);
        var tk=await TaoTaiKhoanAsync(db,"USER");
        tk.MatKhauHash=BCrypt.Net.BCrypt.HashPassword("Thuong@123");
        await db.SaveChangesAsync();
        for(var lan=0;lan<5;lan++)
            await khach.PostAsJsonAsync("/api/xac-thuc/dang-nhap",new {tenDangNhap=tk.TenDangNhap,matKhau="SaiMatKhau"});
        Assert.That((await khach.PostAsJsonAsync("/api/xac-thuc/dang-nhap",
            new {tenDangNhap=tk.TenDangNhap,matKhau="Thuong@123"})).IsSuccessStatusCode,Is.False);
        await db.Entry(tk).ReloadAsync();
        Assert.That(tk.ThoiGianKhoa,Is.GreaterThan(DateTime.UtcNow));
    }

    [Test]
    public async Task NangCapGiuIdVaMatKhauAdminCuAsync()
    {
        await using var db=MoDuLieu();
        await db.GetService<IMigrator>().MigrateAsync("20261215030559_ThemDuLieuPhanQuyen");
        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @v uniqueidentifier=NEWID(), @t uniqueidentifier=NEWID();
            INSERT VaiTro(Id,MaVaiTro,TenVaiTro,CapVaiTro,NgayTao,DaXoa,PhienBanKhoiTaoQuyen)
                VALUES(@v,'ADMIN',N'Quản trị',4,GETUTCDATE(),0,1);
            INSERT TaiKhoan(Id,TenDangNhap,Email,MatKhauHash,TrangThai,LaDangNhapLanDau,SoLanDangNhapSai,NgayTao,DaXoa)
                VALUES(@t,'admin','cu@example.invalid','giu-mat-khau',1,0,0,GETUTCDATE(),0);
            INSERT TaiKhoan_VaiTro(TaiKhoanId,VaiTroId) VALUES(@t,@v);
            """);
        var id=await db.Database.SqlQueryRaw<Guid>("SELECT Id AS Value FROM TaiKhoan").SingleAsync();
        await db.Database.MigrateAsync();
        var goc=await db.TaiKhoan.SingleAsync();
        Assert.That(goc.Id,Is.EqualTo(id));
        Assert.That(goc.LaAdminGoc,Is.True);
        Assert.That(goc.MatKhauHash,Is.EqualTo("giu-mat-khau"));
    }

    [Test]
    public async Task SuaHoSoVaDongBoToChucVanGiuAdminGocAsync()
    {
        await KhoiTaoAsync();
        await using var db=MoDuLieu();
        var goc=await db.TaiKhoan.SingleAsync();
        var nv=await db.NhanVien.SingleAsync();
        var chucVu=await db.ChucVu.SingleAsync(c=>c.MaChucVu=="DEV");
        using var mayChu=TaoMayChu();
        using var khach=TaoKhach(mayChu,goc.Id,"ADMIN");
        khach.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", TaoToken(goc.Id, "ADMIN", nv.Id, nv.PhongBanId));
        var tkKhac=await TaoTaiKhoanAsync(db,"USER");
        var phongKhac=await db.PhongBan.FirstAsync(p=>p.Id!=nv.PhongBanId);
        var nguoiKhac=new NhanVien {TaiKhoanId=tkKhac.Id,ChucVuId=chucVu.Id,PhongBanId=phongKhac.Id,
            HoTen="Người khác",MaNhanVien="NVGOC1",NgaySinh=new DateTime(1995,1,1),NgayVaoLam=DateTime.UtcNow};
        db.NhanVien.Add(nguoiKhac);
        await db.SaveChangesAsync();
        Assert.That((await khach.PutAsJsonAsync("/api/nhan-vien/"+nguoiKhac.Id,
            new {hoTen="Gốc sửa người khác",phongBanId=phongKhac.Id,chucVuId=chucVu.Id})).StatusCode,Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await khach.PutAsJsonAsync("/api/nhan-vien/"+nv.Id,
            new {nv.HoTen,nv.PhongBanId,chucVuId=chucVu.Id})).StatusCode,Is.EqualTo(HttpStatusCode.OK));
        using var phamVi=Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.CreateScope(mayChu.Services);
        var donVi=Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<HRM.Application.Interfaces.IDonViCongViec>(phamVi.ServiceProvider);
        await new HRM.Application.Services.CauHinhToChucService(donVi).DongBoVaiTroAsync([nv.Id]);
        Assert.That(await db.TaiKhoan_VaiTro.AnyAsync(g=>g.TaiKhoanId==goc.Id && g.VaiTro!.MaVaiTro=="ADMIN"),Is.True);
        Assert.That((await khach.PutAsJsonAsync("/api/nhan-vien/"+nv.Id,
            new {nv.HoTen,tenDangNhap="doi-goc"})).StatusCode,Is.EqualTo(HttpStatusCode.Conflict));
    }
}
