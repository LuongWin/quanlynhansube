using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Entities;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IThongBaoRepository.
/// </summary>
namespace HRM.Application.Interfaces.Repositories;

public interface IThongBaoRepository : IKhoLuuChung<ThongBao>
{
    Task<List<ThongBao>> LayDanhSachThongBaoChoNhanVienAsync(Guid nhanVienId, int pageIndex = 1, int pageSize = 20);
    Task<int> DemThongBaoChuaDocAsync(Guid nhanVienId);
}

