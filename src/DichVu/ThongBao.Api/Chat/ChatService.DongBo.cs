using Microsoft.EntityFrameworkCore;
using ThongBao.Api.UngDung;

namespace ThongBao.Api.Chat;

public sealed partial class ChatService
{
    public async Task<DanhSachHoiThoaiChatResponse> DanhSachTrangAsync(int boQua, int soLuong, string? q, CancellationToken ct,Guid? nhanId=null)
    {
        if (boQua < 0 || boQua > 100000 || soLuong is < 1 or > 100 || q?.Length > 100)
            throw new LoiNghiepVuException(400, "Phân trang hoặc từ khóa không hợp lệ.");
        await XacNhanAsync([], ct);
        var nguoiDungId = UserId;
        var truyVan = HoiThoai.Include(h => h.ThanhVien).Where(h => !h.GiaiTan &&
            h.ThanhVien.Any(t => t.TaiKhoanId == nguoiDungId && t.HoatDong));
        var tuKhoa = q?.Trim();
        if(nhanId.HasValue)truyVan=truyVan.Where(h=>db.Set<NhanHoiThoaiChat>().Any(gan=>gan.HoiThoaiId==h.Id&&gan.NhanId==nhanId.Value&&
            db.Set<NhanChat>().Any(n=>n.Id==gan.NhanId&&n.TaiKhoanId==nguoiDungId)));
        if (!string.IsNullOrEmpty(tuKhoa))
            truyVan = truyVan.Where(h => h.LaNhom ? h.Ten.Contains(tuKhoa) :
                h.ThanhVien.Any(t => t.TaiKhoanId != nguoiDungId && t.HoatDong && t.HoTen.Contains(tuKhoa)));
        var danhSach = await truyVan.OrderByDescending(h => db.Set<TuyChonChat>().Any(t=>t.HoiThoaiId==h.Id&&t.TaiKhoanId==nguoiDungId&&t.Ghim))
            .ThenByDescending(h => h.NgayCapNhat).ThenBy(h => h.Id)
            .Skip(boQua).Take(soLuong + 1).ToArrayAsync(ct);
        var ketQua = new List<HoiThoaiChatDto>();
        foreach (var hoiThoai in danhSach.Take(soLuong))
            ketQua.Add(await ChuyenAsync(hoiThoai, hoiThoai.ThanhVien.Single(t => t.TaiKhoanId == nguoiDungId), ct));
        return new(ketQua.ToArray(), danhSach.Length > soLuong, boQua + ketQua.Count);
    }

    public async Task<DongBoTinChatResponse> DongBoAsync(Guid id, long? tu, long? sau, string? phienBan, int soLuong, CancellationToken ct, long? den=null)
    {
        if (soLuong is < 1 or > 100 || tu is < 0 || sau is < 0 || den is <0 || den<tu || sau.HasValue && !tu.HasValue || phienBan?.Length > 128)
            throw new LoiNghiepVuException(400, "Mốc đồng bộ không hợp lệ.");
        await XacNhanAsync([], ct);
        var (hoiThoai, thanhVien) = await LayAsync(id, ct);
        var phienBanHienTai = Convert.ToBase64String(hoiThoai.PhienBan);
        if (phienBan != null && phienBan != phienBanHienTai)
            throw new LoiNghiepVuException(409, "Hội thoại vừa thay đổi. Vui lòng đồng bộ lại.");

        // Mỗi lượt đọc dùng cùng rowversion. Client chỉ thay dữ liệu sau khi nhận đủ các trang;
        // nếu có gửi/sửa/thu hồi hoặc đổi thành viên giữa lượt, bỏ bản nháp và đọc lại.
        var truyVan = TinDuocXem(thanhVien).AsNoTracking();
        if(den.HasValue)truyVan=truyVan.Where(t=>t.ThuTu<=den.Value);
        TinNhanChat[] danhSach;
        bool conTiep;
        if (tu.HasValue)
        {
            var moc = sau ?? (tu.Value > 0 ? tu.Value - 1 : 0);
            var trang = await truyVan.Where(t => t.ThuTu >= tu.Value && t.ThuTu > moc)
                .OrderBy(t => t.ThuTu).Take(soLuong + 1).ToArrayAsync(ct);
            conTiep = trang.Length > soLuong;
            danhSach = trang.Take(soLuong).ToArray();
        }
        else
        {
            danhSach = (await truyVan.OrderByDescending(t => t.ThuTu).Take(soLuong).ToArrayAsync(ct)).Reverse().ToArray();
            conTiep = false;
        }
        var ketQua = new List<TinChatDto>();
        foreach (var tin in danhSach) ketQua.Add(await ChuyenTinAsync(tin, thanhVien, ct));
        var mocDau = tu ?? danhSach.FirstOrDefault()?.ThuTu;
        var conTinCu = mocDau.HasValue && await truyVan.AnyAsync(t => t.ThuTu < mocDau.Value, ct);

        // Không trả một trang đã trộn hai phiên bản, kể cả khi quyền vừa bị thu hồi trong lúc đọc.
        var phienBanCuoi = await HoiThoai.AsNoTracking().Where(h => h.Id == id).Select(h => h.PhienBan).SingleAsync(ct);
        if (!phienBanCuoi.SequenceEqual(hoiThoai.PhienBan))
            throw new LoiNghiepVuException(409, "Hội thoại vừa thay đổi. Vui lòng đồng bộ lại.");
        return new(ketQua.ToArray(), phienBanHienTai, conTiep, danhSach.LastOrDefault()?.ThuTu, conTinCu);
    }
}
