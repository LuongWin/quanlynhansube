using HRM.Application.Constants;
using HRM.Domain.Enums;
using HRM.Infrastructure.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using NhanSuMoi.HopDong;

namespace HRM.Application.Services;

public sealed class DongBoQuyenDuAnService(ApplicationDbContext duLieu, IPublishEndpoint phatSuKien)
{
    public async Task<SnapshotQuyenDuAnResponse> TaoSnapshotAsync(CancellationToken huy = default)
    {
        var truongPhongTheoNv = await duLieu.PhongBan.AsNoTracking()
            .Where(p => !p.DaXoa && p.TruongPhongId.HasValue)
            .Select(p => new { NhanVienId = p.TruongPhongId!.Value, p.Id })
            .ToListAsync(huy);
        var mapPhuTrach = truongPhongTheoNv
            .GroupBy(x => x.NhanVienId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Id).Distinct().ToArray());

        var nhanViens = await duLieu.NhanVien.AsNoTracking()
            .Where(n => !n.DaXoa)
            .Select(n => new { n.Id, n.TaiKhoanId, n.PhongBanId, n.TrangThaiLamViec })
            .ToListAsync(huy);
        var mapNhanVien = nhanViens
            .GroupBy(n => n.TaiKhoanId)
            .ToDictionary(g => g.Key, g => g.First());

        var taiKhoans = await duLieu.TaiKhoan.AsNoTracking()
            .Where(t => !t.DaXoa)
            .Select(t => new
            {
                t.Id,
                t.TrangThai,
                t.LaAdminGoc,
                LaQuanTriHeThong = t.LaAdminGoc || t.TaiKhoan_VaiTros
                    .Any(g => g.VaiTro != null && !g.VaiTro.DaXoa && g.VaiTro.MaVaiTro == "ADMIN"),
                VaiTroIds = t.TaiKhoan_VaiTros
                    .Where(g => g.VaiTro != null && !g.VaiTro.DaXoa)
                    .Select(g => g.VaiTroId)
                    .ToArray()
            })
            .ToListAsync(huy);

        var dsTaiKhoan = new List<TaiKhoanQuyenDuAnItem>(taiKhoans.Count);
        foreach (var tk in taiKhoans)
        {
            mapNhanVien.TryGetValue(tk.Id, out var nv);
            var hoatDong = tk.TrangThai && nv != null && nv.TrangThaiLamViec == TrangThaiLamViec.DangLamViec;
            var phongPhuTrach = nv != null && hoatDong && mapPhuTrach.TryGetValue(nv.Id, out var ids)
                ? ids
                : Array.Empty<Guid>();
            dsTaiKhoan.Add(new TaiKhoanQuyenDuAnItem(
                tk.Id,
                nv?.Id ?? Guid.Empty,
                hoatDong,
                tk.LaAdminGoc,
                tk.LaQuanTriHeThong,
                tk.VaiTroIds,
                nv?.PhongBanId,
                phongPhuTrach));
        }

        var maChucNangs = DanhMucChucNang.ChucNangDuAn;
        var quyenHeThong = await (
            from q in duLieu.VaiTro_Quyen.AsNoTracking()
            join vt in duLieu.VaiTro.AsNoTracking() on q.VaiTroId equals vt.Id
            join cn in duLieu.ChucNang.AsNoTracking() on q.ChucNangId equals cn.Id
            join pv in duLieu.PhamViVaiTroQuyenDuAn.AsNoTracking()
                on new { q.VaiTroId, q.ChucNangId, q.HoatDong }
                equals new { pv.VaiTroId, pv.ChucNangId, pv.HoatDong } into pvJoin
            from pv in pvJoin.DefaultIfEmpty()
            where !vt.DaXoa && !cn.DaXoa && maChucNangs.Contains(cn.MaChucNang)
            select new QuyenHeThongDuAnItem(
                q.VaiTroId,
                vt.MaVaiTro,
                cn.MaChucNang,
                (int)q.HoatDong,
                pv != null ? pv.PhamVi : PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai)
        ).ToArrayAsync(huy);

        var thoiDiem = DateTime.UtcNow;
        return new SnapshotQuyenDuAnResponse(thoiDiem.Ticks, thoiDiem, dsTaiKhoan.ToArray(), quyenHeThong);
    }

    // Ghi sự kiện vào MassTransit EF Outbox (cùng transaction khi gọi trước SaveChangesAsync).
    public async Task PhatSuKienThayDoiAsync(string lyDo, CancellationToken huy = default)
    {
        var snapshot = await TaoSnapshotAsync(huy);
        await phatSuKien.Publish(new QuyenDuAnThayDoiEvent(
            Guid.NewGuid(), 1, DateTime.UtcNow, lyDo, snapshot), huy);
    }
}
