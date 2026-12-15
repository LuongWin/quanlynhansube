using NghiPhep.Api.UngDung;
using NghiPhep.Api.Mien;
using NhanSuMoi.HopDong;
namespace NghiPhep.Api.UngDung.Interfaces;
public interface INhanSuClient
{
    Task<NguoiNopDonResponse> LayNguoiNopAsync(CancellationToken huy);
}
