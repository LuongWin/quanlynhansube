using NghiPhep.Api.UngDung;
using NghiPhep.Api.Mien;
using NhanSuMoi.HopDong;
namespace NghiPhep.Api.UngDung.Interfaces;
public interface IDonTuService
{
    Task<TepTin.DungChung.QuyenTepDinhKemResponse> KiemTraQuyenTepAsync(Guid id, Guid nhanVienId, bool laQuanTri, bool canGhi, CancellationToken huy);
    Task<DonTuResponse> TaoAsync(Guid nhanVienId, TaoDonTuRequest yeuCau, string? maYeuCau, CancellationToken huy);
    Task<DonTuResponse> LayChiTietAsync(Guid id, Guid nhanVienId, bool laQuanTri, CancellationToken huy);
    Task<object> LayCuaToiAsync(Guid nhanVienId, TrangThaiDon? trangThai, int trang, int soLuong, CancellationToken huy);
    Task<object> LayChoDuyetAsync(Guid nhanVienId, bool laQuanTri, TrangThaiDon? trangThai, int trang, int soLuong, CancellationToken huy);
    Task<DonTuResponse> DuyetAsync(Guid id, Guid nguoiDuyetId, bool laQuanTri, DuyetDonTuRequest yeuCau, string? phienBan, CancellationToken huy);
    Task HuyAsync(Guid id, Guid nhanVienId, string? phienBan, CancellationToken huy);
    Task<LichSuDonTuResponse[]> LayLichSuAsync(Guid id, Guid nhanVienId, bool laQuanTri, CancellationToken huy);
}
