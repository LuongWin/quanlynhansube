using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IVaiTroService.
/// </summary>
namespace HRM.Application.Interfaces.Services
{
    public class VaiTroDto
    {
        public Guid Id { get; set; }
        public string TenVaiTro { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
    }

    public interface IVaiTroService
    {
        Task<List<VaiTroDto>> LayDanhSachVaiTroAsync();
    }
}

