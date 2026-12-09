using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ VaiTroService.
/// </summary>
namespace HRM.Application.Services
{
    public class VaiTroService : IVaiTroService
    {
        private readonly IDonViCongViec _donViCongViec;

        public VaiTroService(IDonViCongViec donViCongViec)
        {
            _donViCongViec = donViCongViec;
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachVaiTroAsync
        /// </summary>
        public async Task<List<VaiTroDto>> LayDanhSachVaiTroAsync()
        {
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            var query = await vaiTroRepo.GetAllAsync();
            
            return query.Select(x => new VaiTroDto
            {
                Id = x.Id,
                TenVaiTro = x.TenVaiTro
            }).ToList();
        }
    }
}

