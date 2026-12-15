using System.IO;
using System.Threading.Tasks;

namespace HRM.Application.Interfaces.Services;

public interface IQuetMaDocService
{
    Task<bool> QuetTepTinAsync(string duongDanTep);
    Task<bool> QuetTepTinAsync(Stream fileStream, string fileName = "file.dat");
}

public interface IAntiVirusScanner : IQuetMaDocService
{
    Task<bool> ScanFileAsync(string filePath) => QuetTepTinAsync(filePath);
    Task<bool> ScanFileAsync(Stream fileStream, string fileName = "file.dat") => QuetTepTinAsync(fileStream, fileName);
}

