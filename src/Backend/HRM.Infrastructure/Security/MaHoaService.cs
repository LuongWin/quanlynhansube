using System.Security.Cryptography;
using System.Text;
using HRM.Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn MaHoaService trong hệ thống HRM.
/// </summary>
namespace HRM.Infrastructure.Security;

public class MaHoaService : IMaHoaService, IEncryptionService
{
    private readonly byte[] _key;
    private readonly byte[] _iv;

    public MaHoaService(IConfiguration configuration)
    {
        var keyString = configuration["Security:EncryptionKey"];
        if (string.IsNullOrWhiteSpace(keyString))
            throw new InvalidOperationException("Chưa cấu hình khóa mã hóa riêng. Chạy Scripts/KhoiTaoMoiTruong.ps1 trước.");
        _key = SHA256.HashData(Encoding.UTF8.GetBytes(keyString));
        _iv = MD5.HashData(Encoding.UTF8.GetBytes(keyString));
    }

    public string MaHoa(string plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return plainText;

        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV = _iv;

        using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
        using var ms = new MemoryStream();
        using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
        using (var sw = new StreamWriter(cs))
        {
            sw.Write(plainText);
        }

        return Convert.ToBase64String(ms.ToArray());
    }

    public string GiaiMa(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText)) return cipherText;

        try
        {
            var buffer = Convert.FromBase64String(cipherText);
            using var aes = Aes.Create();
            aes.Key = _key;
            aes.IV = _iv;

            using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
            using var ms = new MemoryStream(buffer);
            using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
            using var sr = new StreamReader(cs);

            return sr.ReadToEnd();
        }
        catch
        {
            return cipherText;
        }
    }

    public string Encrypt(string plainText) => MaHoa(plainText);
    public string Decrypt(string cipherText) => GiaiMa(cipherText);
}

public class EncryptionService : MaHoaService
{
    public EncryptionService(IConfiguration configuration) : base(configuration) { }
}

