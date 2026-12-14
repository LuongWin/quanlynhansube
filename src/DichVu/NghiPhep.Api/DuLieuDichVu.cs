using Microsoft.EntityFrameworkCore;
namespace NghiPhep.Api;
/// <summary>DbContext riêng của service; nghiệp vụ được bổ sung trong đợt chuyển tiếp theo.</summary>
public class DuLieuDichVu : DbContext
{
    public DuLieuDichVu(DbContextOptions<DuLieuDichVu> cauHinh) : base(cauHinh) { }
}
