using NghiPhep.Api.UngDung;
using NghiPhep.Api.Mien;
using NhanSuMoi.HopDong;
namespace NghiPhep.Api.UngDung.Interfaces;
public interface ITienTrinhThongBaoService
{
    Task<TienTrinhThongBaoResponse[]> LayAsync(Guid donTuId, Guid nhanVienId, bool laQuanTri, CancellationToken huy);
    Task<TienTrinhThongBaoResponse> ThuLaiAsync(Guid donTuId, Guid maSuKien, Guid nhanVienId, bool laQuanTri, CancellationToken huy);
}
