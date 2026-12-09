using System.Collections.Generic;
using System.IO;
using HRM.Application.DTOs.Excel;

namespace HRM.Application.Interfaces.Services
{
    /// <summary>
    /// Giao diện dịch vụ xử lý Xuất và Nhập bảng tính Excel dùng chung
    /// </summary>
    public interface IXuatNhapExcelService
    {
        /// <summary>
        /// Xuất danh sách đối tượng T bất kỳ ra mảng byte file Excel (.xlsx) với phong cách thiết kế chuẩn
        /// </summary>
        byte[] XuatDanhSachRaExcel<T>(
            IEnumerable<T> danhSach, 
            List<CauHinhCotExcel<T>> cauHinhCots, 
            string tenSheet = "DuLieu", 
            string? tieuDeBang = null);

        /// <summary>
        /// Tạo file Excel mẫu (.xlsx) phục vụ người dùng tải về điền dữ liệu
        /// </summary>
        byte[] TaoFileMauExcel(
            List<string> tieuDeCots, 
            List<string>? dongMauHuongDan = null, 
            string tenSheet = "FileMau");

        /// <summary>
        /// Đọc và phân tích file Excel import nhân viên
        /// </summary>
        List<NhanVienExcelImportDto> DocDanhSachNhanVienTuExcel(
            Stream fileStream, 
            out List<ChiTietLoiDongExcel> loiDocFile);
    }
}
