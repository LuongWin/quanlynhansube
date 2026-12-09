using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Entities;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IGiaoViecRepository.
/// </summary>
namespace HRM.Application.Interfaces.Repositories;

public interface IGiaoViecRepository : IKhoLuuChung<GiaoViec>
{
    Task<List<GiaoViec>> LayDanhSachTheoDuAnAsync(Guid duAnId);
    Task<List<GiaoViec>> LayDanhSachTheoNhanVienAsync(Guid nhanVienId);
}

