using NghiPhep.Api.Mien;
namespace NghiPhep.Api.UngDung.Interfaces;

public interface IDonTuRepository
{
    Task<DonTu?> LayDeKiemTraQuyenTepAsync(Guid id, CancellationToken huy);
    Task<DonTu?> LayAsync(Guid id, CancellationToken huy);
    Task<DonTu?> LayTheoYeuCauAsync(Guid nhanVienId, string maYeuCau, CancellationToken huy);
    Task<bool> CoDonTrungKhoangNgayAsync(Guid nhanVienId, DateTime tuNgay, DateTime denNgay, CancellationToken huy);
    Task<(DonTu[] DanhSach, int Tong)> LayDanhSachAsync(Guid nhanVienId, bool choDuyet, bool laQuanTri, TrangThaiDon? trangThai, int trang, int soLuong, CancellationToken huy);
    Task<LichSuDonTu[]> LayLichSuAsync(Guid donTuId, CancellationToken huy);
    Task<TienTrinhThongBaoDonTu[]> LayTienTrinhAsync(Guid donTuId, CancellationToken huy);
    Task<TienTrinhThongBaoDonTu?> LayBuocAsync(Guid maSuKien, Guid? donTuId, CancellationToken huy);
    void Them(DonTu don);
    void ThemLichSu(LichSuDonTu lichSu);
    void ThemTienTrinh(TienTrinhThongBaoDonTu tienTrinh);
}
