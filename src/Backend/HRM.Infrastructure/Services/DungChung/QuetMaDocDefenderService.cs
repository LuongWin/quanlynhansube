using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ QuetMaDocDefenderService.
/// </summary>
namespace HRM.Infrastructure.Services;

public class QuetMaDocDefenderService : IQuetMaDocService, IAntiVirusScanner
{
    private readonly ILogger<QuetMaDocDefenderService> _logger;
    private const string MP_CMD_RUN_PATH = @"C:\Program Files\Windows Defender\MpCmdRun.exe";

    public QuetMaDocDefenderService(ILogger<QuetMaDocDefenderService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> QuetTepTinAsync(string duongDanTep)
    {
        if (!File.Exists(duongDanTep)) return true;
        if (!File.Exists(MP_CMD_RUN_PATH))
        {
            _logger.LogWarning("Windows Defender CLI (MpCmdRun.exe) khong ton tai. Bo qua quet virus.");
            return true;
        }

        try
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = MP_CMD_RUN_PATH,
                Arguments = $"-Scan -ScanType 3 -File \"{duongDanTep}\" -DisableRemediation",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = processStartInfo };
            process.Start();

            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(30));
            var processTask = process.WaitForExitAsync();

            if (await Task.WhenAny(processTask, timeoutTask) == timeoutTask)
            {
                process.Kill(true);
                _logger.LogError("Quet virus qua thoi gian quy dinh (30s) cho tep: {FileName}", duongDanTep);
                return false;
            }

            var exitCode = process.ExitCode;
            if (exitCode == 0) return true;
            if (exitCode == 2)
            {
                _logger.LogWarning("Phat hien ma doc trong tep: {FileName}. Exit code: 2", duongDanTep);
                return false;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Loi ngoai le khi quet virus: {FileName}", duongDanTep);
            return false;
        }
    }

    public async Task<bool> QuetTepTinAsync(Stream fileStream, string fileName = "file.dat")
    {
        var tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}_{fileName}");
        try
        {
            using (var tempStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await fileStream.CopyToAsync(tempStream);
            }
            fileStream.Position = 0;
            return await QuetTepTinAsync(tempFilePath);
        }
        finally
        {
            if (File.Exists(tempFilePath))
            {
                try { File.Delete(tempFilePath); } catch { }
            }
        }
    }

    public Task<bool> ScanFileAsync(string filePath) => QuetTepTinAsync(filePath);
    public Task<bool> ScanFileAsync(Stream fileStream, string fileName = "file.dat") => QuetTepTinAsync(fileStream, fileName);
}

public class WindowsDefenderScanner : QuetMaDocDefenderService
{
    public WindowsDefenderScanner(ILogger<QuetMaDocDefenderService> logger) : base(logger) { }
}

