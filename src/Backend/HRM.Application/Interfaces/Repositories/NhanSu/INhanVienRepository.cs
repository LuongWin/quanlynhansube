using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Entities;

namespace HRM.Application.Interfaces.Repositories;

public interface INhanVienRepository : IKhoLuuChung<NhanVien>
{
    Task<NhanVien?> LayChiTietTheoIdAsync(Guid id);
    Task<List<NhanVien>> LayDanhSachTheoPhongBanAsync(Guid phongBanId);
    Task<bool> KiemTraTonTaiMaNhanVienAsync(string maNhanVien, Guid? boQuaId = null);
}

