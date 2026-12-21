using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HRM.Application.Interfaces.Services
{
    public class VaiTroDto
    {
        public Guid Id { get; set; }
        public string MaVaiTro { get; set; } = string.Empty;
        public string TenVaiTro { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
    }

    public interface IVaiTroService
    {
        Task<List<VaiTroDto>> LayDanhSachVaiTroAsync();
    }
}
