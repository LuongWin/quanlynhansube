using System;
using System.Collections.Generic;

/// <summary>
/// NHIỆM VỤ FILE: Chứa DTO dùng chung cho kết quả trả về của tất cả các API có phân trang (Pagination).
/// Bao gồm: Số trang hiện tại, kích thước trang, tổng số bản ghi và danh sách dữ liệu.
/// </summary>
namespace HRM.Application.DTOs.Chung
{
    /// <summary>
    /// Model cấu trúc phản hồi phân trang dùng chung toàn hệ thống
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của danh sách phần tử</typeparam>
    public class PhanTrangResponse<T>
    {
        /// <summary>
        /// Tổng số bản ghi thỏa điều kiện lọc
        /// </summary>
        public int TongSoDong { get; set; }

        /// <summary>
        /// Trang hiện tại (bắt đầu từ 1)
        /// </summary>
        public int TrangHienTai { get; set; }

        /// <summary>
        /// Số dòng trên mỗi trang
        /// </summary>
        public int SoDongTrenTrang { get; set; }

        /// <summary>
        /// Tổng số trang tính toán được
        /// </summary>
        public int TongSoTrang => SoDongTrenTrang > 0 ? (int)Math.Ceiling((double)TongSoDong / SoDongTrenTrang) : 0;

        /// <summary>
        /// Danh sách dữ liệu của trang hiện tại
        /// </summary>
        public IEnumerable<T> DanhSach { get; set; } = new List<T>();

        /// <summary>
        /// Tổng số bản ghi trên toàn bộ hệ thống (dành cho thẻ thống kê)
        /// </summary>
        public int TongToanBo { get; set; }

        /// <summary>
        /// Số lượng tài khoản đang hoạt động
        /// </summary>
        public int SoLuongHoatDong { get; set; }

        /// <summary>
        /// Số lượng tài khoản đã bị khóa
        /// </summary>
        public int SoLuongDaKhoa { get; set; }

        /// <summary>
        /// Số lượng tài khoản quản trị viên (Admin/Director)
        /// </summary>
        public int SoLuongQuanTriVien { get; set; }
    }
}

