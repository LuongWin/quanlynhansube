using DuAn.Api.Mien;
namespace DuAn.Api.UngDung.Interfaces;

public sealed record ThongKeTienDoDto(int TongSoViec, int SoViecDaDong, int SoViecChoDuyet);

public interface IDuAnRepository
{
    Task<Mien.DuAn[]> LayTatCaHoatDongAsync(CancellationToken huy);
    Task<Mien.DuAn?> LayAsync(Guid id, CancellationToken huy);
    Task<Mien.DuAn?> LayTheoYeuCauAsync(Guid nguoiTaoId, string maYeuCau, CancellationToken huy);
    Task<Mien.DuAn[]> LayCacDuAnAsync(Guid[] ids, CancellationToken huy);
    Task<bool> ConViecChuaDongAsync(Guid duAnId, Guid nhanVienId, CancellationToken huy);
    Task<LichSuDuAn[]> LayLichSuAsync(Guid duAnId, CancellationToken huy);
    Task<Dictionary<Guid, ThongKeTienDoDto>> LayThongKeDuAnAsync(Guid[] duAnIds, CancellationToken huy);
    Task<Dictionary<Guid, ThongKeTienDoDto>> LayThongKeGiaiDoanAsync(Guid[] giaiDoanIds, CancellationToken huy);
    Task<GiaiDoanDuAn[]> LayGiaiDoanTheoDuAnAsync(Guid duAnId, CancellationToken huy);
    Task<GiaiDoanDuAn?> LayGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, CancellationToken huy);
    Task<bool> TrungThuTuGiaiDoanAsync(Guid duAnId, int thuTu, Guid? loaiTruId, CancellationToken huy);
    Task<int> DemViecTrongGiaiDoanAsync(Guid giaiDoanId, bool chiChuaDong, CancellationToken huy);
    Task<GiaoViec?> LayViecAsync(Guid id, CancellationToken huy);
    Task<GiaoViec?> LayViecTheoYeuCauAsync(Guid nguoiGiaoId, string maYeuCau, CancellationToken huy);
    Task<GiaoViec[]> LayViecCuaToiAsync(Guid nhanVienId, int trang, int soLuong, CancellationToken huy);
    Task<(GiaoViec[] DanhSach, int TongSoDong)> LayViecCaNhanAsync(Guid nhanVienId, Guid? duAnId, Guid? giaiDoanId, string? loaiCongViec, TrangThaiViec? trangThai, int trang, int soLuong, CancellationToken huy);
    Task<(GiaoViec[] DanhSach, int TongSoDong)> LayViecQuanLyAsync(Guid nhanVienId, bool toanBo, Guid[] phongPhuTrachIds, Guid[] duAnQuanLyIds, Guid? duAnId, Guid? giaiDoanId, string? loaiCongViec, TrangThaiViec? trangThai, int trang, int soLuong, CancellationToken huy);
    Task<GiaoViec[]> LayViecDuAnAsync(Guid duAnId, Guid? giaiDoanId, int trang, int soLuong, CancellationToken huy);
    Task<BangTaiKhoanQuyen?> LayTaiKhoanTheoNhanVienAsync(Guid nhanVienId, CancellationToken huy);
    void Them(Mien.DuAn duAn);
    void ThemGiaiDoan(GiaiDoanDuAn giaiDoan);
    void ThemThanhVien(ThanhVienDuAn thanhVien);
    void ThemViec(GiaoViec giaoViec);
    void ThemLichSu(LichSuDuAn lichSu);
}
