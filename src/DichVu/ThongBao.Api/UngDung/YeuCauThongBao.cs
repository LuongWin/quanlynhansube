using System.ComponentModel.DataAnnotations;
namespace ThongBao.Api.UngDung;

public sealed record GuiThongBaoRequest([Required, MaxLength(250)] string TieuDe,
    [Required, MaxLength(10000)] string NoiDung, [Range(1, 4)] int LoaiDoiTuong,
    [Required, MaxLength(200)] Guid[] DoiTuongIds);
public sealed class LoiNghiepVuException(int maHttp, string thongBao) : Exception(thongBao)
{
    public int MaHttp { get; } = maHttp;
}
/// <summary>Sự kiện hiển thị riêng của Thông báo; chỉ phát sau khi hộp thư đã commit qua outbox.</summary>
public sealed record ThongBaoDaLuuEvent(Guid ThongBaoId);
