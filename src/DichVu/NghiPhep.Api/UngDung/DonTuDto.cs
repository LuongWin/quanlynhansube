using System.ComponentModel.DataAnnotations;
using NghiPhep.Api.Mien;
namespace NghiPhep.Api.UngDung;

/// <summary>Dữ liệu nộp đơn; danh tính và người duyệt được xác định ở phía máy chủ.</summary>
public sealed record TaoDonTuRequest(LoaiDon LoaiDon, DateTime TuNgay, DateTime DenNgay,
    [Required, StringLength(500)] string LyDo);
/// <summary>Quyết định chỉ chấp nhận duyệt hoặc từ chối.</summary>
public sealed record DuyetDonTuRequest(TrangThaiDon TrangThai, [StringLength(1000)] string? GhiChu);
/// <summary>Phản hồi giữ định dạng tương thích FE hiện tại; tên hiển thị lấy từ snapshot lúc nộp.</summary>
public sealed record DonTuResponse(Guid Id, Guid NhanVienId, string TenNhanVien, string MaNhanVien,
    string TenPhongBan, string? TenChucVu, bool LaQuanLy, Guid NguoiDuyetId, string TenNguoiDuyet,
    string LoaiDon, DateTime TuNgay, DateTime DenNgay, double SoNgayNghi, string LyDo,
    string TrangThaiDon, DateTime? NgayDuyet, string? GhiChuCuaNguoiDuyet, DateTime NgayTao,
    string PhienBan);

/// <summary>Lỗi nghiệp vụ có mã HTTP ổn định.</summary>
public sealed class LoiNghiepVuException(int maHttp, string thongBao) : Exception(thongBao)
{
    public int MaHttp { get; } = maHttp;
}
