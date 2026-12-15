using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Constants;
using HRM.Application.DTOs.Chung;
using HRM.Application.DTOs.PhongBan;
using HRM.Application.Exceptions;
using HRM.Application.DTOs.NhanVien;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRM.Application.Services
{
    public class PhongBanService : IPhongBanService
    {
        private readonly IDonViCongViec _donViCongViec;
        private readonly ApplicationDbContext _duLieu;
        private readonly IPhanQuyenService _phanQuyen;
        private readonly DongBoQuyenDuAnService? _dongBoQuyen;

        public PhongBanService(IDonViCongViec donViCongViec, ApplicationDbContext duLieu,
            IPhanQuyenService phanQuyen, DongBoQuyenDuAnService? dongBoQuyen = null)
        {
            _donViCongViec = donViCongViec;
            _duLieu = duLieu;
            _phanQuyen = phanQuyen;
            _dongBoQuyen = dongBoQuyen;
        }

        public async Task<IReadOnlyList<DanhMucPhongBanResponse>> LayDanhMucAsync(CancellationToken huy) =>
            await _duLieu.PhongBan.AsNoTracking().Where(p => !p.DaXoa).OrderBy(p => p.TenPhongBan)
                .Select(p => new DanhMucPhongBanResponse(p.Id, p.MaPhongBan, p.TenPhongBan)).ToListAsync(huy);

        private static IQueryable<NhanVien> UngVienHopLe(IQueryable<NhanVien> nhanVien) => nhanVien.AsNoTracking()
            .Where(n => !n.DaXoa && n.TrangThaiLamViec != TrangThaiLamViec.DaNghi &&
                !n.TaiKhoan!.DaXoa && n.TaiKhoan.TrangThai);

        public async Task<IReadOnlyList<UngVienTruongPhongResponse>> LayUngVienTruongPhongAsync(
            Guid? phongBanId, CancellationToken huy)
        {
            if (phongBanId.HasValue && !await _duLieu.PhongBan.AnyAsync(p => p.Id == phongBanId && !p.DaXoa, huy))
                throw new LoiNghiepVuException(404, "Không tìm thấy phòng ban.");

            // Khi sửa, giữ ứng viên đang phụ trách chính phòng được chọn.
            return await UngVienHopLe(_duLieu.NhanVien).Where(n => !n.QuanLyPhongBans.Any(p => !p.DaXoa && p.Id != phongBanId))
                .OrderBy(n => n.HoTen).ThenBy(n => n.MaNhanVien)
                .Select(n => new UngVienTruongPhongResponse(n.Id, n.MaNhanVien, n.HoTen)).ToListAsync(huy);
        }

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

        private async Task KiemTraPhamViNhanSuAsync(Guid phongBanId)
        {
            var phamVi = await _phanQuyen.LayPhamViNhanSuAsync();
            if (!phamVi.ToanBo && !phamVi.PhongBanIds.Contains(phongBanId))
                throw new LoiNghiepVuException(403, "Bạn không được xem nhân sự của phòng ban này.");
        }

        public async Task<PhanTrangResponse<NhanVienDto>> LayDanhSachNhanVienCuaPhongBanAsync(Guid phongBanId, int trang = 1, int soLuong = 10, string? tuKhoa = null)
        {
            await KiemTraPhamViNhanSuAsync(phongBanId);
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

        private async Task KiemTraQuyenPhanCongAsync()
        {
            if (!await _phanQuyen.CoQuyenAsync(DanhMucChucNang.PHONG_BAN, HoatDong.PhanCongTruongPhong))
                throw new LoiNghiepVuException(403, "Bạn không được thay đổi phân công trưởng phòng.");
        }

        private async Task KiemTraUngVienAsync(Guid nhanVienId, Guid? phongBanId)
        {
            // Khóa cùng ứng viên cho tới khi lưu xong để hai phòng không cùng phân công một người.
            var ungVien = _duLieu.NhanVien.FromSqlInterpolated(
                $"SELECT * FROM [NhanVien] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {nhanVienId}");
            if (!await UngVienHopLe(ungVien).AnyAsync())
                throw new LoiNghiepVuException(404, "Không tìm thấy nhân viên hợp lệ để làm trưởng phòng.");
            var phongKhac = await _duLieu.PhongBan.Where(p => !p.DaXoa && p.Id != phongBanId &&
                p.TruongPhongId == nhanVienId).Select(p => p.TenPhongBan).FirstOrDefaultAsync();
            if (phongKhac != null)
                throw new LoiNghiepVuException(409, $"Nhân viên này đang là trưởng phòng của phòng ban '{phongKhac}'. Mỗi người chỉ được quản lý 1 phòng ban.");
        }

        private async Task<PhongBan> LayDeSuaAsync(Guid id) =>
            await _duLieu.PhongBan.FromSqlInterpolated(
                $"SELECT * FROM [PhongBan] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id}")
                .SingleOrDefaultAsync(p => !p.DaXoa)
            ?? throw new LoiNghiepVuException(404, $"Không tìm thấy phòng ban với ID: {id}");

        public async Task<PhongBanResponse> TaoPhongBanAsync(TaoPhongBanRequest request)
        {
            if (request.TruongPhongId.HasValue)
                await KiemTraQuyenPhanCongAsync();
            await using var giaoDich = await _duLieu.Database.BeginTransactionAsync();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();

            // 1. Kiểm tra trùng Mã phòng ban hoặc Tên phòng ban
            var existings = await phongBanRepo.GetAsync(
                x => !x.DaXoa && (x.MaPhongBan == request.MaPhongBan || x.TenPhongBan == request.TenPhongBan)
            );

            if (existings.Any(x => x.MaPhongBan.Equals(request.MaPhongBan, StringComparison.OrdinalIgnoreCase)))
            {
                throw new LoiNghiepVuException(409, $"Mã phòng ban '{request.MaPhongBan}' đã tồn tại.");
            }

            if (existings.Any(x => x.TenPhongBan.Equals(request.TenPhongBan, StringComparison.OrdinalIgnoreCase)))
            {
                throw new LoiNghiepVuException(409, $"Tên phòng ban '{request.TenPhongBan}' đã tồn tại.");
            }

            if (request.TruongPhongId.HasValue)
                await KiemTraUngVienAsync(request.TruongPhongId.Value, null);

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

            _duLieu.PhongBan.Add(phongBanMoi);
            await _donViCongViec.SaveChangesAsync();
            if (_dongBoQuyen != null && phongBanMoi.TruongPhongId.HasValue)
            {
                await _dongBoQuyen.PhatSuKienThayDoiAsync("TaoPhongBan");
                await _donViCongViec.SaveChangesAsync();
            }
            await giaoDich.CommitAsync();

            return await LayPhongBanTheoIdAsync(phongBanMoi.Id)
                   ?? new PhongBanResponse { Id = phongBanMoi.Id, MaPhongBan = phongBanMoi.MaPhongBan, TenPhongBan = phongBanMoi.TenPhongBan, MoTa = phongBanMoi.MoTa };
        }

        public async Task<PhongBanResponse> CapNhatPhongBanAsync(Guid id, CapNhatPhongBanRequest request)
        {
            await using var giaoDich = await _duLieu.Database.BeginTransactionAsync();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var phongBan = await LayDeSuaAsync(id);
            var doiTruongPhong = request.CoGuiTruongPhong && request.TruongPhongId != phongBan.TruongPhongId;
            if (doiTruongPhong)
                await KiemTraQuyenPhanCongAsync();

            // Kiểm tra trùng tên phòng ban với phòng ban khác
            var duplicateTen = await phongBanRepo.GetAsync(
                x => !x.DaXoa && x.Id != id && x.TenPhongBan == request.TenPhongBan
            );

            if (duplicateTen.Any())
            {
                throw new LoiNghiepVuException(409, $"Tên phòng ban '{request.TenPhongBan}' đã trùng với phòng ban khác.");
            }

            if (doiTruongPhong && request.TruongPhongId.HasValue)
                await KiemTraUngVienAsync(request.TruongPhongId.Value, id);

            phongBan.TenPhongBan = request.TenPhongBan.Trim();
            phongBan.MoTa = request.MoTa?.Trim();
            if (doiTruongPhong)
                phongBan.TruongPhongId = request.TruongPhongId;
            phongBan.NgayCapNhat = DateTime.UtcNow;

            await _donViCongViec.SaveChangesAsync();
            if (_dongBoQuyen != null && doiTruongPhong)
            {
                await _dongBoQuyen.PhatSuKienThayDoiAsync("CapNhatTruongPhong");
                await _donViCongViec.SaveChangesAsync();
            }
            await giaoDich.CommitAsync();

            return await LayPhongBanTheoIdAsync(id)
                   ?? new PhongBanResponse { Id = phongBan.Id, MaPhongBan = phongBan.MaPhongBan, TenPhongBan = phongBan.TenPhongBan, MoTa = phongBan.MoTa };
        }

        public async Task<bool> XoaPhongBanAsync(Guid id)
        {
            await using var giaoDich = await _duLieu.Database.BeginTransactionAsync();
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var phongBan = await LayDeSuaAsync(id);

            // RÀNG BUỘC TOÀN VẸN: Kiểm tra xem có nhân viên nào đang thuộc phòng ban này không
            var nhanViensInPhong = await nhanVienRepo.GetAsync(x => !x.DaXoa && x.PhongBanId == id);
            if (nhanViensInPhong.Any())
            {
                throw new LoiNghiepVuException(409, $"Không thể xóa phòng ban '{phongBan.TenPhongBan}' vì đang có {nhanViensInPhong.Count()} nhân viên thuộc phòng ban này.");
            }

            // Thực hiện Xóa mềm (Soft Delete)
            phongBan.TruongPhongId = null;
            phongBan.DaXoa = true;
            phongBan.NgayCapNhat = DateTime.UtcNow;

            await _donViCongViec.SaveChangesAsync();
            if (_dongBoQuyen != null)
            {
                await _dongBoQuyen.PhatSuKienThayDoiAsync("XoaPhongBan");
                await _donViCongViec.SaveChangesAsync();
            }
            await giaoDich.CommitAsync();
            return true;
        }
    }
}
