using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.DTOs.ChucVu;
using HRM.Application.DTOs.Chung;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ ChucVuService.
/// </summary>
namespace HRM.Application.Services
{
    public class ChucVuService : IChucVuService
    {
        private readonly IDonViCongViec _donViCongViec;

        public ChucVuService(IDonViCongViec donViCongViec)
        {
            _donViCongViec = donViCongViec;
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachChucVuAsync
        /// </summary>
        public async Task<PhanTrangResponse<ChucVuResponse>> LayDanhSachChucVuAsync(int trang = 1, int soLuong = 10, string? tuKhoa = null)
        {
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();

            var allChucVus = await chucVuRepo.GetAsync(
                x => !x.DaXoa && (string.IsNullOrEmpty(tuKhoa) || x.MaChucVu.Contains(tuKhoa) || x.TenChucVu.Contains(tuKhoa)),
                x => x.NhanViens,
                x => x.ChucVuQuanLy,
                x => x.VaiTro
            );

            var listChucVu = allChucVus.ToList();
            int tongSoDong = listChucVu.Count;

            var pagedData = listChucVu
                .OrderByDescending(x => x.NgayTao)
                .Skip((trang - 1) * soLuong)
                .Take(soLuong)
                .Select(x => new ChucVuResponse
                {
                    Id = x.Id,
                    MaChucVu = x.MaChucVu,
                    TenChucVu = x.TenChucVu,
                    MoTa = x.MoTa,
                    SoLuongNhanVien = x.NhanViens?.Count(n => !n.DaXoa) ?? 0,
                    NgayTao = x.NgayTao,
                    ChucVuQuanLyId = x.ChucVuQuanLyId,
                    TenChucVuQuanLy = x.ChucVuQuanLy?.TenChucVu,
                    VaiTroId = x.VaiTroId,
                    TenVaiTro = x.VaiTro?.TenVaiTro
                }).ToList();

            return new PhanTrangResponse<ChucVuResponse>
            {
                TongSoDong = tongSoDong,
                TrangHienTai = trang,
                SoDongTrenTrang = soLuong,
                DanhSach = pagedData
            };
        }

        public async Task<ChucVuResponse?> LayChucVuTheoIdAsync(Guid id)
        {
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();
            var chucVus = await chucVuRepo.GetAsync(
                x => x.Id == id && !x.DaXoa,
                x => x.NhanViens,
                x => x.ChucVuQuanLy,
                x => x.VaiTro
            );

            var chucVu = chucVus.FirstOrDefault();
            if (chucVu == null) return null;

            return new ChucVuResponse
            {
                Id = chucVu.Id,
                MaChucVu = chucVu.MaChucVu,
                TenChucVu = chucVu.TenChucVu,
                MoTa = chucVu.MoTa,
                SoLuongNhanVien = chucVu.NhanViens?.Count(n => !n.DaXoa) ?? 0,
                NgayTao = chucVu.NgayTao,
                ChucVuQuanLyId = chucVu.ChucVuQuanLyId,
                TenChucVuQuanLy = chucVu.ChucVuQuanLy?.TenChucVu,
                VaiTroId = chucVu.VaiTroId,
                TenVaiTro = chucVu.VaiTro?.TenVaiTro
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ thêm mới: TaoChucVuAsync
        /// </summary>
        public async Task<ChucVuResponse> TaoChucVuAsync(TaoChucVuRequest request)
        {
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();

            // 1. Kiểm tra trùng Mã hoặc Tên chức vụ
            var existings = await chucVuRepo.GetAsync(
                x => !x.DaXoa && (x.MaChucVu == request.MaChucVu || x.TenChucVu == request.TenChucVu)
            );

            if (existings.Any(x => x.MaChucVu.Equals(request.MaChucVu, StringComparison.OrdinalIgnoreCase)))
            {
                throw new Exception($"Mã chức vụ '{request.MaChucVu}' đã tồn tại.");
            }

            if (existings.Any(x => x.TenChucVu.Equals(request.TenChucVu, StringComparison.OrdinalIgnoreCase)))
            {
                throw new Exception($"Tên chức vụ '{request.TenChucVu}' đã tồn tại.");
            }

            // 2. Khởi tạo Entity
            var chucVuMoi = new ChucVu
            {
                Id = Guid.NewGuid(),
                MaChucVu = request.MaChucVu.Trim().ToUpper(),
                TenChucVu = request.TenChucVu.Trim(),
                MoTa = request.MoTa?.Trim(),
                ChucVuQuanLyId = request.ChucVuQuanLyId,
                VaiTroId = request.VaiTroId,
                NgayTao = DateTime.UtcNow,
                DaXoa = false
            };

            await chucVuRepo.AddAsync(chucVuMoi);
            await _donViCongViec.SaveChangesAsync();

            return await LayChucVuTheoIdAsync(chucVuMoi.Id)
                   ?? new ChucVuResponse { Id = chucVuMoi.Id, MaChucVu = chucVuMoi.MaChucVu, TenChucVu = chucVuMoi.TenChucVu };
        }

        /// <summary>
        /// Xử lý nghiệp vụ cập nhật: CapNhatChucVuAsync
        /// </summary>
        public async Task<ChucVuResponse> CapNhatChucVuAsync(Guid id, CapNhatChucVuRequest request)
        {
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();
            var chucVu = await chucVuRepo.GetByIdAsync(id);

            if (chucVu == null || chucVu.DaXoa)
            {
                throw new Exception($"Không tìm thấy chức vụ với ID: {id}");
            }

            // Kiểm tra trùng tên chức vụ khác
            var duplicateTen = await chucVuRepo.GetAsync(
                x => !x.DaXoa && x.Id != id && x.TenChucVu == request.TenChucVu
            );

            if (duplicateTen.Any())
            {
                throw new Exception($"Tên chức vụ '{request.TenChucVu}' đã trùng với chức vụ khác.");
            }

            chucVu.TenChucVu = request.TenChucVu.Trim();
            chucVu.MoTa = request.MoTa?.Trim();
            chucVu.ChucVuQuanLyId = request.ChucVuQuanLyId;
            chucVu.VaiTroId = request.VaiTroId;
            chucVu.NgayCapNhat = DateTime.UtcNow;

            await chucVuRepo.UpdateAsync(chucVu);
            await _donViCongViec.SaveChangesAsync();

            return await LayChucVuTheoIdAsync(id)
                   ?? new ChucVuResponse { Id = chucVu.Id, MaChucVu = chucVu.MaChucVu, TenChucVu = chucVu.TenChucVu };
        }

        /// <summary>
        /// Xử lý nghiệp vụ xóa dữ liệu: XoaChucVuAsync
        /// </summary>
        public async Task<bool> XoaChucVuAsync(Guid id)
        {
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();

            var chucVu = await chucVuRepo.GetByIdAsync(id);
            if (chucVu == null || chucVu.DaXoa)
            {
                throw new Exception($"Không tìm thấy chức vụ với ID: {id}");
            }

            // RÀNG BUỘC TOÀN VẸN: Kiểm tra xem có nhân viên nào đang giữ chức vụ này không
            var nhanViensInChucVu = await nhanVienRepo.GetAsync(x => !x.DaXoa && x.ChucVuId == id);
            if (nhanViensInChucVu.Any())
            {
                throw new Exception($"Không thể xóa chức vụ '{chucVu.TenChucVu}' vì đang có {nhanViensInChucVu.Count()} nhân viên giữ chức vụ này.");
            }

            chucVu.DaXoa = true;
            chucVu.NgayCapNhat = DateTime.UtcNow;

            await chucVuRepo.UpdateAsync(chucVu);
            await _donViCongViec.SaveChangesAsync();
            return true;
        }
    }
}

