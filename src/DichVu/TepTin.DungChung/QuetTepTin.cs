using System.Buffers.Binary;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace TepTin.DungChung;

public sealed class QuetTepTin(IConfiguration cauHinh) : IQuetTepTin
{
    public async Task QuetAsync(Stream noiDung, CancellationToken huy)
    {
        using var gioiHan = CancellationTokenSource.CreateLinkedTokenSource(huy);
        gioiHan.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            noiDung.Position = 0;
            if (cauHinh["TepTin:BoQuet"] == "Defender")
                await QuetDefenderAsync(noiDung, gioiHan.Token);
            else
                await QuetClamAvAsync(noiDung, gioiHan.Token);
        }
        catch (OperationCanceledException) when (!huy.IsCancellationRequested)
        { throw new LoiTepTinException(504, "Bộ quét mã độc chưa phản hồi. Tệp chưa được lưu, vui lòng thử lại."); }
        catch (Exception loi) when (loi is SocketException or IOException or System.ComponentModel.Win32Exception)
        { throw new LoiTepTinException(503, "Bộ quét mã độc chưa sẵn sàng. Tệp chưa được lưu, vui lòng thử lại."); }
        finally { noiDung.Position = 0; }
    }

    private async Task QuetClamAvAsync(Stream noiDung, CancellationToken huy)
    {
        using var ketNoi = new TcpClient();
        await ketNoi.ConnectAsync(cauHinh["TepTin:ClamAv:MayChu"] ?? "127.0.0.1",
            cauHinh.GetValue("TepTin:ClamAv:Cong", 3310), huy);
        await using var mang = ketNoi.GetStream();
        await mang.WriteAsync(Encoding.ASCII.GetBytes("zINSTREAM\0"), huy);
        var dem = new byte[64 * 1024];
        var doDai = new byte[4];
        int daDoc;
        while ((daDoc = await noiDung.ReadAsync(dem, huy)) > 0)
        {
            BinaryPrimitives.WriteInt32BigEndian(doDai, daDoc);
            await mang.WriteAsync(doDai, huy);
            await mang.WriteAsync(dem.AsMemory(0, daDoc), huy);
        }
        await mang.WriteAsync(new byte[4], huy);
        var traLoi = new StringBuilder();
        var kyTu = new byte[1];
        while (traLoi.Length < 4096)
        {
            if (await mang.ReadAsync(kyTu, huy) == 0) throw new IOException("Bộ quét đóng kết nối trước kết quả.");
            if (kyTu[0] == 0) break;
            traLoi.Append((char)kyTu[0]);
        }
        var ketQua = traLoi.ToString();
        if (ketQua == "stream: OK") return;
        if (ketQua.StartsWith("stream: ", StringComparison.Ordinal) && ketQua.EndsWith(" FOUND", StringComparison.Ordinal))
            throw new LoiTepTinException(422, "Tệp bị bộ quét mã độc từ chối và chưa được lưu.");
        throw new LoiTepTinException(503, "Bộ quét không xác nhận được tệp an toàn. Tệp chưa được lưu.");
    }

    private static async Task QuetDefenderAsync(Stream noiDung, CancellationToken huy)
    {
        var thuMuc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Microsoft", "Windows Defender", "Platform");
        var chuongTrinh = OperatingSystem.IsWindows() && Directory.Exists(thuMuc)
            ? Directory.EnumerateFiles(thuMuc, "MpCmdRun.exe", SearchOption.AllDirectories).OrderByDescending(p => p, StringComparer.Ordinal).FirstOrDefault()
            : null;
        chuongTrinh ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windows Defender", "MpCmdRun.exe");
        if (!OperatingSystem.IsWindows() || !File.Exists(chuongTrinh))
            throw new LoiTepTinException(503, "Không tìm thấy Windows Defender. Tệp chưa được lưu.");
        var tepTam = Path.Combine(Path.GetTempPath(), $"quet-{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var tep = File.Create(tepTam)) await noiDung.CopyToAsync(tep, huy);
            var thongTin = new ProcessStartInfo(chuongTrinh) { UseShellExecute = false, CreateNoWindow = true };
            foreach (var thamSo in new[] { "-Scan", "-ScanType", "3", "-File", tepTam, "-DisableRemediation" }) thongTin.ArgumentList.Add(thamSo);
            using var tienTrinh = Process.Start(thongTin) ?? throw new IOException("Không khởi động được bộ quét.");
            try { await tienTrinh.WaitForExitAsync(huy); }
            catch (OperationCanceledException) { if (!tienTrinh.HasExited) tienTrinh.Kill(true); throw; }
            if (tienTrinh.ExitCode == 2) throw new LoiTepTinException(422, "Tệp bị bộ quét mã độc từ chối.");
            if (tienTrinh.ExitCode != 0) throw new LoiTepTinException(503, "Bộ quét không xác nhận được tệp an toàn.");
        }
        finally { if (File.Exists(tepTam)) File.Delete(tepTam); }
    }
}
