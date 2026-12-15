using ThongBao.Api.UngDung;
using ThongBao.Api.Mien;
using NhanSuMoi.HopDong;
namespace ThongBao.Api.UngDung.Interfaces;
public interface IThongBaoService
{
    Task<object> GuiAsync(GuiThongBaoRequest yeuCau, CancellationToken huy);
    Task<object> LayCuaToiAsync(int trang, int soLuong, CancellationToken huy);
    Task<object> LayTheoBoLocAsync(Guid? duAnId, Guid? phongBanId, int trang, int soLuong, CancellationToken huy);
    Task<object> LayLichSuAsync(int trang, int soLuong, CancellationToken huy);
    Task<int> DemChuaDocAsync(CancellationToken huy);
    Task DanhDauAsync(Guid id, CancellationToken huy);
    Task<int> DanhDauTatCaAsync(CancellationToken huy);
}
