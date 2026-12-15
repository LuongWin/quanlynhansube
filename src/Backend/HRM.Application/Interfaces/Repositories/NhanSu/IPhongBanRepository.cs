using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Entities;

namespace HRM.Application.Interfaces.Repositories;

public interface IPhongBanRepository : IKhoLuuChung<PhongBan>
{
    Task<PhongBan?> LayChiTietTheoIdAsync(Guid id);
    Task<List<PhongBan>> LayDanhSachKemTruongPhongAsync();
}

