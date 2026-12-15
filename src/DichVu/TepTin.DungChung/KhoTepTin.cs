using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace TepTin.DungChung;

public sealed class KhoTepTin(IWebHostEnvironment moiTruong, IConfiguration cauHinh, IQuetTepTin boQuet) : IKhoTepTin
{
    private readonly string thuMucGoc = Path.GetFullPath(cauHinh["TepTin:ThuMuc"] ?? Path.Combine(moiTruong.ContentRootPath, "DuLieuTep"));

    private string LayThuMuc(PhamViTepTin phamVi)
    {
        if (phamVi.DoiTuongId == Guid.Empty || !Regex.IsMatch(phamVi.Nhom, "^[a-z][a-z-]{0,39}$"))
            throw new LoiTepTinException(400, "Phạm vi tệp không hợp lệ.");
        return Path.Combine(thuMucGoc, phamVi.Nhom, phamVi.DoiTuongId.ToString("N"));
    }

    public async Task<TepTinResponse> LuuAsync(PhamViTepTin phamVi, Guid nguoiTaiLenId, Stream noiDung,
        string tenTep, long dungLuong, bool chiNhanAnh, CancellationToken huy,
        Func<CancellationToken, Task>? kiemTraTruocLuu = null)
    {
        KiemTraTepTin.KiemTraTenVaDungLuong(tenTep, dungLuong, chiNhanAnh);
        if (nguoiTaiLenId == Guid.Empty) throw new LoiTepTinException(401, "Phiên đăng nhập không hợp lệ.");
        var thuMuc = LayThuMuc(phamVi);
        Directory.CreateDirectory(thuMuc);
        var id = Guid.NewGuid();
        var tam = Path.Combine(thuMuc, $"{id:N}.tmp");
        var dich = Path.Combine(thuMuc, $"{id:N}.dat");
        var moTa = Path.Combine(thuMuc, $"{id:N}.json");
        try
        {
            string loai;
            await using (var tep = new FileStream(tam, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536, true))
            {
                var dem = new byte[65536];
                long tong = 0;
                int soByte;
                while ((soByte = await noiDung.ReadAsync(dem, huy)) > 0)
                {
                    tong += soByte;
                    if (tong > dungLuong || tong > KiemTraTepTin.DUNG_LUONG_TEP_TOI_DA)
                        throw new LoiTepTinException(413, "Dung lượng tệp vượt giới hạn khai báo.");
                    await tep.WriteAsync(dem.AsMemory(0, soByte), huy);
                }
                if (tong != dungLuong) throw new LoiTepTinException(400, "Nội dung tệp chưa được tải lên đầy đủ.");
                await tep.FlushAsync(huy);
                loai = await KiemTraTepTin.KiemTraNoiDungAsync(tep, tenTep, chiNhanAnh, huy);
                await boQuet.QuetAsync(tep, huy);
            }
            var ketQua = new TepTinResponse(id, tenTep, loai, dungLuong, DateTime.UtcNow, nguoiTaiLenId);
            // Quyền hoặc trạng thái bản ghi có thể thay đổi trong lúc scanner đang xử lý.
            if (kiemTraTruocLuu != null) await kiemTraTruocLuu(huy);
            File.Move(tam, dich);
            // Chỉ file có metadata đã ghi xong mới được liệt kê hoặc tải xuống.
            await File.WriteAllTextAsync(moTa + ".tmp", JsonSerializer.Serialize(ketQua), huy);
            File.Move(moTa + ".tmp", moTa);
            return ketQua;
        }
        catch
        {
            foreach (var tep in new[] { tam, dich, moTa, moTa + ".tmp" }) if (File.Exists(tep)) File.Delete(tep);
            throw;
        }
    }

    public async Task<TepTinResponse[]> LayDanhSachAsync(PhamViTepTin phamVi, CancellationToken huy)
    {
        var thuMuc = LayThuMuc(phamVi);
        if (!Directory.Exists(thuMuc)) return [];
        var ketQua = new List<TepTinResponse>();
        foreach (var tep in Directory.EnumerateFiles(thuMuc, "*.json").Take(1000))
        {
            await using var doc = File.OpenRead(tep);
            var thongTin = await JsonSerializer.DeserializeAsync<TepTinResponse>(doc, cancellationToken: huy);
            if (thongTin != null) ketQua.Add(thongTin);
        }
        return ketQua.OrderByDescending(t => t.NgayTaiLen).ToArray();
    }

    public async Task<NoiDungTepTin> MoAsync(PhamViTepTin phamVi, Guid id, CancellationToken huy)
    {
        var thuMuc = LayThuMuc(phamVi);
        var moTa = Path.Combine(thuMuc, $"{id:N}.json");
        var tep = Path.Combine(thuMuc, $"{id:N}.dat");
        if (!File.Exists(moTa) || !File.Exists(tep)) throw new LoiTepTinException(404, "Tệp không tồn tại trong phạm vi này.");
        await using var doc = File.OpenRead(moTa);
        var thongTin = await JsonSerializer.DeserializeAsync<TepTinResponse>(doc, cancellationToken: huy)
            ?? throw new LoiTepTinException(404, "Không tìm thấy thông tin tệp.");
        return new NoiDungTepTin(File.OpenRead(tep), thongTin);
    }

    public async Task XoaAsync(PhamViTepTin phamVi, Guid id, Guid nguoiTaiLenId, bool coQuyenQuanLy, CancellationToken huy)
    {
        var tep = await MoAsync(phamVi, id, huy);
        await tep.NoiDung.DisposeAsync();
        if (!coQuyenQuanLy && tep.ThongTin.NguoiTaiLenId != nguoiTaiLenId)
            throw new LoiTepTinException(403, "Chỉ người tải lên hoặc người quản lý được xóa tệp.");
        var thuMuc = LayThuMuc(phamVi);
        File.Delete(Path.Combine(thuMuc, $"{id:N}.json"));
        File.Delete(Path.Combine(thuMuc, $"{id:N}.dat"));
    }

    public async Task<string> LuuAnhCongKhaiAsync(Guid nguoiTaiLenId, Stream noiDung, string tenTep,
        long dungLuong, string nhomAnh, CancellationToken huy)
    {
        if (nhomAnh is not ("employee-avatars" or "employee-cards")) throw new LoiTepTinException(400, "Nhóm ảnh không hợp lệ.");
        var phamVi = new PhamViTepTin("anh-ho-so", nguoiTaiLenId);
        var thongTin = await LuuAsync(phamVi, nguoiTaiLenId, noiDung, tenTep, dungLuong, true, huy);
        var thuMuc = Path.Combine(moiTruong.WebRootPath ?? Path.Combine(moiTruong.ContentRootPath, "wwwroot"), "uploads", nhomAnh);
        Directory.CreateDirectory(thuMuc);
        var tenMoi = $"{thongTin.Id:N}{Path.GetExtension(tenTep).ToLowerInvariant()}";
        var dich = Path.Combine(thuMuc, tenMoi);
        try
        {
            var tep = await MoAsync(phamVi, thongTin.Id, huy);
            await using var nguon = tep.NoiDung;
            await using (var xuat = new FileStream(dich + ".tmp", FileMode.CreateNew)) await nguon.CopyToAsync(xuat, huy);
            File.Move(dich + ".tmp", dich);
            return $"/uploads/{nhomAnh}/{tenMoi}";
        }
        finally
        {
            if (File.Exists(dich + ".tmp")) File.Delete(dich + ".tmp");
            await XoaAsync(phamVi, thongTin.Id, nguoiTaiLenId, false, CancellationToken.None);
        }
    }
}
