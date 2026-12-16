using DuAn.Api.Mien;
using DuAn.Api.UngDung.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DuAn.Api.HaTang.Repositories;

public sealed class DuAnRepository(DuLieuDichVu duLieu, BoNhoDem.DungChung.CacheSoLieu cache) : IDuAnRepository
{
    public Task<Mien.DuAn[]> LayTatCaHoatDongAsync(CancellationToken huy) =>
        duLieu.DuAn
            .AsNoTracking()
            .Include(d => d.DanhSachThanhVien)
            .Where(d => !d.DaXoa)
            .OrderByDescending(d => d.NgayTao)
            .ThenBy(d => d.Id)
            .ToArrayAsync(huy);

    public Task<Mien.DuAn?> LayAsync(Guid id, CancellationToken huy) =>
        duLieu.DuAn
            .Include(d => d.DanhSachThanhVien)
            .SingleOrDefaultAsync(d => d.Id == id && !d.DaXoa, huy);

    public Task<Mien.DuAn?> LayTheoYeuCauAsync(Guid nguoiTaoId, string maYeuCau, CancellationToken huy) =>
        duLieu.DuAn
            .Include(d => d.DanhSachThanhVien)
            .SingleOrDefaultAsync(d => d.NguoiTaoId == nguoiTaoId && d.MaYeuCau == maYeuCau, huy);

    public Task<Mien.DuAn[]> LayCacDuAnAsync(Guid[] ids, CancellationToken huy) =>
        duLieu.DuAn
            .AsNoTracking()
            .Include(d => d.DanhSachThanhVien)
            .Where(d => !d.DaXoa && ids.Contains(d.Id))
            .ToArrayAsync(huy);

    public Task<bool> ConViecChuaDongAsync(Guid duAnId, Guid nhanVienId, CancellationToken huy) =>
        duLieu.GiaoViec.AnyAsync(
            g => g.DuAnId == duAnId &&
                g.NguoiNhanViecId == nhanVienId &&
                g.TrangThaiViec != TrangThaiViec.DaDong,
            huy);

    public Task<LichSuDuAn[]> LayLichSuAsync(Guid duAnId, CancellationToken huy) =>
        duLieu.LichSuDuAn
            .AsNoTracking()
            .Where(l => l.DuAnId == duAnId)
            .OrderBy(l => l.ThoiDiem)
            .ThenBy(l => l.Id)
            .ToArrayAsync(huy);

    public async Task<Dictionary<Guid, ThongKeTienDoDto>> LayThongKeDuAnAsync(Guid[] duAnIds, CancellationToken huy)
    {
        var ds = await cache.LayNhieuAsync("DuAn:tien-do:du-an", duAnIds.Select(id => id.ToString("N")).ToArray(),
            async thieu => (await DocThongKeDuAnAsync(thieu.Select(Guid.Parse).ToArray(), huy))
                .ToDictionary(m => m.Key.ToString("N"), m => m.Value), huy);
        return ds.ToDictionary(m => Guid.Parse(m.Key), m => m.Value);
    }

    private async Task<Dictionary<Guid, ThongKeTienDoDto>> DocThongKeDuAnAsync(Guid[] duAnIds, CancellationToken huy)
    {
        if (duAnIds.Length == 0) return new();
        var ds = await duLieu.GiaoViec.AsNoTracking()
            .Where(g => g.DuAnId.HasValue && duAnIds.Contains(g.DuAnId.Value))
            .GroupBy(g => g.DuAnId!.Value)
            .Select(grp => new
            {
                Id = grp.Key,
                Tong = grp.Count(),
                DaDong = grp.Count(x => x.TrangThaiViec == TrangThaiViec.DaDong),
                ChoDuyet = grp.Count(x => x.TrangThaiViec == TrangThaiViec.DanhGia)
            })
            .ToListAsync(huy);
        var ketQua = ds.ToDictionary(x => x.Id, x => new ThongKeTienDoDto(x.Tong, x.DaDong, x.ChoDuyet));
        foreach (var id in duAnIds) ketQua.TryAdd(id, new ThongKeTienDoDto(0, 0, 0));
        return ketQua;
    }

    public async Task<Dictionary<Guid, ThongKeTienDoDto>> LayThongKeGiaiDoanAsync(Guid[] giaiDoanIds, CancellationToken huy)
    {
        var ds = await cache.LayNhieuAsync("DuAn:tien-do:giai-doan", giaiDoanIds.Select(id => id.ToString("N")).ToArray(),
            async thieu => (await DocThongKeGiaiDoanAsync(thieu.Select(Guid.Parse).ToArray(), huy))
                .ToDictionary(m => m.Key.ToString("N"), m => m.Value), huy);
        return ds.ToDictionary(m => Guid.Parse(m.Key), m => m.Value);
    }

    private async Task<Dictionary<Guid, ThongKeTienDoDto>> DocThongKeGiaiDoanAsync(Guid[] giaiDoanIds, CancellationToken huy)
    {
        if (giaiDoanIds.Length == 0) return new();
        var ds = await duLieu.GiaoViec.AsNoTracking()
            .Where(g => g.GiaiDoanId.HasValue && giaiDoanIds.Contains(g.GiaiDoanId.Value))
            .GroupBy(g => g.GiaiDoanId!.Value)
            .Select(grp => new
            {
                Id = grp.Key,
                Tong = grp.Count(),
                DaDong = grp.Count(x => x.TrangThaiViec == TrangThaiViec.DaDong),
                ChoDuyet = grp.Count(x => x.TrangThaiViec == TrangThaiViec.DanhGia)
            })
            .ToListAsync(huy);
        var ketQua = ds.ToDictionary(x => x.Id, x => new ThongKeTienDoDto(x.Tong, x.DaDong, x.ChoDuyet));
        foreach (var id in giaiDoanIds) ketQua.TryAdd(id, new ThongKeTienDoDto(0, 0, 0));
        return ketQua;
    }

    public Task<GiaiDoanDuAn[]> LayGiaiDoanTheoDuAnAsync(Guid duAnId, CancellationToken huy) =>
        duLieu.GiaiDoanDuAn.AsNoTracking()
            .Where(g => g.DuAnId == duAnId && !g.DaXoa)
            .OrderBy(g => g.ThuTu)
            .ThenBy(g => g.Id)
            .ToArrayAsync(huy);

    public Task<GiaiDoanDuAn?> LayGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, CancellationToken huy) =>
        duLieu.GiaiDoanDuAn.SingleOrDefaultAsync(g => g.DuAnId == duAnId && g.Id == giaiDoanId && !g.DaXoa, huy);

    public Task<bool> TrungThuTuGiaiDoanAsync(Guid duAnId, int thuTu, Guid? loaiTruId, CancellationToken huy) =>
        duLieu.GiaiDoanDuAn.AnyAsync(
            g => g.DuAnId == duAnId && !g.DaXoa && g.ThuTu == thuTu && (!loaiTruId.HasValue || g.Id != loaiTruId.Value),
            huy);

    public Task<int> DemViecTrongGiaiDoanAsync(Guid giaiDoanId, bool chiChuaDong, CancellationToken huy) =>
        duLieu.GiaoViec.CountAsync(
            g => g.GiaiDoanId == giaiDoanId && (!chiChuaDong || g.TrangThaiViec != TrangThaiViec.DaDong),
            huy);

    public Task<GiaoViec?> LayViecAsync(Guid id, CancellationToken huy) =>
        duLieu.GiaoViec
            .Include(g => g.DuAn)
            .Include(g => g.GiaiDoan)
            .SingleOrDefaultAsync(g => g.Id == id, huy);

    public Task<GiaoViec?> LayViecTheoYeuCauAsync(Guid nguoiGiaoId, string maYeuCau, CancellationToken huy) =>
        duLieu.GiaoViec
            .Include(g => g.DuAn)
            .Include(g => g.GiaiDoan)
            .SingleOrDefaultAsync(g => g.NguoiGiaoViecId == nguoiGiaoId && g.MaYeuCau == maYeuCau, huy);

    public Task<GiaoViec[]> LayViecCuaToiAsync(Guid nhanVienId, int trang, int soLuong, CancellationToken huy) =>
        duLieu.GiaoViec
            .AsNoTracking()
            .Include(g => g.DuAn)
            .Include(g => g.GiaiDoan)
            .Where(g => (g.DuAnId == null && (g.NguoiNhanViecId == nhanVienId || g.NguoiGiaoViecId == nhanVienId)) ||
                (g.DuAn != null && !g.DuAn.DaXoa && g.NguoiNhanViecId == nhanVienId &&
                    g.DuAn.DanhSachThanhVien.Any(t => !t.DaXoa && t.NhanVienId == nhanVienId)))
            .OrderByDescending(g => g.NgayTao)
            .ThenBy(g => g.Id)
            .Skip((trang - 1) * soLuong)
            .Take(soLuong)
            .ToArrayAsync(huy);

    public async Task<(GiaoViec[] DanhSach, int TongSoDong)> LayViecCaNhanAsync(
        Guid nhanVienId, Guid? duAnId, Guid? giaiDoanId, string? loaiCongViec,
        TrangThaiViec? trangThai, int trang, int soLuong, CancellationToken huy)
    {
        var truyVan = duLieu.GiaoViec.AsNoTracking()
            .Include(g => g.DuAn)
            .Include(g => g.GiaiDoan)
            .Where(g =>
                (g.DuAnId == null && g.NguoiNhanViecId == nhanVienId) ||
                (g.DuAn != null && !g.DuAn.DaXoa && g.NguoiNhanViecId == nhanVienId &&
                    g.DuAn.DanhSachThanhVien.Any(t => !t.DaXoa && t.NhanVienId == nhanVienId)));

        truyVan = ApDungBoLoc(truyVan, duAnId, giaiDoanId, loaiCongViec, trangThai);
        var tong = await truyVan.CountAsync(huy);
        var ds = await truyVan
            .OrderByDescending(g => g.NgayTao).ThenBy(g => g.Id)
            .Skip((trang - 1) * soLuong).Take(soLuong)
            .ToArrayAsync(huy);
        return (ds, tong);
    }

    public async Task<(GiaoViec[] DanhSach, int TongSoDong)> LayViecQuanLyAsync(
        Guid nhanVienId, bool toanBo, Guid[] phongPhuTrachIds, Guid[] duAnQuanLyIds,
        Guid? duAnId, Guid? giaiDoanId, string? loaiCongViec,
        TrangThaiViec? trangThai, int trang, int soLuong, CancellationToken huy)
    {
        var truyVan = duLieu.GiaoViec.AsNoTracking()
            .Include(g => g.DuAn)
            .Include(g => g.GiaiDoan)
            .Where(g =>
                // Công việc dự án thuộc phạm vi quản lý
                (g.DuAn != null && !g.DuAn.DaXoa &&
                    (toanBo ||
                     (g.DuAn.PhongBanChuTriId.HasValue && phongPhuTrachIds.Contains(g.DuAn.PhongBanChuTriId.Value)) ||
                     duAnQuanLyIds.Contains(g.DuAn.Id))) ||
                // Công việc ngoài dự án do cấp trên giao (không lộ việc cá nhân tự tạo của người khác)
                (g.DuAnId == null && !g.TuHoanTat &&
                    (toanBo ||
                     g.NguoiGiaoViecId == nhanVienId ||
                     (g.PhongBanId.HasValue && phongPhuTrachIds.Contains(g.PhongBanId.Value)))));

        truyVan = ApDungBoLoc(truyVan, duAnId, giaiDoanId, loaiCongViec, trangThai);
        var tong = await truyVan.CountAsync(huy);
        var ds = await truyVan
            .OrderByDescending(g => g.NgayTao).ThenBy(g => g.Id)
            .Skip((trang - 1) * soLuong).Take(soLuong)
            .ToArrayAsync(huy);
        return (ds, tong);
    }

    private static IQueryable<GiaoViec> ApDungBoLoc(
        IQueryable<GiaoViec> q, Guid? duAnId, Guid? giaiDoanId, string? loaiCongViec, TrangThaiViec? trangThai)
    {
        if (string.Equals(loaiCongViec, "DuAn", StringComparison.OrdinalIgnoreCase))
            q = q.Where(g => g.DuAnId != null);
        else if (string.Equals(loaiCongViec, "NgoaiDuAn", StringComparison.OrdinalIgnoreCase))
            q = q.Where(g => g.DuAnId == null);
        if (duAnId.HasValue) q = q.Where(g => g.DuAnId == duAnId.Value);
        if (giaiDoanId.HasValue) q = q.Where(g => g.GiaiDoanId == giaiDoanId.Value);
        if (trangThai.HasValue) q = q.Where(g => g.TrangThaiViec == trangThai.Value);
        return q;
    }

    public Task<GiaoViec[]> LayViecDuAnAsync(Guid duAnId, Guid? giaiDoanId, int trang, int soLuong, CancellationToken huy) =>
        duLieu.GiaoViec
            .AsNoTracking()
            .Include(g => g.DuAn)
            .Include(g => g.GiaiDoan)
            .Where(g => g.DuAnId == duAnId && (!giaiDoanId.HasValue || g.GiaiDoanId == giaiDoanId.Value))
            .OrderByDescending(g => g.NgayTao)
            .ThenBy(g => g.Id)
            .Skip((trang - 1) * soLuong)
            .Take(soLuong)
            .ToArrayAsync(huy);

    public Task<BangTaiKhoanQuyen?> LayTaiKhoanTheoNhanVienAsync(Guid nhanVienId, CancellationToken huy) =>
        duLieu.BangTaiKhoanQuyen.AsNoTracking().FirstOrDefaultAsync(t => t.NhanVienId == nhanVienId, huy);

    public void Them(Mien.DuAn duAn) => duLieu.DuAn.Add(duAn);
    public void ThemGiaiDoan(GiaiDoanDuAn giaiDoan) => duLieu.GiaiDoanDuAn.Add(giaiDoan);
    public void ThemThanhVien(ThanhVienDuAn thanhVien) => duLieu.ThanhVienDuAn.Add(thanhVien);
    public void ThemViec(GiaoViec giaoViec) => duLieu.GiaoViec.Add(giaoViec);
    public void ThemLichSu(LichSuDuAn lichSu) => duLieu.LichSuDuAn.Add(lichSu);
}
