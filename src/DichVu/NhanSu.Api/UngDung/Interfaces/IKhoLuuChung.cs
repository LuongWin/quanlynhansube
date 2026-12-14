using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using HRM.Domain.Entities;

namespace HRM.Application.Interfaces
{
    /// <summary>
    /// Giao diện Repository dùng chung cho các thực thể kế thừa ThucTheCoSo
    /// </summary>
    public interface IKhoLuuChung<T> where T : ThucTheCoSo
    {
        /// <summary>
        /// Lấy thực thể theo định danh Id
        /// </summary>
        Task<T?> LayTheoIdAsync(Guid id);

        /// <summary>
        /// Lấy toàn bộ danh sách thực thể
        /// </summary>
        Task<IReadOnlyList<T>> LayTatCaAsync();

        /// <summary>
        /// Lấy danh sách theo điều kiện kèm nạp các bảng liên quan (Include Expression)
        /// </summary>
        Task<IReadOnlyList<T>> LayDanhSachAsync(Expression<Func<T, bool>> predicate, params Expression<Func<T, object>>[] includes);

        /// <summary>
        /// Lấy danh sách theo điều kiện với chuỗi include hỗ trợ nested navigation (VD: "NhanVien.ChucVu")
        /// </summary>
        Task<IReadOnlyList<T>> LayDanhSachAsync(Expression<Func<T, bool>> predicate, string[] includeStrings);

        /// <summary>
        /// Thêm mới một bản ghi
        /// </summary>
        Task<T> ThemAsync(T entity);

        /// <summary>
        /// Thêm mới hàng loạt bản ghi
        /// </summary>
        Task ThemNhieuAsync(IEnumerable<T> entities);

        /// <summary>
        /// Đánh dấu cập nhật bản ghi
        /// </summary>
        Task CapNhatAsync(T entity);

        /// <summary>
        /// Xóa vĩnh viễn bản ghi khỏi CSDL
        /// </summary>
        Task XoaAsync(T entity);

        /// <summary>
        /// Xóa mềm bản ghi (đánh dấu DaXoa = true)
        /// </summary>
        Task XoaMemAsync(T entity);

        /// <summary>
        /// Đếm số lượng bản ghi thỏa mãn điều kiện
        /// </summary>
        Task<int> DemAsync(Expression<Func<T, bool>>? predicate = null);

        /// <summary>
        /// Lấy dữ liệu phân trang kèm điều kiện lọc và nạp bảng liên quan
        /// </summary>
        Task<(IReadOnlyList<T> DanhSach, int TongSoDong)> LayPhanTrangAsync(
            Expression<Func<T, bool>> predicate,
            int trang,
            int soLuong,
            Func<IQueryable<T>, IOrderedQueryable<T>>? sapXep = null,
            params Expression<Func<T, object>>[] includes);

        #region Aliases tương thích ngược (100% không làm gãy code cũ)
        Task<T?> GetByIdAsync(Guid id) => LayTheoIdAsync(id);
        Task<IReadOnlyList<T>> GetAllAsync() => LayTatCaAsync();
        Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate, params Expression<Func<T, object>>[] includes) => LayDanhSachAsync(predicate, includes);
        Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate, string[] includeStrings) => LayDanhSachAsync(predicate, includeStrings);
        Task<T> AddAsync(T entity) => ThemAsync(entity);
        Task AddRangeAsync(IEnumerable<T> entities) => ThemNhieuAsync(entities);
        Task UpdateAsync(T entity) => CapNhatAsync(entity);
        Task DeleteAsync(T entity) => XoaAsync(entity);
        Task SoftDeleteAsync(T entity) => XoaMemAsync(entity);
        Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null) => DemAsync(predicate);
        #endregion
    }

    /// <summary>
    /// Alias tương thích ngược cho IKhoLuuTrungBinh
    /// </summary>
    public interface IKhoLuuTrungBinh<T> : IKhoLuuChung<T> where T : ThucTheCoSo { }
}
