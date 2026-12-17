using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MassTransit;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using ThongBao.Api.UngDung;
using ThongBao.Api.UngDung.Interfaces;
using TepTin.DungChung;

namespace ThongBao.Api.Chat;

public sealed partial class ChatService(DuLieuDichVu db, IDonViCongViec uow, IDanhBaChatClient danhBa,
    IPublishEndpoint publish, IHttpContextAccessor http, IDataProtectionProvider baoVe, IKhoTepTin tep)
{
    private readonly IDataProtector protector = baoVe.CreateProtector("TruyenThong.Chat.NoiDung.v1");
    public Guid UserId => Guid.TryParse(http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id != Guid.Empty
        ? id : throw new LoiNghiepVuException(401, "Phiên đăng nhập không hợp lệ.");
    private DbSet<HoiThoaiChat> HoiThoai => db.Set<HoiThoaiChat>();
    private DbSet<TinNhanChat> TinNhan => db.Set<TinNhanChat>();

    public async Task<(HoiThoaiChat HoiThoai, ThanhVienChat Toi)> LayAsync(Guid id, CancellationToken ct)
    {
        var h = await HoiThoai.Include(x => x.ThanhVien).SingleOrDefaultAsync(x => x.Id == id, ct);
        var tv = h?.ThanhVien.SingleOrDefault(x => x.TaiKhoanId == UserId);
        QuyTacChat.Doc(h, tv);
        return (h!, tv!);
    }

    private async Task<NhanSuMoi.HopDong.XacNhanChatResponse> XacNhanAsync(Guid[] ids, CancellationToken ct)
    {
        if (ids.Length > 199 || ids.Contains(Guid.Empty)) throw new LoiNghiepVuException(400, "Hỗ trợ tối đa 200 thành viên, ID phải hợp lệ.");
        var ds = await danhBa.XacNhanAsync(ids.Distinct().ToArray(), ct);
        if (ds.NguoiGoi.TaiKhoanId != UserId || ids.Except(ds.TaiKhoan.Select(x => x.TaiKhoanId)).Any())
            throw new LoiNghiepVuException(503, "Danh tính liên service không khớp.");
        return ds;
    }

    public async Task<HoiThoaiChatDto[]> DanhSachAsync(CancellationToken ct)
    {
        await XacNhanAsync([], ct);
        var id = UserId;
        var ds = await HoiThoai.Include(h => h.ThanhVien).Where(h => !h.GiaiTan && h.ThanhVien.Any(t => t.TaiKhoanId == id && t.HoatDong))
            .OrderByDescending(h => h.NgayCapNhat).ThenBy(h => h.Id).Take(100).ToArrayAsync(ct);
        var result = new List<HoiThoaiChatDto>();
        foreach (var h in ds) result.Add(await ChuyenAsync(h, h.ThanhVien.Single(t => t.TaiKhoanId == id), ct));
        return result.ToArray();
    }

    public async Task<HoiThoaiChatDto> ChiTietAsync(Guid id, CancellationToken ct)
    {
        await XacNhanAsync([], ct);
        var (h, tv) = await LayAsync(id, ct);
        return await ChuyenAsync(h, tv, ct);
    }

    private IQueryable<TinNhanChat> TinDuocXem(ThanhVienChat tv) => TinNhan.Where(t => t.HoiThoaiId == tv.HoiThoaiId &&
        (tv.XemLichSuCu || t.NgayGui >= tv.NgayThamGia));

    private async Task<HoiThoaiChatDto> ChuyenAsync(HoiThoaiChat h, ThanhVienChat tv, CancellationToken ct)
    {
        var latest = await TinDuocXem(tv).OrderByDescending(t => t.ThuTu).FirstOrDefaultAsync(ct);
        var unread = await TinDuocXem(tv).CountAsync(t => t.ThuTu > tv.DaDocDen && t.NguoiGuiId != UserId && !t.ThuHoi, ct);
        var active = h.ThanhVien.Where(t => t.HoatDong).ToArray();
        return new(h.Id, h.LaNhom ? 1 : 0, h.LaNhom ? h.Ten : active.FirstOrDefault(t => t.TaiKhoanId != UserId)?.HoTen ?? "Hội thoại riêng",
            h.MoTa, active.FirstOrDefault(t => t.VaiTro == VaiTroChat.TruongNhom)?.TaiKhoanId,
            active.Select(t => t.TaiKhoanId).ToArray(), active.Select(t => new ThanhVienChatDto(t.TaiKhoanId, t.HoTen, t.VaiTro, t.XemLichSuCu)).ToArray(),
            latest == null ? null : await ChuyenTinAsync(latest, tv, ct), unread, tv.VaiTro, h.LuuTru, h.ChiQuanTriNhanTin, Convert.ToBase64String(h.PhienBan), tv.DaDocDen);
    }

    private async Task<TinChatDto> ChuyenTinAsync(TinNhanChat t, ThanhVienChat tv, CancellationToken ct)
    {
        string? trichDan = null;
        if (t.TraLoiId.HasValue)
        {
            var goc = await TinNhan.AsNoTracking().SingleOrDefaultAsync(x => x.Id == t.TraLoiId && x.HoiThoaiId == t.HoiThoaiId, ct);
            if (goc != null) trichDan = !QuyTacChat.XemTin(tv, goc) ? "Tin nhắn trước khi bạn tham gia" :
                goc.ThuHoi ? "Tin nhắn đã thu hồi" : NoiDung(goc)[..Math.Min(120, NoiDung(goc).Length)];
        }
        return new(t.Id, t.HoiThoaiId, t.NguoiGuiId, t.TenNguoiGui, t.ThuHoi ? "Tin nhắn đã thu hồi" : NoiDung(t),
            t.TepId.HasValue ? "file" : "text", QuyTacChat.GioUtc(t.NgayGui), t.ThuHoi, t.NgaySua.HasValue,
            t.NgaySua.HasValue ? QuyTacChat.GioUtc(t.NgaySua.Value) : null, t.NguoiGuiId == UserId,
            t.ThuTu, t.TraLoiId, trichDan, t.ThuHoi ? null : t.TepId,
            t.ThuHoi || !t.TepId.HasValue ? null : $"/api/chat/cuoc-tro-chuyen/{t.HoiThoaiId}/tep/{t.TepId}",
            t.ThuHoi ? null : t.TenTep, t.ThuHoi ? null : t.DungLuong, t.NguoiGuiId == UserId ? t.MaYeuCau : null);
    }
    private string NoiDung(TinNhanChat tin) => protector.Unprotect(tin.NoiDungBaoVe);

    public async Task XacNhanTaiKhoanAsync(CancellationToken ct) => await XacNhanAsync([], ct);

    public async Task<TinChatDto> LayTinAsync(Guid id, CancellationToken ct)
    {
        await XacNhanAsync([], ct);
        var tin = await TinNhan.SingleOrDefaultAsync(t => t.Id == id, ct) ?? throw new LoiNghiepVuException(404, "Không tìm thấy tin nhắn.");
        var (_, tv) = await LayAsync(tin.HoiThoaiId, ct);
        if (!QuyTacChat.XemTin(tv, tin)) throw new LoiNghiepVuException(404, "Không tìm thấy tin nhắn.");
        return await ChuyenTinAsync(tin, tv, ct);
    }

    private async Task LuuAsync(HoiThoaiChat h, string action, Guid? tinId, Guid? target, CancellationToken ct)
    {
        h.NgayCapNhat = DateTime.UtcNow; h.LanThayDoi++;
        db.Set<NhatKyChat>().Add(new() { HoiThoaiId = h.Id, NguoiThucHienId = UserId, DoiTuongId = target ?? tinId, HanhDong = action });
        var ids = h.ThanhVien.Where(t => t.HoatDong || t.TaiKhoanId == target).Select(t => t.TaiKhoanId).Distinct().ToArray();
        await publish.Publish(new ChatThayDoiEvent(Guid.NewGuid(), h.Id, tinId, action, ids), ct);
        await uow.LuuAsync(ct);
    }

    public async Task<HoiThoaiChatDto> TrucTiepAsync(Guid receiverId, CancellationToken ct)
    {
        if (receiverId == UserId) throw new LoiNghiepVuException(400, "Hãy chọn một tài khoản khác.");
        var danhSach = await XacNhanAsync([receiverId], ct);
        var cap = string.Join(":", new[] { UserId, receiverId }.Order().Select(id => id.ToString("N")));
        var h = await HoiThoai.Include(x => x.ThanhVien).SingleOrDefaultAsync(x => x.CapTrucTiep == cap, ct);
        if (h == null)
        {
            h = new() { CapTrucTiep = cap };
            h.ThanhVien = danhSach.TaiKhoan.Select(t => new ThanhVienChat { HoiThoaiId = h.Id, TaiKhoanId = t.TaiKhoanId, HoTen = t.HoTen }).ToList();
            HoiThoai.Add(h);
            try { await LuuAsync(h, "TaoTrucTiep", null, null, ct); }
            catch (LoiTrungDuLieuException)
            {
                db.ChangeTracker.Clear();
                h = await HoiThoai.Include(x => x.ThanhVien).SingleAsync(x => x.CapTrucTiep == cap, ct);
            }
        }
        return await ChuyenAsync(h, h.ThanhVien.Single(t => t.TaiKhoanId == UserId), ct);
    }

    public async Task<TinChatDto[]> LichSuAsync(Guid id, int skip, int take, long? truoc, CancellationToken ct)
    {
        if (skip < 0 || skip > 100000 || take is < 1 or > 100) throw new LoiNghiepVuException(400, "Phân trang không hợp lệ.");
        await XacNhanAsync([], ct);
        var (_, tv) = await LayAsync(id, ct);
        var query = TinDuocXem(tv);
        if (truoc.HasValue) query = query.Where(t => t.ThuTu < truoc.Value);
        var ds = await query.OrderByDescending(t => t.ThuTu).Skip(skip).Take(take).ToArrayAsync(ct);
        var result = new List<TinChatDto>();
        foreach (var tin in ds) result.Add(await ChuyenTinAsync(tin, tv, ct));
        return result.ToArray();
    }

    public async Task<TinChatDto> GuiAsync(GuiChat req, string? khoa, CancellationToken ct)
    {
        var danhTinh = await XacNhanAsync([], ct);
        var (h, tv) = await LayAsync(req.CuocTroChuyenId, ct);
        QuyTacChat.Ghi(h, tv, true);
        if (req.LoaiNoiDung is not ("text" or "file") || (req.LoaiNoiDung == "file") != req.TepId.HasValue)
            throw new LoiNghiepVuException(400, "Loại tin nhắn hoặc tệp không hợp lệ.");
        var content = QuyTacChat.VanBan(req.NoiDung, 4000);
        if (khoa != null && (string.IsNullOrWhiteSpace(khoa) || khoa.Length > 128)) throw new LoiNghiepVuException(400, "Khóa gửi lại không hợp lệ.");
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(req with { NoiDung = content }))));
        if (khoa != null)
        {
            var cu = await TinNhan.SingleOrDefaultAsync(t => t.NguoiGuiId == UserId && t.MaYeuCau == khoa, ct);
            if (cu != null) return await RetryAsync(cu, fingerprint, tv, ct);
        }
        if (req.TraLoiId.HasValue)
        {
            var goc = await TinDuocXem(tv).SingleOrDefaultAsync(t => t.Id == req.TraLoiId, ct);
            if (goc == null || goc.ThuHoi) throw new LoiNghiepVuException(400, "Không thể trả lời tin nhắn không được phép xem hoặc đã thu hồi.");
        }
        TepTinResponse? file = null;
        if (req.TepId.HasValue)
        {
            if (await TinNhan.AnyAsync(t => t.TepId == req.TepId, ct))
                throw new LoiNghiepVuException(409, "Tệp đã được gắn vào một tin nhắn. Hãy tải lại nếu cần gửi thêm.");
            file = (await tep.LayDanhSachAsync(new("chat", h.Id), ct)).SingleOrDefault(t => t.Id == req.TepId && t.NguoiTaiLenId == UserId)
                ?? throw new LoiNghiepVuException(400, "Tệp không thuộc lượt tải lên của bạn trong hội thoại này.");
        }
        var tin = new TinNhanChat { HoiThoaiId = h.Id, NguoiGuiId = UserId, TenNguoiGui = danhTinh.NguoiGoi.HoTen,
            NoiDungBaoVe = protector.Protect(content), TraLoiId = req.TraLoiId, TepId = file?.Id, TenTep = file?.TenTep,
            DungLuong = file?.DungLuong, MaYeuCau = khoa, DauVanTay = fingerprint };
        TinNhan.Add(tin);
        try { await LuuAsync(h, "TinMoi", tin.Id, null, ct); }
        catch (Exception loi) when (khoa != null && loi is LoiTrungDuLieuException or LoiXungDotDuLieuException)
        {
            db.ChangeTracker.Clear();
            var cu = await TinNhan.SingleOrDefaultAsync(t => t.NguoiGuiId == UserId && t.MaYeuCau == khoa, ct);
            if (cu == null) throw;
            var (_, moi) = await LayAsync(h.Id, ct);
            return await RetryAsync(cu, fingerprint, moi, ct);
        }
        return await ChuyenTinAsync(tin, tv, ct);
    }
    private async Task<TinChatDto> RetryAsync(TinNhanChat cu, string fingerprint, ThanhVienChat tv, CancellationToken ct)
    {
        if (cu.HoiThoaiId != tv.HoiThoaiId || cu.DauVanTay != fingerprint) throw new LoiNghiepVuException(409, "Khóa gửi lại đã được dùng cho nội dung khác.");
        return await ChuyenTinAsync(cu, tv, ct);
    }

    public async Task<TinChatDto> SuaAsync(Guid id, string? noiDung, bool thuHoi, CancellationToken ct)
    {
        await XacNhanAsync([], ct);
        var tin = await TinNhan.SingleOrDefaultAsync(t => t.Id == id, ct) ?? throw new LoiNghiepVuException(404, "Không tìm thấy tin nhắn.");
        var (h, tv) = await LayAsync(tin.HoiThoaiId, ct);
        QuyTacChat.SuaTin(h, tv, tin, DateTime.UtcNow);
        if (!thuHoi && tin.TepId.HasValue) throw new LoiNghiepVuException(400, "Chỉ sửa được tin nhắn văn bản.");
        tin.NoiDungBaoVe = protector.Protect(thuHoi ? "Tin nhắn đã thu hồi" : QuyTacChat.VanBan(noiDung, 4000));
        tin.ThuHoi = thuHoi; tin.NgaySua = DateTime.UtcNow;
        await LuuAsync(h, thuHoi ? "ThuHoi" : "SuaTin", tin.Id, null, ct);
        return await ChuyenTinAsync(tin, tv, ct);
    }

    public async Task DaDocAsync(Guid id, long? den, CancellationToken ct)
    {
        await XacNhanAsync([], ct);
        var (_, tv) = await LayAsync(id, ct);
        var query = TinDuocXem(tv);
        if (den.HasValue) query = query.Where(t => t.ThuTu <= den.Value);
        var max = await query.Select(t => (long?)t.ThuTu).MaxAsync(ct) ?? 0;
        if (max > tv.DaDocDen) { tv.DaDocDen = max; await uow.LuuAsync(ct); }
    }
}
