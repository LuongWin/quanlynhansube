using System.Security.Claims;
using System.Text.RegularExpressions;
using HRM.Application.Services;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using HRM.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace KiemThu.PhanQuyen.MocA;

public abstract class CoSoKiemThu
{
    protected const string MIGRATION_CU = "20261214073716_KhoiTaoNhanSu";
    protected string ChuoiKetNoi = string.Empty;
    protected string TenDatabase = string.Empty;
    private string chuoiKetNoiGoc = string.Empty;
    private bool daTao;

    [SetUp]
    public async Task TaoDatabaseRiengAsync()
    {
        var chuoiGoc = Environment.GetEnvironmentVariable("KIEM_THU_SQL")
            ?? throw new InvalidOperationException("Chạy Scripts/KiemTraPhanQuyenMocA.ps1 để cấp kết nối SQL kiểm thử.");
        var cauHinh = new SqlConnectionStringBuilder(chuoiGoc)
        {
            InitialCatalog = "master", Pooling = false, ConnectTimeout = 10
        };
        chuoiKetNoiGoc = cauHinh.ConnectionString;
        TenDatabase = "KiemThuQuyenA_" + Guid.NewGuid().ToString("N");
        await using var ketNoi = new SqlConnection(chuoiKetNoiGoc);
        await ketNoi.OpenAsync();
        await using var lenh = new SqlCommand($"CREATE DATABASE [{TenDatabase}]", ketNoi);
        await lenh.ExecuteNonQueryAsync();
        daTao = true;
        cauHinh.InitialCatalog = TenDatabase;
        ChuoiKetNoi = cauHinh.ConnectionString;
    }

    [TearDown]
    public async Task DonDatabaseRiengAsync()
    {
        // Chỉ xóa database ngẫu nhiên do chính ca thử này tạo, không nhận tên DB từ tham số.
        if (!daTao || !Regex.IsMatch(TenDatabase, "^KiemThuQuyenA_[a-f0-9]{32}$")) return;
        await using var ketNoi = new SqlConnection(chuoiKetNoiGoc);
        await ketNoi.OpenAsync();
        await using var lenh = new SqlCommand(
            $"ALTER DATABASE [{TenDatabase}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{TenDatabase}];", ketNoi);
        await lenh.ExecuteNonQueryAsync();
    }

    protected ApplicationDbContext MoDuLieu() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseSqlServer(ChuoiKetNoi).Options);

    protected async Task KhoiTaoAsync()
    {
        await using var duLieu = MoDuLieu();
        await KhoiTaoDuLieu.SeedAsync(duLieu);
    }

    protected static PhanQuyenService TaoDichVu(ApplicationDbContext duLieu, Guid taiKhoanId,
        string vaiTroTrongToken = "USER", bool daDangNhap = true)
    {
        var danhTinh = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, taiKhoanId.ToString()),
            new Claim(ClaimTypes.Role, vaiTroTrongToken)
        }, daDangNhap ? "KiemThu" : null);
        var nguCanh = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(danhTinh) } };
        return new PhanQuyenService(duLieu, new CurrentUserService(nguCanh), NullLogger<PhanQuyenService>.Instance);
    }

    protected static async Task<TaiKhoan> TaoTaiKhoanAsync(ApplicationDbContext duLieu, params string[] maVaiTros)
    {
        var ma = Guid.NewGuid().ToString("N");
        var taiKhoan = new TaiKhoan { TenDangNhap = "thu_" + ma, Email = ma + "@example.invalid", MatKhauHash = "kiem-thu" };
        var vaiTros = await duLieu.VaiTro.Where(v => maVaiTros.Contains(v.MaVaiTro)).ToListAsync();
        foreach (var vaiTro in vaiTros)
            taiKhoan.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro { TaiKhoanId = taiKhoan.Id, VaiTroId = vaiTro.Id });
        duLieu.TaiKhoan.Add(taiKhoan);
        await duLieu.SaveChangesAsync();
        return taiKhoan;
    }

    protected static async Task<string> DocDuLieuCuAsync(ApplicationDbContext duLieu)
    {
        var ketQua = new List<string>();
        var truyVans = new[]
        {
            "SELECT (SELECT * FROM TaiKhoan ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]",
            "SELECT (SELECT * FROM NhanVien ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]",
            "SELECT (SELECT * FROM PhongBan ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]",
            "SELECT (SELECT * FROM ChucVu ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]",
            "SELECT (SELECT * FROM RefreshToken ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]",
            "SELECT (SELECT * FROM TaiKhoan_VaiTro ORDER BY TaiKhoanId, VaiTroId FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]"
        };
        foreach (var truyVan in truyVans)
        {
            var json = await duLieu.Database.SqlQueryRaw<string>(truyVan).SingleAsync();
            ketQua.Add(json);
        }
        return string.Join('\n', ketQua);
    }
}
