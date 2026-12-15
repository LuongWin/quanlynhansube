using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Entities;

namespace HRM.Application.Interfaces.Repositories;

public interface IGiaoViecRepository : IKhoLuuChung<GiaoViec>
{
    Task<List<GiaoViec>> LayDanhSachTheoDuAnAsync(Guid duAnId);
    Task<List<GiaoViec>> LayDanhSachTheoNhanVienAsync(Guid nhanVienId);
}

