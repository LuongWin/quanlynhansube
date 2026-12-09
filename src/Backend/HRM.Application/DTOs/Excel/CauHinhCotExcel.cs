using System;
using System.Collections.Generic;

/// <summary>
/// NHIỆM VỤ FILE: Chứa DTO cấu hình định dạng cột phục vụ chức năng Xuất / Nhập tệp tin Excel dùng chung.
/// </summary>
namespace HRM.Application.DTOs.Excel
{
    /// <summary>
    /// Cấu hình định nghĩa từng cột khi xuất file Excel
    /// </summary>
    public class CauHinhCotExcel<T>
    {
        /// <summary>
        /// Tiêu đề hiển thị ở dòng đầu (Header)
        /// </summary>
        public string TieuDe { get; set; } = string.Empty;

        /// <summary>
        /// Hàm trích xuất giá trị từ đối tượng dữ liệu
        /// </summary>
        public Func<T, object?> LayGiaTri { get; set; } = null!;

        /// <summary>
        /// Định dạng hiển thị (ví dụ: "dd/MM/yyyy", "#,##0 VNĐ", ...)
        /// </summary>
        public string? DinhDang { get; set; }

        /// <summary>
        /// Độ rộng tùy chỉnh của cột (nếu null sẽ tự động co giãn theo nội dung)
        /// </summary>
        public double? DoRong { get; set; }

        public CauHinhCotExcel(string tieuDe, Func<T, object?> layGiaTri, string? dinhDang = null, double? doRong = null)
        {
            TieuDe = tieuDe;
            LayGiaTri = layGiaTri;
            DinhDang = dinhDang;
            DoRong = doRong;
        }
    }

    /// <summary>
    /// Chi tiết lỗi tại một dòng khi nhập file Excel
    /// </summary>
    public class ChiTietLoiDongExcel
    {
        public int SoDong { get; set; }
        public string TruongLoi { get; set; } = string.Empty;
        public string GiaTriDauVao { get; set; } = string.Empty;
        public string ThongDiepLoi { get; set; } = string.Empty;
    }

    /// <summary>
    /// Kết quả trả về sau khi xử lý nhập dữ liệu từ file Excel
    /// </summary>
    public class KetQuaNhapExcelDto
    {
        public bool ThanhCong { get; set; }
        public string ThongDiepChung { get; set; } = string.Empty;
        public int TongSoDong { get; set; }
        public int SoDongThanhCong { get; set; }
        public int SoDongThatBai { get; set; }
        public List<ChiTietLoiDongExcel> DanhSachLoi { get; set; } = new();
    }

    /// <summary>
    /// DTO đại diện cho dòng nhân viên đọc từ file Excel
    /// </summary>
    public class NhanVienExcelImportDto
    {
        public int SoDong { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string Cccd { get; set; } = string.Empty;
        public string GioiTinh { get; set; } = "Nam";
        public DateTime? NgaySinh { get; set; }
        public string? QueQuan { get; set; }
        public string? DiaChi { get; set; }
        public string? TenPhongBan { get; set; }
        public string? TenChucVu { get; set; }
        public string? TrinhDoHocVan { get; set; }
        public DateTime? NgayVaoLam { get; set; }
    }
}

