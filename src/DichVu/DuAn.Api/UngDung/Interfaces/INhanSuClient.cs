using NhanSuMoi.HopDong;

namespace DuAn.Api.UngDung.Interfaces;

public interface INhanSuClient
{
    Task<NhanSuDuAnResponse[]> TraCuuAsync(Guid[] ids, CancellationToken huy);
    Task<TimNhanSuDuAnResponse> TimKiemAsync(TimNhanSuDuAnRequest yeuCau, CancellationToken huy);
    Task<PhongBanNoiBoResponse> LayPhongBanAsync(Guid phongBanId, CancellationToken huy);
    Task<SnapshotQuyenDuAnResponse> LaySnapshotQuyenAsync(CancellationToken huy);
}
