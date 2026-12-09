using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn SecretsExtensions trong hệ thống HRM.
/// </summary>
namespace HRM.Infrastructure.Security
{
    /// <summary>
    /// Extension methods để integrate encrypted secrets vào DI container
    /// </summary>
    public static class SecretsExtensions
    {
        /// <summary>
        /// Đăng ký SecretsManager với IServiceCollection
        /// </summary>
        public static IServiceCollection AddSecretsManager(
            this IServiceCollection services,
            string masterKey,
            string secretsFilePath = "appsettings.secrets.encrypted")
        {
            var manager = new SecretsManager(masterKey, secretsFilePath);
            services.AddSingleton(manager);
            return services;
        }

        /// <summary>
        /// Load encrypted secrets vào IConfiguration
        /// </summary>
        public static IConfigurationBuilder AddEncryptedSecretsFile(
            this IConfigurationBuilder builder,
            string masterKey,
            string secretsFilePath = "appsettings.secrets.encrypted")
        {
            var secretsDict = new Dictionary<string, string>();
            
            try
            {
                // Kiểm tra file tồn tại
                if (!File.Exists(secretsFilePath))
                {
                    System.Console.WriteLine($" Secrets file not found: {secretsFilePath}. Using appsettings.json values.");
                    return builder;
                }

                // Đọc file JSON
                string json = File.ReadAllText(secretsFilePath);
                var secretsData = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                
                if (secretsData != null)
                {
                    // Hiện tại: Nếu file chứa encrypted data, decrypt nó
                    // Nếu file chứa plaintext, sử dụng trực tiếp
                    foreach (var kvp in secretsData)
                    {
                        try
                        {
                            // Cố gắng giải mã
                            var manager = new SecretsManager(masterKey, secretsFilePath);
                            secretsDict[kvp.Key] = manager.GetDecryptedSecret(kvp.Key);
                        }
                        catch
                        {
                            // Nếu giải mã thất bại, giả định là plaintext
                            secretsDict[kvp.Key] = kvp.Value;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($" Error loading secrets: {ex.Message}. Using appsettings.json values.");
            }

            // Thêm secrets vào configuration
            if (secretsDict.Count > 0)
            {
                builder.AddInMemoryCollection(secretsDict);
            }
            
            return builder;
        }

        /// <summary>
        /// Helper: Load secrets từ file encrypted
        /// </summary>
        private static Dictionary<string, string> LoadSecretsFile(this SecretsManager manager, string filePath = "appsettings.secrets.encrypted")
        {
            if (!File.Exists(filePath))
                return new Dictionary<string, string>();

            using (StreamReader reader = new StreamReader(filePath))
            {
                var json = reader.ReadToEnd();
                return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
            }
        }
    }
}


