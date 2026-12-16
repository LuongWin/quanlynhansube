using Microsoft.EntityFrameworkCore;
using ThongBao.Api.UngDung;

namespace ThongBao.Api.Chat;

public sealed partial class ChatService
{
    public async Task<HoiThoaiChatDto> TaoNhomAsync(TaoNhomChat req, CancellationToken ct)
    {
        var ten = QuyTacChat.TenNhom(req.TenNhom);
        var moTa = MoTa(req.MieuTa);
        var ids = (req.ThanhVienIds ?? []).Where(id => id != UserId).Distinct().ToArray();
        if (ids.Length == 0) throw new LoiNghiepVuException(400, "Chọn ít nhất một thành viên khác.");
        var ds = await XacNhanAsync(ids, ct);
        var h = new HoiThoaiChat { LaNhom = true, Ten = ten, MoTa = moTa };
        h.ThanhVien = ds.TaiKhoan.Select(t => new ThanhVienChat { HoiThoaiId = h.Id, TaiKhoanId = t.TaiKhoanId,
            HoTen = t.HoTen, VaiTro = t.TaiKhoanId == UserId ? VaiTroChat.TruongNhom : VaiTroChat.ThanhVien }).ToList();
        HoiThoai.Add(h);
        await LuuAsync(h, "TaoNhom", null, null, ct);
        return await ChuyenAsync(h, h.ThanhVien.Single(t => t.TaiKhoanId == UserId), ct);
    }
    private static string? MoTa(string? text)
    {
        if (text?.Trim().Length > 1000) throw new LoiNghiepVuException(400, "Mô tả tối đa 1000 ký tự.");
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
    public async Task<HoiThoaiChatDto> SuaNhomAsync(Guid id, SuaNhomChat req, CancellationToken ct)
    {
        await XacNhanAsync([], ct); var (h, tv) = await LayAsync(id, ct); QuyTacChat.QuanTri(h, tv);
        h.Ten = QuyTacChat.TenNhom(req.TenNhom); h.MoTa = MoTa(req.MieuTa);
        await LuuAsync(h, "SuaNhom", null, null, ct); return await ChuyenAsync(h, tv, ct);
    }
    public async Task<HoiThoaiChatDto> ThemAsync(Guid id, ThemNguoiChat req, CancellationToken ct)
    {
        var ids = (req.ThanhVienIds ?? []).Distinct().ToArray();
        if (ids.Length == 0) throw new LoiNghiepVuException(400, "Chọn thành viên cần thêm.");
        var ds = await XacNhanAsync(ids, ct); var (h, tv) = await LayAsync(id, ct); QuyTacChat.QuanTri(h, tv);
        if (h.ThanhVien.Count(t => t.HoatDong) + ids.Count(i => !h.ThanhVien.Any(t => t.HoatDong && t.TaiKhoanId == i)) > 200)
            throw new LoiNghiepVuException(400, "Nhóm hỗ trợ tối đa 200 thành viên.");
        foreach (var profile in ds.TaiKhoan.Where(t => ids.Contains(t.TaiKhoanId)))
        {
            var member = h.ThanhVien.SingleOrDefault(t => t.TaiKhoanId == profile.TaiKhoanId);
            if (member?.HoatDong == true) continue;
            if (member == null) { member = new() { HoiThoaiId = h.Id, TaiKhoanId = profile.TaiKhoanId }; h.ThanhVien.Add(member); }
            member.HoTen = profile.HoTen; member.HoatDong = true; member.VaiTro = VaiTroChat.ThanhVien;
            member.NgayThamGia = DateTime.UtcNow; member.XemLichSuCu = req.XemLichSuCu; member.DaDocDen = 0;
        }
        await LuuAsync(h, "ThemThanhVien", null, null, ct); return await ChuyenAsync(h, tv, ct);
    }
    public async Task<HoiThoaiChatDto> XoaAsync(Guid id, Guid targetId, CancellationToken ct)
    {
        await XacNhanAsync([], ct); var (h, tv) = await LayAsync(id, ct);
        var target = h.ThanhVien.SingleOrDefault(t => t.TaiKhoanId == targetId) ?? throw new LoiNghiepVuException(404, "Không tìm thấy thành viên.");
        QuyTacChat.XoaThanhVien(h, tv, target); target.HoatDong = false;
        await LuuAsync(h, "XoaThanhVien", null, targetId, ct); return await ChuyenAsync(h, tv, ct);
    }
    public async Task<HoiThoaiChatDto> DoiVaiTroAsync(Guid id, Guid targetId, VaiTroChat role, CancellationToken ct)
    {
        await XacNhanAsync([], ct); var (h, tv) = await LayAsync(id, ct); QuyTacChat.QuanTri(h, tv, true);
        if (!Enum.IsDefined(role) || targetId == UserId) throw new LoiNghiepVuException(400, "Không thể tự đổi vai trò hoặc vai trò không hợp lệ.");
        var target = h.ThanhVien.SingleOrDefault(t => t.HoatDong && t.TaiKhoanId == targetId)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy thành viên đang hoạt động.");
        await XacNhanAsync([targetId], ct);
        target.VaiTro = role;
        if (role == VaiTroChat.TruongNhom) tv.VaiTro = VaiTroChat.ThanhVien;
        await LuuAsync(h, "DoiVaiTro", null, targetId, ct); return await ChuyenAsync(h, tv, ct);
    }
    public async Task RoiAsync(Guid id, Guid? successor, CancellationToken ct)
    {
        await XacNhanAsync([], ct); var (h, tv) = await LayAsync(id, ct);
        if (!h.LaNhom) throw new LoiNghiepVuException(400, "Không thể rời hội thoại riêng.");
        if (tv.VaiTro == VaiTroChat.TruongNhom)
        {
            var conLai = h.ThanhVien.Where(t => t.HoatDong && t.TaiKhoanId != UserId).ToArray();
            if (conLai.Length == 0) h.GiaiTan = true;
            else
            {
                ThanhVienChat? moi = null;
                var ungVien = successor.HasValue ? conLai.Where(t => t.TaiKhoanId == successor) :
                    conLai.OrderByDescending(t => t.VaiTro).ThenBy(t => t.NgayThamGia).ThenBy(t => t.TaiKhoanId).AsEnumerable();
                foreach (var candidate in ungVien)
                {
                    try { await XacNhanAsync([candidate.TaiKhoanId], ct); moi = candidate; break; }
                    catch (LoiNghiepVuException loi) when (loi.MaHttp == 422 && !successor.HasValue) { }
                }
                if (moi == null) throw new LoiNghiepVuException(400, "Người kế nhiệm phải là thành viên đang hoạt động.");
                moi.VaiTro = VaiTroChat.TruongNhom;
            }
        }
        tv.HoatDong = false; tv.VaiTro = VaiTroChat.ThanhVien;
        await LuuAsync(h, "RoiNhom", null, UserId, ct);
    }
    public async Task<HoiThoaiChatDto> CaiDatAsync(Guid id, string loai, bool bat, CancellationToken ct)
    {
        await XacNhanAsync([], ct); var (h, tv) = await LayAsync(id, ct);
        if (!h.LaNhom || tv.VaiTro != VaiTroChat.TruongNhom) throw new LoiNghiepVuException(403, "Chỉ trưởng nhóm được thay đổi cài đặt.");
        if (loai == "luu-tru") h.LuuTru = bat;
        else { QuyTacChat.Ghi(h, tv); h.ChiQuanTriNhanTin = bat; }
        await LuuAsync(h, loai, null, null, ct); return await ChuyenAsync(h, tv, ct);
    }
    public async Task GiaiTanAsync(Guid id, CancellationToken ct)
    {
        await XacNhanAsync([], ct); var (h, tv) = await LayAsync(id, ct);
        if (!h.LaNhom || tv.VaiTro != VaiTroChat.TruongNhom) throw new LoiNghiepVuException(403, "Chỉ trưởng nhóm được giải tán.");
        h.GiaiTan = true; await LuuAsync(h, "GiaiTan", null, null, ct);
    }
}
