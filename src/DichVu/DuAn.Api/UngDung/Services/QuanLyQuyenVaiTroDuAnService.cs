using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using DuAn.Api.Mien;
using DuAn.Api.TiepNhan;
using DuAn.Api.UngDung.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DuAn.Api.UngDung;

public sealed record MucQuyenVaiTroDuAnDto(string MaChucNang, int HoatDong);
public sealed record MaTranVaiTroDuAnResponse(VaiTroDuAn VaiTroDuAn, string TenVaiTro, IReadOnlyList<MucQuyenVaiTroDuAnDto> Quyen);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CapNhatQuyenVaiTroDuAnRequest(IReadOnlyList<MucQuyenVaiTroDuAnDto>? Quyen);

public sealed class QuanLyQuyenVaiTroDuAnService(
    DuLieuDichVu duLieu,
    BoKiemQuyenDuAn kiemQuyen,
    INhanSuClient nhanSu,
    BoApDungSnapshotQuyen apDung)
{
    private async Task<BoQuyenNguoiDung> KiemTraQuanTriAsync(CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        if (!bo.LaQuanTriHeThong)
            throw new LoiNghiepVuException(403, "Chỉ quản trị viên mới được cấu hình quyền vai trò dự án.");
        return bo;
    }

    public async Task<object> LayDanhMucAsync(CancellationToken huy)
    {
        await KiemTraQuanTriAsync(huy);
        var vaiTro = Enum.GetValues<VaiTroDuAn>()
            .Select(v => new { id = (int)v, maVaiTro = v.ToString() })
            .ToArray();
        var chucNang = MaHoatDongDuAn.TheoChucNang.Select(kv => new
        {
            maChucNang = kv.Key,
            hoatDong = kv.Value.Where(h => MaHoatDongDuAn.HoTroChoVaiTroDuAn(kv.Key, h)).ToArray()
        }).ToArray();
        return new { vaiTro, chucNang };
    }

    private static (MaTranVaiTroDuAnResponse MaTran, string PhienBan) TaoMaTran(
        VaiTroDuAn vaiTro, IEnumerable<MucQuyenVaiTroDuAnDto> ds)
    {
        var sapXep = ds.OrderBy(q => q.MaChucNang, StringComparer.Ordinal).ThenBy(q => q.HoatDong).ToArray();
        var maTran = new MaTranVaiTroDuAnResponse(vaiTro, vaiTro.ToString(), sapXep);
        var bam = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(maTran));
        return (maTran, $"\"{Convert.ToHexString(bam)}\"");
    }

    public async Task<(MaTranVaiTroDuAnResponse MaTran, string PhienBan)> LayTheoVaiTroAsync(
        VaiTroDuAn vaiTro, CancellationToken huy)
    {
        await KiemTraQuanTriAsync(huy);
        if (!Enum.IsDefined(vaiTro))
            throw new LoiNghiepVuException(404, "Không tìm thấy vai trò dự án.");
        var rows = await duLieu.QuyenVaiTroDuAn.AsNoTracking()
            .Where(q => q.VaiTroDuAn == vaiTro)
            .Select(q => new MucQuyenVaiTroDuAnDto(q.MaChucNang, q.HoatDong))
            .ToListAsync(huy);
        return TaoMaTran(vaiTro, rows);
    }

    public async Task<(MaTranVaiTroDuAnResponse MaTran, string PhienBan)> CapNhatAsync(
        VaiTroDuAn vaiTro, CapNhatQuyenVaiTroDuAnRequest yeuCau, string phienBan, CancellationToken huy)
    {
        var bo = await KiemTraQuanTriAsync(huy);
        if (!Enum.IsDefined(vaiTro))
            throw new LoiNghiepVuException(404, "Không tìm thấy vai trò dự án.");
        if (string.IsNullOrWhiteSpace(phienBan))
            throw new LoiNghiepVuException(428, "Cần gửi If-Match với phiên bản quyền đang chỉnh sửa.");
        if (yeuCau.Quyen is null)
            throw new LoiNghiepVuException(400, "Cần gửi danh sách quyền.");

        var moi = new List<MucQuyenVaiTroDuAnDto>();
        var tap = new HashSet<(string, int)>();
        foreach (var q in yeuCau.Quyen)
        {
            if (q is null || !MaHoatDongDuAn.HoTroChoVaiTroDuAn(q.MaChucNang, q.HoatDong))
                throw new LoiNghiepVuException(400, "Chức năng hoặc thao tác không hợp lệ cho vai trò dự án.");
            if (!tap.Add((q.MaChucNang, q.HoatDong)))
                throw new LoiNghiepVuException(400, "Danh sách quyền bị trùng.");
            moi.Add(q);
        }
        foreach (var nhom in moi.GroupBy(q => q.MaChucNang))
        {
            if (!nhom.Any(q => q.HoatDong == MaHoatDongDuAn.Xem))
                throw new LoiNghiepVuException(400, $"Phải cấp quyền Xem cho {nhom.Key} trước các thao tác khác.");
        }

        await using var giaoDich = await duLieu.Database.BeginTransactionAsync(huy);
        await duLieu.Database.ExecuteSqlRawAsync("""
            DECLARE @ketQua int;
            EXEC @ketQua = sys.sp_getapplock @Resource = N'DuAn_CapNhatQuyenVaiTro',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @ketQua < 0 THROW 50001, N'Không lấy được khóa cập nhật quyền vai trò dự án.', 1;
            """, huy);

        var cu = await duLieu.QuyenVaiTroDuAn.Where(q => q.VaiTroDuAn == vaiTro).ToListAsync(huy);
        var truoc = TaoMaTran(vaiTro, cu.Select(q => new MucQuyenVaiTroDuAnDto(q.MaChucNang, q.HoatDong)));
        if (phienBan != truoc.PhienBan)
            throw new LoiNghiepVuException(412, "Quyền vai trò dự án đã thay đổi. Hãy tải lại trước khi lưu.");

        var sau = TaoMaTran(vaiTro, moi);
        if (sau.PhienBan != truoc.PhienBan)
        {
            duLieu.QuyenVaiTroDuAn.RemoveRange(cu);
            foreach (var item in sau.MaTran.Quyen)
                duLieu.QuyenVaiTroDuAn.Add(new QuyenVaiTroDuAn
                {
                    VaiTroDuAn = vaiTro, MaChucNang = item.MaChucNang, HoatDong = item.HoatDong
                });
            duLieu.NhatKyQuyenDuAn.Add(new NhatKyQuyenDuAn
            {
                TaiKhoanId = bo.TaiKhoanId,
                HanhDong = $"CapNhatQuyenVaiTroDuAn:{vaiTro}",
                DuLieuCu = JsonSerializer.Serialize(truoc.MaTran),
                DuLieuMoi = JsonSerializer.Serialize(sau.MaTran)
            });
            await duLieu.SaveChangesAsync(huy);
        }
        await giaoDich.CommitAsync(huy);
        return sau;
    }

    public async Task<object> DongBoThuCongAsync(CancellationToken huy)
    {
        await KiemTraQuanTriAsync(huy);
        var snapshot = await nhanSu.LaySnapshotQuyenAsync(huy);
        await apDung.ApDungAsync(snapshot, true, huy);
        return new { snapshot.PhienBan, SoTaiKhoan = snapshot.TaiKhoan.Length, SoQuyen = snapshot.QuyenHeThong.Length };
    }
}
