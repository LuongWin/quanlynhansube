using DuAn.Api.UngDung.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using DuAn.Api.Mien;
namespace DuAn.Api.UngDung;

public class TaoDuAnRequest
{
    [Required, MaxLength(250)] public string TenDuAn { get; set; } = "";
    [MaxLength(5000)] public string MoTa { get; set; } = "";
    public DateTime NgayBatDau { get; set; }
    public DateTime? NgayKetThucDuKien { get; set; }
    public TrangThaiDuAn TrangThaiDuAn { get; set; } = TrangThaiDuAn.KhoiTao;
    public LoaiDuAn LoaiDuAn { get; set; }
}
public sealed class CapNhatDuAnRequest : TaoDuAnRequest
{
    public DateTime? NgayKetThucThucTe { get; set; }
}
public sealed record ThemThanhVienRequest([Required, MinLength(1), MaxLength(200)] Guid[] NhanVienIds, VaiTroDuAn VaiTroDuAn);
public sealed record CapNhatVaiTroRequest(VaiTroDuAn VaiTroDuAn);
public sealed record TaoGiaoViecRequest(Guid NguoiNhanViecId, [Required, MaxLength(250)] string TieuDe,
    [MaxLength(5000)] string MoTa, DateTime NgayBatDau, DateTime NgayHanChot, MucDoUuTien MucDoUuTien);
public sealed record CapNhatTrangThaiRequest(
    [property: JsonConverter(typeof(JsonStringEnumConverter))] TrangThaiViec TrangThaiMoi,
    [MaxLength(100000)] string? BaoCaoKetQua);
public sealed record DuyetVaDongTaskRequest([Range(1, 5)] int DiemDanhGia, [MaxLength(2000)] string? NhanXet);
public sealed class LoiNghiepVuException(int maHttp, string thongBao) : Exception(thongBao)
{
    public int MaHttp { get; } = maHttp;
}
