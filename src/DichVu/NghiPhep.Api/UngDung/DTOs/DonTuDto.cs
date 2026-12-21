using NghiPhep.Api.UngDung.Interfaces;
using System.ComponentModel.DataAnnotations;
using NghiPhep.Api.Mien;
namespace NghiPhep.Api.UngDung;

public sealed record TaoDonTuRequest(LoaiDon LoaiDon, DateTime TuNgay, DateTime DenNgay,
    [Required, StringLength(500)] string LyDo);
public sealed record DuyetDonTuRequest(TrangThaiDon TrangThai, [StringLength(1000)] string? GhiChu);
public sealed record TuChoiDonTuRequest([Required(ErrorMessage = "Vui lòng nhập lý do từ chối."), StringLength(1000)] string GhiChu);
public sealed record DonTuResponse(Guid Id, Guid NhanVienId, string TenNhanVien, string MaNhanVien,
    string TenPhongBan, string? TenChucVu, bool LaQuanLy, Guid NguoiDuyetId, string TenNguoiDuyet,
    string LoaiDon, DateTime TuNgay, DateTime DenNgay, double SoNgayNghi, string LyDo,
    string TrangThaiDon, DateTime? NgayDuyet, string? GhiChuCuaNguoiDuyet, DateTime NgayTao,
    string PhienBan);
public sealed record LichSuDonTuResponse(Guid Id, Guid DonTuId, Guid NguoiThucHienId,
    string TenNguoiThucHien, string HanhDong, string TrangThai, string? GhiChu, DateTime ThoiDiem);

public sealed class LoiNghiepVuException(int maHttp, string thongBao) : Exception(thongBao)
{
    public int MaHttp { get; } = maHttp;
}
