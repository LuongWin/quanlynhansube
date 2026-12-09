using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chung;
using HRM.Application.DTOs.NhanVien;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Application.Helpers;
using HRM.Domain.Entities;
using MassTransit;
using HRM.Application.Events;
using HRM.Application.DTOs.Excel;
using Microsoft.Extensions.Logging;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ NhanVienService.
/// </summary>
namespace HRM.Application.Services
{
    public class NhanVienService : INhanVienService
    {
        private readonly IDonViCongViec _donViCongViec;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly IEmailService _emailService;
        private readonly IXuatNhapExcelService _xuatNhapExcelService;
        private readonly ILogger<NhanVienService> _logger;

        public NhanVienService(
            IDonViCongViec donViCongViec, 
            IPublishEndpoint publishEndpoint, 
            IEmailService emailService, 
            IXuatNhapExcelService xuatNhapExcelService,
            ILogger<NhanVienService> logger)
        {
            _donViCongViec = donViCongViec;
            _publishEndpoint = publishEndpoint;
            _emailService = emailService;
            _xuatNhapExcelService = xuatNhapExcelService;
            _logger = logger;
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachTaiKhoanAsync
        /// </summary>
        public async Task<PhanTrangResponse<NhanVienDto>> LayDanhSachTaiKhoanAsync(
            int trang = 1,
            int soLuong = 10,
            string? tuKhoa = null,
            Guid? phongBanId = null,
            Guid? locTheoPhongBan = null,   //  Mới: Trưởng phòng bắt buộc lọc theo phòng của họ
            Guid? chucVuId = null,
            bool? trangThai = null,
            bool? chiLayQuanTriVien = null)
        {
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();

            tuKhoa = tuKhoa?.Trim();

            //  Nếu locTheoPhongBan có giá trị, ép phongBanId = locTheoPhongBan (Trưởng phòng chỉ xem nhân viên phòng mình)
            if (locTheoPhongBan.HasValue)
            {
                phongBanId = locTheoPhongBan.Value;
            }

            var vaiTros = await vaiTroRepo.GetAllAsync();
            var adminRoleIds = vaiTros
                .Where(v => v.MaVaiTro == "ADMIN" || v.MaVaiTro == "DIRECTOR" ||
                            (v.TenVaiTro != null && (v.TenVaiTro.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
                                                     v.TenVaiTro.Contains("Quản trị", StringComparison.OrdinalIgnoreCase) ||
                                                     v.TenVaiTro.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase))))
                .Select(v => v.Id)
                .ToList();

            // Truy vấn phân trang trực tiếp từ Database với bộ lọc
            var (taiKhoans, tongSoDong) = await taiKhoanRepo.LayPhanTrangAsync(
                tk => !tk.DaXoa
                      && (!trangThai.HasValue || tk.TrangThai == trangThai.Value)
                      && (!phongBanId.HasValue || (tk.NhanVien != null && tk.NhanVien.PhongBanId == phongBanId.Value))
                      && (!chucVuId.HasValue || (tk.NhanVien != null && tk.NhanVien.ChucVuId == chucVuId.Value))
                      && (!chiLayQuanTriVien.HasValue || (chiLayQuanTriVien.Value && tk.TaiKhoan_VaiTros.Any(tv => adminRoleIds.Contains(tv.VaiTroId))))
                      && (string.IsNullOrEmpty(tuKhoa)
                          || tk.TenDangNhap.Contains(tuKhoa)
                          || tk.Email.Contains(tuKhoa)
                          || (tk.NhanVien != null && (tk.NhanVien.HoTen.Contains(tuKhoa)
                                                     || tk.NhanVien.MaNhanVien.Contains(tuKhoa)
                                                     || tk.NhanVien.SoDienThoai.Contains(tuKhoa)))),
                trang,
                soLuong,
                q => q.OrderByDescending(x => x.NgayTao),
                tk => tk.TaiKhoan_VaiTros,
                tk => tk.NhanVien!
            );

            var phongBans = await phongBanRepo.GetAllAsync();
            var chucVus = await chucVuRepo.GetAllAsync();

            var result = new List<NhanVienDto>();

            foreach (var tk in taiKhoans)
            {
                var nv = tk.NhanVien;

                var roles = tk.TaiKhoan_VaiTros
                                  .Select(tv => vaiTros.FirstOrDefault(v => v.Id == tv.VaiTroId)?.TenVaiTro ?? "")
                                  .Where(name => !string.IsNullOrEmpty(name))
                                  .ToList();

                var phongBan = nv?.PhongBanId.HasValue == true ? phongBans.FirstOrDefault(p => p.Id == nv.PhongBanId.Value) : null;
                var chucVu = nv?.ChucVuId != null ? chucVus.FirstOrDefault(c => c.Id == nv.ChucVuId) : null;

                result.Add(new NhanVienDto
                {
                    Id = nv?.Id ?? Guid.NewGuid(), // Fake ID nếu chưa có nhân viên
                    TaiKhoanId = tk.Id,
                    MaNhanVien = nv?.MaNhanVien ?? "TEMP",
                    TenDangNhap = tk.TenDangNhap ?? "",
                    HoTen = nv?.HoTen ?? tk.TenDangNhap ?? "Chưa có thông tin",
                    Email = tk.Email,
                    VaiTros = roles,
                    TrangThai = tk.TrangThai,
                    NgayTao = nv?.NgayTao ?? tk.NgayTao,
                    NgaySinh = nv?.NgaySinh,
                    GioiTinh = nv?.GioiTinh.ToString() ?? null,
                    SoDienThoai = nv?.SoDienThoai ?? null,
                    DiaChi = nv?.DiaChi ?? null,
                    QueQuan = nv?.QueQuan,
                    TrinhDoHocVan = nv?.TrinhDoHocVan,
                    Cccd = nv?.CCCD,
                    DanToc = nv?.DanToc,
                    PhongBanId = nv?.PhongBanId,
                    TenPhongBan = phongBan?.TenPhongBan,
                    LaTruongPhong = nv != null && phongBan != null && phongBan.TruongPhongId == nv.Id,
                    ChucVuId = nv?.ChucVuId,
                    TenChucVu = chucVu?.TenChucVu,
                    AnhDaiDien = nv?.AnhDaiDien
                });
            }

            // Tính toán thống kê trên toàn bộ phạm vi tài khoản (áp dụng theo phân quyền nếu là Trưởng phòng, không bị ảnh hưởng bởi bộ lọc trangThai/Admin tạm thời)
            var allScopedAccounts = await taiKhoanRepo.GetAsync(
                tk => !tk.DaXoa && (!locTheoPhongBan.HasValue || (tk.NhanVien != null && tk.NhanVien.PhongBanId == locTheoPhongBan.Value)),
                tk => tk.TaiKhoan_VaiTros,
                tk => tk.NhanVien!
            );
            var listAllScoped = allScopedAccounts.ToList();
            int tongToanBo = listAllScoped.Count;
            int soLuongHoatDong = listAllScoped.Count(x => x.TrangThai);
            int soLuongDaKhoa = listAllScoped.Count(x => !x.TrangThai);
            int soLuongQuanTriVien = listAllScoped.Count(tk => tk.TaiKhoan_VaiTros.Any(tv => adminRoleIds.Contains(tv.VaiTroId)));

            return new PhanTrangResponse<NhanVienDto>
            {
                TongSoDong = tongSoDong,
                TongToanBo = tongToanBo,
                TrangHienTai = trang,
                SoDongTrenTrang = soLuong,
                DanhSach = result,
                SoLuongHoatDong = soLuongHoatDong,
                SoLuongDaKhoa = soLuongDaKhoa,
                SoLuongQuanTriVien = soLuongQuanTriVien
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachNhanVienAsync
        /// </summary>
        public async Task<IEnumerable<NhanVienDto>> LayDanhSachNhanVienAsync()
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();

            // Lấy nhân viên chưa bị xóa (DaXoa = false) - Include TaiKhoan
            var nhanViens = await nhanVienRepo.GetAsync(nv => !nv.DaXoa, nv => nv.TaiKhoan!);
            
            // Lấy tất cả vai trò, phòng ban, chức vụ
            var vaiTros = await vaiTroRepo.GetAllAsync();
            var phongBans = await phongBanRepo.GetAllAsync();
            var chucVus = await chucVuRepo.GetAllAsync();

            var result = new List<NhanVienDto>();

            foreach (var nv in nhanViens)
            {
                var tk = nv.TaiKhoan;
                if (tk == null || tk.DaXoa) continue;

                // Lấy vai trò của tài khoản
                var taiKhoanVaiTros = await taiKhoanRepo.GetAsync(t => t.Id == nv.TaiKhoanId, t => t.TaiKhoan_VaiTros);
                var tkVT = taiKhoanVaiTros.FirstOrDefault();
                
                var roles = new List<string>();
                if (tkVT?.TaiKhoan_VaiTros != null)
                {
                    roles = tkVT.TaiKhoan_VaiTros
                                      .Select(tv => vaiTros.FirstOrDefault(v => v.Id == tv.VaiTroId)?.TenVaiTro ?? "")
                                      .Where(name => !string.IsNullOrEmpty(name))
                                      .ToList();
                }

                var phongBan = nv.PhongBanId.HasValue ? phongBans.FirstOrDefault(p => p.Id == nv.PhongBanId.Value) : null;
                var chucVu = chucVus.FirstOrDefault(c => c.Id == nv.ChucVuId);

                result.Add(new NhanVienDto
                {
                    Id = nv.Id,
                    TaiKhoanId = nv.TaiKhoanId,
                    MaNhanVien = nv.MaNhanVien,
                    TenDangNhap = tk.TenDangNhap ?? "",
                    HoTen = nv.HoTen,
                    Email = tk.Email,
                    VaiTros = roles,
                    TrangThai = tk.TrangThai,
                    NgayTao = nv.NgayTao,
                    NgaySinh = nv.NgaySinh,
                    GioiTinh = nv.GioiTinh.ToString(),
                    SoDienThoai = nv.SoDienThoai,
                    DiaChi = nv.DiaChi,
                    QueQuan = nv.QueQuan,
                    TrinhDoHocVan = nv.TrinhDoHocVan,
                    Cccd = nv.CCCD,
                    DanToc = nv.DanToc,
                    PhongBanId = nv.PhongBanId,
                    TenPhongBan = phongBan?.TenPhongBan,
                    LaTruongPhong = phongBan != null && phongBan.TruongPhongId == nv.Id,
                    ChucVuId = nv.ChucVuId,
                    TenChucVu = chucVu?.TenChucVu,
                    AnhDaiDien = nv.AnhDaiDien
                });
            }

            return result;
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayChiTietNhanVienAsync
        /// </summary>
        public async Task<NhanVienChiTietDto> LayChiTietNhanVienAsync(Guid nhanVienId)
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();

            var nhanVien = await nhanVienRepo.GetByIdAsync(nhanVienId);
            if (nhanVien == null || nhanVien.DaXoa)
            {
                var nhanViens = await nhanVienRepo.GetAsync(nv => nv.TaiKhoanId == nhanVienId && !nv.DaXoa);
                nhanVien = nhanViens.FirstOrDefault();
            }

            if (nhanVien == null || nhanVien.DaXoa)
            {
                var taiKhoanOnly = await taiKhoanRepo.GetByIdAsync(nhanVienId);
                if (taiKhoanOnly != null && !taiKhoanOnly.DaXoa)
                {
                    var allRoles = await vaiTroRepo.GetAllAsync();
                    var userRoles = taiKhoanOnly.TaiKhoan_VaiTros?
                        .Select(tv => allRoles.FirstOrDefault(v => v.Id == tv.VaiTroId)?.TenVaiTro ?? "")
                        .Where(name => !string.IsNullOrEmpty(name))
                        .ToList() ?? new List<string>();

                    return new NhanVienChiTietDto
                    {
                        Id = Guid.Empty,
                        TaiKhoanId = taiKhoanOnly.Id,
                        TenDangNhap = taiKhoanOnly.TenDangNhap,
                        MaNhanVien = "ADMIN",
                        HoTen = "Quản trị viên",
                        Email = taiKhoanOnly.Email,
                        TenPhongBan = "Ban Quản Trị",
                        TenChucVu = "Quản trị viên hệ thống",
                        VaiTros = userRoles,
                        NgayTao = taiKhoanOnly.NgayTao,
                        NgayVaoLam = taiKhoanOnly.NgayTao,
                        TrangThaiLamViec = "DangLamViec"
                    };
                }
                throw new Exception("Nhân viên không tồn tại hoặc đã bị xóa.");
            }

            var taiKhoans = await taiKhoanRepo.GetAsync(t => t.Id == nhanVien.TaiKhoanId, t => t.TaiKhoan_VaiTros);
            var taiKhoan = taiKhoans.FirstOrDefault();
            var vaiTros = await vaiTroRepo.GetAllAsync();
            var roles = taiKhoan?.TaiKhoan_VaiTros
                                  .Select(tv => vaiTros.FirstOrDefault(v => v.Id == tv.VaiTroId)?.TenVaiTro ?? "")
                                  .Where(name => !string.IsNullOrEmpty(name))
                                  .ToList() ?? new List<string>();

            var phongBan = nhanVien.PhongBanId.HasValue ? await phongBanRepo.GetByIdAsync(nhanVien.PhongBanId.Value) : null;
            var chucVu = nhanVien.ChucVuId != Guid.Empty ? await chucVuRepo.GetByIdAsync(nhanVien.ChucVuId) : null;

            string tenChucVuHienThi = chucVu?.TenChucVu ?? "";
            if (string.IsNullOrEmpty(tenChucVuHienThi))
            {
                if (roles.Any(r => r.Contains("Admin", StringComparison.OrdinalIgnoreCase) || r.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase)))
                    tenChucVuHienThi = "Quản trị viên / Giám đốc";
                else if (roles.Any(r => r.Contains("Manager", StringComparison.OrdinalIgnoreCase) || r.Contains("Quản lý", StringComparison.OrdinalIgnoreCase) || r.Contains("Trưởng phòng", StringComparison.OrdinalIgnoreCase)))
                    tenChucVuHienThi = "Quản lý / Trưởng phòng";
                else
                    tenChucVuHienThi = "Nhân viên";
            }

            return new NhanVienChiTietDto
            {
                Id = nhanVien.Id,
                TaiKhoanId = nhanVien.TaiKhoanId,
                TenDangNhap = taiKhoan?.TenDangNhap ?? "",
                MaNhanVien = nhanVien.MaNhanVien,
                HoTen = nhanVien.HoTen,
                NgaySinh = nhanVien.NgaySinh,
                GioiTinh = nhanVien.GioiTinh.ToString(),
                SoDienThoai = nhanVien.SoDienThoai,
                DiaChi = nhanVien.DiaChi,
                QueQuan = nhanVien.QueQuan,
                TrinhDoHocVan = nhanVien.TrinhDoHocVan,
                CCCD = nhanVien.CCCD,
                DanToc = nhanVien.DanToc,
                AnhDaiDien = nhanVien.AnhDaiDien,
                AnhTheNhanVien = nhanVien.AnhTheNhanVien,
                NgayVaoLam = nhanVien.NgayVaoLam != default ? nhanVien.NgayVaoLam : nhanVien.NgayTao,
                TrangThaiLamViec = nhanVien.TrangThaiLamViec.ToString(),
                LuongCoBan = nhanVien.LuongCoBan,
                Email = taiKhoan?.Email ?? "",
                TenPhongBan = phongBan?.TenPhongBan ?? "Chưa phân bổ phòng ban",
                LaTruongPhong = phongBan != null && phongBan.TruongPhongId == nhanVien.Id,
                TenChucVu = tenChucVuHienThi,
                VaiTros = roles,
                NgayTao = nhanVien.NgayTao
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ cập nhật: CapNhatHoSoCaNhanAsync
        /// </summary>
        public async Task<CapNhatHoSoCaNhanDto> CapNhatHoSoCaNhanAsync(Guid nhanVienId, CapNhatHoSoCaNhanRequest request)
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();

            var nhanVien = await nhanVienRepo.GetByIdAsync(nhanVienId);
            if (nhanVien == null || nhanVien.DaXoa)
            {
                var nhanViens = await nhanVienRepo.GetAsync(nv => nv.TaiKhoanId == nhanVienId && !nv.DaXoa);
                nhanVien = nhanViens.FirstOrDefault();
            }

            if (nhanVien == null || nhanVien.DaXoa)
            {
                throw new Exception("Nhân viên không tồn tại hoặc đã bị xóa.");
            }

            // Cập nhật thông tin cá nhân
            if (!string.IsNullOrEmpty(request.HoTen))
                nhanVien.HoTen = request.HoTen;

            if (request.NgaySinh != default)
                nhanVien.NgaySinh = request.NgaySinh;

            // Kiểm tra và cập nhật Số điện thoại (Chặn trùng lặp)
            if (!string.IsNullOrWhiteSpace(request.SoDienThoai))
            {
                var phoneTrim = request.SoDienThoai.Trim();
                if (phoneTrim != nhanVien.SoDienThoai)
                {
                    var existingPhone = await nhanVienRepo.GetAsync(nv => nv.SoDienThoai == phoneTrim && nv.Id != nhanVien.Id && !nv.DaXoa);
                    if (existingPhone.Any())
                    {
                        throw new Exception("Số điện thoại này đã được đăng ký bởi một nhân sự khác trong hệ thống.");
                    }
                    nhanVien.SoDienThoai = phoneTrim;
                }
            }

            if (!string.IsNullOrEmpty(request.DiaChi))
                nhanVien.DiaChi = request.DiaChi;

            if (request.QueQuan != null)
                nhanVien.QueQuan = request.QueQuan;

            if (request.TrinhDoHocVan != null)
                nhanVien.TrinhDoHocVan = request.TrinhDoHocVan;

            // Kiểm tra và cập nhật CCCD (Chặn trùng lặp)
            if (!string.IsNullOrWhiteSpace(request.CCCD))
            {
                var cccdTrim = request.CCCD.Trim();
                if (cccdTrim != nhanVien.CCCD)
                {
                    var existingCccd = await nhanVienRepo.GetAsync(nv => nv.CCCD == cccdTrim && nv.Id != nhanVien.Id && !nv.DaXoa);
                    if (existingCccd.Any())
                    {
                        throw new Exception("Số Căn cước công dân (CCCD) này đã được đăng ký cho một nhân sự khác trong hệ thống.");
                    }
                    nhanVien.CCCD = cccdTrim;
                }
            }

            if (request.DanToc != null)
                nhanVien.DanToc = request.DanToc;

            if (!string.IsNullOrEmpty(request.AnhDaiDien))
                nhanVien.AnhDaiDien = request.AnhDaiDien;

            if (!string.IsNullOrEmpty(request.GioiTinh))
                nhanVien.GioiTinh = ChuyenDoiGioiTinh(request.GioiTinh);

            // Cập nhật email tài khoản nếu có (Chặn trùng lặp)
            if (!string.IsNullOrWhiteSpace(request.Email))
            {
                var emailTrim = request.Email.Trim().ToLowerInvariant();
                var taiKhoan = await taiKhoanRepo.GetByIdAsync(nhanVien.TaiKhoanId);
                if (taiKhoan != null && !taiKhoan.DaXoa && taiKhoan.Email.ToLowerInvariant() != emailTrim)
                {
                    var existingEmail = await taiKhoanRepo.GetAsync(t => t.Email.ToLower() == emailTrim && t.Id != taiKhoan.Id && !t.DaXoa);
                    if (existingEmail.Any())
                    {
                        throw new Exception("Email này đã được sử dụng bởi một tài khoản khác trong hệ thống.");
                    }
                    taiKhoan.Email = emailTrim;
                    taiKhoan.NgayCapNhat = DateTime.UtcNow;
                    await taiKhoanRepo.UpdateAsync(taiKhoan);
                }
            }

            nhanVien.NgayCapNhat = DateTime.UtcNow;

            await nhanVienRepo.UpdateAsync(nhanVien);
            await _donViCongViec.SaveChangesAsync();

            var currentTaiKhoan = await taiKhoanRepo.GetByIdAsync(nhanVien.TaiKhoanId);

            return new CapNhatHoSoCaNhanDto
            {
                Id = nhanVien.Id,
                MaNhanVien = nhanVien.MaNhanVien,
                HoTen = nhanVien.HoTen,
                SoDienThoai = nhanVien.SoDienThoai,
                DiaChi = nhanVien.DiaChi,
                QueQuan = nhanVien.QueQuan,
                TrinhDoHocVan = nhanVien.TrinhDoHocVan,
                CCCD = nhanVien.CCCD,
                DanToc = nhanVien.DanToc,
                AnhDaiDien = nhanVien.AnhDaiDien,
                Email = currentTaiKhoan?.Email,
                NgaySinh = nhanVien.NgaySinh,
                GioiTinh = nhanVien.GioiTinh.ToString(),
                NgayCapNhat = nhanVien.NgayCapNhat ?? DateTime.UtcNow
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ cập nhật: CapNhatAnhTheAsync
        /// </summary>
        public async Task<UploadAnhTheResponse> CapNhatAnhTheAsync(Guid nhanVienId, string? duongDanAnh)
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();

            var nhanVien = await nhanVienRepo.GetByIdAsync(nhanVienId);
            if (nhanVien == null || nhanVien.DaXoa)
            {
                var nhanViens = await nhanVienRepo.GetAsync(nv => nv.TaiKhoanId == nhanVienId && !nv.DaXoa);
                nhanVien = nhanViens.FirstOrDefault();
            }

            if (nhanVien == null || nhanVien.DaXoa)
            {
                throw new Exception("Nhân viên không tồn tại hoặc đã bị xóa.");
            }

            nhanVien.AnhTheNhanVien = duongDanAnh;
            nhanVien.NgayCapNhat = DateTime.UtcNow;

            await nhanVienRepo.UpdateAsync(nhanVien);
            await _donViCongViec.SaveChangesAsync();

            return new UploadAnhTheResponse
            {
                Id = nhanVien.Id,
                MaNhanVien = nhanVien.MaNhanVien,
                HoTen = nhanVien.HoTen,
                AnhTheNhanVien = nhanVien.AnhTheNhanVien,
                NgayCapNhat = nhanVien.NgayCapNhat ?? DateTime.UtcNow
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ cập nhật: CapNhatAnhDaiDienAsync
        /// </summary>
        public async Task<CapNhatAnhDaiDienDto> CapNhatAnhDaiDienAsync(Guid nhanVienId, string? duongDanAnh)
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();

            var nhanVien = await nhanVienRepo.GetByIdAsync(nhanVienId);
            if (nhanVien == null || nhanVien.DaXoa)
            {
                var nhanViens = await nhanVienRepo.GetAsync(nv => nv.TaiKhoanId == nhanVienId && !nv.DaXoa);
                nhanVien = nhanViens.FirstOrDefault();
            }

            if (nhanVien == null || nhanVien.DaXoa)
            {
                throw new Exception("Nhân viên không tồn tại hoặc đã bị xóa.");
            }

            nhanVien.AnhDaiDien = duongDanAnh;
            nhanVien.NgayCapNhat = DateTime.UtcNow;

            await nhanVienRepo.UpdateAsync(nhanVien);
            await _donViCongViec.SaveChangesAsync();

            return new CapNhatAnhDaiDienDto
            {
                Id = nhanVien.Id,
                MaNhanVien = nhanVien.MaNhanVien,
                HoTen = nhanVien.HoTen,
                AnhDaiDien = nhanVien.AnhDaiDien,
                NgayCapNhat = nhanVien.NgayCapNhat ?? DateTime.UtcNow
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ thêm mới: TaoNhanVienAsync
        /// </summary>
        public async Task<TaoNhanVienResponse> TaoNhanVienAsync(
            TaoNhanVienRequest request,
            string currentUserRole,
            Guid? currentPhongBanId = null)  //  Mới: Phòng ban của Trưởng phòng (nếu có)
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var nhatKyRepo = _donViCongViec.Repository<NhatKyHoatDong>();

            // 1. Kiểm tra quyền
            bool isAdminOrDirector = currentUserRole.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
                                     currentUserRole.Contains("ADMIN", StringComparison.OrdinalIgnoreCase) ||
                                     currentUserRole.Contains("Director", StringComparison.OrdinalIgnoreCase) ||
                                     currentUserRole.Contains("DIRECTOR", StringComparison.OrdinalIgnoreCase) ||
                                     currentUserRole.Contains("Quản trị viên", StringComparison.OrdinalIgnoreCase) ||
                                     currentUserRole.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase);

            bool isTruongPhong = currentPhongBanId.HasValue;

            if (!isAdminOrDirector && !isTruongPhong)
            {
                throw new UnauthorizedAccessException("Chỉ Admin, Giám đốc, hoặc Trưởng phòng mới có quyền tạo nhân viên.");
            }

            //  Nếu là Trưởng phòng, ép phongBanId = currentPhongBanId (bỏ qua giá trị client gửi lên)
            if (isTruongPhong && currentPhongBanId.HasValue)
            {
                request.PhongBanId = currentPhongBanId.Value;
                _logger.LogInformation("Trưởng phòng {PhongBanId} tạo nhân viên mới", currentPhongBanId.Value);
            }

            // 2. Kiểm tra tên đăng nhập và email trùng
            var existingAccounts = await taiKhoanRepo.GetAsync(tk => 
                !tk.DaXoa && (tk.TenDangNhap == request.TenDangNhap || tk.Email == request.Email));
            if (existingAccounts.Any(tk => tk.TenDangNhap == request.TenDangNhap))
                throw new Exception("Tên đăng nhập đã tồn tại.");
            if (existingAccounts.Any(tk => tk.Email == request.Email))
                throw new Exception("Email đã được sử dụng.");

            await _donViCongViec.BeginTransactionAsync();
            try
            {
                // 3. Xử lý mật khẩu ngẫu nhiên nếu không nhập
                string rawPassword = request.MatKhau ?? string.Empty;
                if (string.IsNullOrEmpty(rawPassword))
                {
                    rawPassword = $"Hrm@{DateTime.Now.Millisecond}{new Random().Next(1000, 9999)}!";
                }
                
                PasswordHelper.KiemTraDoPhucTap(rawPassword);
                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(rawPassword);

                var taiKhoan = new TaiKhoan
                {
                    TenDangNhap = request.TenDangNhap,
                    Email = request.Email,
                    MatKhauHash = hashedPassword,
                    TrangThai = true,
                    LaDangNhapLanDau = true,
                    NgayTao = DateTime.UtcNow
                };

                await taiKhoanRepo.AddAsync(taiKhoan);
                await _donViCongViec.SaveChangesAsync();

                // 4. Tạo nhân viên
                Guid chucVuId = request.ChucVuId ?? Guid.Empty;
                if (chucVuId == Guid.Empty)
                {
                    var allCvs = await chucVuRepo.GetAsync(cv => !cv.DaXoa);
                    var userChucVu = allCvs.FirstOrDefault(cv => 
                        (cv.TenChucVu?.Contains("Nhân viên", StringComparison.OrdinalIgnoreCase) == true ||
                         cv.TenChucVu?.Contains("Lập trình viên", StringComparison.OrdinalIgnoreCase) == true ||
                         cv.TenChucVu?.Contains("Chuyên viên", StringComparison.OrdinalIgnoreCase) == true ||
                         cv.TenChucVu?.Contains("Thực tập sinh", StringComparison.OrdinalIgnoreCase) == true) &&
                        !cv.TenChucVu.Contains("Trưởng phòng", StringComparison.OrdinalIgnoreCase));
                    
                    chucVuId = userChucVu?.Id ?? allCvs.FirstOrDefault()?.Id ?? Guid.Empty;
                }

                //  Kiểm tra quyền của Trưởng phòng: chỉ được chọn chức vụ cấp dưới, không được chọn Trưởng phòng / Giám đốc / Admin
                if (isTruongPhong)
                {
                    if (request.LaTruongPhong)
                    {
                        throw new UnauthorizedAccessException("Trưởng phòng không thể chỉ định quyền Trưởng phòng cho người khác.");
                    }

                    if (chucVuId != Guid.Empty)
                    {
                        await KiemTraQuyenChucVuTruongPhongAsync(chucVuId);
                    }
                }

                // Gán vai trò theo chức vụ (nếu có)
                var chucVuToAssign = await chucVuRepo.GetByIdAsync(chucVuId);
                if (chucVuToAssign?.VaiTroId != null)
                {
                    taiKhoan.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro
                    {
                        TaiKhoanId = taiKhoan.Id,
                        VaiTroId = chucVuToAssign.VaiTroId.Value
                    });
                    await taiKhoanRepo.UpdateAsync(taiKhoan);
                    await _donViCongViec.SaveChangesAsync();
                }

                // Xử lý Race Condition mã nhân viên
                string maNhanVien = "";
                int retryCount = 0;
                bool isUnique = false;
                
                while (!isUnique && retryCount < 5)
                {
                    var count = (await nhanVienRepo.GetAllAsync()).Count;
                    maNhanVien = $"NV-{(count + 1 + retryCount).ToString("D4")}";
                    var existing = await nhanVienRepo.GetAsync(x => x.MaNhanVien == maNhanVien);
                    if (!existing.Any())
                    {
                        isUnique = true;
                    }
                    retryCount++;
                }

                if (!isUnique)
                {
                    maNhanVien = $"NV-{DateTime.UtcNow:yyMMddHHmmss}";
                }

                // Tự động xác định Quản lý trực tiếp (Trưởng phòng của phòng ban)
                Guid? quanLyTrucTiepId = null;
                if (request.PhongBanId.HasValue)
                {
                    var phongBanTarget = await phongBanRepo.GetByIdAsync(request.PhongBanId.Value);
                    if (phongBanTarget != null && phongBanTarget.TruongPhongId.HasValue)
                    {
                        quanLyTrucTiepId = phongBanTarget.TruongPhongId.Value;
                    }
                }

                var nhanVien = new NhanVien
                {
                    TaiKhoanId = taiKhoan.Id,
                    MaNhanVien = maNhanVien,
                    HoTen = request.HoTen,
                    NgaySinh = request.NgaySinh,
                    GioiTinh = ChuyenDoiGioiTinh(request.GioiTinh),
                    SoDienThoai = request.SoDienThoai ?? string.Empty,
                    DiaChi = request.DiaChi ?? string.Empty,
                    QueQuan = request.QueQuan,
                    TrinhDoHocVan = request.TrinhDoHocVan,
                    CCCD = request.CCCD,
                    DanToc = request.DanToc,
                    AnhDaiDien = request.AnhDaiDien,
                    ChucVuId = chucVuId,
                    PhongBanId = request.PhongBanId,
                    QuanLyTrucTiepId = quanLyTrucTiepId,
                    NgayVaoLam = request.NgayVaoLam ?? DateTime.UtcNow,
                    TrangThaiLamViec = HRM.Domain.Enums.TrangThaiLamViec.DangLamViec,
                    NgayTao = DateTime.UtcNow
                };

                await nhanVienRepo.AddAsync(nhanVien);
                await _donViCongViec.SaveChangesAsync();

                // Xử lý gán Trưởng phòng (dựa vào cờ LaTruongPhong hoặc chức vụ Trưởng phòng)
                bool isManager = request.LaTruongPhong || (chucVuToAssign?.TenChucVu != null && chucVuToAssign.TenChucVu.Contains("Trưởng phòng", StringComparison.OrdinalIgnoreCase));
                if (isManager && request.PhongBanId.HasValue)
                {
                    var phongBan = await phongBanRepo.GetByIdAsync(request.PhongBanId.Value);
                    if (phongBan != null)
                    {
                        // Nếu phòng ban đã có trưởng phòng khác, sẽ tự động thay thế
                        if (phongBan.TruongPhongId.HasValue && phongBan.TruongPhongId != nhanVien.Id)
                        {
                            // Xóa quyền trưởng phòng cũ (cập nhật phòng ban hiện tại của người cũ)
                            var oldManagerId = phongBan.TruongPhongId.Value;
                            var oldManager = await nhanVienRepo.GetByIdAsync(oldManagerId);
                            if (oldManager != null && oldManager.PhongBanId.HasValue)
                            {
                                var oldManagerPhongBan = await phongBanRepo.GetByIdAsync(oldManager.PhongBanId.Value);
                                if (oldManagerPhongBan != null && oldManagerPhongBan.TruongPhongId == oldManagerId)
                                {
                                    oldManagerPhongBan.TruongPhongId = null;
                                    await phongBanRepo.UpdateAsync(oldManagerPhongBan);
                                }
                            }
                        }
                        // Gán trưởng phòng mới
                        phongBan.TruongPhongId = nhanVien.Id;
                        await phongBanRepo.UpdateAsync(phongBan);

                        // Trưởng phòng thì không có quản lý trực tiếp trong phòng
                        nhanVien.QuanLyTrucTiepId = null;
                        await nhanVienRepo.UpdateAsync(nhanVien);

                        // Cập nhật tất cả nhân viên khác trong cùng phòng ban trỏ về Trưởng phòng mới
                        var thanhVienPhong = await nhanVienRepo.GetAsync(nv => nv.PhongBanId == phongBan.Id && nv.Id != nhanVien.Id && !nv.DaXoa);
                        foreach (var tv in thanhVienPhong)
                        {
                            tv.QuanLyTrucTiepId = nhanVien.Id;
                            await nhanVienRepo.UpdateAsync(tv);
                        }
                        await _donViCongViec.SaveChangesAsync();
                    }
                }

                // 5. Ghi Audit Log
                var nhatKy = new NhatKyHoatDong
                {
                    TenBang = "NhanVien",
                    HanhDong = "TẠO MỚI",
                    DuLieuMoi = $"Mã NV: {maNhanVien}, Tên: {nhanVien.HoTen}, Email: {taiKhoan.Email}",
                    ThoiGian = DateTime.UtcNow
                };
                await nhatKyRepo.AddAsync(nhatKy);
                await _donViCongViec.SaveChangesAsync();

                await _donViCongViec.CommitTransactionAsync();

                // 6. Gửi email trực tiếp (không qua RabbitMQ để đảm bảo gửi được ngay)
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var subject = "Chào mừng bạn gia nhập công ty - HRM System";
                        var body = $@"<h2>Xin chào <b>{nhanVien.HoTen}</b>,</h2>
<p>Tài khoản của bạn đã được tạo thành công trên Hệ thống Quản lý Nhân sự <b>HRM</b>.</p>
<table border='1' cellpadding='10' cellspacing='0' style='border-collapse:collapse; font-family:Arial;'>
    <tr style='background:#f2f2f2;'><td><b>Tên đăng nhập</b></td><td><b>{taiKhoan.TenDangNhap}</b></td></tr>
    <tr><td><b>Mật khẩu tạm thời</b></td><td><b>{rawPassword}</b></td></tr>
</table>
<br/><p style='color:red;'><b> Lưu ý:</b> Vui lòng đổi mật khẩu ngay trong lần đăng nhập đầu tiên.</p>
<p>Trân trọng,<br/><b>HRM System</b></p>";
                        await _emailService.SendEmailAsync(taiKhoan.Email, subject, body);
                        _logger.LogInformation(" Gửi email chào mừng thành công tới {Email}", taiKhoan.Email);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, " Lỗi gửi email chào mừng tới {Email}", taiKhoan.Email);
                    }
                });

                // 7. (Giữ lại) Publish event cho các consumer khác nếu cần
                await _publishEndpoint.Publish(new TaiKhoanMoiDuocTaoEvent
                {
                    Email = taiKhoan.Email,
                    HoTen = nhanVien.HoTen,
                    TenDangNhap = taiKhoan.TenDangNhap,
                    MatKhau = rawPassword
                });

                return new TaoNhanVienResponse
                {
                    NhanVienId = nhanVien.Id,
                    TaiKhoanId = taiKhoan.Id,
                    MaNhanVien = nhanVien.MaNhanVien,
                    HoTen = nhanVien.HoTen,
                    Email = taiKhoan.Email,
                    TenDangNhap = taiKhoan.TenDangNhap,
                    NgayTao = nhanVien.NgayTao
                };
            }
            catch (Exception)
            {
                await _donViCongViec.RollbackTransactionAsync();
                throw;
            }
        }

        /// <summary>
        /// Xử lý nghiệp vụ cập nhật: CapNhatNhanVienAsync
        /// </summary>
        public async Task<CapNhatNhanVienResponse> CapNhatNhanVienAsync(Guid nhanVienId, CapNhatNhanVienRequest request, string currentUserRole, Guid? currentPhongBanId = null, Guid? currentUserId = null)
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();

            // Lấy thông tin nhân viên trước
            var nhanVien = await nhanVienRepo.GetByIdAsync(nhanVienId);
            if (nhanVien == null || nhanVien.DaXoa)
            {
                var nhanViens = await nhanVienRepo.GetAsync(nv => nv.TaiKhoanId == nhanVienId && !nv.DaXoa);
                nhanVien = nhanViens.FirstOrDefault();
            }

            if (nhanVien == null || nhanVien.DaXoa)
                throw new Exception("Nhân viên không tồn tại hoặc đã bị xóa.");

            // 1. Kiểm tra quyền
            bool isAdmin = currentUserRole.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
                          currentUserRole.Contains("Quản trị viên", StringComparison.OrdinalIgnoreCase);
            bool isHR = currentUserRole.Contains("HR", StringComparison.OrdinalIgnoreCase) ||
                       currentUserRole.Contains("Nhân sự", StringComparison.OrdinalIgnoreCase);
            bool isDirector = currentUserRole.Contains("Director", StringComparison.OrdinalIgnoreCase) ||
                             currentUserRole.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase);
            bool isTruongPhong = currentPhongBanId.HasValue;

            //  Kiểm tra xem có phải chính nhân viên này đang tự chỉnh sửa hồ sơ của mình không
            bool isSelf = currentUserId.HasValue && 
                         (nhanVien.Id == currentUserId.Value || nhanVien.TaiKhoanId == currentUserId.Value);

            bool isAuthorized = isAdmin || isHR || isDirector || isTruongPhong || isSelf;

            if (!isAuthorized)
            {
                throw new UnauthorizedAccessException("Bạn không có quyền chỉnh sửa nhân viên này.");
            }

            // Nếu là chính nhân viên tự chỉnh sửa (và không phải Admin/HR/Director/Trưởng phòng)
            // thì giữ nguyên phòng ban và chức vụ hiện tại
            if (isSelf && !isAdmin && !isHR && !isDirector && !isTruongPhong)
            {
                request.PhongBanId = nhanVien.PhongBanId;
                request.ChucVuId = nhanVien.ChucVuId;
            }

            await _donViCongViec.BeginTransactionAsync();

            try
            {

                // 3. Kiểm tra quyền cho Trưởng phòng: chỉ được chỉnh sửa nhân viên trong phòng mình
                if (isTruongPhong && nhanVien.PhongBanId != currentPhongBanId)
                {
                    _logger.LogWarning("Trưởng phòng {CurrentPhongBanId} cố gắng chỉnh sửa nhân viên {NhanVienId} từ phòng khác {NhanVienPhongBanId}",
                        currentPhongBanId, nhanVienId, nhanVien.PhongBanId);
                    throw new UnauthorizedAccessException("Bạn chỉ có quyền chỉnh sửa nhân viên trong phòng ban của mình.");
                }

                // 4. Kiểm tra: Nếu là Trưởng phòng cố gắng thay đổi phòng ban, không cho phép
                if (isTruongPhong && request.PhongBanId.HasValue && request.PhongBanId != nhanVien.PhongBanId)
                {
                    _logger.LogWarning("Trưởng phòng {CurrentPhongBanId} cố gắng thay đổi phòng ban cho nhân viên {NhanVienId}",
                        currentPhongBanId, nhanVienId);
                    throw new UnauthorizedAccessException("Trưởng phòng không thể thay đổi phòng ban cho nhân viên.");
                }

                // 5. Cập nhật thông tin nhân viên
                if (!string.IsNullOrEmpty(request.HoTen))
                    nhanVien.HoTen = request.HoTen;
                if (request.NgaySinh.HasValue)
                    nhanVien.NgaySinh = request.NgaySinh.Value;
                if (!string.IsNullOrEmpty(request.GioiTinh))
                    nhanVien.GioiTinh = ChuyenDoiGioiTinh(request.GioiTinh);
                // Kiểm tra và cập nhật Số điện thoại (Chặn trùng lặp)
                if (!string.IsNullOrWhiteSpace(request.SoDienThoai))
                {
                    var phoneTrim = request.SoDienThoai.Trim();
                    if (phoneTrim != nhanVien.SoDienThoai)
                    {
                        var existingPhone = await nhanVienRepo.GetAsync(nv => nv.SoDienThoai == phoneTrim && nv.Id != nhanVien.Id && !nv.DaXoa);
                        if (existingPhone.Any())
                        {
                            throw new Exception("Số điện thoại này đã được đăng ký bởi một nhân sự khác trong hệ thống.");
                        }
                        nhanVien.SoDienThoai = phoneTrim;
                    }
                }

                if (!string.IsNullOrEmpty(request.DiaChi))
                    nhanVien.DiaChi = request.DiaChi;
                if (!string.IsNullOrEmpty(request.QueQuan))
                    nhanVien.QueQuan = request.QueQuan;
                if (!string.IsNullOrEmpty(request.TrinhDoHocVan))
                    nhanVien.TrinhDoHocVan = request.TrinhDoHocVan;

                // Kiểm tra và cập nhật CCCD (Chặn trùng lặp)
                if (!string.IsNullOrWhiteSpace(request.CCCD))
                {
                    var cccdTrim = request.CCCD.Trim();
                    if (cccdTrim != nhanVien.CCCD)
                    {
                        var existingCccd = await nhanVienRepo.GetAsync(nv => nv.CCCD == cccdTrim && nv.Id != nhanVien.Id && !nv.DaXoa);
                        if (existingCccd.Any())
                        {
                            throw new Exception("Số Căn cước công dân (CCCD) này đã được đăng ký cho một nhân sự khác trong hệ thống.");
                        }
                        nhanVien.CCCD = cccdTrim;
                    }
                }

                if (!string.IsNullOrEmpty(request.DanToc))
                    nhanVien.DanToc = request.DanToc;
                if (request.AnhDaiDien != null)
                    nhanVien.AnhDaiDien = request.AnhDaiDien;
                
                var oldPhongBanId = nhanVien.PhongBanId;
                // Trưởng phòng không được thay đổi phòng ban (đã kiểm tra ở trên, nhưng đặt lại để an toàn)
                if (!isTruongPhong && request.PhongBanId.HasValue)
                {
                    if (request.PhongBanId != oldPhongBanId)
                    {
                        nhanVien.PhongBanId = request.PhongBanId;
                        var newPb = await phongBanRepo.GetByIdAsync(request.PhongBanId.Value);
                        if (newPb != null && newPb.TruongPhongId.HasValue && newPb.TruongPhongId != nhanVien.Id)
                        {
                            nhanVien.QuanLyTrucTiepId = newPb.TruongPhongId.Value;
                        }
                        else
                        {
                            nhanVien.QuanLyTrucTiepId = null;
                        }
                    }
                }
                
                if (request.ChucVuId.HasValue)
                {
                    // Nếu là Trưởng phòng: kiểm tra chức vụ chỉ được là chức vụ cấp dưới
                    if (isTruongPhong)
                    {
                        await KiemTraQuyenChucVuTruongPhongAsync(request.ChucVuId.Value);
                    }
                    nhanVien.ChucVuId = request.ChucVuId.Value;
                }

                nhanVien.NgayCapNhat = DateTime.UtcNow;
                await nhanVienRepo.UpdateAsync(nhanVien);

                // 6. Cập nhật thông tin tài khoản (Tên đăng nhập, Email, Mật khẩu, Vai trò theo chức vụ)
                var chucVu = await chucVuRepo.GetByIdAsync(nhanVien.ChucVuId);
                var taiKhoans = await taiKhoanRepo.GetAsync(t => t.Id == nhanVien.TaiKhoanId, t => t.TaiKhoan_VaiTros);
                var taiKhoan = taiKhoans.FirstOrDefault();
                
                if (taiKhoan != null)
                {
                    // Cập nhật tên đăng nhập nếu có thay đổi
                    if (!string.IsNullOrWhiteSpace(request.TenDangNhap) && !request.TenDangNhap.Trim().Equals(taiKhoan.TenDangNhap, StringComparison.OrdinalIgnoreCase))
                    {
                        var tenMoi = request.TenDangNhap.Trim();
                        var existingTen = await taiKhoanRepo.GetAsync(t => !t.DaXoa && t.Id != taiKhoan.Id && t.TenDangNhap == tenMoi);
                        if (existingTen.Any())
                        {
                            throw new Exception($"Tên đăng nhập '{tenMoi}' đã được sử dụng bởi tài khoản khác.");
                        }
                        taiKhoan.TenDangNhap = tenMoi;
                    }

                    // Cập nhật Email nếu có thay đổi
                    if (!string.IsNullOrWhiteSpace(request.Email) && !request.Email.Trim().Equals(taiKhoan.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        var emailMoi = request.Email.Trim();
                        var existingEmail = await taiKhoanRepo.GetAsync(t => !t.DaXoa && t.Id != taiKhoan.Id && t.Email == emailMoi);
                        if (existingEmail.Any())
                        {
                            throw new Exception($"Email '{emailMoi}' đã được sử dụng bởi tài khoản khác.");
                        }
                        taiKhoan.Email = emailMoi;
                    }

                    // Cập nhật Mật khẩu nếu được cung cấp
                    if (!string.IsNullOrWhiteSpace(request.MatKhau))
                    {
                        if (request.MatKhau.Length < 6)
                        {
                            throw new Exception("Mật khẩu mới phải có tối thiểu 6 ký tự.");
                        }
                        taiKhoan.MatKhauHash = BCrypt.Net.BCrypt.HashPassword(request.MatKhau);
                    }

                    // Cập nhật vai trò theo chức vụ
                    if (chucVu?.VaiTroId != null)
                    {
                        var currentRoleIds = taiKhoan.TaiKhoan_VaiTros.Select(tv => tv.VaiTroId).ToList();
                        var hasCorrectRole = currentRoleIds.Count == 1 && currentRoleIds.Contains(chucVu.VaiTroId.Value);
                        
                        if (!hasCorrectRole)
                        {
                            var oldRoles = taiKhoan.TaiKhoan_VaiTros.ToList();
                            foreach (var r in oldRoles)
                            {
                                taiKhoan.TaiKhoan_VaiTros.Remove(r);
                            }
                            taiKhoan.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro
                            {
                                TaiKhoanId = taiKhoan.Id,
                                VaiTroId = chucVu.VaiTroId.Value
                            });
                        }
                    }

                    taiKhoan.NgayCapNhat = DateTime.UtcNow;
                    await taiKhoanRepo.UpdateAsync(taiKhoan);
                }

                // 7. Xử lý Trưởng phòng tự động dựa vào Chức vụ
                bool isManager = chucVu?.TenChucVu != null && chucVu.TenChucVu.Contains("Trưởng phòng", StringComparison.OrdinalIgnoreCase);

                if (isManager && nhanVien.PhongBanId.HasValue)
                {
                    var phongBan = await phongBanRepo.GetByIdAsync(nhanVien.PhongBanId.Value);
                    if (phongBan != null)
                    {
                        phongBan.TruongPhongId = nhanVien.Id;
                        await phongBanRepo.UpdateAsync(phongBan);
                    }
                }
                else
                {
                    // Nếu nhân viên không còn là trưởng phòng hoặc chuyển phòng: xóa chức vụ trưởng phòng ở phòng cũ
                    if (oldPhongBanId.HasValue)
                    {
                        var oldPb = await phongBanRepo.GetByIdAsync(oldPhongBanId.Value);
                        if (oldPb != null && oldPb.TruongPhongId == nhanVien.Id)
                        {
                            oldPb.TruongPhongId = null;
                            await phongBanRepo.UpdateAsync(oldPb);
                        }
                    }
                    if (nhanVien.PhongBanId.HasValue && nhanVien.PhongBanId != oldPhongBanId)
                    {
                        var currentPb = await phongBanRepo.GetByIdAsync(nhanVien.PhongBanId.Value);
                        if (currentPb != null && currentPb.TruongPhongId == nhanVien.Id)
                        {
                            currentPb.TruongPhongId = null;
                            await phongBanRepo.UpdateAsync(currentPb);
                        }
                    }
                }

                // Lưu tất cả thay đổi đồng bộ
                await _donViCongViec.SaveChangesAsync();
                await _donViCongViec.CommitTransactionAsync();

                var taiKhoanInfo = await taiKhoanRepo.GetByIdAsync(nhanVien.TaiKhoanId);

                return new CapNhatNhanVienResponse
                {
                    Id = nhanVien.Id,
                    MaNhanVien = nhanVien.MaNhanVien,
                    HoTen = nhanVien.HoTen,
                    Email = taiKhoanInfo?.Email ?? "",
                    NgayCapNhat = nhanVien.NgayCapNhat ?? DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                await _donViCongViec.RollbackTransactionAsync();
                _logger.LogError(ex, "Lỗi khi cập nhật nhân viên {NhanVienId}: {Message}. Inner: {InnerMessage}",
                    nhanVienId, ex.Message, ex.InnerException?.Message);
                throw;
            }
        }

        /// <summary>
        /// Kiểm tra chức vụ có hợp lệ cho Trưởng phòng phân bổ hay không (chỉ được gán chức vụ cấp dưới)
        /// </summary>
        private async Task KiemTraQuyenChucVuTruongPhongAsync(Guid chucVuId)
        {
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            
            var chucVu = await chucVuRepo.GetByIdAsync(chucVuId);
            if (chucVu == null || chucVu.DaXoa)
            {
                throw new Exception("Chức vụ không tồn tại hoặc đã bị xóa.");
            }

            var tenChucVu = (chucVu.TenChucVu ?? "").ToLower();
            var tuKhoaCam = new[] { "trưởng phòng", "phó phòng", "quản lý", "giám đốc", "phó giám đốc", "admin", "director", "manager", "chủ tịch" };
            if (tuKhoaCam.Any(kw => tenChucVu.Contains(kw)))
            {
                throw new UnauthorizedAccessException($"Trưởng phòng không thể phân bổ chức vụ cấp '{chucVu.TenChucVu}'. Bạn chỉ có quyền gán các chức vụ cấp dưới trong phòng.");
            }

            if (chucVu.VaiTroId.HasValue)
            {
                var vaiTro = await vaiTroRepo.GetByIdAsync(chucVu.VaiTroId.Value);
                if (vaiTro != null)
                {
                    var maVT = (vaiTro.MaVaiTro ?? "").ToUpper();
                    if (maVT == "ADMIN" || maVT == "DIRECTOR" || maVT == "MANAGER")
                    {
                        throw new UnauthorizedAccessException($"Trưởng phòng không thể phân bổ chức vụ gắn liền với quyền quản trị '{vaiTro.TenVaiTro}'.");
                    }
                }
            }
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachQuanLyByPhongBanAsync
        /// </summary>
        public async Task<object> LayDanhSachQuanLyByPhongBanAsync(Guid phongBanId)
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();

            // Lấy các nhân viên thuộc phòng ban
            var nhanViens = await nhanVienRepo.GetAsync(nv => !nv.DaXoa && nv.PhongBanId == phongBanId);
            var chucVus = await chucVuRepo.GetAllAsync();

            var result = nhanViens.Select(nv => new
            {
                Id = nv.Id,
                MaNhanVien = nv.MaNhanVien,
                HoTen = nv.HoTen,
                ChucVu = chucVus.FirstOrDefault(c => c.Id == nv.ChucVuId)?.TenChucVu
            }).ToList();

            return result;
        }
        /// <summary>
        /// Lấy danh sách nhân viên để nhắn tin (hỗ trợ lọc theo phòng ban và tìm kiếm toàn công ty tối ưu SQL Server)
        /// </summary>
        public async Task<IEnumerable<object>> LayDanhSachNhanVienDeNhanTinAsync(
            Guid currentUserId, 
            Guid? phongBanId, 
            string? searchQuery, 
            bool isDirectorOrAdmin)
        {
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();

            searchQuery = searchQuery?.Trim();

            var allAccounts = await taiKhoanRepo.GetAsync(tk => tk.TrangThai && !tk.DaXoa);
            var allNhans = await nhanVienRepo.GetAsync(nv => !nv.DaXoa, nv => nv.PhongBan, nv => nv.ChucVu);
            var nhanVienDict = allNhans.ToDictionary(nv => nv.TaiKhoanId, nv => nv);

            var query = allAccounts.Select(tk =>
            {
                var hasNhanVien = nhanVienDict.TryGetValue(tk.Id, out var nv);
                return new
                {
                    id = hasNhanVien ? nv!.Id : tk.Id,
                    taiKhoanId = tk.Id,
                    hoTen = hasNhanVien ? nv!.HoTen : tk.TenDangNhap,
                    email = tk.Email,
                    soDienThoai = hasNhanVien ? nv!.SoDienThoai : "",
                    anhDaiDien = hasNhanVien ? nv!.AnhDaiDien : null,
                    chucVu = hasNhanVien ? (nv!.ChucVu?.TenChucVu ?? "Nhân viên") : "Admin",
                    phongBan = hasNhanVien ? (nv!.PhongBan?.TenPhongBan ?? "Chưa phân phòng") : null,
                    phongBanId = hasNhanVien ? nv!.PhongBanId : (Guid?)null,
                    trangThaiLamViec = hasNhanVien ? (int)nv!.TrangThaiLamViec : 1,
                    loaiTaiKhoan = hasNhanVien ? "NhanVien" : "Admin",
                    laToi = (tk.Id == currentUserId)
                };
            });

            // 1. Nếu có tìm kiếm: Tìm kiếm TOP(30) trên toàn công ty
            if (!string.IsNullOrEmpty(searchQuery))
            {
                var q = searchQuery.ToLowerInvariant();
                return query.Where(u =>
                    (u.hoTen != null && u.hoTen.ToLowerInvariant().Contains(q)) ||
                    (u.email != null && u.email.ToLowerInvariant().Contains(q)) ||
                    (u.soDienThoai != null && u.soDienThoai.Contains(q)) ||
                    (u.chucVu != null && u.chucVu.ToLowerInvariant().Contains(q)) ||
                    (u.phongBan != null && u.phongBan.ToLowerInvariant().Contains(q))
                ).Take(30).ToList();
            }

            // 2. Nếu có lọc theo phòng ban (Giám đốc chọn phòng hoặc Nhân viên lọc phòng mình)
            if (phongBanId.HasValue)
            {
                query = query.Where(u => u.phongBanId == phongBanId.Value);
            }

            return query.ToList();
        }

        /// <summary>
        /// Chuyển đổi chuỗi giới tính sang enum GioiTinh tương ứng, hỗ trợ cả Tiếng Việt có dấu và không dấu
        /// </summary>
        private static HRM.Domain.Enums.GioiTinh ChuyenDoiGioiTinh(string? rawGioiTinh)
        {
            if (string.IsNullOrWhiteSpace(rawGioiTinh)) return HRM.Domain.Enums.GioiTinh.Nam;

            var val = rawGioiTinh.Trim().ToLowerInvariant();
            if (val == "nu" || val == "nữ" || val == "1" || val == "female")
            {
                return HRM.Domain.Enums.GioiTinh.Nu;
            }
            if (val == "khac" || val == "khác" || val == "2" || val == "other")
            {
                return HRM.Domain.Enums.GioiTinh.Khac;
            }
            return HRM.Domain.Enums.GioiTinh.Nam;
        }

        /// <summary>
        /// Xuất danh sách nhân viên ra file Excel (.xlsx) theo bộ lọc
        /// </summary>
        public async Task<byte[]> XuatExcelDanhSachNhanVienAsync(
            Guid? phongBanId = null,
            Guid? chucVuId = null,
            bool? trangThai = null,
            string? tuKhoa = null)
        {
            _logger.LogInformation("Bắt đầu xuất Excel danh sách nhân viên");

            var allEmployees = await LayDanhSachNhanVienAsync();
            var filtered = allEmployees.AsEnumerable();

            if (phongBanId.HasValue)
            {
                filtered = filtered.Where(x => x.PhongBanId == phongBanId.Value);
            }

            if (chucVuId.HasValue)
            {
                filtered = filtered.Where(x => x.ChucVuId == chucVuId.Value);
            }

            if (trangThai.HasValue)
            {
                filtered = filtered.Where(x => x.TrangThai == trangThai.Value);
            }

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                var q = tuKhoa.Trim().ToLowerInvariant();
                filtered = filtered.Where(x =>
                    (!string.IsNullOrEmpty(x.HoTen) && x.HoTen.ToLowerInvariant().Contains(q)) ||
                    (!string.IsNullOrEmpty(x.Email) && x.Email.ToLowerInvariant().Contains(q)) ||
                    (!string.IsNullOrEmpty(x.MaNhanVien) && x.MaNhanVien.ToLowerInvariant().Contains(q)) ||
                    (!string.IsNullOrEmpty(x.SoDienThoai) && x.SoDienThoai.Contains(q)) ||
                    (!string.IsNullOrEmpty(x.Cccd) && x.Cccd.Contains(q)));
            }

            var danhSach = filtered.ToList();

            // Định nghĩa các cột Excel chuẩn
            var cauHinhCots = new List<CauHinhCotExcel<NhanVienDto>>
            {
                new CauHinhCotExcel<NhanVienDto>("STT", nv => danhSach.IndexOf(nv) + 1, doRong: 8),
                new CauHinhCotExcel<NhanVienDto>("Mã Nhân Viên", nv => nv.MaNhanVien, doRong: 15),
                new CauHinhCotExcel<NhanVienDto>("Họ Và Tên", nv => nv.HoTen, doRong: 25),
                new CauHinhCotExcel<NhanVienDto>("Email", nv => nv.Email, doRong: 28),
                new CauHinhCotExcel<NhanVienDto>("Số Điện Thoại", nv => nv.SoDienThoai ?? "---", doRong: 16),
                new CauHinhCotExcel<NhanVienDto>("Số CCCD", nv => nv.Cccd ?? "---", doRong: 18),
                new CauHinhCotExcel<NhanVienDto>("Giới Tính", nv => nv.GioiTinh ?? "Nam", doRong: 12),
                new CauHinhCotExcel<NhanVienDto>("Ngày Sinh", nv => nv.NgaySinh, dinhDang: "dd/MM/yyyy", doRong: 15),
                new CauHinhCotExcel<NhanVienDto>("Phòng Ban", nv => nv.TenPhongBan ?? "Chưa phân bổ", doRong: 25),
                new CauHinhCotExcel<NhanVienDto>("Chức Vụ", nv => nv.TenChucVu ?? "Nhân viên", doRong: 22),
                new CauHinhCotExcel<NhanVienDto>("Trình Độ", nv => nv.TrinhDoHocVan ?? "Đại học", doRong: 16),
                new CauHinhCotExcel<NhanVienDto>("Trạng Thái", nv => nv.TrangThai ? "Đang hoạt động" : "Đã khóa", doRong: 18)
            };

            return _xuatNhapExcelService.XuatDanhSachRaExcel(
                danhSach, 
                cauHinhCots, 
                tenSheet: "NhanVien", 
                tieuDeBang: "DANH SÁCH NHÂN SỰ DOANH NGHIỆP");
        }

        /// <summary>
        /// Tạo file mẫu Excel (.xlsx) để người dùng tải về nhập nhân viên hàng loạt
        /// </summary>
        public async Task<byte[]> TaoFileMauNhapNhanVienExcelAsync()
        {
            var tieuDes = new List<string>
            {
                "Họ và tên (*)",
                "Email (*)",
                "Số điện thoại (*)",
                "Số CCCD (*)",
                "Giới tính (Nam/Nữ)",
                "Ngày sinh (dd/MM/yyyy)",
                "Quê quán",
                "Địa chỉ hiện tại",
                "Phòng ban",
                "Chức vụ",
                "Trình độ học vấn",
                "Ngày vào làm (dd/MM/yyyy)"
            };

            var dongMau = new List<string>
            {
                "Nguyễn Văn An (Ví dụ)",
                "nguyenvanan.hrm@gmail.com",
                "0912345678",
                "001202001234",
                "Nam",
                "15/08/1995",
                "Hà Nội",
                "123 Hoàng Cầu, Đống Đa, Hà Nội",
                "Phòng Công Nghệ Thông Tin",
                "Lập trình viên",
                "Đại học",
                "01/01/2024"
            };

            return await Task.FromResult(_xuatNhapExcelService.TaoFileMauExcel(tieuDes, dongMau, tenSheet: "MauNhapNhanVien"));
        }

        /// <summary>
        /// Xử lý nhập dữ liệu danh sách nhân viên từ file Excel
        /// </summary>
        public async Task<KetQuaNhapExcelDto> NhapNhanVienTuExcelAsync(
            System.IO.Stream fileStream,
            string currentUserRole,
            Guid? currentPhongBanId = null)
        {
            var ketQua = new KetQuaNhapExcelDto();

            // 1. Phân quyền: Chỉ Quản lý, Giám đốc, Admin được nhập
            bool isAdminOrDirector = currentUserRole.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
                                     currentUserRole.Contains("Director", StringComparison.OrdinalIgnoreCase) ||
                                     currentUserRole.Contains("Quản trị viên", StringComparison.OrdinalIgnoreCase) ||
                                     currentUserRole.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase);

            bool isTruongPhong = currentPhongBanId.HasValue;

            if (!isAdminOrDirector && !isTruongPhong)
            {
                throw new UnauthorizedAccessException("Chỉ Quản trị viên, Giám đốc hoặc Trưởng phòng mới có quyền nhập nhân viên từ Excel.");
            }

            // 2. Đọc dữ liệu từ file Excel
            var danhSachDocDuoc = _xuatNhapExcelService.DocDanhSachNhanVienTuExcel(fileStream, out var loiDocFile);
            ketQua.TongSoDong = danhSachDocDuoc.Count + loiDocFile.Count;

            // Đưa các lỗi cú pháp/định dạng file vào danh sách lỗi
            if (loiDocFile.Count > 0)
            {
                ketQua.DanhSachLoi.AddRange(loiDocFile);
                ketQua.SoDongThatBai += loiDocFile.Count;
            }

            if (danhSachDocDuoc.Count == 0)
            {
                ketQua.ThanhCong = false;
                ketQua.ThongDiepChung = "Không tìm thấy dữ liệu hợp lệ nào trong file Excel.";
                return ketQua;
            }

            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            var nhatKyRepo = _donViCongViec.Repository<NhatKyHoatDong>();

            // Lấy danh mục hệ thống để mapping
            var danhSachPhongBan = await phongBanRepo.GetAllAsync();
            var danhSachChucVu = await chucVuRepo.GetAllAsync();
            var danhSachTaiKhoan = await taiKhoanRepo.GetAllAsync();
            var danhSachNhanVien = await nhanVienRepo.GetAllAsync();
            var vaiTroNhanVien = (await vaiTroRepo.GetAsync(v => v.MaVaiTro == "USER" || v.TenVaiTro.Contains("Nhân viên"))).FirstOrDefault();

            var daDungEmails = new HashSet<string>(danhSachTaiKhoan.Where(t => !t.DaXoa).Select(t => t.Email.ToLowerInvariant()));
            var daDungPhones = new HashSet<string>(danhSachNhanVien.Where(n => !n.DaXoa && !string.IsNullOrEmpty(n.SoDienThoai)).Select(n => n.SoDienThoai!));
            var daDungCccds = new HashSet<string>(danhSachNhanVien.Where(n => !n.DaXoa && !string.IsNullOrEmpty(n.CCCD)).Select(n => n.CCCD!));

            int countNhanVienHienTai = danhSachNhanVien.Count;

            // 3. Duyệt từng dòng để thêm mới
            foreach (var item in danhSachDocDuoc)
            {
                var emailNorm = item.Email.ToLowerInvariant();

                // Kiểm tra trùng Email
                if (daDungEmails.Contains(emailNorm))
                {
                    ketQua.DanhSachLoi.Add(new ChiTietLoiDongExcel
                    {
                        SoDong = item.SoDong,
                        TruongLoi = "Email",
                        GiaTriDauVao = item.Email,
                        ThongDiepLoi = $"Email '{item.Email}' đã tồn tại trong hệ thống hoặc bị trùng lặp trong file."
                    });
                    ketQua.SoDongThatBai++;
                    continue;
                }

                // Kiểm tra trùng Số điện thoại
                if (daDungPhones.Contains(item.SoDienThoai))
                {
                    ketQua.DanhSachLoi.Add(new ChiTietLoiDongExcel
                    {
                        SoDong = item.SoDong,
                        TruongLoi = "Số điện thoại",
                        GiaTriDauVao = item.SoDienThoai,
                        ThongDiepLoi = $"Số điện thoại '{item.SoDienThoai}' đã được đăng ký bởi nhân sự khác."
                    });
                    ketQua.SoDongThatBai++;
                    continue;
                }

                // Kiểm tra trùng CCCD
                if (daDungCccds.Contains(item.Cccd))
                {
                    ketQua.DanhSachLoi.Add(new ChiTietLoiDongExcel
                    {
                        SoDong = item.SoDong,
                        TruongLoi = "CCCD",
                        GiaTriDauVao = item.Cccd,
                        ThongDiepLoi = $"Số CCCD '{item.Cccd}' đã được đăng ký trong hệ thống."
                    });
                    ketQua.SoDongThatBai++;
                    continue;
                }

                try
                {
                    // Xác định Phòng ban
                    Guid? phongBanId = null;
                    if (isTruongPhong && currentPhongBanId.HasValue)
                    {
                        phongBanId = currentPhongBanId.Value;
                    }
                    else if (!string.IsNullOrWhiteSpace(item.TenPhongBan))
                    {
                        var pb = danhSachPhongBan.FirstOrDefault(p => 
                            p.TenPhongBan.Equals(item.TenPhongBan, StringComparison.OrdinalIgnoreCase) ||
                            p.TenPhongBan.Contains(item.TenPhongBan, StringComparison.OrdinalIgnoreCase));
                        phongBanId = pb?.Id;
                    }

                    // Xác định Chức vụ
                    Guid chucVuId = Guid.Empty;
                    if (!string.IsNullOrWhiteSpace(item.TenChucVu))
                    {
                        var cv = danhSachChucVu.FirstOrDefault(c => 
                            c.TenChucVu.Equals(item.TenChucVu, StringComparison.OrdinalIgnoreCase) ||
                            c.TenChucVu.Contains(item.TenChucVu, StringComparison.OrdinalIgnoreCase));
                        if (cv != null) chucVuId = cv.Id;
                    }

                    if (chucVuId == Guid.Empty)
                    {
                        var cvMacDinh = danhSachChucVu.FirstOrDefault(c => 
                            c.TenChucVu.Contains("Nhân viên", StringComparison.OrdinalIgnoreCase)) ?? danhSachChucVu.FirstOrDefault();
                        chucVuId = cvMacDinh?.Id ?? Guid.Empty;
                    }

                    // Xác định Quản lý trực tiếp
                    Guid? quanLyTrucTiepId = null;
                    if (phongBanId.HasValue)
                    {
                        var pbTarget = danhSachPhongBan.FirstOrDefault(p => p.Id == phongBanId.Value);
                        if (pbTarget?.TruongPhongId != null)
                        {
                            quanLyTrucTiepId = pbTarget.TruongPhongId.Value;
                        }
                    }

                    // Tạo Tên đăng nhập từ Email hoặc Họ tên
                    string tenDangNhap = emailNorm.Split('@')[0];
                    if (danhSachTaiKhoan.Any(t => t.TenDangNhap.Equals(tenDangNhap, StringComparison.OrdinalIgnoreCase)))
                    {
                        tenDangNhap = $"{tenDangNhap}_{DateTime.Now.Millisecond}";
                    }

                    // Mật khẩu mặc định: Hrm@2026!
                    string matKhauMacDinh = "Hrm@2026!";
                    string matKhauHash = BCrypt.Net.BCrypt.HashPassword(matKhauMacDinh);

                    var taiKhoanMoi = new TaiKhoan
                    {
                        TenDangNhap = tenDangNhap,
                        Email = emailNorm,
                        MatKhauHash = matKhauHash,
                        TrangThai = true,
                        LaDangNhapLanDau = true,
                        NgayTao = DateTime.UtcNow
                    };

                    if (vaiTroNhanVien != null)
                    {
                        taiKhoanMoi.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro
                        {
                            TaiKhoanId = taiKhoanMoi.Id,
                            VaiTroId = vaiTroNhanVien.Id
                        });
                    }

                    await taiKhoanRepo.AddAsync(taiKhoanMoi);

                    // Sinh mã nhân viên tăng dần
                    countNhanVienHienTai++;
                    string maNhanVien = $"NV-{countNhanVienHienTai:D4}";

                    var nhanVienMoi = new NhanVien
                    {
                        TaiKhoanId = taiKhoanMoi.Id,
                        MaNhanVien = maNhanVien,
                        HoTen = item.HoTen,
                        SoDienThoai = item.SoDienThoai,
                        CCCD = item.Cccd,
                        GioiTinh = ChuyenDoiGioiTinh(item.GioiTinh),
                        NgaySinh = item.NgaySinh ?? new DateTime(2000, 1, 1),
                        QueQuan = item.QueQuan,
                        DiaChi = item.DiaChi,
                        TrinhDoHocVan = item.TrinhDoHocVan,
                        PhongBanId = phongBanId,
                        ChucVuId = chucVuId,
                        QuanLyTrucTiepId = quanLyTrucTiepId,
                        NgayVaoLam = item.NgayVaoLam ?? DateTime.UtcNow,
                        TrangThaiLamViec = HRM.Domain.Enums.TrangThaiLamViec.DangLamViec,
                        NgayTao = DateTime.UtcNow
                    };

                    await nhanVienRepo.AddAsync(nhanVienMoi);
                    await _donViCongViec.SaveChangesAsync();

                    // Đánh dấu đã dùng
                    daDungEmails.Add(emailNorm);
                    daDungPhones.Add(item.SoDienThoai);
                    daDungCccds.Add(item.Cccd);

                    ketQua.SoDongThanhCong++;
                }
                catch (Exception exRow)
                {
                    _logger.LogError(exRow, "Lỗi khi tạo nhân viên dòng {Dong}: {Message}", item.SoDong, exRow.Message);
                    ketQua.DanhSachLoi.Add(new ChiTietLoiDongExcel
                    {
                        SoDong = item.SoDong,
                        TruongLoi = "HeThong",
                        GiaTriDauVao = item.HoTen,
                        ThongDiepLoi = $"Lỗi xử lý dữ liệu: {exRow.Message}"
                    });
                    ketQua.SoDongThatBai++;
                }
            }

            // 4. Ghi nhật ký hoạt động
            try
            {
                await nhatKyRepo.AddAsync(new NhatKyHoatDong
                {
                    TenBang = "NhanVien",
                    HanhDong = "NHẬP EXCEL HÀNG LOẠT",
                    DuLieuMoi = $"Thành công: {ketQua.SoDongThanhCong}/{ketQua.TongSoDong} dòng. Thất bại: {ketQua.SoDongThatBai} dòng.",
                    ThoiGian = DateTime.UtcNow
                });
                await _donViCongViec.SaveChangesAsync();
            }
            catch { }

            ketQua.ThanhCong = ketQua.SoDongThanhCong > 0;
            ketQua.ThongDiepChung = ketQua.SoDongThanhCong > 0 
                ? $"Đã nhập thành công {ketQua.SoDongThanhCong}/{ketQua.TongSoDong} nhân sự vào hệ thống."
                : "Không thể nhập nhân viên nào do có lỗi dữ liệu.";

            return ketQua;
        }
    }
}


