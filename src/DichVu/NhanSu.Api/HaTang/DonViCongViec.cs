using System;
using System.Collections;
using System.Threading.Tasks;
using HRM.Application.Interfaces;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;

namespace HRM.Infrastructure.Repositories
{
    /// <summary>
    /// Triển khai Đơn vị Công việc (Unit of Work)
    /// </summary>
    public class DonViCongViec : IDonViCongViec
    {
        private readonly ApplicationDbContext _dbContext;
        private Hashtable _repositories = new Hashtable();

        public DonViCongViec(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public async Task<int> LuuThayDoiAsync()
        {
            return await _dbContext.SaveChangesAsync();
        }

        public async Task<int> ThucThiSqlThoAsync(string sql, params object[] parameters)
        {
            return await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(_dbContext.Database, sql, parameters);
        }

        public IKhoLuuChung<T> LayKhoLuu<T>() where T : ThucTheCoSo
        {
            var type = typeof(T).Name;
            if (!_repositories.ContainsKey(type))
            {
                var repositoryType = typeof(KhoLuuChung<>);
                var repositoryInstance = Activator.CreateInstance(repositoryType.MakeGenericType(typeof(T)), _dbContext);
                _repositories.Add(type, repositoryInstance);
            }

            return (IKhoLuuChung<T>)_repositories[type]!;
        }

        public void Dispose()
        {
            _dbContext.Dispose();
        }

        public async Task BatDauGiaoDichAsync()
        {
            await _dbContext.Database.BeginTransactionAsync();
        }

        public async Task XacNhanGiaoDichAsync()
        {
            await _dbContext.Database.CommitTransactionAsync();
        }

        public async Task HuyGiaoDichAsync()
        {
            await _dbContext.Database.RollbackTransactionAsync();
        }
    }
}
