using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ThongBao.Api.UngDung;

namespace ThongBao.Api.Chat;

public sealed partial class ChatService
{
    public async Task<NhanChatResponse[]> NhanRiengAsync(CancellationToken ct)
    {
        await XacNhanAsync([],ct); return await db.Set<NhanChat>().Where(n=>n.TaiKhoanId==UserId).OrderBy(n=>n.Ten)
            .Select(n=>new NhanChatResponse(n.Id,n.Ten,n.Mau)).ToArrayAsync(ct);
    }
    public async Task<NhanChatResponse> LuuNhanAsync(Guid? id,NhanChatRequest req,CancellationToken ct)
    {
        await XacNhanAsync([],ct); var ten=QuyTacChat.VanBan(req.Ten,50,"Tên nhãn");
        if(!Regex.IsMatch(req.Mau??"",@"^#[0-9A-Fa-f]{6}$"))throw new LoiNghiepVuException(400,"Màu nhãn không hợp lệ.");
        var nhan=id.HasValue?await db.Set<NhanChat>().SingleOrDefaultAsync(n=>n.Id==id&&n.TaiKhoanId==UserId,ct)
            ??throw new LoiNghiepVuException(404,"Không tìm thấy nhãn."):new NhanChat{TaiKhoanId=UserId};
        if(!id.HasValue && await db.Set<NhanChat>().CountAsync(n=>n.TaiKhoanId==UserId,ct)>=50)throw new LoiNghiepVuException(409,"Tối đa 50 nhãn cá nhân.");
        nhan.Ten=ten; nhan.Mau=req.Mau!; if(!id.HasValue)db.Add(nhan); await uow.LuuAsync(ct); return new(nhan.Id,nhan.Ten,nhan.Mau);
    }
    public async Task XoaNhanAsync(Guid id,CancellationToken ct)
    {
        await XacNhanAsync([],ct); var nhan=await db.Set<NhanChat>().SingleOrDefaultAsync(n=>n.Id==id&&n.TaiKhoanId==UserId,ct)
            ??throw new LoiNghiepVuException(404,"Không tìm thấy nhãn."); db.Remove(nhan); await uow.LuuAsync(ct);
    }
    public async Task GanNhanAsync(Guid id,Guid[] ids,CancellationToken ct)
    {
        await XacNhanAsync([],ct); await LayAsync(id,ct);
        if(ids==null||ids.Length>20)throw new LoiNghiepVuException(400,"Tối đa 20 nhãn mỗi hội thoại.");
        var cuaToi=await db.Set<NhanChat>().Where(n=>n.TaiKhoanId==UserId).Select(n=>n.Id).ToArrayAsync(ct);
        if(ids.Except(cuaToi).Any())throw new LoiNghiepVuException(404,"Nhãn không tồn tại.");
        var cu=await db.Set<NhanHoiThoaiChat>().Where(n=>n.HoiThoaiId==id&&cuaToi.Contains(n.NhanId)).ToArrayAsync(ct);
        db.RemoveRange(cu.Where(n=>!ids.Contains(n.NhanId)));
        db.AddRange(ids.Distinct().Except(cu.Select(n=>n.NhanId)).Select(n=>new NhanHoiThoaiChat{NhanId=n,HoiThoaiId=id}));
        await publish.Publish(new ChatThayDoiEvent(Guid.NewGuid(),id,null,"Nhan",[UserId]),ct); await uow.LuuAsync(ct);
    }
    public async Task<MauTinChatResponse[]> MauTinAsync(CancellationToken ct)
    {
        await XacNhanAsync([],ct); var ds=await db.Set<MauTinChat>().Where(m=>m.TaiKhoanId==UserId).OrderBy(m=>m.Ten).ToArrayAsync(ct);
        return ds.Select(m=>new MauTinChatResponse(m.Id,m.Ten,protector.Unprotect(m.NoiDungBaoVe))).ToArray();
    }
    public async Task<MauTinChatResponse> LuuMauAsync(Guid? id,MauTinChatRequest req,CancellationToken ct)
    {
        await XacNhanAsync([],ct); var ten=QuyTacChat.VanBan(req.Ten,100,"Tên mẫu"); var noiDung=QuyTacChat.VanBan(req.NoiDung,4000);
        var mau=id.HasValue?await db.Set<MauTinChat>().SingleOrDefaultAsync(m=>m.Id==id&&m.TaiKhoanId==UserId,ct)
            ??throw new LoiNghiepVuException(404,"Không tìm thấy mẫu."):new MauTinChat{TaiKhoanId=UserId};
        if(!id.HasValue && await db.Set<MauTinChat>().CountAsync(m=>m.TaiKhoanId==UserId,ct)>=100)throw new LoiNghiepVuException(409,"Tối đa 100 mẫu trả lời.");
        mau.Ten=ten;mau.NoiDungBaoVe=protector.Protect(noiDung);if(!id.HasValue)db.Add(mau);await uow.LuuAsync(ct);return new(mau.Id,mau.Ten,noiDung);
    }
    public async Task XoaMauAsync(Guid id,CancellationToken ct)
    {
        await XacNhanAsync([],ct); var mau=await db.Set<MauTinChat>().SingleOrDefaultAsync(m=>m.Id==id&&m.TaiKhoanId==UserId,ct)
            ??throw new LoiNghiepVuException(404,"Không tìm thấy mẫu."); db.Remove(mau); await uow.LuuAsync(ct);
    }
    public async Task<NhacHenChatResponse[]> NhacHenAsync(CancellationToken ct)
    {
        await XacNhanAsync([],ct); var ds=await db.Set<NhacHenChat>().Where(n=>n.TaiKhoanId==UserId &&
            HoiThoai.Any(h=>h.Id==n.HoiThoaiId&&!h.GiaiTan&&h.ThanhVien.Any(tv=>tv.TaiKhoanId==UserId&&tv.HoatDong)))
            .OrderByDescending(n=>n.GioNhac).Take(200).ToArrayAsync(ct);
        return ds.Select(n=>new NhacHenChatResponse(n.Id,n.HoiThoaiId,n.TinNhanId,protector.Unprotect(n.NoiDungBaoVe),QuyTacChat.GioUtc(n.GioNhac),n.DaGui,n.DaHuy)).ToArray();
    }
    public async Task<NhacHenChatResponse> TaoNhacHenAsync(NhacHenChatRequest req,CancellationToken ct)
    {
        var danhTinh=await XacNhanAsync([],ct); await LayAsync(req.HoiThoaiId,ct);
        var noiDung=QuyTacChat.VanBan(req.NoiDung,1000,"Nội dung nhắc");var gio=req.GioNhac.UtcDateTime;
        if(req.TinNhanId.HasValue){var(h,_,_)=await LayTinDuocXemAsync(req.TinNhanId.Value,ct);if(h.Id!=req.HoiThoaiId)throw new LoiNghiepVuException(400,"Tin nhắn không thuộc hội thoại.");}
        var id=req.Id??Guid.NewGuid(); if(id==Guid.Empty)throw new LoiNghiepVuException(400,"Mã nhắc hẹn không hợp lệ.");
        var cu=await db.Set<NhacHenChat>().SingleOrDefaultAsync(n=>n.Id==id,ct);
        if(cu!=null)
        {
            if(cu.TaiKhoanId!=UserId||cu.HoiThoaiId!=req.HoiThoaiId||cu.TinNhanId!=req.TinNhanId||cu.GioNhac!=gio||protector.Unprotect(cu.NoiDungBaoVe)!=noiDung)
                throw new LoiNghiepVuException(409,"Mã nhắc hẹn đã được sử dụng.");
            return new(cu.Id,cu.HoiThoaiId,cu.TinNhanId,noiDung,QuyTacChat.GioUtc(cu.GioNhac),cu.DaGui,cu.DaHuy);
        }
        if(gio<=DateTime.UtcNow||gio>DateTime.UtcNow.AddYears(1))throw new LoiNghiepVuException(400,"Giờ nhắc phải trong tương lai và không quá một năm.");
        if(await db.Set<NhacHenChat>().CountAsync(n=>n.TaiKhoanId==UserId&&!n.DaHuy&&!n.DaGui,ct)>=100)throw new LoiNghiepVuException(409,"Tối đa 100 nhắc hẹn đang chờ.");
        var nhanVienId=danhTinh.NguoiGoi.NhanVienId??throw new LoiNghiepVuException(400,"Tài khoản cần có hồ sơ nhân sự để nhận nhắc hẹn.");
        db.Add(new NhacHenChat{Id=id,TaiKhoanId=UserId,NhanVienId=nhanVienId,HoiThoaiId=req.HoiThoaiId,TinNhanId=req.TinNhanId,NoiDungBaoVe=protector.Protect(noiDung),GioNhac=gio});
        await uow.LuuAsync(ct);return new(id,req.HoiThoaiId,req.TinNhanId,noiDung,gio,false,false);
    }
    public async Task HuyNhacHenAsync(Guid id,CancellationToken ct)
    {
        await XacNhanAsync([],ct); var nhac=await db.Set<NhacHenChat>().SingleOrDefaultAsync(n=>n.Id==id&&n.TaiKhoanId==UserId,ct)
            ??throw new LoiNghiepVuException(404,"Không tìm thấy nhắc hẹn.");
        if(nhac.DaGui)throw new LoiNghiepVuException(409,"Nhắc hẹn đã gửi.");nhac.DaHuy=true;await uow.LuuAsync(ct);
    }
}
