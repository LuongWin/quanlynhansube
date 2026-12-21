using System.Linq.Expressions;
using System.Reflection;
using HRM.Api.Middleware;
using HRM.Application.Constants;
using HRM.Application.DTOs.XacThuc;
using HRM.Application.Exceptions;
using HRM.Application.Interfaces;
using HRM.Application.Services;
using HRM.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace KiemThu.XacThucVaNghiPhep;

[TestFixture]
public class XacThucDangKyKiemThu
{
    [Test]
    public async Task DangKyThanhCongBamMatKhauVaGanVaiTroUser()
    {
        var danhSachTaiKhoan = new List<TaiKhoan>();
        var vaiTroUser = new VaiTro
        {
            Id = Guid.NewGuid(),
            MaVaiTro = HangSoVaiTro.USER,
            TenVaiTro = "Nhân viên"
        };

        var uow = new DonViGia(danhSachTaiKhoan, [vaiTroUser]);
        var service = new XacThucService(uow, new ConfigurationBuilder().Build(), null!, null!, null!, null!);

        var kq = await service.DangKyAsync(new DangKyRequest
        {
            TenDangNhap = "nguyenvana",
            Email = "NVA@CongTy.VN",
            MatKhau = "MatKhau@123",
            XacNhanMatKhau = "MatKhau@123"
        });

        Assert.That(kq.VaiTro, Is.EqualTo(HangSoVaiTro.USER));
        Assert.That(kq.Email, Is.EqualTo("nva@congty.vn"));
        Assert.That(danhSachTaiKhoan.Count, Is.EqualTo(1));
        Assert.That(danhSachTaiKhoan[0].LaAdminGoc, Is.False);
        Assert.That(BCrypt.Net.BCrypt.Verify("MatKhau@123", danhSachTaiKhoan[0].MatKhauHash), Is.True);
    }

    [Test]
    public void DangKyTrungTenDangNhapHoacEmailTra409()
    {
        var daCo = new TaiKhoan
        {
            Id = Guid.NewGuid(),
            TenDangNhap = "nguyenvana",
            Email = "nva@congty.vn",
            MatKhauHash = "hash"
        };
        var uow = new DonViGia([daCo], []);
        var service = new XacThucService(uow, new ConfigurationBuilder().Build(), null!, null!, null!, null!);

        var loi = Assert.ThrowsAsync<LoiNghiepVuException>(() => service.DangKyAsync(new DangKyRequest
        {
            TenDangNhap = "nguyenvana",
            Email = "khac@congty.vn",
            MatKhau = "MatKhau@123",
            XacNhanMatKhau = "MatKhau@123"
        }));
        Assert.That(loi!.MaHttp, Is.EqualTo(409));
    }

    [Test]
    public async Task ChanTokenMiddlewareTra401KhiTokenBiThuHoi()
    {
        var cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        var token = "token-bi-thu-hoi";
        var bam = Convert.ToBase64String(
            System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
        await cache.SetStringAsync($"blacklist_{bam}", "1");

        var middleware = new ChanTokenMiddleware(_ => throw new AssertionException("Không được cho đi tiếp."));
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Request.Path = "/api/don-tu/cua-toi";
        context.Request.Headers.Authorization = $"Bearer {token}";

        await middleware.Invoke(context, cache);

        Assert.That(context.Response.StatusCode, Is.EqualTo(401));
    }

    private sealed class DonViGia(List<TaiKhoan> taiKhoans, List<VaiTro> vaiTros) : IDonViCongViec
    {
        public IKhoLuuChung<T> LayKhoLuu<T>() where T : ThucTheCoSo
        {
            if (typeof(T) == typeof(TaiKhoan))
                return (IKhoLuuChung<T>)(object)new KhoGia<TaiKhoan>(taiKhoans);
            if (typeof(T) == typeof(VaiTro))
                return (IKhoLuuChung<T>)(object)new KhoGia<VaiTro>(vaiTros);
            throw new NotSupportedException(typeof(T).Name);
        }

        public Task<int> LuuThayDoiAsync() => Task.FromResult(1);
        public Task<int> ThucThiSqlThoAsync(string sql, params object[] parameters) => Task.FromResult(1);
        public Task BatDauGiaoDichAsync() => Task.CompletedTask;
        public Task XacNhanGiaoDichAsync() => Task.CompletedTask;
        public Task HuyGiaoDichAsync() => Task.CompletedTask;
        public void Dispose() { }
    }

    private sealed class KhoGia<T>(List<T> data) : IKhoLuuChung<T> where T : ThucTheCoSo
    {
        public Task<IReadOnlyList<T>> GetAllAsync() => Task.FromResult<IReadOnlyList<T>>(data.ToArray());
        public Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate) =>
            Task.FromResult<IReadOnlyList<T>>(data.Where(predicate.Compile()).ToArray());
        public Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate, params Expression<Func<T, object>>[] includes) =>
            GetAsync(predicate);
        public Task<T?> GetByIdAsync(Guid id) => Task.FromResult(data.FirstOrDefault(x => x.Id == id));
        public Task<T> AddAsync(T entity) { data.Add(entity); return Task.FromResult(entity); }
        public Task UpdateAsync(T entity) => Task.CompletedTask;
        public Task DeleteAsync(T entity) { data.Remove(entity); return Task.CompletedTask; }
        public IQueryable<T> AsQueryable() => data.AsQueryable();
    }
}
