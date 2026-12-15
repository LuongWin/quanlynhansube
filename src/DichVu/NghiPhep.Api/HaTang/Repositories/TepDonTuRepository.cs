using Microsoft.EntityFrameworkCore;
using NghiPhep.Api.Mien;

namespace NghiPhep.Api.HaTang.Repositories;

public sealed partial class DonTuRepository
{
    public Task<DonTu?> LayDeKiemTraQuyenTepAsync(Guid id, CancellationToken huy) =>
        duLieu.DonTu.AsNoTracking().SingleOrDefaultAsync(d => d.Id == id, huy);
}
