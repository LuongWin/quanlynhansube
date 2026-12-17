using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ThongBao.Api.UngDung;

namespace ThongBao.Api.Chat;

public sealed partial class ChatService
{
    private async Task<TepTinChatResponse[]> LayTepTinAsync(TinNhanChat tin, CancellationToken ct)
    {
        var ds=await db.Set<TepTinChat>().AsNoTracking().Where(t=>t.TinNhanId==tin.Id)
            .Select(t=>new TepTinChatResponse(t.TepId,t.TenTep,t.DungLuong)).ToArrayAsync(ct);
        return ds.Length>0 ? ds : tin.TepId.HasValue ? [new(tin.TepId.Value,tin.TenTep??"Tệp",tin.DungLuong??0)] : [];
    }
    private async Task<BieuCamChatResponse[]> LayBieuCamAsync(Guid tinId, CancellationToken ct)
    {
        var ds=await db.Set<BieuCamTinChat>().AsNoTracking().Where(b=>b.TinNhanId==tinId).ToArrayAsync(ct);
        return ds.GroupBy(b=>b.Ma).Select(n=>new BieuCamChatResponse(n.Key,n.Count(),n.Any(b=>b.TaiKhoanId==UserId))).ToArray();
    }
    private async Task<(HoiThoaiChat HoiThoai,ThanhVienChat Toi,TinNhanChat Tin)> LayTinDuocXemAsync(Guid id,CancellationToken ct)
    {
        var tin=await TinNhan.SingleOrDefaultAsync(t=>t.Id==id,ct)??throw new LoiNghiepVuException(404,"Không tìm thấy tin nhắn.");
        var (h,tv)=await LayAsync(tin.HoiThoaiId,ct);
        if(!QuyTacChat.XemTin(tv,tin)||tin.ThuHoi)throw new LoiNghiepVuException(404,"Tin nhắn đã thu hồi hoặc không trong phạm vi lịch sử.");
        return(h,tv,tin);
    }

    public async Task<TrangTinChatResponse> TimTinAsync(Guid id,string? q,string loai,long? sau,int soLuong,CancellationToken ct)
    {
        if(soLuong is <1 or >50 || sau is <0 || q?.Length>200 || loai is not ("noi-dung" or "anh" or "tep" or "lien-ket"))
            throw new LoiNghiepVuException(400,"Điều kiện tìm kiếm không hợp lệ.");
        await XacNhanAsync([],ct); var (_,tv)=await LayAsync(id,ct);
        var truyVan=TinDuocXem(tv).AsNoTracking().Where(t=>!t.ThuHoi);
        if(loai is "anh" or "tep")truyVan=truyVan.Where(t=>t.TepId!=null||db.Set<TepTinChat>().Any(f=>f.TinNhanId==t.Id));
        var ketQua=new List<TinChatDto>(); long? moc=sau; var daQuet=0; var conTiep=false;
        var tuKhoa=q?.Trim()??"";
        // Tìm trên nội dung đã giải mã trong đúng phạm vi. Không lưu chỉ mục nội dung rõ.
        while(ketQua.Count<soLuong && daQuet<1000)
        {
            var trang=await truyVan.Where(t=>!moc.HasValue||t.ThuTu<moc.Value).OrderByDescending(t=>t.ThuTu).Take(100).ToArrayAsync(ct);
            if(trang.Length==0)break;
            foreach(var tin in trang)
            {
                moc=tin.ThuTu; daQuet++;
                var noiDung=NoiDung(tin); var dsTep=loai is "anh" or "tep"?await LayTepTinAsync(tin,ct):[];
                var hopLe=loai switch {
                    "anh"=>dsTep.Any(t=>Regex.IsMatch(t.FileName,@"\.(jpe?g|png|webp)$",RegexOptions.IgnoreCase)),
                    "tep"=>dsTep.Length>0,
                    "lien-ket"=>Regex.IsMatch(noiDung,@"https?://[^\s<>]+",RegexOptions.IgnoreCase),
                    _=>noiDung.Contains(tuKhoa,StringComparison.OrdinalIgnoreCase)
                };
                if(hopLe)ketQua.Add(await ChuyenTinAsync(tin,tv,ct));
                if(ketQua.Count>=soLuong)break;
            }
            conTiep=await truyVan.AnyAsync(t=>t.ThuTu<moc!.Value,ct);
            if(!conTiep)break;
        }
        return new(ketQua.ToArray(),conTiep,moc);
    }

    public async Task<NguCanhTinChatResponse> NguCanhAsync(Guid tinId,CancellationToken ct)
    {
        await XacNhanAsync([],ct); var (h,tv,tin)=await LayTinDuocXemAsync(tinId,ct); var truyVan=TinDuocXem(tv).AsNoTracking();
        var truoc=await truyVan.Where(t=>t.ThuTu<=tin.ThuTu).OrderByDescending(t=>t.ThuTu).Take(31).ToArrayAsync(ct);
        var sau=await truyVan.Where(t=>t.ThuTu>tin.ThuTu).OrderBy(t=>t.ThuTu).Take(30).ToArrayAsync(ct);
        var ds=truoc.Reverse().Concat(sau).ToArray(); var ketQua=new List<TinChatDto>();
        foreach(var t in ds)ketQua.Add(await ChuyenTinAsync(t,tv,ct));
        var dau=ds[0].ThuTu;var cuoi=ds[ds.Length-1].ThuTu;
        return new(ketQua.ToArray(),h.Id,await truyVan.AnyAsync(t=>t.ThuTu<dau,ct),await truyVan.AnyAsync(t=>t.ThuTu>cuoi,ct));
    }

    public async Task<BieuCamChatResponse[]> DoiBieuCamAsync(Guid id,string ma,CancellationToken ct)
    {
        if(!new[]{"👍","❤️","😂","😮","😢","😡"}.Contains(ma))throw new LoiNghiepVuException(400,"Biểu cảm không được hỗ trợ.");
        await XacNhanAsync([],ct); var (h,tv,_)=await LayTinDuocXemAsync(id,ct); QuyTacChat.Ghi(h,tv);
        var cu=await db.Set<BieuCamTinChat>().SingleOrDefaultAsync(b=>b.TinNhanId==id&&b.TaiKhoanId==UserId&&b.Ma==ma,ct);
        if(cu==null)db.Add(new BieuCamTinChat{TinNhanId=id,TaiKhoanId=UserId,Ma=ma}); else db.Remove(cu);
        await LuuAsync(h,"BieuCam",id,null,ct); return await LayBieuCamAsync(id,ct);
    }

    public async Task GhimTinAsync(Guid id,bool ghim,CancellationToken ct)
    {
        await XacNhanAsync([],ct); var(h,tv,_)=await LayTinDuocXemAsync(id,ct); QuyTacChat.Ghi(h,tv);
        if(h.LaNhom)QuyTacChat.QuanTri(h,tv);
        var cu=await db.Set<GhimTinChat>().SingleOrDefaultAsync(g=>g.HoiThoaiId==h.Id&&g.TinNhanId==id,ct);
        if(ghim&&cu==null)
        {
            if(await db.Set<GhimTinChat>().CountAsync(g=>g.HoiThoaiId==h.Id&&TinNhan.Any(t=>t.Id==g.TinNhanId&&!t.ThuHoi),ct)>=5)
                throw new LoiNghiepVuException(409,"Mỗi hội thoại tối đa 5 tin ghim.");
            db.Add(new GhimTinChat{HoiThoaiId=h.Id,TinNhanId=id,NguoiGhimId=UserId});
        }
        else if(!ghim&&cu!=null)db.Remove(cu);
        else return;
        await LuuAsync(h,"GhimTin",id,null,ct);
    }

    public async Task<TinChatDto[]> TinGhimAsync(Guid id,CancellationToken ct)
    {
        await XacNhanAsync([],ct); var(_,tv)=await LayAsync(id,ct);
        var ds=await TinDuocXem(tv).Where(t=>!t.ThuHoi&&db.Set<GhimTinChat>().Any(g=>g.HoiThoaiId==id&&g.TinNhanId==t.Id))
            .OrderBy(t=>t.ThuTu).ToArrayAsync(ct); var ketQua=new List<TinChatDto>();
        foreach(var tin in ds)ketQua.Add(await ChuyenTinAsync(tin,tv,ct)); return ketQua.ToArray();
    }

    public async Task<HoiThoaiChatDto> TuyChonAsync(Guid id,TuyChonChatRequest req,CancellationToken ct)
    {
        await XacNhanAsync([],ct); var(h,tv)=await LayAsync(id,ct);
        // Giữ khóa phạm vi đếm đến khi lưu để hai tab không cùng vượt giới hạn ghim.
        await using var giaoDich=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
        var tuyChon=await db.Set<TuyChonChat>().SingleOrDefaultAsync(x=>x.HoiThoaiId==id&&x.TaiKhoanId==UserId,ct);
        if(tuyChon==null){tuyChon=new(){HoiThoaiId=id,TaiKhoanId=UserId};db.Add(tuyChon);}
        if(req.Ghim==true&&!tuyChon.Ghim&&await db.Set<TuyChonChat>().CountAsync(x=>x.TaiKhoanId==UserId&&x.Ghim,ct)>=5)
            throw new LoiNghiepVuException(409,"Bạn chỉ được ghim tối đa 5 hội thoại.");
        if(req.Ghim.HasValue)tuyChon.Ghim=req.Ghim.Value;
        if(req.TatThongBao.HasValue)tuyChon.TatThongBao=req.TatThongBao.Value;
        if(req.ChuaDoc.HasValue)tuyChon.ChuaDocThuCong=req.ChuaDoc.Value;
        // Tùy chọn riêng chỉ báo cho chính tài khoản, không làm lộ trạng thái cá nhân.
        await publish.Publish(new ChatThayDoiEvent(Guid.NewGuid(),id,null,"TuyChon",[UserId]),ct); await uow.LuuAsync(ct);
        await giaoDich.CommitAsync(ct);
        return await ChuyenAsync(h,tv,ct);
    }

    public async Task<KetQuaChuyenTiepChatResponse[]> ChuyenTiepAsync(ChuyenTiepChatRequest req,CancellationToken ct)
    {
        if(req.DichIds is not {Length:>0 and <=5}||req.TinNhanIds is not {Length:>0 and <=5}||string.IsNullOrWhiteSpace(req.Khoa)||req.Khoa.Length>64)
            throw new LoiNghiepVuException(400,"Chọn tối đa 5 tin và 5 hội thoại, kèm khóa chuyển tiếp hợp lệ.");
        await XacNhanAsync([],ct); var ketQua=new List<KetQuaChuyenTiepChatResponse>();
        foreach(var dich in req.DichIds.Distinct()) foreach(var nguon in req.TinNhanIds.Distinct())
        {
            try
            {
                db.ChangeTracker.Clear(); var(_,tvNguon,tin)=await LayTinDuocXemAsync(nguon,ct); var(h,tv)=await LayAsync(dich,ct); QuyTacChat.Ghi(h,tv,true);
                if(await db.Set<BinhChonChat>().AnyAsync(b=>b.TinNhanId==nguon,ct))throw new LoiNghiepVuException(400,"Hãy tham gia bình chọn tại hội thoại gốc.");
                var khoa=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"chuyen:{req.Khoa}:{nguon}:{dich}")));
                var daCo=await TinNhan.SingleOrDefaultAsync(t=>t.NguoiGuiId==UserId&&t.MaYeuCau==khoa&&t.HoiThoaiId==dich,ct);
                if(daCo!=null){ketQua.Add(new(dich,nguon,await ChuyenTinAsync(daCo,tv,ct),null));continue;}
                var tepNguon=await LayTepTinAsync(tin,ct); var ids=new List<Guid>();
                foreach(var f in tepNguon)
                {
                    var noiDung=await tep.MoAsync(new("chat",tin.HoiThoaiId),f.TepId,ct);
                    await using var luong=noiDung.NoiDung;
                    var moi=await tep.LuuAsync(new("chat",dich),UserId,luong,f.FileName,f.FileSize,false,ct,async huy=>{
                        db.ChangeTracker.Clear();await LayTinDuocXemAsync(nguon,huy);
                        var(d,t)=await LayAsync(dich,huy);QuyTacChat.Ghi(d,t,true);
                    });
                    ids.Add(moi.Id);
                }
                // Tạo bản sao tệp ở phạm vi đích, không dùng lại ID/URL được cấp quyền ở nguồn.
                var gui=await GuiNoiBoAsync(new(dich,NoiDung(tin),ids.Count>0?"file":"text",TepIds:ids.Count>0?ids.ToArray():null),khoa,true,ct);
                ketQua.Add(new(dich,nguon,gui,null));
            }
            catch(LoiNghiepVuException loi){db.ChangeTracker.Clear();ketQua.Add(new(dich,nguon,null,loi.Message));}
            catch(TepTin.DungChung.LoiTepTinException loi){db.ChangeTracker.Clear();ketQua.Add(new(dich,nguon,null,loi.Message));}
        }
        return ketQua.ToArray();
    }
}
