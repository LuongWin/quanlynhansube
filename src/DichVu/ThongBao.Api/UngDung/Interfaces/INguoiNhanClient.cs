using ThongBao.Api.UngDung;
using ThongBao.Api.Mien;
using NhanSuMoi.HopDong;
namespace ThongBao.Api.UngDung.Interfaces;
public interface INguoiNhanClient
{
    Task<NguoiNhanThongBaoResponse> PhanGiaiAsync(int loai, Guid[] ids, CancellationToken huy);
}
