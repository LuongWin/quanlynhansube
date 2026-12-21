using Microsoft.EntityFrameworkCore;
using NghiPhep.Api.Mien;
using NghiPhep.Api.UngDung.Interfaces;

namespace NghiPhep.Api.HaTang.Repositories;

public sealed partial class DonTuRepository(DuLieuDichVu duLieu) : IDonTuRepository
{
    public Task<DonTu?> LayAsync(Guid id, CancellationToken huy) => duLieu.DonTu.SingleOrDefaultAsync(d => d.Id == id, huy);

    public Task<DonTu?> LayTheoYeuCauAsync(Guid nhanVienId, string maYeuCau, CancellationToken huy) =>
        duLieu.DonTu
            .AsNoTracking()
            .SingleOrDefaultAsync(d => d.NhanVienId == nhanVienId && d.MaYeuCau == maYeuCau, huy);

    public Task<bool> CoDonTrungKhoangNgayAsync(Guid nhanVienId, DateTime tuNgay, DateTime denNgay, CancellationToken huy) =>
        duLieu.DonTu
            .AsNoTracking()
            .AnyAsync(d =>
                d.NhanVienId == nhanVienId &&
                (d.TrangThaiDon == TrangThaiDon.ChoXetDuyet || d.TrangThaiDon == TrangThaiDon.DaDuyet) &&
                d.TuNgay <= denNgay &&
                d.DenNgay >= tuNgay,
                huy);

    public async Task<(DonTu[] DanhSach, int Tong)> LayDanhSachAsync(
        Guid nhanVienId,
        bool choDuyet,
        bool laQuanTri,
        TrangThaiDon? trangThai,
        int trang,
        int soLuong,
        CancellationToken huy)
    {
        var trangThaiLoc = choDuyet ? (trangThai ?? TrangThaiDon.ChoXetDuyet) : trangThai;
        var ds = duLieu.DonTu
            .AsNoTracking()
            .Where(d => choDuyet
                ? (laQuanTri || d.NguoiDuyetId == nhanVienId)
                : d.NhanVienId == nhanVienId);
        if (trangThaiLoc.HasValue)
            ds = ds.Where(d => d.TrangThaiDon == trangThaiLoc.Value);
        var tong = await ds.CountAsync(huy);
        return (await ds
            .OrderByDescending(d => d.NgayTao)
            .ThenBy(d => d.Id)
            .Skip((trang - 1) * soLuong)
            .Take(soLuong)
            .ToArrayAsync(huy), tong);
    }

    public Task<LichSuDonTu[]> LayLichSuAsync(Guid donTuId, CancellationToken huy) =>
        duLieu.LichSuDonTu
            .AsNoTracking()
            .Where(l => l.DonTuId == donTuId)
            .OrderBy(l => l.ThoiDiem)
            .ToArrayAsync(huy);

    public Task<TienTrinhThongBaoDonTu[]> LayTienTrinhAsync(Guid donTuId, CancellationToken huy) =>
        duLieu.TienTrinhThongBaoDonTu
            .AsNoTracking()
            .Where(t => t.DonTuId == donTuId)
            .OrderBy(t => t.NgayTao)
            .ThenBy(t => t.MaSuKien)
            .ToArrayAsync(huy);

    public Task<TienTrinhThongBaoDonTu?> LayBuocAsync(Guid maSuKien, Guid? donTuId, CancellationToken huy) =>
        duLieu.TienTrinhThongBaoDonTu.SingleOrDefaultAsync(
            t => t.MaSuKien == maSuKien && (!donTuId.HasValue || t.DonTuId == donTuId),
            huy);

    public void Them(DonTu don) => duLieu.DonTu.Add(don);

    public void ThemLichSu(LichSuDonTu lichSu) => duLieu.LichSuDonTu.Add(lichSu);

    public void ThemTienTrinh(TienTrinhThongBaoDonTu tienTrinh) => duLieu.TienTrinhThongBaoDonTu.Add(tienTrinh);
}
