using HRM.Application.Interfaces.Services;
using TepTin.DungChung;

namespace HRM.Infrastructure.Services;

// Adapter giữ hợp đồng cũ; lỗi bộ quét không còn được coi là tệp an toàn.
public class QuetMaDocDefenderService(IQuetTepTin boQuet) : IQuetMaDocService, IAntiVirusScanner
{
    public async Task<bool> QuetTepTinAsync(string duongDanTep)
    {
        if (!File.Exists(duongDanTep)) return false;
        await using var noiDung = File.OpenRead(duongDanTep);
        return await QuetTepTinAsync(noiDung);
    }

    public async Task<bool> QuetTepTinAsync(Stream noiDung, string fileName = "file.dat")
    {
        try { await boQuet.QuetAsync(noiDung, CancellationToken.None); return true; }
        catch (LoiTepTinException) { return false; }
    }

    public Task<bool> ScanFileAsync(string filePath) => QuetTepTinAsync(filePath);
    public Task<bool> ScanFileAsync(Stream fileStream, string fileName = "file.dat") => QuetTepTinAsync(fileStream, fileName);
}

public sealed class WindowsDefenderScanner(IQuetTepTin boQuet) : QuetMaDocDefenderService(boQuet);