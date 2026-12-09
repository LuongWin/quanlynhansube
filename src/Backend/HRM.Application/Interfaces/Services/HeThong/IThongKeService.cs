using System;
using System.Threading.Tasks;
using HRM.Application.DTOs.ThongKe;

namespace HRM.Application.Interfaces.Services
{
    /// <summary>
    /// Giao diện dịch vụ thống kê báo cáo và chỉ số tổng quan hệ thống
    /// </summary>
    public interface IThongKeService
    {
        /// <summary>
        /// Lấy các chỉ số thống kê tổng quan doanh nghiệp phục vụ trang Dashboard Quản lý
        /// </summary>
        /// <param name="taiKhoanId">ID tài khoản của người dùng hiện tại để phân quyền dữ liệu</param>
        /// <returns>Đối tượng chứa các chỉ số KPI thống kê</returns>
        Task<ThongKeTongQuanResponse> LayThongKeTongQuanAsync(Guid taiKhoanId);

        /// <summary>
        /// Lấy dữ liệu Lịch biểu & Sự kiện sắp tới cá nhân hóa theo từng tài khoản (Công việc, Deadline dự án, Nghỉ phép, Sinh nhật, Sự kiện)
        /// </summary>
        /// <param name="taiKhoanId">ID tài khoản của người dùng đang đăng nhập</param>
        /// <returns>Dữ liệu lịch biểu và sự kiện sắp tới</returns>
        Task<LichBieuSuKienResponse> LayLichBieuVaSuKienAsync(Guid taiKhoanId);
    }
}
