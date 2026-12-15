using DuAn.Api.UngDung;
using DuAn.Api.Mien;
using NhanSuMoi.HopDong;
namespace DuAn.Api.UngDung.Interfaces;
public interface INhanSuClient
{
    Task<NhanSuDuAnResponse[]> TraCuuAsync(Guid[] ids, CancellationToken huy);
    Task<TimNhanSuDuAnResponse> TimKiemAsync(TimNhanSuDuAnRequest yeuCau, CancellationToken huy);
}
