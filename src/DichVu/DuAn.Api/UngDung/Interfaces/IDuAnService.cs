using DuAn.Api.Mien;
using DuAn.Api.UngDung;
using TepTin.DungChung;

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

    // Giai đoạn dự án
    Task<object> LayDanhSachGiaiDoanAsync(Guid duAnId, CancellationToken huy);
    Task<object> LayChiTietGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, CancellationToken huy);
    Task<object> TaoGiaiDoanAsync(Guid duAnId, TaoGiaiDoanRequest yeuCau, CancellationToken huy);
    Task<object> CapNhatGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, CapNhatGiaiDoanRequest yeuCau, CancellationToken huy);
    Task<object> TamDungGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, CancellationToken huy);
    Task<object> DongGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, CancellationToken huy);
    Task<object> MoLaiGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, MoLaiGiaiDoanRequest yeuCau, CancellationToken huy);
    Task XoaGiaiDoanAsync(Guid duAnId, Guid giaiDoanId, CancellationToken huy);

    // Công việc (cả luồng cũ /api/giaoviec và 2 luồng mới /api/cong-viec/quan-ly & /api/cong-viec/ca-nhan)
    Task<object> TaoGiaoViecAsync(Guid duAnId, TaoGiaoViecRequest yeuCau, CancellationToken huy);
    Task<object> LayViecCuaToiAsync(int trang, int soLuong, CancellationToken huy);
    Task<object> LayViecDuAnAsync(Guid duAnId, Guid? giaiDoanId, int trang, int soLuong, CancellationToken huy);
    Task<object> LayViecQuanLyAsync(Guid? duAnId, Guid? giaiDoanId, string? loaiCongViec, TrangThaiViec? trangThai, int trang, int soLuong, CancellationToken huy);
    Task<object> LayViecCaNhanAsync(Guid? duAnId, Guid? giaiDoanId, string? loaiCongViec, TrangThaiViec? trangThai, int trang, int soLuong, CancellationToken huy);
    Task<object> TaoCongViecQuanLyAsync(TaoCongViecQuanLyRequest yeuCau, CancellationToken huy);
    Task<object> TaoCongViecCaNhanAsync(TaoCongViecCaNhanRequest yeuCau, CancellationToken huy);
    Task<object> ChuyenGiaiDoanAsync(Guid giaoViecId, ChuyenGiaiDoanRequest yeuCau, CancellationToken huy);
    Task<object> TuHoanTatAsync(Guid giaoViecId, TuHoanTatRequest? yeuCau, CancellationToken huy);
    Task<object> LayChiTietViecAsync(Guid id, CancellationToken huy);
    Task<QuyenTepDinhKemResponse> KiemTraQuyenTepDuAnAsync(Guid id, bool canGhi, CancellationToken huy);
    Task<bool> KiemTraQuyenTepViecAsync(Guid id, bool canGhi, CancellationToken huy);
    Task<object> CapNhatTrangThaiAsync(Guid id, CapNhatTrangThaiRequest yeuCau, CancellationToken huy);
    Task<object> DuyetDongAsync(Guid id, DuyetVaDongTaskRequest yeuCau, CancellationToken huy);
}
