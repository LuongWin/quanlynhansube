using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using HRM.Application.Interfaces;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRM.Infrastructure.Repositories;

public class KhoLuuChung<T> : IKhoLuuChung<T>, IKhoLuuTrungBinh<T> where T : ThucTheCoSo
{
    protected readonly ApplicationDbContext _dbContext;

    public KhoLuuChung(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<T?> LayTheoIdAsync(Guid id)
    {
        // .FindAsync: Tận dụng Cache cấp 1 (ChangeTracker) của EF Core trước khi truy vấn SQL
        return await _dbContext.Set<T>().FindAsync(id);
    }

    public async Task<IReadOnlyList<T>> LayTatCaAsync()
    {
        // .ToListAsync: Sinh SQL SELECT * FROM [Table] và trả về danh sách
        return await _dbContext.Set<T>().ToListAsync();
    }

    public async Task<IReadOnlyList<T>> LayDanhSachAsync(Expression<Func<T, bool>> predicate, params Expression<Func<T, object>>[] includes)
    {
        var query = _dbContext.Set<T>().AsQueryable();
        
        // Lặp qua từng bảng liên kết để JOIN tự động (Eager Loading)
        if (includes != null)
        {
            foreach (var include in includes)
            {
                query = query.Include(include);
            }
        }
        
        // Áp dụng điều kiện lọc WHERE và thực thi SQL
        return await query.Where(predicate).ToListAsync();
    }

    public async Task<IReadOnlyList<T>> LayDanhSachAsync(Expression<Func<T, bool>> predicate, string[] includeStrings)
    {
        var query = _dbContext.Set<T>().AsQueryable();
        if (includeStrings != null)
        {
            foreach (var includeStr in includeStrings)
            {
                query = query.Include(includeStr);
            }
        }
        return await query.Where(predicate).ToListAsync();
    }

    public async Task<T> ThemAsync(T entity)
    {
        await _dbContext.Set<T>().AddAsync(entity);
        await _dbContext.SaveChangesAsync();
        return entity;
    }

    public async Task ThemNhieuAsync(IEnumerable<T> entities)
    {
        await _dbContext.Set<T>().AddRangeAsync(entities);
    }

    public Task CapNhatAsync(T entity)
    {
        _dbContext.Entry(entity).State = EntityState.Modified;
        return Task.CompletedTask;
    }

    public Task XoaAsync(T entity)
    {
        _dbContext.Set<T>().Remove(entity);
        return Task.CompletedTask;
    }

    public Task XoaMemAsync(T entity)
    {
        entity.DaXoa = true;
        _dbContext.Entry(entity).State = EntityState.Modified;
        return Task.CompletedTask;
    }

    public async Task<(IReadOnlyList<T> DanhSach, int TongSoDong)> LayPhanTrangAsync(
        Expression<Func<T, bool>> predicate,
        int trang,
        int soLuong,
        Func<IQueryable<T>, IOrderedQueryable<T>>? sapXep = null,
        params Expression<Func<T, object>>[] includes)
    {
        var query = _dbContext.Set<T>().AsQueryable();

        // Nạp trước các bảng liên kết
        if (includes != null)
        {
            foreach (var include in includes)
            {
                query = query.Include(include);
            }
        }

        // Áp dụng bộ lọc WHERE
        query = query.Where(predicate);

        // Đếm tổng số bản ghi thỏa mãn điều kiện (cho Frontend vẽ số trang)
        var tongSoDong = await query.CountAsync();

        // Áp dụng hàm sắp xếp (nếu có)
        if (sapXep != null)
        {
            query = sapXep(query);
        }

        // Phân trang SQL: Bỏ qua các trang trước (.Skip) và lấy số lượng dòng của trang hiện tại (.Take)
        var danhSach = await query
            .Skip((trang - 1) * soLuong)
            .Take(soLuong)
            .ToListAsync();

        return (danhSach, tongSoDong);
    }

    public async Task<int> DemAsync(Expression<Func<T, bool>>? predicate = null)
    {
        if (predicate == null)
        {
            return await _dbContext.Set<T>().CountAsync();
        }
        return await _dbContext.Set<T>().CountAsync(predicate);
    }

    #region Aliases tương thích ngược
    public Task<T?> GetByIdAsync(Guid id) => LayTheoIdAsync(id);
    public Task<IReadOnlyList<T>> GetAllAsync() => LayTatCaAsync();
    public Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate, params Expression<Func<T, object>>[] includes) => LayDanhSachAsync(predicate, includes);
    public Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate, string[] includeStrings) => LayDanhSachAsync(predicate, includeStrings);
    public Task<T> AddAsync(T entity) => ThemAsync(entity);
    public Task AddRangeAsync(IEnumerable<T> entities) => ThemNhieuAsync(entities);
    public Task UpdateAsync(T entity) => CapNhatAsync(entity);
    public Task DeleteAsync(T entity) => XoaAsync(entity);
    public Task SoftDeleteAsync(T entity) => XoaMemAsync(entity);
    public Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null) => DemAsync(predicate);
    #endregion
}

public class KhoLuuTrungBinh<T> : KhoLuuChung<T> where T : ThucTheCoSo
{
    public KhoLuuTrungBinh(ApplicationDbContext dbContext) : base(dbContext) { }
}


