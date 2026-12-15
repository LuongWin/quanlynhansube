using Microsoft.EntityFrameworkCore;

namespace ThongBao.Api.HaTang.Repositories;

public sealed partial class ThongBaoRepository
{
    public Task<Mien.ThongBao?> LayDeKiemTraQuyenTepAsync(Guid id, CancellationToken huy) =>
        duLieu.ThongBao.AsNoTracking().SingleOrDefaultAsync(t => t.Id == id, huy);

    public Task<bool> CoNguoiNhanThongBaoAsync(Guid thongBaoId, Guid nhanVienId, CancellationToken huy) =>
        duLieu.ThongBaoNguoiNhan.AnyAsync(n => n.ThongBaoId == thongBaoId && n.NhanVienId == nhanVienId, huy);
}
