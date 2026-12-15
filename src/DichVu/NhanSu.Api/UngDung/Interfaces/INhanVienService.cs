using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chung;
using HRM.Application.DTOs.NhanVien;

namespace HRM.Application.Interfaces.Services
{
    public interface INhanVienService
    {
        Task<PhanTrangResponse<NhanVienDto>> LayDanhSachTaiKhoanAsync(
            int trang = 1,
            int soLuong = 10,
            string? tuKhoa = null,
            Guid? phongBanId = null,
            Guid? locTheoPhongBan = null,   //  Mới: Trưởng phòng bắt buộc lọc theo phòng của họ
            Guid? chucVuId = null,
            bool? trangThai = null,
            bool? chiLayQuanTriVien = null);

        Task<IEnumerable<NhanVienDto>> LayDanhSachNhanVienAsync();

        Task<NhanVienChiTietDto> LayChiTietNhanVienAsync(Guid nhanVienId);

        Task<bool> CoQuyenTruyCapHoSoAsync(
            Guid mucTieuId,
            Guid? nhanVienIdHienTai,
            Guid? taiKhoanIdHienTai,
            bool laQuanTri,
            bool laQuanLy,
            Guid? phongBanIdHienTai);

        Task<TaoNhanVienResponse> TaoNhanVienAsync(
            TaoNhanVienRequest request,
            string currentUserRole,
            Guid? currentPhongBanId = null);  //  Mới: Phòng ban của Trưởng phòng (nếu có)

        Task<CapNhatNhanVienResponse> CapNhatNhanVienAsync(
            Guid nhanVienId,
            CapNhatNhanVienRequest request,
            string currentUserRole,
            Guid? currentPhongBanId = null,
            Guid? currentUserId = null);

        Task<CapNhatHoSoCaNhanDto> CapNhatHoSoCaNhanAsync(Guid nhanVienId, CapNhatHoSoCaNhanRequest request);

        Task<UploadAnhTheResponse> CapNhatAnhTheAsync(Guid nhanVienId, string? duongDanAnh);

        Task<CapNhatAnhDaiDienDto> CapNhatAnhDaiDienAsync(Guid nhanVienId, string? duongDanAnh);

        Task<object> LayDanhSachQuanLyByPhongBanAsync(Guid phongBanId);

        Task<IEnumerable<object>> LayDanhSachNhanVienDeNhanTinAsync(Guid currentUserId, Guid? phongBanId, string? searchQuery, bool isDirectorOrAdmin);

        Task<byte[]> XuatExcelDanhSachNhanVienAsync(
            Guid? phongBanId = null,
            Guid? chucVuId = null,
            bool? trangThai = null,
            string? tuKhoa = null);

        Task<byte[]> TaoFileMauNhapNhanVienExcelAsync();

        Task<HRM.Application.DTOs.Excel.KetQuaNhapExcelDto> NhapNhanVienTuExcelAsync(
            System.IO.Stream fileStream,
            string currentUserRole,
            Guid? currentPhongBanId = null);
    }
}
