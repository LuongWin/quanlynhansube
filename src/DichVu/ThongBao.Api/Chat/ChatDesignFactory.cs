using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ThongBao.Api.Chat;

public sealed class ChatDesignFactory : IDesignTimeDbContextFactory<DuLieuDichVu>
{
    public DuLieuDichVu CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<DuLieuDichVu>()
        .UseSqlServer("Server=localhost;Database=ChiSinhMigrationThongBao;Integrated Security=true;TrustServerCertificate=true").Options);
}
