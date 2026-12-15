namespace HRM.Domain.Entities;

public sealed class ChucNang : ThucTheCoSo
{
    public string MaChucNang { get; set; } = string.Empty;
    public string TenChucNang { get; set; } = string.Empty;
    public Guid? ChucNangChaId { get; set; }
    public string? DuongDan { get; set; }
    public string? BieuTuong { get; set; }
    public int ThuTu { get; set; }
    public ChucNang? ChucNangCha { get; set; }
}
