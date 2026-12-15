using DuAn.Api.UngDung;
using DuAn.Api.Mien;
using NhanSuMoi.HopDong;
namespace DuAn.Api.UngDung.Interfaces;
public interface IDuAnService
{
    Task<object> LayDanhSachAsync(CancellationToken huy);
    Task<object> LayChiTietAsync(Guid id, CancellationToken huy);
    Task<object> TaoAsync(TaoDuAnRequest yeuCau, CancellationToken huy);
    Task<object> CapNhatAsync(Guid id, CapNhatDuAnRequest yeuCau, CancellationToken huy);
    Task XoaAsync(Guid id, CancellationToken huy);
    Task<object> LayThanhVienAsync(Guid id, CancellationToken huy);
    Task ThemThanhVienAsync(Guid id, ThemThanhVienRequest yeuCau, CancellationToken huy);
    Task XoaThanhVienAsync(Guid id, Guid nhanVienId, CancellationToken huy);
    Task DoiVaiTroAsync(Guid id, Guid nhanVienId, CapNhatVaiTroRequest yeuCau, CancellationToken huy);
    Task<object> TimNhanVienAsync(Guid id, string? tuKhoa, int trang, int soLuong, CancellationToken huy);
    Task<object> LayLichSuAsync(Guid id, CancellationToken huy);
    Task<object> TaoGiaoViecAsync(Guid duAnId, TaoGiaoViecRequest yeuCau, CancellationToken huy);
    Task<object> LayViecCuaToiAsync(int trang, int soLuong, CancellationToken huy);
    Task<object> LayViecDuAnAsync(Guid duAnId, int trang, int soLuong, CancellationToken huy);
    Task<object> LayChiTietViecAsync(Guid id, CancellationToken huy);
    Task<bool> KiemTraQuyenTepViecAsync(Guid id, bool canGhi, CancellationToken huy);
    Task<object> CapNhatTrangThaiAsync(Guid id, CapNhatTrangThaiRequest yeuCau, CancellationToken huy);
    Task<object> DuyetDongAsync(Guid id, DuyetVaDongTaskRequest yeuCau, CancellationToken huy);
}
