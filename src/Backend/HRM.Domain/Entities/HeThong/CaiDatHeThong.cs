using System;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho CaiDatHeThong.
/// </summary>
namespace HRM.Domain.Entities
{
    public class CaiDatHeThong : ThucTheCoSo
    {
        public string NhomCaiDat { get; set; } = string.Empty;
        public string MaCaiDat { get; set; } = string.Empty;
        public string GiaTri { get; set; } = string.Empty;
        public bool LaBaoMat { get; set; } = false;
        public string? MoTa { get; set; }
    }
}

