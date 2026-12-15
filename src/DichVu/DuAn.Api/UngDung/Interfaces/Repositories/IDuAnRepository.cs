using DuAn.Api.Mien;
namespace DuAn.Api.UngDung.Interfaces;

public interface IDuAnRepository
{
    Task<Mien.DuAn[]> LayDanhSachAsync(Guid nhanVienId, bool laQuanTri, CancellationToken huy);
    Task<Mien.DuAn?> LayAsync(Guid id, CancellationToken huy);
    Task<Mien.DuAn?> LayTheoYeuCauAsync(Guid nguoiTaoId, string maYeuCau, CancellationToken huy);
    Task<Mien.DuAn[]> LayCacDuAnAsync(Guid[] ids, CancellationToken huy);
    Task<bool> ConViecChuaDongAsync(Guid duAnId, Guid nhanVienId, CancellationToken huy);
    Task<LichSuDuAn[]> LayLichSuAsync(Guid duAnId, CancellationToken huy);
    Task<GiaoViec?> LayViecAsync(Guid id, CancellationToken huy);
    Task<GiaoViec?> LayViecTheoYeuCauAsync(Guid nguoiGiaoId, string maYeuCau, CancellationToken huy);
    Task<GiaoViec[]> LayViecCuaToiAsync(Guid nhanVienId, int trang, int soLuong, CancellationToken huy);
    Task<GiaoViec[]> LayViecDuAnAsync(Guid duAnId, int trang, int soLuong, CancellationToken huy);
    void Them(Mien.DuAn duAn);
    void ThemThanhVien(ThanhVienDuAn thanhVien);
    void ThemViec(GiaoViec giaoViec);
    void ThemLichSu(LichSuDuAn lichSu);
}
