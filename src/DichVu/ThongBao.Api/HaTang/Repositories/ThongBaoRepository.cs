using Microsoft.EntityFrameworkCore;
using ThongBao.Api.Mien;
using ThongBao.Api.UngDung;
using ThongBao.Api.UngDung.Interfaces;

namespace ThongBao.Api.HaTang.Repositories;

public sealed partial class ThongBaoRepository(DuLieuDichVu duLieu) : IThongBaoRepository
{
    public Task<Mien.ThongBao?> LayTheoYeuCauAsync(Guid nguoiGuiId, string maYeuCau, CancellationToken huy) =>
        duLieu.ThongBao
            .Include(t => t.NguoiNhan)
            .SingleOrDefaultAsync(t => t.NguoiGuiId == nguoiGuiId && t.MaYeuCau == maYeuCau, huy);

    public Task<Mien.ThongBao?> LayAsync(Guid id, CancellationToken huy) => duLieu.ThongBao.SingleOrDefaultAsync(t => t.Id == id, huy);

    public Task<SuKienDaXuLy?> LayDauSuKienAsync(Guid maSuKien, CancellationToken huy) =>
        duLieu.SuKienDaXuLy.SingleOrDefaultAsync(s => s.MaSuKien == maSuKien, huy);

    public async Task<(ThongBaoNguoiNhan[] DanhSach, int Tong)> LayHopThuAsync(
        Guid nhanVienId,
        int trang,
        int soLuong,
        CancellationToken huy)
    {
        var ds = duLieu.ThongBaoNguoiNhan.AsNoTracking().Where(n => n.NhanVienId == nhanVienId);
        var tong = await ds.CountAsync(huy);
        return (await ds
            .Include(n => n.ThongBao)
            .OrderByDescending(n => n.ThongBao.NgayTao)
            .ThenBy(n => n.Id)
            .Skip((trang - 1) * soLuong)
            .Take(soLuong)
            .ToArrayAsync(huy), tong);
    }

    public async Task<(Mien.ThongBao[] DanhSach, int Tong)> LayTheoBoLocAsync(
        Guid nhanVienId,
        Guid? duAnId,
        Guid? phongBanId,
        int trang,
        int soLuong,
        CancellationToken huy)
    {
        // Phạm vi người nhận/người gửi luôn áp trước bộ lọc nhóm để tránh đọc vượt quyền.
        var ds = duLieu.ThongBao
            .AsNoTracking()
            .Where(t => t.NguoiGuiId == nhanVienId || t.NguoiNhan.Any(n => n.NhanVienId == nhanVienId));
        if (duAnId.HasValue)
            ds = ds.Where(t => t.DuAnId == duAnId ||
                t.PhamVi.Any(p => p.LoaiDoiTuong == 3 && p.DoiTuongId == duAnId));

        if (phongBanId.HasValue)
            ds = ds.Where(t => t.PhongBanId == phongBanId ||
                t.PhamVi.Any(p => p.LoaiDoiTuong == 2 && p.DoiTuongId == phongBanId));

        var tong = await ds.CountAsync(huy);
        return (await ds
            .Include(t => t.NguoiNhan.Where(n => n.NhanVienId == nhanVienId))
            .OrderByDescending(t => t.NgayTao)
            .ThenBy(t => t.Id)
            .Skip((trang - 1) * soLuong)
            .Take(soLuong)
            .ToArrayAsync(huy), tong);
    }

    public async Task<(ThongBaoDaGuiResponse[] DanhSach, int Tong)> LayLichSuGuiAsync(
        Guid nhanVienId,
        int trang,
        int soLuong,
        CancellationToken huy)
    {
        var ds = duLieu.ThongBao
            .AsNoTracking()
            .Where(t => t.NguoiGuiId == nhanVienId && t.Nguon == "ThuCong");
        var tong = await ds.CountAsync(huy);
        return (await ds
            .OrderByDescending(t => t.NgayTao)
            .ThenBy(t => t.Id)
            .Skip((trang - 1) * soLuong)
            .Take(soLuong)
            .Select(t => new ThongBaoDaGuiResponse(
                t.Id,
                t.TieuDe,
                t.NoiDung,
                DateTime.SpecifyKind(t.NgayTao, DateTimeKind.Utc),
                t.NguoiNhan.Count))
            .ToArrayAsync(huy), tong);
    }

    public Task<int> DemChuaDocAsync(Guid nhanVienId, CancellationToken huy) =>
        duLieu.ThongBaoNguoiNhan.CountAsync(n => n.NhanVienId == nhanVienId && !n.DaDoc, huy);

    public Task<bool> CoHopThuAsync(Guid id, Guid nhanVienId, CancellationToken huy) =>
        duLieu.ThongBaoNguoiNhan.AnyAsync(n => n.Id == id && n.NhanVienId == nhanVienId, huy);

    public Task<int> DanhDauAsync(
        Guid? id,
        Guid nhanVienId,
        DateTime ngayDoc,
        CancellationToken huy) =>
        duLieu.ThongBaoNguoiNhan
            .Where(n => n.NhanVienId == nhanVienId && !n.DaDoc && (!id.HasValue || n.Id == id))
            .ExecuteUpdateAsync(n => n
                .SetProperty(t => t.DaDoc, true)
                .SetProperty(t => t.NgayDoc, ngayDoc), huy);

    public Task<Guid[]> LayNguoiNhanAsync(Guid thongBaoId, CancellationToken huy) =>
        duLieu.ThongBaoNguoiNhan
            .AsNoTracking()
            .Where(n => n.ThongBaoId == thongBaoId)
            .Select(n => n.NhanVienId)
            .ToArrayAsync(huy);

    public void Them(Mien.ThongBao thongBao) => duLieu.ThongBao.Add(thongBao);

    public void ThemDauSuKien(SuKienDaXuLy suKien) => duLieu.SuKienDaXuLy.Add(suKien);
}
