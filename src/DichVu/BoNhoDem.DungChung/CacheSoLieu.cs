using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace BoNhoDem.DungChung;

// Chỉ dành cho số liệu hiển thị, không dùng cho xác thực hoặc quyết định nghiệp vụ.
public sealed class CacheSoLieu(IDistributedCache cache, ILogger<CacheSoLieu> logger)
{
    public static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);
    private static string KhoaPhienBan(string nhom) => $"solieu:v1:{nhom}:version";

    public async Task VoHieuNhieuAsync(IEnumerable<string> nhom, CancellationToken huy)
    {
        foreach (var lo in nhom.Distinct().Chunk(64))
            await Task.WhenAll(lo.Select(n => VoHieuAsync(n, huy)));
    }

    private async Task<T?> ThuCacheAsync<T>(Func<Task<T>> thaoTac, CancellationToken huy)
    {
        huy.ThrowIfCancellationRequested();
        try { return await thaoTac().WaitAsync(TimeSpan.FromMilliseconds(500), huy); }
        catch (OperationCanceledException) when (huy.IsCancellationRequested) { throw; }
        catch (Exception loi)
        {
            logger.LogWarning(loi, "Cache số liệu không khả dụng; dùng dữ liệu SQL.");
            return default;
        }
    }

    public async Task VoHieuAsync(string nhom, CancellationToken huy)
    {
        // Đổi phiên bản thay vì xóa: truy vấn đang chạy không thể ghi lại cache phiên bản mới.
        await ThuCacheAsync(async () =>
        {
            await cache.SetStringAsync(KhoaPhienBan(nhom), Guid.NewGuid().ToString("N"),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1) }, huy);
            return true;
        }, huy);
    }

    public async Task<T> LayAsync<T>(string nhom, string id, Func<Task<T>> docSql, CancellationToken huy)
    {
        var ds = await LayNhieuAsync(nhom, new[] { id }, async _ =>
            new Dictionary<string, T> { [id] = await docSql() }, huy);
        return ds[id];
    }

    public async Task<Dictionary<string, T>> LayNhieuAsync<T>(string nhom, string[] ids,
        Func<string[], Task<Dictionary<string, T>>> docSql, CancellationToken huy)
    {
        ids = ids.Distinct().ToArray();
        if (ids.Length == 0) return new();
        // Lỗi đọc version thì bỏ cache hoàn toàn cho request này.
        var version = await ThuCacheAsync(async () =>
            await cache.GetStringAsync(KhoaPhienBan(nhom), huy) ?? "0", huy);
        if (version == null) return await docSql(ids);
        string Khoa(string id) => $"solieu:v1:{nhom}:{version}:{id}";
        var ketQua = new Dictionary<string, T>();
        var daDoc = await Task.WhenAll(ids.Select(async id =>
        {
            var json = await ThuCacheAsync(() => cache.GetStringAsync(Khoa(id), huy), huy);
            if (json == null) return (Id: id, Co: false, GiaTri: default(T));
            try { return (Id: id, Co: true, GiaTri: JsonSerializer.Deserialize<T>(json)); }
            catch (JsonException) { return (Id: id, Co: false, GiaTri: default(T)); }
        }));
        foreach (var muc in daDoc)
            if (muc.Co && muc.GiaTri is not null) ketQua[muc.Id] = muc.GiaTri;
        var thieu = ids.Where(id => !ketQua.ContainsKey(id)).ToArray();
        if (thieu.Length == 0) return ketQua;
        // Một truy vấn SQL theo lô, không truy vấn từng dự án khi cache miss.
        var moi = await docSql(thieu);
        await Task.WhenAll(moi.Select(async muc =>
        {
            await ThuCacheAsync(async () =>
            {
                await cache.SetStringAsync(Khoa(muc.Key), JsonSerializer.Serialize(muc.Value),
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Ttl }, huy);
                return true;
            }, huy);
        }));
        foreach (var muc in moi) ketQua[muc.Key] = muc.Value;
        return ketQua;
    }
}
