using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Entities;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IDuAnRepository.
/// </summary>
namespace HRM.Application.Interfaces.Repositories;

public interface IDuAnRepository : IKhoLuuChung<DuAn>
{
    Task<DuAn?> LayChiTietKemThanhVienAsync(Guid duAnId);
    Task<List<DuAn>> LayDanhSachDuAnCuaNhanVienAsync(Guid nhanVienId);
}

