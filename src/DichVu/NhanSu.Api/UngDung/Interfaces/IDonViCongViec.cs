using System;
using System.Threading.Tasks;
using HRM.Domain.Entities;

namespace HRM.Application.Interfaces
{
    /// <summary>
    /// Giao diện Quản lý Đơn vị Công việc (Unit of Work) & Transaction
    /// </summary>
    public interface IDonViCongViec : IDisposable
    {
        /// <summary>
        /// Lấy kho lưu trữ chung theo loại thực thể
        /// </summary>
        IKhoLuuChung<T> LayKhoLuu<T>() where T : ThucTheCoSo;

        /// <summary>
        /// Lưu tất cả thay đổi vào CSDL
        /// </summary>
        Task<int> LuuThayDoiAsync();

        /// <summary>
        /// Thực thi câu lệnh SQL thô
        /// </summary>
        Task<int> ThucThiSqlThoAsync(string sql, params object[] parameters);

        /// <summary>
        /// Bắt đầu giao dịch CSDL
        /// </summary>
        Task BatDauGiaoDichAsync();

        /// <summary>
        /// Xác nhận giao dịch CSDL
        /// </summary>
        Task XacNhanGiaoDichAsync();

        /// <summary>
        /// Hủy giao dịch CSDL
        /// </summary>
        Task HuyGiaoDichAsync();

        #region Aliases tương thích ngược
        IKhoLuuChung<T> Repository<T>() where T : ThucTheCoSo => LayKhoLuu<T>();
        Task<int> SaveChangesAsync() => LuuThayDoiAsync();
        Task<int> ExecuteSqlRawAsync(string sql, params object[] parameters) => ThucThiSqlThoAsync(sql, parameters);
        Task BeginTransactionAsync() => BatDauGiaoDichAsync();
        Task CommitTransactionAsync() => XacNhanGiaoDichAsync();
        Task RollbackTransactionAsync() => HuyGiaoDichAsync();
        #endregion
    }
}
