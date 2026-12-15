using ThongBao.Api.UngDung;
using ThongBao.Api.Mien;
using NhanSuMoi.HopDong;
namespace ThongBao.Api.UngDung.Interfaces;
public interface ILuuThongBaoSuKien
{
    Task<Guid> LuuAsync(Guid maSuKien, int phienBan, DateTime thoiDiem, string nguon, Guid taiNguyenId, Guid? duAnId, Guid[] nguoiNhanIds, string tieuDe, string noiDung, CancellationToken huy);
}
