using HRM.Domain.Enums;
using NhanSuMoi.HopDong;

namespace HRM.Domain.Entities;

public class PhamViVaiTroQuyenDuAn
{
    public Guid VaiTroId { get; set; }
    public Guid ChucNangId { get; set; }
    public HoatDong HoatDong { get; set; }
    public PhamViQuyenDuAn PhamVi { get; set; }
    public VaiTro_Quyen? VaiTroQuyen { get; set; }
}
