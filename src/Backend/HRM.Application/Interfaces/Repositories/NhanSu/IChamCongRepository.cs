using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Entities;

namespace HRM.Application.Interfaces.Repositories;

public interface IChamCongRepository : IKhoLuuChung<ChamCong>
{
    Task<List<ChamCong>> LayLichSuChamCongTheoThangAsync(Guid nhanVienId, int thang, int nam);
}

