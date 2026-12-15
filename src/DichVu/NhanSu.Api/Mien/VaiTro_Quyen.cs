using HRM.Domain.Enums;

namespace HRM.Domain.Entities;

public sealed class VaiTro_Quyen
{
    public Guid VaiTroId { get; set; }
    public Guid ChucNangId { get; set; }
    public HoatDong HoatDong { get; set; }
    public VaiTro VaiTro { get; set; } = null!;
    public ChucNang ChucNang { get; set; } = null!;
}
