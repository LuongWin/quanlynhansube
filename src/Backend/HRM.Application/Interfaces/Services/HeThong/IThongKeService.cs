using System;
using System.Threading.Tasks;
using HRM.Application.DTOs.ThongKe;

namespace HRM.Application.Interfaces.Services
{
    public interface IThongKeService
    {
        /// <param name="taiKhoanId">ID tài khoản của người dùng hiện tại để phân quyền dữ liệu</param>
        /// <returns>Đối tượng chứa các chỉ số KPI thống kê</returns>
        Task<ThongKeTongQuanResponse> LayThongKeTongQuanAsync(Guid taiKhoanId);

        /// <param name="taiKhoanId">ID tài khoản của người dùng đang đăng nhập</param>
        /// <returns>Dữ liệu lịch biểu và sự kiện sắp tới</returns>
        Task<LichBieuSuKienResponse> LayLichBieuVaSuKienAsync(Guid taiKhoanId);
    }
}
