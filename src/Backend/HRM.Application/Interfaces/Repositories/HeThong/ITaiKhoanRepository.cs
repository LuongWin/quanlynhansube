using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Entities;

namespace HRM.Application.Interfaces.Repositories;

public interface ITaiKhoanRepository : IKhoLuuChung<TaiKhoan>
{
    Task<TaiKhoan?> LayTheoTenDangNhapKemVaiTroAsync(string tenDangNhap);
    Task<TaiKhoan?> LayTheoEmailKemVaiTroAsync(string email);
    Task<List<string>> LayDanhSachTenVaiTroAsync(Guid taiKhoanId);
}

