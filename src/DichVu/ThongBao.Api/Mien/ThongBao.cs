namespace ThongBao.Api.Mien;

/// <summary>Nội dung và người gửi snapshot, không tham chiếu DB Nhân sự/Dự án.</summary>
public sealed class ThongBao
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TieuDe { get; set; } = "";
    public string NoiDung { get; set; } = "";
    public Guid? NguoiGuiId { get; set; }
    public string TenNguoiGui { get; set; } = "Hệ thống";
    public int LoaiThongBao { get; set; } = 1;
    public Guid? DuAnId { get; set; }
    public Guid? PhongBanId { get; set; }
    public Guid? TaiNguyenId { get; set; }
    public string Nguon { get; set; } = "ThuCong";
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public string? MaYeuCau { get; set; }
    public string DauVanTay { get; set; } = "";
    public List<ThongBaoNguoiNhan> NguoiNhan { get; set; } = [];
    public List<PhamViThongBao> PhamVi { get; set; } = [];
}

/// <summary>Hộp thư từng nhân viên, trạng thái đã đọc chỉ thuộc người nhận.</summary>
public sealed class ThongBaoNguoiNhan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ThongBaoId { get; set; }
    public ThongBao ThongBao { get; set; } = null!;
    public Guid NhanVienId { get; set; }
    public bool DaDoc { get; set; }
    public DateTime? NgayDoc { get; set; }
}

/// <summary>Lưu đầy đủ phạm vi khi gửi một tin đến nhiều phòng ban hoặc dự án.</summary>
public sealed class PhamViThongBao
{
    public Guid ThongBaoId { get; set; }
    public int LoaiDoiTuong { get; set; }
    public Guid DoiTuongId { get; set; }
}

/// <summary>Dấu đã xử lý theo mã sự kiện nghiệp vụ, giữ chống trùng cả khi MessageId thay đổi.</summary>
public sealed class SuKienDaXuLy
{
    public Guid MaSuKien { get; set; }
    public string Nguon { get; set; } = "";
    public Guid ThongBaoId { get; set; }
    public DateTime ThoiDiem { get; set; } = DateTime.UtcNow;
}
