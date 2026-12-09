using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using HRM.Application.DTOs.HeThong;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ SaoLuuService.
/// </summary>
namespace HRM.Infrastructure.Services
{
    /// <summary>
    /// Triển khai dịch vụ quản trị Sao lưu và Phục hồi cơ sở dữ liệu
    /// </summary>
    public class SaoLuuService : ISaoLuuService
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IConfiguration _configuration;
        private readonly ILogger<SaoLuuService> _logger;
        private readonly string _thuMucHostBackup;

        public SaoLuuService(
            ApplicationDbContext dbContext,
            IConfiguration configuration,
            ILogger<SaoLuuService> logger)
        {
            _dbContext = dbContext;
            _configuration = configuration;
            _logger = logger;

            // Xác định thư mục Backups trên máy tính host
            var rootDir = Directory.GetCurrentDirectory();
            var backupDir = Path.Combine(rootDir, "Backups");
            if (!Directory.Exists(backupDir))
            {
                // Thử tìm ở cấp workspace gốc
                var parentDir = Directory.GetParent(rootDir)?.Parent?.Parent?.FullName;
                if (parentDir != null && Directory.Exists(Path.Combine(parentDir, "Backups")))
                {
                    backupDir = Path.Combine(parentDir, "Backups");
                }
                else
                {
                    Directory.CreateDirectory(backupDir);
                }
            }
            _thuMucHostBackup = backupDir;
        }

        /// <summary>
        /// Tạo bản sao lưu CSDL mới (Thủ công hoặc Tự động)
        /// </summary>
        public async Task<KetQuaTaoSaoLuuResponse> TaoBanSaoLuuAsync(bool laTuDong = false, string? ghiChu = null)
        {
            var now = DateTime.UtcNow;
            var loai = laTuDong ? "TuDong" : "ThuCong";
            var tenFile = $"HRM_DB_{loai}_{now:yyyyMMdd_HHmmss}.bak";
            var containerBackupPath = $"/var/opt/mssql/backup/{tenFile}";
            var hostFilePath = Path.Combine(_thuMucHostBackup, tenFile);

            try
            {
                _logger.LogInformation(" Bắt đầu tạo bản sao lưu CSDL: {TenFile} (Loại: {Loai})", tenFile, loai);

                // 1. Thực thi lệnh T-SQL BACKUP DATABASE vào trong SQL Server thông qua EF Core Database facade
                var query = $@"
                    BACKUP DATABASE [HRM_DB] 
                    TO DISK = N'{containerBackupPath}' 
                    WITH FORMAT, INIT, 
                         NAME = N'Full Backup HRM_DB - {loai}', 
                         SKIP, NOREWIND, NOUNLOAD, STATS = 10;
                ";

                _dbContext.Database.SetCommandTimeout(120); // 2 phút cho việc backup
                await _dbContext.Database.ExecuteSqlRawAsync(query);

                _logger.LogInformation(" Lệnh BACKUP DATABASE trong SQL Server hoàn tất.");

                // 2. Đảm bảo file sao lưu có mặt trong thư mục Backups của Host
                if (!File.Exists(hostFilePath))
                {
                    await CopyFileTuDockerRaHostAsync(containerBackupPath, hostFilePath);
                }

                long dungLuong = 0;
                if (File.Exists(hostFilePath))
                {
                    var fileInfo = new FileInfo(hostFilePath);
                    dungLuong = fileInfo.Length;
                }

                var thongTin = new ThongTinBanSaoLuuDto
                {
                    TenFile = tenFile,
                    DuongDan = hostFilePath,
                    DungLuongBytes = dungLuong,
                    DungLuongHienThi = DinhDangDungLuong(dungLuong),
                    NgayTao = DateTime.UtcNow,
                    LoaiSaoLuu = laTuDong ? "TuDongHangTuan" : "ThuCong",
                    MoTa = ghiChu ?? (laTuDong ? "Bản sao lưu tự động định kỳ hàng tuần" : "Bản sao lưu thủ công từ giao diện Quản trị viên")
                };

                // 3. Ghi Nhật ký hoạt động
                try
                {
                    await _dbContext.Set<NhatKyHoatDong>().AddAsync(new NhatKyHoatDong
                    {
                        TenBang = "HeThong",
                        HanhDong = laTuDong ? "SAO LƯU TỰ ĐỘNG" : "SAO LƯU THỦ CÔNG",
                        DuLieuMoi = $"Tên file: {tenFile} | Dung lượng: {thongTin.DungLuongHienThi}",
                        ThoiGian = DateTime.UtcNow
                    });
                    await _dbContext.SaveChangesAsync();
                }
                catch (Exception exLog)
                {
                    _logger.LogWarning(exLog, "Không thể ghi nhật ký hoạt động cho bản sao lưu.");
                }

                return new KetQuaTaoSaoLuuResponse
                {
                    ThanhCong = true,
                    ThongDiep = $"Tạo bản sao lưu thành công: {tenFile} ({thongTin.DungLuongHienThi})",
                    ThongTinSaoLuu = thongTin
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, " Lỗi khi sao lưu CSDL: {Message}", ex.Message);
                return new KetQuaTaoSaoLuuResponse
                {
                    ThanhCong = false,
                    ThongDiep = $"Sao lưu thất bại: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// Lấy danh sách các bản sao lưu đã có
        /// </summary>
        public async Task<List<ThongTinBanSaoLuuDto>> LayDanhSachBanSaoLuuAsync()
        {
            var danhSach = new List<ThongTinBanSaoLuuDto>();

            try
            {
                if (!Directory.Exists(_thuMucHostBackup))
                {
                    return danhSach;
                }

                var files = Directory.GetFiles(_thuMucHostBackup, "*.bak")
                    .Select(f => new FileInfo(f))
                    .OrderByDescending(f => f.CreationTimeUtc)
                    .ToList();

                foreach (var file in files)
                {
                    var laTuDong = file.Name.Contains("TuDong", StringComparison.OrdinalIgnoreCase);
                    danhSach.Add(new ThongTinBanSaoLuuDto
                    {
                        TenFile = file.Name,
                        DuongDan = file.FullName,
                        DungLuongBytes = file.Length,
                        DungLuongHienThi = DinhDangDungLuong(file.Length),
                        NgayTao = file.CreationTimeUtc,
                        LoaiSaoLuu = laTuDong ? "TuDongHangTuan" : "ThuCong",
                        MoTa = laTuDong ? "Bản sao lưu tự động định kỳ hàng tuần" : "Bản sao lưu thủ công từ giao diện Quản trị viên"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách bản sao lưu: {Message}", ex.Message);
            }

            return await Task.FromResult(danhSach);
        }

        /// <summary>
        /// Tải nội dung file sao lưu .bak về máy khách
        /// </summary>
        public async Task<(byte[] DuLieu, string TenFile)?> TaiBanSaoLuuAsync(string tenFile)
        {
            try
            {
                // Bảo mật: ngăn chặn Directory Traversal
                var safeFileName = Path.GetFileName(tenFile);
                var filePath = Path.Combine(_thuMucHostBackup, safeFileName);

                if (!File.Exists(filePath))
                {
                    // Nếu chưa có trên host, thử kéo từ docker container
                    var containerPath = $"/var/opt/mssql/backup/{safeFileName}";
                    await CopyFileTuDockerRaHostAsync(containerPath, filePath);
                }

                if (File.Exists(filePath))
                {
                    var bytes = await File.ReadAllBytesAsync(filePath);
                    return (bytes, safeFileName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đọc file sao lưu {TenFile}: {Message}", tenFile, ex.Message);
            }

            return null;
        }

        /// <summary>
        /// Xóa một bản sao lưu
        /// </summary>
        public async Task<bool> XoaBanSaoLuuAsync(string tenFile)
        {
            try
            {
                var safeFileName = Path.GetFileName(tenFile);
                var filePath = Path.Combine(_thuMucHostBackup, safeFileName);

                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }

                // Xóa cả trong container nếu có
                _ = Task.Run(() =>
                {
                    try
                    {
                        var process = new Process
                        {
                            StartInfo = new ProcessStartInfo
                            {
                                FileName = "docker",
                                Arguments = $"exec hrm-sqlserver rm -f /var/opt/mssql/backup/{safeFileName}",
                                RedirectStandardOutput = true,
                                RedirectStandardError = true,
                                UseShellExecute = false,
                                CreateNoWindow = true
                            }
                        };
                        process.Start();
                    }
                    catch { }
                });

                return await Task.FromResult(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa file sao lưu {TenFile}: {Message}", tenFile, ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Dọn dẹp các bản sao lưu tự động cũ quá số tuần quy định
        /// </summary>
        public async Task<int> DonDepBanSaoLuuCuAsync(int soTuanLuuTru = 4)
        {
            int dem = 0;
            try
            {
                if (!Directory.Exists(_thuMucHostBackup)) return 0;

                var hanDung = DateTime.UtcNow.AddDays(-soTuanLuuTru * 7);
                var files = Directory.GetFiles(_thuMucHostBackup, "HRM_DB_TuDong_*.bak");

                foreach (var file in files)
                {
                    var fi = new FileInfo(file);
                    if (fi.CreationTimeUtc < hanDung)
                    {
                        fi.Delete();
                        dem++;
                        _logger.LogInformation(" Đã dọn dẹp file sao lưu tự động cũ: {FileName}", fi.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi dọn dẹp file sao lưu cũ: {Message}", ex.Message);
            }

            return await Task.FromResult(dem);
        }

        #region Helper Methods
        /// <summary>
        /// Hàm tiện ích nội bộ: CopyFileTuDockerRaHostAsync
        /// </summary>
        private async Task CopyFileTuDockerRaHostAsync(string containerPath, string hostPath)
        {
            try
            {
                var processInfo = new ProcessStartInfo
                {
                    FileName = "docker",
                    Arguments = $"cp hrm-sqlserver:{containerPath} \"{hostPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(processInfo);
                if (process != null)
                {
                    await process.WaitForExitAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể copy file từ container: {Message}", ex.Message);
            }
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: DinhDangDungLuong
        /// </summary>
        private static string DinhDangDungLuong(long bytes)
        {
            if (bytes <= 0) return "0 B";
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
        #endregion
    }
}



