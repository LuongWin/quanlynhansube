using System;
using System.Threading.Tasks;
using HRM.Domain.Entities;

namespace HRM.Application.Interfaces
{
    public interface IDonViCongViec : IDisposable
    {
        IKhoLuuChung<T> LayKhoLuu<T>() where T : ThucTheCoSo;

        Task<int> LuuThayDoiAsync();

        Task<int> ThucThiSqlThoAsync(string sql, params object[] parameters);

        Task BatDauGiaoDichAsync();

        Task XacNhanGiaoDichAsync();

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
