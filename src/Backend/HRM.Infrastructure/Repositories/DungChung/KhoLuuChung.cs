using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using HRM.Application.Interfaces;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Nhiệm vụ: Thực thi các câu lệnh truy vấn CSDL cho KhoLuuChung.
/// </summary>
namespace HRM.Infrastructure.Repositories;

/// <summary>
/// Triển khai Generic Repository dùng chung cho toàn bộ các thực thể CSDL kế thừa từ ThucTheCoSo
/// </summary>
public class KhoLuuChung<T> : IKhoLuuChung<T>, IKhoLuuTrungBinh<T> where T : ThucTheCoSo
{
    protected readonly ApplicationDbContext _dbContext;

    public KhoLuuChung(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// Tìm bản ghi theo Khóa chính (Primary Key Id)
    /// </summary>
    public async Task<T?> LayTheoIdAsync(Guid id)
    {
        // .FindAsync: Tận dụng Cache cấp 1 (ChangeTracker) của EF Core trước khi truy vấn SQL
        return await _dbContext.Set<T>().FindAsync(id);
    }

    /// <summary>
    /// Lấy toàn bộ danh sách bản ghi trong bảng
    /// </summary>
    public async Task<IReadOnlyList<T>> LayTatCaAsync()
    {
        // .ToListAsync: Sinh SQL SELECT * FROM [Table] và trả về danh sách
        return await _dbContext.Set<T>().ToListAsync();
    }

    /// <summary>
    /// Lấy danh sách bản ghi theo điều kiện lọc (Predicate) kèm danh sách bảng liên kết (Includes Expression)
    /// </summary>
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

    /// <summary>
    /// Lấy danh sách bản ghi theo điều kiện lọc kèm chuỗi tên bảng liên kết (Include Strings)
    /// </summary>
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

    /// <summary>
    /// Thêm mới 1 bản ghi vào CSDL
    /// </summary>
    public async Task<T> ThemAsync(T entity)
    {
        await _dbContext.Set<T>().AddAsync(entity);
        await _dbContext.SaveChangesAsync();
        return entity;
    }

    /// <summary>
    /// Thêm mới nhiều bản ghi cùng một lúc (Batch Insert)
    /// </summary>
    public async Task ThemNhieuAsync(IEnumerable<T> entities)
    {
        await _dbContext.Set<T>().AddRangeAsync(entities);
    }

    /// <summary>
    /// Đánh dấu bản ghi đã chỉnh sửa để chuẩn bị lưu vào CSDL
    /// </summary>
    public Task CapNhatAsync(T entity)
    {
        _dbContext.Entry(entity).State = EntityState.Modified;
        return Task.CompletedTask;
    }

    /// <summary>
    /// Xóa cứng (Hard Delete) bản ghi vĩnh viễn khỏi CSDL
    /// </summary>
    public Task XoaAsync(T entity)
    {
        _dbContext.Set<T>().Remove(entity);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Xóa mềm (Soft Delete) - Chỉ đánh dấu cờ DaXoa = true mà không làm mất dữ liệu lịch sử
    /// </summary>
    public Task XoaMemAsync(T entity)
    {
        entity.DaXoa = true;
        _dbContext.Entry(entity).State = EntityState.Modified;
        return Task.CompletedTask;
    }

    /// <summary>
    /// Lấy dữ liệu phân trang nâng cao (Pagination) kèm tính tổng số dòng để hiển thị trang 1, 2, 3...
    /// </summary>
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

    /// <summary>
    /// Đếm tổng số lượng bản ghi thỏa mãn điều kiện
    /// </summary>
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
    /// <summary>
    /// Thực thi phương thức: AddRangeAsync
    /// </summary>
    public Task AddRangeAsync(IEnumerable<T> entities) => ThemNhieuAsync(entities);
    /// <summary>
    /// Thực thi phương thức: UpdateAsync
    /// </summary>
    public Task UpdateAsync(T entity) => CapNhatAsync(entity);
    /// <summary>
    /// Thực thi phương thức: DeleteAsync
    /// </summary>
    public Task DeleteAsync(T entity) => XoaAsync(entity);
    /// <summary>
    /// Thực thi phương thức: SoftDeleteAsync
    /// </summary>
    public Task SoftDeleteAsync(T entity) => XoaMemAsync(entity);
    public Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null) => DemAsync(predicate);
    #endregion
}

/// <summary>
/// Alias tương thích ngược cho KhoLuuTrungBinh
/// </summary>
public class KhoLuuTrungBinh<T> : KhoLuuChung<T> where T : ThucTheCoSo
{
    public KhoLuuTrungBinh(ApplicationDbContext dbContext) : base(dbContext) { }
}


