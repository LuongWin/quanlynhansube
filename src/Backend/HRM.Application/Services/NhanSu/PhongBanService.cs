using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chung;
using HRM.Application.DTOs.PhongBan;
using HRM.Application.DTOs.NhanVien;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ PhongBanService.
/// </summary>
namespace HRM.Application.Services
{
    public class PhongBanService : IPhongBanService
    {
        private readonly IDonViCongViec _donViCongViec;

        public PhongBanService(IDonViCongViec donViCongViec)
        {
            _donViCongViec = donViCongViec;
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachPhongBanAsync
        /// </summary>
        public async Task<PhanTrangResponse<PhongBanResponse>> LayDanhSachPhongBanAsync(int trang = 1, int soLuong = 10, string? tuKhoa = null)
        {
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();

            var allPhongBans = await phongBanRepo.GetAsync(
                x => !x.DaXoa && (string.IsNullOrEmpty(tuKhoa) || x.MaPhongBan.Contains(tuKhoa) || x.TenPhongBan.Contains(tuKhoa)),
                x => x.TruongPhong!,
                x => x.NhanViens
            );

            var listPhongBan = allPhongBans.ToList();
            int tongSoDong = listPhongBan.Count;

            var pagedData = listPhongBan
                .OrderByDescending(x => x.NgayTao)
                .Skip((trang - 1) * soLuong)
                .Take(soLuong)
                .Select(x => new PhongBanResponse
                {
                    Id = x.Id,
                    MaPhongBan = x.MaPhongBan,
                    TenPhongBan = x.TenPhongBan,
                    MoTa = x.MoTa,
                    TruongPhongId = x.TruongPhongId,
                    TenTruongPhong = x.TruongPhong != null ? x.TruongPhong.HoTen : null,
                    SoLuongNhanVien = x.NhanViens?.Count(n => !n.DaXoa) ?? 0,
                    NgayTao = x.NgayTao
                }).ToList();

            return new PhanTrangResponse<PhongBanResponse>
            {
                TongSoDong = tongSoDong,
                TrangHienTai = trang,
                SoDongTrenTrang = soLuong,
                DanhSach = pagedData
            };
        }

        public async Task<PhongBanResponse?> LayPhongBanTheoIdAsync(Guid id)
        {
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var phongBans = await phongBanRepo.GetAsync(
                x => x.Id == id && !x.DaXoa,
                x => x.TruongPhong!,
                x => x.NhanViens
            );

            var phongBan = phongBans.FirstOrDefault();
            if (phongBan == null) return null;

            return new PhongBanResponse
            {
                Id = phongBan.Id,
                MaPhongBan = phongBan.MaPhongBan,
                TenPhongBan = phongBan.TenPhongBan,
                MoTa = phongBan.MoTa,
                TruongPhongId = phongBan.TruongPhongId,
                TenTruongPhong = phongBan.TruongPhong != null ? phongBan.TruongPhong.HoTen : null,
                SoLuongNhanVien = phongBan.NhanViens?.Count(n => !n.DaXoa) ?? 0,
                NgayTao = phongBan.NgayTao
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachNhanVienCuaPhongBanAsync
        /// </summary>
        public async Task<PhanTrangResponse<NhanVienDto>> LayDanhSachNhanVienCuaPhongBanAsync(Guid phongBanId, int trang = 1, int soLuong = 10, string? tuKhoa = null)
        {
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();

            // 1. Kiểm tra tồn tại
            var phongBan = await phongBanRepo.GetByIdAsync(phongBanId);
            if (phongBan == null || phongBan.DaXoa)
            {
                throw new KeyNotFoundException($"Không tìm thấy phòng ban với ID: {phongBanId}");
            }

            // 2. Lấy nhân viên theo phòng ban + tìm kiếm
            var allNhanViens = await nhanVienRepo.GetAsync(
                nv => !nv.DaXoa && nv.PhongBanId == phongBanId && 
                      (string.IsNullOrEmpty(tuKhoa) || nv.MaNhanVien.Contains(tuKhoa) || nv.HoTen.Contains(tuKhoa)),
                nv => nv.TaiKhoan!
            );

            var listNhanVien = allNhanViens.ToList();
            int tongSoDong = listNhanVien.Count;

            // 3. Phân trang và map sang DTO
            var chucVus = await chucVuRepo.GetAllAsync();
            
            var pagedData = listNhanVien
                .OrderByDescending(nv => nv.NgayTao)
                .Skip((trang - 1) * soLuong)
                .Take(soLuong)
                .Select(nv => new NhanVienDto
                {
                    Id = nv.Id,
                    TaiKhoanId = nv.TaiKhoanId,
                    MaNhanVien = nv.MaNhanVien,
                    HoTen = nv.HoTen,
                    Email = nv.TaiKhoan?.Email ?? "",
                    VaiTros = new List<string>(), // Không cần thiết thiết trong tab này, hoặc có thể map nếu cần
                    TrangThai = nv.TaiKhoan?.TrangThai ?? false,
                    NgayTao = nv.NgayTao,
                    NgaySinh = nv.NgaySinh,
                    GioiTinh = nv.GioiTinh.ToString(),
                    SoDienThoai = nv.SoDienThoai,
                    DiaChi = nv.DiaChi,
                    TenChucVu = chucVus.FirstOrDefault(c => c.Id == nv.ChucVuId)?.TenChucVu
                }).ToList();

            return new PhanTrangResponse<NhanVienDto>
            {
                TongSoDong = tongSoDong,
                TrangHienTai = trang,
                SoDongTrenTrang = soLuong,
                DanhSach = pagedData
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ thêm mới: TaoPhongBanAsync
        /// </summary>
        public async Task<PhongBanResponse> TaoPhongBanAsync(TaoPhongBanRequest request)
        {
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();

            // 1. Kiểm tra trùng Mã phòng ban hoặc Tên phòng ban
            var existings = await phongBanRepo.GetAsync(
                x => !x.DaXoa && (x.MaPhongBan == request.MaPhongBan || x.TenPhongBan == request.TenPhongBan)
            );

            if (existings.Any(x => x.MaPhongBan.Equals(request.MaPhongBan, StringComparison.OrdinalIgnoreCase)))
            {
                throw new Exception($"Mã phòng ban '{request.MaPhongBan}' đã tồn tại.");
            }

            if (existings.Any(x => x.TenPhongBan.Equals(request.TenPhongBan, StringComparison.OrdinalIgnoreCase)))
            {
                throw new Exception($"Tên phòng ban '{request.TenPhongBan}' đã tồn tại.");
            }

            // Kiểm tra tính hợp lệ của TruongPhongId
            if (request.TruongPhongId.HasValue)
            {
                var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
                var nv = await nhanVienRepo.GetByIdAsync(request.TruongPhongId.Value);
                if (nv == null || nv.DaXoa) throw new Exception("Nhân viên được chọn làm trưởng phòng không tồn tại.");

                var existPb = await phongBanRepo.GetAsync(p => p.TruongPhongId == request.TruongPhongId.Value && !p.DaXoa);
                if (existPb.Any())
                {
                    throw new Exception($"Nhân viên này đang là trưởng phòng của phòng ban '{existPb.First().TenPhongBan}'. Mỗi người chỉ được quản lý 1 phòng ban.");
                }
            }

            // 2. Tạo Entity mới
            var phongBanMoi = new PhongBan
            {
                Id = Guid.NewGuid(),
                MaPhongBan = request.MaPhongBan.Trim().ToUpper(),
                TenPhongBan = request.TenPhongBan.Trim(),
                MoTa = request.MoTa?.Trim(),
                TruongPhongId = request.TruongPhongId,
                NgayTao = DateTime.UtcNow,
                DaXoa = false
            };

            await phongBanRepo.AddAsync(phongBanMoi);
            await _donViCongViec.SaveChangesAsync();

            return await LayPhongBanTheoIdAsync(phongBanMoi.Id) 
                   ?? new PhongBanResponse { Id = phongBanMoi.Id, MaPhongBan = phongBanMoi.MaPhongBan, TenPhongBan = phongBanMoi.TenPhongBan, MoTa = phongBanMoi.MoTa };
        }

        /// <summary>
        /// Xử lý nghiệp vụ cập nhật: CapNhatPhongBanAsync
        /// </summary>
        public async Task<PhongBanResponse> CapNhatPhongBanAsync(Guid id, CapNhatPhongBanRequest request)
        {
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var phongBan = await phongBanRepo.GetByIdAsync(id);

            if (phongBan == null || phongBan.DaXoa)
            {
                throw new Exception($"Không tìm thấy phòng ban với ID: {id}");
            }

            // Kiểm tra trùng tên phòng ban với phòng ban khác
            var duplicateTen = await phongBanRepo.GetAsync(
                x => !x.DaXoa && x.Id != id && x.TenPhongBan == request.TenPhongBan
            );

            if (duplicateTen.Any())
            {
                throw new Exception($"Tên phòng ban '{request.TenPhongBan}' đã trùng với phòng ban khác.");
            }

            // Kiểm tra tính hợp lệ của TruongPhongId
            if (request.TruongPhongId.HasValue && request.TruongPhongId != phongBan.TruongPhongId)
            {
                var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
                var nv = await nhanVienRepo.GetByIdAsync(request.TruongPhongId.Value);
                if (nv == null || nv.DaXoa) throw new Exception("Nhân viên được chọn làm trưởng phòng không tồn tại.");

                var existPb = await phongBanRepo.GetAsync(p => p.Id != id && p.TruongPhongId == request.TruongPhongId.Value && !p.DaXoa);
                if (existPb.Any())
                {
                    throw new Exception($"Nhân viên này đang là trưởng phòng của phòng ban '{existPb.First().TenPhongBan}'. Mỗi người chỉ được quản lý 1 phòng ban.");
                }
            }

            phongBan.TenPhongBan = request.TenPhongBan.Trim();
            phongBan.MoTa = request.MoTa?.Trim();
            phongBan.TruongPhongId = request.TruongPhongId;
            phongBan.NgayCapNhat = DateTime.UtcNow;

            await phongBanRepo.UpdateAsync(phongBan);
            await _donViCongViec.SaveChangesAsync();

            return await LayPhongBanTheoIdAsync(id) 
                   ?? new PhongBanResponse { Id = phongBan.Id, MaPhongBan = phongBan.MaPhongBan, TenPhongBan = phongBan.TenPhongBan, MoTa = phongBan.MoTa };
        }

        /// <summary>
        /// Xử lý nghiệp vụ xóa dữ liệu: XoaPhongBanAsync
        /// </summary>
        public async Task<bool> XoaPhongBanAsync(Guid id)
        {
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();

            var phongBan = await phongBanRepo.GetByIdAsync(id);
            if (phongBan == null || phongBan.DaXoa)
            {
                throw new Exception($"Không tìm thấy phòng ban với ID: {id}");
            }

            // RÀNG BUỘC TOÀN VẸN: Kiểm tra xem có nhân viên nào đang thuộc phòng ban này không
            var nhanViensInPhong = await nhanVienRepo.GetAsync(x => !x.DaXoa && x.PhongBanId == id);
            if (nhanViensInPhong.Any())
            {
                throw new Exception($"Không thể xóa phòng ban '{phongBan.TenPhongBan}' vì đang có {nhanViensInPhong.Count()} nhân viên thuộc phòng ban này.");
            }

            // Thực hiện Xóa mềm (Soft Delete)
            phongBan.TruongPhongId = null;
            phongBan.DaXoa = true;
            phongBan.NgayCapNhat = DateTime.UtcNow;

            await phongBanRepo.UpdateAsync(phongBan);
            await _donViCongViec.SaveChangesAsync();
            return true;
        }
    }
}


