using System.IO.Compression;
using System.Text;

namespace TepTin.DungChung;

public static class KiemTraTepTin
{
    public const long DUNG_LUONG_ANH_TOI_DA = 5 * 1024 * 1024;
    public const long DUNG_LUONG_TEP_TOI_DA = 25 * 1024 * 1024;
    private static readonly Dictionary<string, string> DinhDang = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png", [".webp"] = "image/webp",
        [".pdf"] = "application/pdf", [".txt"] = "text/plain", [".csv"] = "text/csv",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation"
    };

    public static string KiemTraTenVaDungLuong(string tenTep, long dungLuong, bool chiNhanAnh)
    {
        if (string.IsNullOrWhiteSpace(tenTep) || tenTep.Length > 180 || tenTep.Any(c => char.IsControl(c) || "<>:\"/\\|?*".Contains(c))
            || tenTep.EndsWith('.') || tenTep.EndsWith(' '))
            throw new LoiTepTinException(400, "Tên tệp không hợp lệ.");
        var duoi = Path.GetExtension(tenTep).ToLowerInvariant();
        if (!DinhDang.TryGetValue(duoi, out var loai) || (chiNhanAnh && !loai.StartsWith("image/")))
            throw new LoiTepTinException(415, "Chỉ nhận JPG, PNG, WebP, PDF, TXT, CSV, DOCX, XLSX hoặc PPTX; ảnh hồ sơ chỉ nhận JPG, PNG, WebP.");
        var gioiHan = loai.StartsWith("image/") ? DUNG_LUONG_ANH_TOI_DA : DUNG_LUONG_TEP_TOI_DA;
        if (dungLuong <= 0) throw new LoiTepTinException(400, "Vui lòng chọn tệp có nội dung.");
        if (dungLuong > gioiHan) throw new LoiTepTinException(413, "Ảnh tối đa 5 MB; tài liệu tối đa 25 MB.");
        return loai;
    }

    public static async Task<string> KiemTraNoiDungAsync(Stream noiDung, string tenTep, bool chiNhanAnh, CancellationToken huy)
    {
        var loai = KiemTraTenVaDungLuong(tenTep, noiDung.Length, chiNhanAnh);
        var duoi = Path.GetExtension(tenTep).ToLowerInvariant();
        var dau = new byte[16];
        noiDung.Position = 0;
        var soByte = await noiDung.ReadAsync(dau, huy);
        bool khop = duoi switch
        {
            ".jpg" or ".jpeg" => soByte >= 3 && dau[0] == 0xff && dau[1] == 0xd8 && dau[2] == 0xff,
            ".png" => soByte >= 8 && dau.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".webp" => soByte >= 12 && Encoding.ASCII.GetString(dau, 0, 4) == "RIFF" && Encoding.ASCII.GetString(dau, 8, 4) == "WEBP",
            ".pdf" => soByte >= 5 && Encoding.ASCII.GetString(dau, 0, 5) == "%PDF-",
            ".docx" or ".xlsx" or ".pptx" => await KiemTraOfficeAsync(noiDung, duoi, huy),
            ".txt" or ".csv" => await KiemTraVanBanAsync(noiDung, huy),
            _ => false
        };
        noiDung.Position = 0;
        if (!khop) throw new LoiTepTinException(415, "Nội dung tệp không khớp định dạng hoặc tệp bị hỏng.");
        return loai;
    }

    private static async Task<bool> KiemTraVanBanAsync(Stream noiDung, CancellationToken huy)
    {
        noiDung.Position = 0;
        try
        {
            using var doc = new StreamReader(noiDung, new UTF8Encoding(false, true), false, 4096, true);
            var dem = new char[4096];
            int soKyTu;
            while ((soKyTu = await doc.ReadAsync(dem.AsMemory(), huy)) > 0)
                if (dem.Take(soKyTu).Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t'))) return false;
            return true;
        }
        catch (DecoderFallbackException) { return false; }
    }

    private static Task<bool> KiemTraOfficeAsync(Stream noiDung, string duoi, CancellationToken huy)
    {
        try
        {
            noiDung.Position = 0;
            using var goi = new ZipArchive(noiDung, ZipArchiveMode.Read, true);
            if (goi.Entries.Count > 2000) return Task.FromResult(false);
            long tong = 0;
            foreach (var tep in goi.Entries)
            {
                huy.ThrowIfCancellationRequested();
                tong += tep.Length;
                var ten = tep.FullName;
                // Không giải nén; chặn đường dẫn lạ, macro, đối tượng nhúng và gói có dung lượng bung quá lớn.
                if (tong > 100 * 1024 * 1024 || ten.Contains("..") || ten.StartsWith('/') || ten.Contains('\\') || ten.Contains(':')
                    || ten.Contains("vbaProject", StringComparison.OrdinalIgnoreCase)
                    || ten.Contains("/embeddings/", StringComparison.OrdinalIgnoreCase)
                    || Path.GetExtension(ten).Equals(".bin", StringComparison.OrdinalIgnoreCase)) return Task.FromResult(false);
            }
            var tepChinh = duoi switch { ".docx" => "word/document.xml", ".xlsx" => "xl/workbook.xml", _ => "ppt/presentation.xml" };
            return Task.FromResult(goi.GetEntry("[Content_Types].xml") != null && goi.GetEntry(tepChinh) != null);
        }
        catch (InvalidDataException) { return Task.FromResult(false); }
    }
}
