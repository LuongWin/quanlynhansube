using System.ComponentModel.DataAnnotations;
using System;

namespace HRM.Application.DTOs.PhongBan
{
    public sealed record DanhMucPhongBanResponse(Guid Id, string MaPhongBan, string TenPhongBan);
    public sealed record UngVienTruongPhongResponse(Guid Id, string MaNhanVien, string HoTen);

public class CapNhatPhongBanRequest
    {
        public string TenPhongBan { get; set; } = string.Empty;
        public string? MoTa { get; set; }

        // Phân biệt bỏ qua trường khi sửa thông tin với gửi null để bỏ phân công.
        private Guid? truongPhongId;
        public Guid? TruongPhongId
        {
            get => truongPhongId;
            set { truongPhongId = value; CoGuiTruongPhong = true; }
        }

        [System.Text.Json.Serialization.JsonIgnore]
        public bool CoGuiTruongPhong { get; private set; }
    }

public class GuiThongBaoPhongBanRequest
    {
        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        public string TieuDe { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nội dung không được để trống")]
        public string NoiDung { get; set; } = string.Empty;
    }

public class PhongBanResponse
    {
        public Guid Id { get; set; }
        public string MaPhongBan { get; set; } = string.Empty;
        public string TenPhongBan { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public Guid? TruongPhongId { get; set; }
        public string? TenTruongPhong { get; set; }
        public int SoLuongNhanVien { get; set; }
        public DateTime NgayTao { get; set; }
    }

public class TaoPhongBanRequest
    {
        public string MaPhongBan { get; set; } = string.Empty;
        public string TenPhongBan { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public Guid? TruongPhongId { get; set; }
    }

public class ThongBaoPhongBanDto
    {
        public Guid Id { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public DateTime ThoiGianTao { get; set; }

        public string TenNguoiGui { get; set; } = string.Empty;
        public string AnhDaiDien { get; set; } = string.Empty;
    }
}
