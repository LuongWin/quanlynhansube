using ThongBao.Api.UngDung;

namespace ThongBao.Api.Chat;

// Chuyển các quy tắc tương ứng ChatRules/ChatGroupRules/ChatInteractionRules của VPDT.
public static class QuyTacChat
{
    // SQL datetime2 giữ giá trị UTC nhưng không giữ Kind; JSON phải luôn có hậu tố Z.
    public static DateTime GioUtc(DateTime gio) => gio.Kind == DateTimeKind.Local
        ? gio.ToUniversalTime() : DateTime.SpecifyKind(gio, DateTimeKind.Utc);
    public static string TenNhom(string? ten) => VanBan(ten, 255, "Tên nhóm");
    public static string VanBan(string? text, int max, string ten = "Nội dung")
    {
        var s = text?.Trim() ?? "";
        if (s.Length == 0 || s.Length > max) throw new LoiNghiepVuException(400, $"{ten} phải có từ 1 đến {max} ký tự.");
        return s;
    }
    public static void Doc(HoiThoaiChat? h, ThanhVienChat? tv)
    {
        if (h == null || h.GiaiTan) throw new LoiNghiepVuException(404, "Hội thoại không tồn tại hoặc đã giải tán.");
        if (tv == null || !tv.HoatDong || tv.HoiThoaiId != h.Id) throw new LoiNghiepVuException(403, "Bạn không còn là thành viên hội thoại.");
    }
    public static void Ghi(HoiThoaiChat h, ThanhVienChat tv, bool nhanTin = false)
    {
        Doc(h, tv);
        if (h.LuuTru) throw new LoiNghiepVuException(409, "Hội thoại đã lưu trữ, chỉ được đọc.");
        if (nhanTin && h.ChiQuanTriNhanTin && tv.VaiTro == VaiTroChat.ThanhVien)
            throw new LoiNghiepVuException(403, "Chỉ trưởng nhóm và phó nhóm được gửi tin nhắn.");
    }
    public static void QuanTri(HoiThoaiChat h, ThanhVienChat tv, bool chiTruong = false)
    {
        Ghi(h, tv);
        if (!h.LaNhom) throw new LoiNghiepVuException(400, "Thao tác chỉ áp dụng cho nhóm.");
        if (tv.VaiTro == VaiTroChat.ThanhVien || chiTruong && tv.VaiTro != VaiTroChat.TruongNhom)
            throw new LoiNghiepVuException(403, chiTruong ? "Chỉ trưởng nhóm được thực hiện." : "Chỉ trưởng nhóm hoặc phó nhóm được thực hiện.");
    }
    public static bool XemTin(ThanhVienChat tv, TinNhanChat tin) =>
        tv.HoiThoaiId == tin.HoiThoaiId && (tv.XemLichSuCu || tin.NgayGui >= tv.NgayThamGia);
    public static void SuaTin(HoiThoaiChat h, ThanhVienChat tv, TinNhanChat tin, DateTime now)
    {
        Ghi(h, tv, true);
        if (!XemTin(tv, tin)) throw new LoiNghiepVuException(404, "Không tìm thấy tin nhắn.");
        if (tin.NguoiGuiId != tv.TaiKhoanId) throw new LoiNghiepVuException(403, "Bạn chỉ được sửa hoặc thu hồi tin nhắn của mình.");
        if (tin.ThuHoi) throw new LoiNghiepVuException(409, "Tin nhắn đã thu hồi.");
        if (now < tin.NgayGui || now - tin.NgayGui > TimeSpan.FromMinutes(15))
            throw new LoiNghiepVuException(409, "Chỉ được sửa hoặc thu hồi trong vòng 15 phút.");
    }
    public static void XoaThanhVien(HoiThoaiChat h, ThanhVienChat actor, ThanhVienChat target)
    {
        QuanTri(h, actor);
        if (actor.TaiKhoanId == target.TaiKhoanId) throw new LoiNghiepVuException(400, "Hãy dùng chức năng rời nhóm.");
        if (!target.HoatDong) throw new LoiNghiepVuException(404, "Thành viên không còn trong nhóm.");
        if (target.VaiTro == VaiTroChat.TruongNhom || actor.VaiTro == VaiTroChat.PhoNhom && target.VaiTro != VaiTroChat.ThanhVien)
            throw new LoiNghiepVuException(403, "Không được xóa thành viên có vai trò này.");
    }
}
