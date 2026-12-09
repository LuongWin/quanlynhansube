using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chung;
using HRM.Application.DTOs.NhanVien;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho INhanVienService.
/// </summary>
namespace HRM.Application.Interfaces.Services
{
    public interface INhanVienService
    {
        /// <summary>
        /// Lấy danh sách tài khoản phân trang (bao gồm cả tài khoản chưa có nhân viên) kèm tìm kiếm và lọc
        /// </summary>
        Task<PhanTrangResponse<NhanVienDto>> LayDanhSachTaiKhoanAsync(
            int trang = 1,
            int soLuong = 10,
            string? tuKhoa = null,
            Guid? phongBanId = null,
            Guid? locTheoPhongBan = null,   //  Mới: Trưởng phòng bắt buộc lọc theo phòng của họ
            Guid? chucVuId = null,
            bool? trangThai = null,
            bool? chiLayQuanTriVien = null);

        /// <summary>
        /// Lấy danh sách tất cả nhân viên
        /// </summary>
        Task<IEnumerable<NhanVienDto>> LayDanhSachNhanVienAsync();

        /// <summary>
        /// Lấy chi tiết nhân viên theo ID
        /// </summary>
        Task<NhanVienChiTietDto> LayChiTietNhanVienAsync(Guid nhanVienId);

        /// <summary>
        /// Tạo nhân viên mới (kèm tài khoản)
        /// </summary>
        Task<TaoNhanVienResponse> TaoNhanVienAsync(
            TaoNhanVienRequest request,
            string currentUserRole,
            Guid? currentPhongBanId = null);  //  Mới: Phòng ban của Trưởng phòng (nếu có)

        /// <summary>
        /// Chỉnh sửa thông tin nhân viên
        /// </summary>
        Task<CapNhatNhanVienResponse> CapNhatNhanVienAsync(
            Guid nhanVienId,
            CapNhatNhanVienRequest request,
            string currentUserRole,
            Guid? currentPhongBanId = null,
            Guid? currentUserId = null);

        /// <summary>
        /// Cập nhật hồ sơ cá nhân nhân viên
        /// </summary>
        Task<CapNhatHoSoCaNhanDto> CapNhatHoSoCaNhanAsync(Guid nhanVienId, CapNhatHoSoCaNhanRequest request);

        /// <summary>
        /// Cập nhật ảnh thẻ nhân viên
        /// </summary>
        Task<UploadAnhTheResponse> CapNhatAnhTheAsync(Guid nhanVienId, string? duongDanAnh);

        /// <summary>
        /// Cập nhật ảnh đại diện nhân viên
        /// </summary>
        Task<CapNhatAnhDaiDienDto> CapNhatAnhDaiDienAsync(Guid nhanVienId, string? duongDanAnh);

        /// <summary>
        /// Lấy danh sách quản lý của một phòng ban
        /// </summary>
        Task<object> LayDanhSachQuanLyByPhongBanAsync(Guid phongBanId);

        /// <summary>
        /// Lấy danh sách nhân viên để nhắn tin (hỗ trợ lọc theo phòng ban và tìm kiếm toàn công ty)
        /// </summary>
        Task<IEnumerable<object>> LayDanhSachNhanVienDeNhanTinAsync(Guid currentUserId, Guid? phongBanId, string? searchQuery, bool isDirectorOrAdmin);

        /// <summary>
        /// Xuất danh sách nhân viên ra file Excel (.xlsx) theo bộ lọc
        /// </summary>
        Task<byte[]> XuatExcelDanhSachNhanVienAsync(
            Guid? phongBanId = null, 
            Guid? chucVuId = null, 
            bool? trangThai = null, 
            string? tuKhoa = null);

        /// <summary>
        /// Tạo file mẫu Excel (.xlsx) để nhập nhân viên hàng loạt
        /// </summary>
        Task<byte[]> TaoFileMauNhapNhanVienExcelAsync();

        /// <summary>
        /// Xử lý nhập dữ liệu danh sách nhân viên từ file Excel
        /// </summary>
        Task<HRM.Application.DTOs.Excel.KetQuaNhapExcelDto> NhapNhanVienTuExcelAsync(
            System.IO.Stream fileStream, 
            string currentUserRole, 
            Guid? currentPhongBanId = null);
    }
}


