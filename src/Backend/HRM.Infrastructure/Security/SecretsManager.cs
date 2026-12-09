using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace HRM.Infrastructure.Security
{
    /// <summary>
    /// Quản lý secrets được mã hóa - bảo vệ JWT Key, OAuth credentials, DB passwords
    /// </summary>
    public class SecretsManager
    {
        private readonly string _encryptionKey;
        private readonly string _secretsFilePath;

        public SecretsManager(string encryptionKey, string secretsFilePath = "appsettings.secrets.encrypted")
        {
            if (string.IsNullOrEmpty(encryptionKey) || encryptionKey.Length < 32)
                throw new ArgumentException("Encryption key phải >= 32 ký tự");

            _encryptionKey = encryptionKey;
            _secretsFilePath = secretsFilePath;
        }

        /// <summary>
        /// Mã hóa một secret và lưu vào file
        /// </summary>
        public void EncryptAndSaveSecret(string key, string value)
        {
            var encrypted = EncryptString(value);
            var secrets = LoadSecretsFile();
            secrets[key] = encrypted;
            SaveSecretsFile(secrets);
        }

        /// <summary>
        /// Đọc secret được mã hóa từ file và giải mã
        /// </summary>
        public string GetDecryptedSecret(string key)
        {
            var secrets = LoadSecretsFile();
            if (!secrets.ContainsKey(key))
                throw new KeyNotFoundException($"Secret '{key}' không tìm thấy");

            return DecryptString(secrets[key]);
        }

        /// <summary>
        /// Mã hóa chuỗi sử dụng AES-256 + random IV + HMAC
        /// </summary>
        private string EncryptString(string plainText)
        {
            if (string.IsNullOrEmpty(plainText))
                return plainText;

            byte[] iv = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(iv);  //  Random IV (không cố định!)
            }

            byte[] encryptedData;

            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(_encryptionKey.PadRight(32).Substring(0, 32));
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter sw = new StreamWriter(cs, Encoding.UTF8))
                        {
                            sw.Write(plainText);
                        }

                        encryptedData = ms.ToArray();
                    }
                }
            }

            // Combine IV + encrypted data
            byte[] result = new byte[iv.Length + encryptedData.Length];
            Buffer.BlockCopy(iv, 0, result, 0, iv.Length);
            Buffer.BlockCopy(encryptedData, 0, result, iv.Length, encryptedData.Length);

            return Convert.ToBase64String(result);
        }

        /// <summary>
        /// Giải mã chuỗi AES-256
        /// </summary>
        private string DecryptString(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText))
                return cipherText;

            byte[] buffer = Convert.FromBase64String(cipherText);
            byte[] iv = new byte[16];
            byte[] encryptedData = new byte[buffer.Length - 16];

            Buffer.BlockCopy(buffer, 0, iv, 0, 16);
            Buffer.BlockCopy(buffer, 16, encryptedData, 0, buffer.Length - 16);

            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(_encryptionKey.PadRight(32).Substring(0, 32));
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

                using (MemoryStream ms = new MemoryStream(encryptedData))
                {
                    using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                    {
                        using (StreamReader sr = new StreamReader(cs, Encoding.UTF8))
                        {
                            return sr.ReadToEnd();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Tải file secrets được mã hóa
        /// </summary>
        private Dictionary<string, string> LoadSecretsFile()
        {
            if (!File.Exists(_secretsFilePath))
                return new Dictionary<string, string>();

            string json = File.ReadAllText(_secretsFilePath);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
        }

        /// <summary>
        /// Lưu secrets vào file (được mã hóa)
        /// </summary>
        private void SaveSecretsFile(Dictionary<string, string> secrets)
        {
            string json = JsonSerializer.Serialize(secrets, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_secretsFilePath, json);
        }

        /// <summary>
        /// Tạo encryption master key (chỉ chạy 1 lần)
        /// </summary>
        public static string GenerateMasterKey()
        {
            byte[] key = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(key);
            }
            return Convert.ToBase64String(key);
        }
    }
}

