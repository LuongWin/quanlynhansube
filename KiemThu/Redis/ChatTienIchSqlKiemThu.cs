using KiemThu.Redis;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using TepTin.DungChung;
using ThongBao.Api.Chat;
using ThongBao.Api.UngDung;
using ThongBao.Api.UngDung.Interfaces;

namespace KiemThu.Chat;

public partial class ChatSqlKiemThu
{
    [Test]
    public async Task TimKiemNguCanhVaThuVienKhongVuotMocThamGiaHoacTinThuHoi()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);var s=Service(db,owner);
        var cu=await s.GuiAsync(new(h.Id,"Bí mật cũ https://example.com/cu"),null,default);
        await s.GhimTinAsync(cu.Id,true,default);await s.ThemAsync(h.Id,new([outsider],false),default);
        var moi=await s.GuiAsync(new(h.Id,"Tin mới https://example.com/moi"),null,default);var x=Service(db,outsider);
        Assert.That((await x.TimTinAsync(h.Id,"", "lien-ket",null,20,default)).DuLieu.Select(t=>t.Id),Is.EquivalentTo(new[]{moi.Id}));
        Assert.That((await x.TinGhimAsync(h.Id,default)),Is.Empty);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>x.NguCanhAsync(cu.Id,default))!.MaHttp,Is.EqualTo(404));
        Assert.That((await x.NguCanhAsync(moi.Id,default)).DuLieu.Select(t=>t.Id),Is.EquivalentTo(new[]{moi.Id}));
        await s.SuaAsync(moi.Id,null,true,default);
        Assert.That((await x.TimTinAsync(h.Id,"", "noi-dung",null,20,default)).DuLieu,Is.Empty);
        await s.XoaAsync(h.Id,outsider,default);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>x.TimTinAsync(h.Id,"", "tep",null,20,default))!.MaHttp,Is.EqualTo(403));
    }
    [Test]
    public async Task BieuCamGhimVaTuyChonTonTrongQuyenVaPhamViRieng()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);var s=Service(db,owner);var tv=Service(db,member);
        var tin=await s.GuiAsync(new(h.Id,"Tin phản hồi"),null,default);
        Assert.That((await tv.DoiBieuCamAsync(tin.Id,"👍",default)).Single().CuaToi,Is.True);
        Assert.That((await s.LayTinAsync(tin.Id,default)).BieuCam!.Single().CuaToi,Is.False);
        Assert.That(await tv.DoiBieuCamAsync(tin.Id,"👍",default),Is.Empty);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>tv.GhimTinAsync(tin.Id,true,default))!.MaHttp,Is.EqualTo(403));
        await s.GhimTinAsync(tin.Id,true,default);Assert.That((await s.TinGhimAsync(h.Id,default)).Length,Is.EqualTo(1));
        var rieng=await tv.TuyChonAsync(h.Id,new(true,true,true),default);
        Assert.That(rieng.DaGhim&&rieng.TatThongBao&&rieng.ChuaDocThuCong,Is.True);
        Assert.That((await s.ChiTietAsync(h.Id,default)).DaGhim,Is.False);
        await tv.DaDocAsync(h.Id,tin.ThuTu,default);Assert.That((await tv.ChiTietAsync(h.Id,default)).ChuaDocThuCong,Is.False);
        Assert.That((await s.ChiTietAsync(h.Id,default)).ThanhVien.Single(n=>n.TaiKhoanId==member).DaDocDen,Is.EqualTo(tin.ThuTu));
        await s.CaiDatAsync(h.Id,"luu-tru",true,default);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>tv.DoiBieuCamAsync(tin.Id,"❤️",default))!.MaHttp,Is.EqualTo(409));
    }
    [Test]
    public async Task BinhChonMaHoaChongTaoTrungBoPhieuVaDongDungQuyen()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);var s=Service(db,owner);
        var req=new TaoBinhChonChatRequest(h.Id,"Câu hỏi riêng",["Phương án một","Phương án hai"],false,false,null,Guid.NewGuid().ToString());
        var bc=await s.TaoBinhChonAsync(req,default);var lap=await s.TaoBinhChonAsync(req,default);
        Assert.That(lap.Id,Is.EqualTo(bc.Id));Assert.That((await s.DanhSachBinhChonAsync(h.Id,default)).Length,Is.EqualTo(1));
        Assert.That((await db.Set<BinhChonChat>().SingleAsync(b=>b.Id==bc.Id)).TieuDeBaoVe,Does.Not.Contain("Câu hỏi riêng"));
        var tv=Service(db,member);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>tv.BoPhieuAsync(bc.Id,bc.LuaChon.Select(l=>l.Id).ToArray(),default))!.MaHttp,Is.EqualTo(400));
        var phieu=await tv.BoPhieuAsync(bc.Id,[bc.LuaChon[0].Id],default);Assert.That(phieu.LuaChon[0].SoPhieu,Is.EqualTo(1));
        await tv.BoPhieuAsync(bc.Id,[bc.LuaChon[1].Id],default);await tv.BoPhieuAsync(bc.Id,[],default);
        Assert.That((await tv.BinhChonAsync(bc.Id,default)).LuaChon.Sum(l=>l.SoPhieu),Is.Zero);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>tv.ThemLuaChonAsync(bc.Id,"Không được",default))!.MaHttp,Is.EqualTo(403));
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>tv.DongBinhChonAsync(bc.Id,default))!.MaHttp,Is.EqualTo(403));
        db.ChangeTracker.Clear();await s.DongBinhChonAsync(bc.Id,default);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>tv.BoPhieuAsync(bc.Id,[bc.LuaChon[0].Id],default))!.MaHttp,Is.EqualTo(409));
    }
    [Test]
    public async Task BinhChonKhongLoChoNguoiMoiVaChanGuiTrongNhomChiQuanTri()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);var s=Service(db,owner);
        var req=new TaoBinhChonChatRequest(h.Id,"Chọn giờ",["Sáng","Chiều"],true,true,null,Guid.NewGuid().ToString());var bc=await s.TaoBinhChonAsync(req,default);
        await s.ThemAsync(h.Id,new([outsider],false),default);var x=Service(db,outsider);
        Assert.That((await x.DanhSachBinhChonAsync(h.Id,default)),Is.Empty);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>x.BinhChonAsync(bc.Id,default))!.MaHttp,Is.EqualTo(404));
        await s.CaiDatAsync(h.Id,"chi-quan-tri",true,default);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>Service(db,member).TaoBinhChonAsync(req with{Khoa=Guid.NewGuid().ToString()},default))!.MaHttp,Is.EqualTo(403));
        var ket=await Service(db,member).BoPhieuAsync(bc.Id,bc.LuaChon.Select(l=>l.Id).ToArray(),default);
        Assert.That(ket.LuaChon.All(l=>l.DaChon),Is.True);
        db.ChangeTracker.Clear();var boSung=await Service(db,member).ThemLuaChonAsync(bc.Id,"Tối",default);
        Assert.That(boSung.LuaChon.Length,Is.EqualTo(3));db.ChangeTracker.Clear();
        Assert.That((await s.BinhChonAsync(bc.Id,default)).LuaChon.Select(l=>l.NoiDung),Does.Contain("Tối"));
    }
    [Test]
    public async Task NhanMauVaNhacHenChiChuSoHuuDuocDocSua()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);var s=Service(db,owner);var tv=Service(db,member);
        var nhan=await s.LuuNhanAsync(null,new("Quan trọng","#123456"),default);await s.GanNhanAsync(h.Id,[nhan.Id],default);
        Assert.That((await tv.ChiTietAsync(h.Id,default)).Nhan,Is.Empty);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>tv.GanNhanAsync(h.Id,[nhan.Id],default))!.MaHttp,Is.EqualTo(404));
        var mau=await s.LuuMauAsync(null,new("Mẫu riêng","Nội dung mẫu riêng"),default);
        Assert.That((await tv.MauTinAsync(default)),Is.Empty);
        Assert.That((await db.Set<MauTinChat>().SingleAsync(m=>m.Id==mau.Id)).NoiDungBaoVe,Does.Not.Contain("Nội dung mẫu riêng"));
        var req=new NhacHenChatRequest(h.Id,null,"Nhắc riêng",DateTimeOffset.UtcNow.AddHours(1),Guid.NewGuid());
        var nhac=await s.TaoNhacHenAsync(req,default);Assert.That((await s.TaoNhacHenAsync(req,default)).Id,Is.EqualTo(nhac.Id));
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>tv.HuyNhacHenAsync(nhac.Id,default))!.MaHttp,Is.EqualTo(404));
        await s.HuyNhacHenAsync(nhac.Id,default);Assert.That((await s.NhacHenAsync(default)).Single(n=>n.Id==nhac.Id).DaHuy,Is.True);
    }
    [Test]
    public async Task NhacDenHanGhiCungThongBaoVaKhongGuiLaiSauKhoiDongLai()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);var s=Service(db,owner);
        var nhac=await s.TaoNhacHenAsync(new(h.Id,null,"Nội dung không lộ",DateTimeOffset.UtcNow.AddHours(1)),default);
        var banGhi=await db.Set<NhacHenChat>().SingleAsync(n=>n.Id==nhac.Id);banGhi.GioNhac=DateTime.UtcNow.AddSeconds(-1);await db.SaveChangesAsync();
        var phat=ProxyThu.Tao<MassTransit.IPublishEndpoint>((_,_)=>Task.CompletedTask);
        var luu=new ThongBao.Api.TiepNhan.LuuThongBaoSuKien(new ThongBao.Api.HaTang.Repositories.ThongBaoRepository(db),new ThongBao.Api.HaTang.DonViCongViec(db),phat);
        await new NhacHenChatXuLy(db,luu).XuLyAsync(default);db.ChangeTracker.Clear();await new NhacHenChatXuLy(db,luu).XuLyAsync(default);
        Assert.That((await db.Set<NhacHenChat>().SingleAsync(n=>n.Id==nhac.Id)).DaGui,Is.True);
        var tin=await db.Set<ThongBao.Api.Mien.ThongBao>().Where(t=>t.TaiNguyenId==h.Id&&t.Nguon=="ChatNhacHen").ToArrayAsync();
        Assert.That(tin.Length,Is.EqualTo(1));Assert.That(tin[0].NoiDung,Does.Not.Contain("Nội dung không lộ"));
    }
    [Test]
    public async Task NhacHenTuHuyKhiNguoiNhanDaRoiNhom()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);var s=Service(db,owner);
        var nhac=await Service(db,member).TaoNhacHenAsync(new(h.Id,null,"Nhắc",DateTimeOffset.UtcNow.AddHours(1)),default);
        var n=await db.Set<NhacHenChat>().SingleAsync(n=>n.Id==nhac.Id);n.GioNhac=DateTime.UtcNow.AddSeconds(-1);await db.SaveChangesAsync();await s.XoaAsync(h.Id,member,default);
        var luu=ProxyThu.Tao<ILuuThongBaoSuKien>((_,_)=>throw new AssertionException("Không được gửi nhắc cho người đã bị xóa."));
        await new NhacHenChatXuLy(db,luu).XuLyAsync(default);Assert.That(n.DaHuy,Is.True);
    }
    [Test]
    public async Task NhieuTepTuongThichTinCuVaTaiTepThuHaiVanKiemQuyen()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);
        var ds=new[]{new TepTinResponse(Guid.NewGuid(),"mot.txt","text/plain",5,DateTime.UtcNow,owner),new TepTinResponse(Guid.NewGuid(),"hai.txt","text/plain",8,DateTime.UtcNow,owner)};
        var kho=ProxyThu.Tao<IKhoTepTin>((m,a)=>m.Name=="LayDanhSachAsync"?Task.FromResult(ds):m.Name=="MoAsync"?Task.FromResult(new NoiDungTepTin(new MemoryStream([1]),ds.Single(t=>t.Id==(Guid)a![1]!))):throw new NotSupportedException());
        var s=Service(db,owner,realFiles:kho);var tin=await s.GuiAsync(new(h.Id,"Hai tệp","file",TepIds:ds.Select(t=>t.Id).ToArray()),"da-tep-"+Guid.NewGuid(),default);
        Assert.That(tin.TepDinhKem!.Length,Is.EqualTo(2));Assert.That(tin.TepId,Is.EqualTo(ds[0].Id));
        var ctl=new TepChatController(Service(db,member,realFiles:kho),db,kho){ControllerContext=new ControllerContext{HttpContext=new DefaultHttpContext()}};
        var tep=(FileStreamResult)await ctl.TaiXuong(h.Id,ds[1].Id,default);tep.FileStream.Dispose();
        Assert.That((await s.TimTinAsync(h.Id,null,"tep",null,20,default)).DuLieu.Single().TepDinhKem!.Length,Is.EqualTo(2));
        await s.SuaAsync(tin.Id,null,true,default);
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>ctl.TaiXuong(h.Id,ds[1].Id,default))!.MaHttp,Is.EqualTo(404));
    }
    [Test]
    public async Task ChuyenTiepVanBanChongTrungVaKiemQuyenNguonDichTungCap()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);var s=Service(db,owner);var dich=await s.TrucTiepAsync(member,default);
        var tin=await s.GuiAsync(new(h.Id,"Cần chuyển"),null,default);var req=new ChuyenTiepChatRequest([dich.Id],[tin.Id],Guid.NewGuid().ToString());
        var a=(await s.ChuyenTiepAsync(req,default)).Single();var b=(await s.ChuyenTiepAsync(req,default)).Single();
        Assert.That(a.Loi,Is.Null);Assert.That(a.TinMoi!.LaChuyenTiep,Is.True);Assert.That(b.TinMoi!.Id,Is.EqualTo(a.TinMoi.Id));
        await s.XoaAsync(h.Id,member,default);
        var biChan=(await Service(db,member).ChuyenTiepAsync(req with{Khoa=Guid.NewGuid().ToString()},default)).Single();
        Assert.That(biChan.TinMoi,Is.Null);Assert.That(biChan.Loi,Is.Not.Empty);
    }

    [Test]
    public async Task ChuyenTiepTepSaoChepSangPhamViDichVaKiemTraQuyenTruocLuu()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);var s=Service(db,owner);var dich=await s.TrucTiepAsync(member,default);
        var goc=new TepTinResponse(Guid.NewGuid(),"ghi-chu.txt","text/plain",2,DateTime.UtcNow,owner);TepTinResponse? banSao=null;var daKiemTra=false;
        var kho=ProxyThu.Tao<IKhoTepTin>((m,a)=>
        {
            var phamVi=(PhamViTepTin)a![0]!;
            if(m.Name=="LayDanhSachAsync")return Task.FromResult(phamVi.DoiTuongId==h.Id?new[]{goc}:new[]{banSao!});
            if(m.Name=="MoAsync"){Assert.That(phamVi.DoiTuongId,Is.EqualTo(h.Id));return Task.FromResult(new NoiDungTepTin(new MemoryStream([1,2]),goc));}
            if(m.Name=="LuuAsync")return SaoChepAsync();
            throw new NotSupportedException(m.Name);
            async Task<TepTinResponse> SaoChepAsync(){Assert.That(phamVi.DoiTuongId,Is.EqualTo(dich.Id));var kiemTra=(Func<CancellationToken,Task>)a[7]!;await kiemTra(default);daKiemTra=true;return banSao=new(Guid.NewGuid(),goc.TenTep,goc.ContentType,goc.DungLuong,DateTime.UtcNow,owner);}
        });
        var coTep=Service(db,owner,realFiles:kho);var tin=await coTep.GuiAsync(new(h.Id,"Có tệp","file",TepId:goc.Id),null,default);
        var ket=(await coTep.ChuyenTiepAsync(new([dich.Id],[tin.Id],Guid.NewGuid().ToString()),default)).Single();
        Assert.That(ket.Loi,Is.Null);Assert.That(daKiemTra,Is.True);Assert.That(ket.TinMoi!.TepId,Is.EqualTo(banSao!.Id));Assert.That(ket.TinMoi.TepId,Is.Not.EqualTo(goc.Id));
    }
    [Test]
    public async Task HienDienChiTraThanhVienChungConPhienHopLe()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);var ds=new KetNoiChat();var cache=new CacheThu();var nhip=new NhipNhapChat();
        foreach(var id in new[]{member,deputy,outsider}){ds.Them(new(new ChatRealtimeKiemThu.ContextThu(id.ToString(),id),id,id.ToString(),DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds()));nhip.Ghi(id,h.Id,true);}
        await Microsoft.Extensions.Caching.Distributed.DistributedCacheExtensions.SetStringAsync(cache,"blacklist_"+deputy,"true");
        var ctl=new HienDienChatController(Service(db,owner),ds,nhip,cache);var ket=await ctl.LayAsync(h.Id,default);
        Assert.That(ket.TrucTuyen,Is.EquivalentTo(new[]{member}));Assert.That(ket.DangNhap,Is.EquivalentTo(new[]{member}));
        await Service(db,owner).XoaAsync(h.Id,member,default);Assert.That((await ctl.LayAsync(h.Id,default)).TrucTuyen,Is.Empty);
    }
    [Test]
    public async Task CuaSoNguCanhDongBoKhongKeoThemTinMoiVaNhanLocLaCuaRieng()
    {
        await using var db=new ThongBao.Api.DuLieuDichVu(options);var h=await Tao(db);var s=Service(db,owner);
        var dau=await s.GuiAsync(new(h.Id,"Tin đầu"),null,default);await s.GuiAsync(new(h.Id,"Tin sau"),null,default);
        var trang=await s.DongBoAsync(h.Id,dau.ThuTu,null,null,100,default,dau.ThuTu);Assert.That(trang.DuLieu.Select(t=>t.Id),Is.EquivalentTo(new[]{dau.Id}));Assert.That(trang.ConTiep,Is.False);
        var nhan=await s.LuuNhanAsync(null,new("Lọc riêng","#123456"),default);await s.GanNhanAsync(h.Id,[nhan.Id],default);
        Assert.That((await s.DanhSachTrangAsync(0,30,null,default,nhan.Id)).DuLieu.Select(x=>x.Id),Is.EquivalentTo(new[]{h.Id}));
        Assert.That((await Service(db,member).DanhSachTrangAsync(0,30,null,default,nhan.Id)).DuLieu,Is.Empty);
    }
}
