using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using HRM.Domain.Entities;

namespace HRM.Application.Interfaces
{
    public interface IKhoLuuChung<T> where T : ThucTheCoSo
    {
        Task<T?> LayTheoIdAsync(Guid id);

        Task<IReadOnlyList<T>> LayTatCaAsync();

        Task<IReadOnlyList<T>> LayDanhSachAsync(Expression<Func<T, bool>> predicate, params Expression<Func<T, object>>[] includes);

        Task<IReadOnlyList<T>> LayDanhSachAsync(Expression<Func<T, bool>> predicate, string[] includeStrings);

        Task<T> ThemAsync(T entity);

        Task ThemNhieuAsync(IEnumerable<T> entities);

        Task CapNhatAsync(T entity);

        Task XoaAsync(T entity);

        Task XoaMemAsync(T entity);

        Task<int> DemAsync(Expression<Func<T, bool>>? predicate = null);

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

    public interface IKhoLuuTrungBinh<T> : IKhoLuuChung<T> where T : ThucTheCoSo { }
}
