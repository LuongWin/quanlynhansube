using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using ThongBao.Api.UngDung;

namespace ThongBao.Api.Chat;

public sealed partial class ChatService
{
    private async Task<BinhChonChatResponse> ChuyenBinhChonAsync(BinhChonChat bc,CancellationToken ct)
    {
        var ids=bc.LuaChon.Select(l=>l.Id).ToArray();var phieu=await db.Set<PhieuBinhChonChat>().Where(p=>ids.Contains(p.LuaChonId)).ToArrayAsync(ct);
        return new(bc.Id,bc.TinNhanId,bc.NguoiTaoId,protector.Unprotect(bc.TieuDeBaoVe),bc.NhieuLuaChon,bc.ChoThemLuaChon,
            bc.DaDong||bc.HanChot.HasValue&&bc.HanChot<=DateTime.UtcNow,bc.HanChot.HasValue?QuyTacChat.GioUtc(bc.HanChot.Value):null,
            bc.LuaChon.Select(l=>new LuaChonChatResponse(l.Id,protector.Unprotect(l.NoiDungBaoVe),phieu.Count(p=>p.LuaChonId==l.Id),phieu.Any(p=>p.LuaChonId==l.Id&&p.TaiKhoanId==UserId))).ToArray());
    }
    private async Task<(BinhChonChat BinhChon,HoiThoaiChat HoiThoai,ThanhVienChat Toi)> LayBinhChonAsync(Guid id,CancellationToken ct)
    {
        var bc=await db.Set<BinhChonChat>().Include(b=>b.LuaChon).SingleOrDefaultAsync(b=>b.Id==id,ct)
            ??throw new LoiNghiepVuException(404,"Không tìm thấy bình chọn.");
        var(h,tv,_)=await LayTinDuocXemAsync(bc.TinNhanId,ct);return(bc,h,tv);
    }
    public async Task<BinhChonChatResponse> BinhChonAsync(Guid id,CancellationToken ct)
    {await XacNhanAsync([],ct);var(bc,_,_)=await LayBinhChonAsync(id,ct);return await ChuyenBinhChonAsync(bc,ct);}
    public async Task<BinhChonChatResponse[]> DanhSachBinhChonAsync(Guid id,CancellationToken ct)
    {
        await XacNhanAsync([],ct);var(_,tv)=await LayAsync(id,ct);
        var tinDuocXem=TinDuocXem(tv);
        var ds=await db.Set<BinhChonChat>().Include(b=>b.LuaChon).Where(b=>b.HoiThoaiId==id&&tinDuocXem.Any(t=>t.Id==b.TinNhanId&&!t.ThuHoi))
            .OrderByDescending(b=>b.Id).Take(100).ToArrayAsync(ct);var ketQua=new List<BinhChonChatResponse>();
        foreach(var bc in ds)ketQua.Add(await ChuyenBinhChonAsync(bc,ct));return ketQua.ToArray();
    }
    public async Task<BinhChonChatResponse> TaoBinhChonAsync(TaoBinhChonChatRequest req,CancellationToken ct)
    {
        var danhTinh=await XacNhanAsync([],ct);var(h,tv)=await LayAsync(req.HoiThoaiId,ct);QuyTacChat.Ghi(h,tv,true);
        var tieuDe=QuyTacChat.VanBan(req.TieuDe,300,"Câu hỏi");
        if(req.LuaChon is not {Length:>=2 and <=20}||string.IsNullOrWhiteSpace(req.Khoa)||req.Khoa.Length>64)
            throw new LoiNghiepVuException(400,"Bình chọn cần 2–20 lựa chọn và mã yêu cầu hợp lệ.");
        var luaChon=req.LuaChon.Select(l=>QuyTacChat.VanBan(l,200,"Lựa chọn")).ToArray();
        if(luaChon.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=luaChon.Length)throw new LoiNghiepVuException(400,"Lựa chọn không được trùng.");
        var khoa="bc_"+req.Khoa;
        var dau=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(req with{TieuDe=tieuDe,LuaChon=luaChon}))));
        var cu=await TinNhan.SingleOrDefaultAsync(t=>t.NguoiGuiId==UserId&&t.MaYeuCau==khoa,ct);
        if(cu!=null)
        {
            if(cu.HoiThoaiId!=h.Id||cu.DauVanTay!=dau)throw new LoiNghiepVuException(409,"Mã yêu cầu đã dùng cho bình chọn khác.");
            var daCo=await db.Set<BinhChonChat>().Include(b=>b.LuaChon).SingleAsync(b=>b.TinNhanId==cu.Id,ct);return await ChuyenBinhChonAsync(daCo,ct);
        }
        if(req.HanChot.HasValue&&req.HanChot.Value<=DateTimeOffset.UtcNow)throw new LoiNghiepVuException(400,"Hạn bình chọn phải ở tương lai.");
        var tin=new TinNhanChat{HoiThoaiId=h.Id,NguoiGuiId=UserId,TenNguoiGui=danhTinh.NguoiGoi.HoTen,NoiDungBaoVe=protector.Protect("📊 "+tieuDe),MaYeuCau=khoa,DauVanTay=dau};
        var bc=new BinhChonChat{HoiThoaiId=h.Id,TinNhanId=tin.Id,NguoiTaoId=UserId,TieuDeBaoVe=protector.Protect(tieuDe),NhieuLuaChon=req.NhieuLuaChon,ChoThemLuaChon=req.ChoThemLuaChon,HanChot=req.HanChot?.UtcDateTime};
        bc.LuaChon=luaChon.Select(l=>new LuaChonBinhChonChat{BinhChonId=bc.Id,NoiDungBaoVe=protector.Protect(l)}).ToList();
        db.Add(tin);db.Add(bc);
        try{await LuuAsync(h,"TaoBinhChon",tin.Id,null,ct);}
        catch(Exception loi)when(loi is LoiTrungDuLieuException or LoiXungDotDuLieuException)
        {
            db.ChangeTracker.Clear();cu=await TinNhan.SingleOrDefaultAsync(t=>t.NguoiGuiId==UserId&&t.MaYeuCau==khoa,ct);
            if(cu==null||cu.HoiThoaiId!=h.Id||cu.DauVanTay!=dau)throw;
            bc=await db.Set<BinhChonChat>().Include(b=>b.LuaChon).SingleAsync(b=>b.TinNhanId==cu.Id,ct);
        }
        return await ChuyenBinhChonAsync(bc,ct);
    }
    public async Task<BinhChonChatResponse> BoPhieuAsync(Guid id,Guid[] ids,CancellationToken ct)
    {
        await XacNhanAsync([],ct);var(bc,h,tv)=await LayBinhChonAsync(id,ct);QuyTacChat.Ghi(h,tv);
        if(bc.DaDong||bc.HanChot<=DateTime.UtcNow)throw new LoiNghiepVuException(409,"Bình chọn đã đóng.");
        if(ids==null||ids.Length>20||!bc.NhieuLuaChon&&ids.Length>1||ids.Except(bc.LuaChon.Select(l=>l.Id)).Any())throw new LoiNghiepVuException(400,"Lựa chọn không hợp lệ.");
        var luaChon=bc.LuaChon.Select(l=>l.Id).ToArray();var cu=await db.Set<PhieuBinhChonChat>().Where(p=>p.TaiKhoanId==UserId&&luaChon.Contains(p.LuaChonId)).ToArrayAsync(ct);
        db.RemoveRange(cu.Where(p=>!ids.Contains(p.LuaChonId)));
        db.AddRange(ids.Distinct().Except(cu.Select(p=>p.LuaChonId)).Select(l=>new PhieuBinhChonChat{LuaChonId=l,TaiKhoanId=UserId}));
        await LuuAsync(h,"BoPhieu",bc.TinNhanId,null,ct);return await ChuyenBinhChonAsync(bc,ct);
    }
    public async Task<BinhChonChatResponse> ThemLuaChonAsync(Guid id,string noiDung,CancellationToken ct)
    {
        await XacNhanAsync([],ct);var(bc,h,tv)=await LayBinhChonAsync(id,ct);QuyTacChat.Ghi(h,tv);
        if(bc.DaDong||bc.HanChot<=DateTime.UtcNow)throw new LoiNghiepVuException(409,"Bình chọn đã đóng.");
        if(!bc.ChoThemLuaChon&&bc.NguoiTaoId!=UserId&&tv.VaiTro==VaiTroChat.ThanhVien)throw new LoiNghiepVuException(403,"Không được thêm lựa chọn.");
        var nd=QuyTacChat.VanBan(noiDung,200,"Lựa chọn");
        if(bc.LuaChon.Count>=20||bc.LuaChon.Any(l=>protector.Unprotect(l.NoiDungBaoVe).Equals(nd,StringComparison.OrdinalIgnoreCase)))throw new LoiNghiepVuException(409,"Lựa chọn trùng hoặc đã đạt giới hạn 20.");
        // ID được cấp trước; đánh dấu Added rõ ràng để EF không UPDATE một GUID chưa có trong SQL.
        var moi=new LuaChonBinhChonChat{BinhChonId=bc.Id,NoiDungBaoVe=protector.Protect(nd)};
        db.Add(moi);
        await LuuAsync(h,"ThemLuaChon",bc.TinNhanId,null,ct);return await ChuyenBinhChonAsync(bc,ct);
    }
    public async Task<BinhChonChatResponse> DongBinhChonAsync(Guid id,CancellationToken ct)
    {
        await XacNhanAsync([],ct);var(bc,h,tv)=await LayBinhChonAsync(id,ct);QuyTacChat.Ghi(h,tv);
        if(bc.NguoiTaoId!=UserId&&tv.VaiTro==VaiTroChat.ThanhVien)throw new LoiNghiepVuException(403,"Chỉ người tạo hoặc quản trị nhóm được đóng.");
        if(!bc.DaDong){bc.DaDong=true;await LuuAsync(h,"DongBinhChon",bc.TinNhanId,null,ct);}return await ChuyenBinhChonAsync(bc,ct);
    }
}
