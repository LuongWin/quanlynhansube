using DuAn.Api.Mien;
using DuAn.Api.UngDung.Interfaces;
using Microsoft.EntityFrameworkCore;
namespace DuAn.Api.HaTang.Repositories;

public sealed class DuAnRepository(DuLieuDichVu duLieu) : IDuAnRepository
{
    public Task<Mien.DuAn[]> LayDanhSachAsync(Guid nhanVienId, bool laQuanTri, CancellationToken huy) =>
        duLieu.DuAn.AsNoTracking().Include(d => d.DanhSachThanhVien)
        .Where(d => !d.DaXoa && (laQuanTri || d.NguoiTaoId == nhanVienId || d.LoaiDuAn == LoaiDuAn.CongKhai ||
            d.DanhSachThanhVien.Any(t => !t.DaXoa && t.NhanVienId == nhanVienId)))
        .OrderByDescending(d => d.NgayTao).ThenBy(d => d.Id).ToArrayAsync(huy);
    public Task<Mien.DuAn?> LayAsync(Guid id, CancellationToken huy) => duLieu.DuAn.Include(d => d.DanhSachThanhVien)
        .SingleOrDefaultAsync(d => d.Id == id && !d.DaXoa, huy);
    public Task<Mien.DuAn?> LayTheoYeuCauAsync(Guid nguoiTaoId, string maYeuCau, CancellationToken huy) => duLieu.DuAn.Include(d => d.DanhSachThanhVien)
        .SingleOrDefaultAsync(d => d.NguoiTaoId == nguoiTaoId && d.MaYeuCau == maYeuCau, huy);
    public Task<Mien.DuAn[]> LayCacDuAnAsync(Guid[] ids, CancellationToken huy) => duLieu.DuAn.AsNoTracking().Include(d => d.DanhSachThanhVien)
        .Where(d => !d.DaXoa && ids.Contains(d.Id)).ToArrayAsync(huy);
    public Task<bool> ConViecChuaDongAsync(Guid duAnId, Guid nhanVienId, CancellationToken huy) => duLieu.GiaoViec
        .AnyAsync(g => g.DuAnId == duAnId && g.NguoiNhanViecId == nhanVienId && g.TrangThaiViec != TrangThaiViec.DaDong, huy);
    public Task<LichSuDuAn[]> LayLichSuAsync(Guid duAnId, CancellationToken huy) => duLieu.LichSuDuAn.AsNoTracking()
        .Where(l => l.DuAnId == duAnId).OrderBy(l => l.ThoiDiem).ThenBy(l => l.Id).ToArrayAsync(huy);
    public Task<GiaoViec?> LayViecAsync(Guid id, CancellationToken huy) => duLieu.GiaoViec.SingleOrDefaultAsync(g => g.Id == id, huy);
    public Task<GiaoViec?> LayViecTheoYeuCauAsync(Guid nguoiGiaoId, string maYeuCau, CancellationToken huy) => duLieu.GiaoViec.Include(g => g.DuAn)
        .SingleOrDefaultAsync(g => g.NguoiGiaoViecId == nguoiGiaoId && g.MaYeuCau == maYeuCau, huy);
    public Task<GiaoViec[]> LayViecCuaToiAsync(Guid nhanVienId, int trang, int soLuong, CancellationToken huy) => duLieu.GiaoViec.AsNoTracking().Include(g => g.DuAn)
        .Where(g => !g.DuAn.DaXoa && g.NguoiNhanViecId == nhanVienId && g.DuAn.DanhSachThanhVien.Any(t => !t.DaXoa && t.NhanVienId == nhanVienId))
        .OrderByDescending(g => g.NgayTao).ThenBy(g => g.Id).Skip((trang - 1) * soLuong).Take(soLuong).ToArrayAsync(huy);
    public Task<GiaoViec[]> LayViecDuAnAsync(Guid duAnId, int trang, int soLuong, CancellationToken huy) => duLieu.GiaoViec.AsNoTracking().Include(g => g.DuAn)
        .Where(g => g.DuAnId == duAnId).OrderByDescending(g => g.NgayTao).ThenBy(g => g.Id).Skip((trang - 1) * soLuong).Take(soLuong).ToArrayAsync(huy);
    public void Them(Mien.DuAn duAn) => duLieu.DuAn.Add(duAn);
    public void ThemThanhVien(ThanhVienDuAn thanhVien) => duLieu.ThanhVienDuAn.Add(thanhVien);
    public void ThemViec(GiaoViec giaoViec) => duLieu.GiaoViec.Add(giaoViec);
    public void ThemLichSu(LichSuDuAn lichSu) => duLieu.LichSuDuAn.Add(lichSu);
}
