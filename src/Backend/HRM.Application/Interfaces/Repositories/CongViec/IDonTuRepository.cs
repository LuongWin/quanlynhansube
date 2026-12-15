using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Entities;

namespace HRM.Application.Interfaces.Repositories;

public interface IDonTuRepository : IKhoLuuChung<DonTu>
{
    Task<List<DonTu>> LayDanhSachChoDuyetCuaQuanLyAsync(Guid quanLyId);
    Task<List<DonTu>> LayLichSuDonTuCuaNhanVienAsync(Guid nhanVienId);
}

