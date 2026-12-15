using ThongBao.Api.Mien;
namespace ThongBao.Api.UngDung.Interfaces;

public interface IThongBaoRepository
{
    Task<Mien.ThongBao?> LayDeKiemTraQuyenTepAsync(Guid id, CancellationToken huy);
    Task<bool> CoNguoiNhanThongBaoAsync(Guid thongBaoId, Guid nhanVienId, CancellationToken huy);
    Task<Mien.ThongBao?> LayTheoYeuCauAsync(Guid nguoiGuiId, string maYeuCau, CancellationToken huy);
    Task<Mien.ThongBao?> LayAsync(Guid id, CancellationToken huy);
    Task<SuKienDaXuLy?> LayDauSuKienAsync(Guid maSuKien, CancellationToken huy);
    Task<(ThongBaoNguoiNhan[] DanhSach, int Tong)> LayHopThuAsync(Guid nhanVienId, int trang, int soLuong, CancellationToken huy);
    Task<(Mien.ThongBao[] DanhSach, int Tong)> LayTheoBoLocAsync(Guid nhanVienId, Guid? duAnId, Guid? phongBanId, int trang, int soLuong, CancellationToken huy);
    Task<(ThongBaoDaGuiResponse[] DanhSach, int Tong)> LayLichSuGuiAsync(Guid nhanVienId, int trang, int soLuong, CancellationToken huy);
    Task<int> DemChuaDocAsync(Guid nhanVienId, CancellationToken huy);
    Task<bool> CoHopThuAsync(Guid id, Guid nhanVienId, CancellationToken huy);
    Task<int> DanhDauAsync(Guid? id, Guid nhanVienId, DateTime ngayDoc, CancellationToken huy);
    Task<Guid[]> LayNguoiNhanAsync(Guid thongBaoId, CancellationToken huy);
    void Them(Mien.ThongBao thongBao);
    void ThemDauSuKien(SuKienDaXuLy suKien);
}
