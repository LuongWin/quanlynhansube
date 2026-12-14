using System.ComponentModel.DataAnnotations;

namespace NghiPhep.Api.Mien;

/// <summary>Tiến trình bền của mỗi thay đổi đơn; chỉ hoàn tất sau xác nhận từ database Thông báo.</summary>
public sealed class TienTrinhThongBaoDonTu
{
    public Guid MaSuKien { get; set; }
    public Guid DonTuId { get; set; }
    public string HanhDong { get; set; } = "";
    public string TrangThai { get; set; } = "PENDING";
    public string NoiDungSuKien { get; set; } = "";
    public DateTime NgayTao { get; set; }
    public DateTime LanGuiCuoi { get; set; }
    public int SoLanGui { get; set; } = 1;
    public Guid? ThongBaoId { get; set; }
    public DateTime? ThoiDiemDaLuu { get; set; }
    public DateTime? NgayHoanTat { get; set; }
    [Timestamp] public byte[] PhienBan { get; set; } = [];
}
