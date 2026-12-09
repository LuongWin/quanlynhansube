/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IMaHoaService.
/// </summary>
namespace HRM.Application.Interfaces.Services;

public interface IMaHoaService
{
    string MaHoa(string plainText);
    string GiaiMa(string cipherText);
}

public interface IEncryptionService : IMaHoaService
{
    string Encrypt(string plainText) => MaHoa(plainText);
    string Decrypt(string cipherText) => GiaiMa(cipherText);
}

