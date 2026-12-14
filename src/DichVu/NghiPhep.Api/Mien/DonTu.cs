using System.ComponentModel.DataAnnotations;
namespace NghiPhep.Api.Mien;

public enum LoaiDon { NghiPhep, NghiOm, NghiKhongLuong, CongTac, NghiCheDo, Khac }
public enum TrangThaiDon { ChoXetDuyet, DaDuyet, TuChoi, DaHuy }

/// <summary>Đơn và snapshot người nộp/người duyệt do service Nghỉ phép sở hữu; không có FK sang Nhân sự.</summary>
public sealed class DonTu
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid NhanVienId { get; set; }
    public Guid NguoiDuyetId { get; set; }
    public string TenNhanVien { get; set; } = "";
    public string MaNhanVien { get; set; } = "";
    public string TenPhongBan { get; set; } = "";
    public string? TenChucVu { get; set; }
    public bool LaQuanLy { get; set; }
    public string TenNguoiDuyet { get; set; } = "";
    public LoaiDon LoaiDon { get; set; }
    public DateTime TuNgay { get; set; }
    public DateTime DenNgay { get; set; }
    public string LyDo { get; set; } = "";
    public TrangThaiDon TrangThaiDon { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime? NgayDuyet { get; set; }
    public string? GhiChuCuaNguoiDuyet { get; set; }
    public string? MaYeuCau { get; set; }
    public string DauVanTay { get; set; } = "";
    [Timestamp] public byte[] PhienBan { get; set; } = [];
}

/// <summary>Lịch sử bất biến của việc nộp và xử lý đơn, lưu trong cùng transaction với đơn.</summary>
public sealed class LichSuDonTu
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DonTuId { get; set; }
    public Guid NguoiThucHienId { get; set; }
    public string HanhDong { get; set; } = "";
    public TrangThaiDon TrangThai { get; set; }
    public string? GhiChu { get; set; }
    public DateTime ThoiDiem { get; set; } = DateTime.UtcNow;
}
