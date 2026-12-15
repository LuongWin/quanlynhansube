using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Constants;
using HRM.Application.DTOs.TaiKhoan;
using HRM.Application.Exceptions;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Caching;
using HRM.Application.Interfaces.Services;
using HRM.Application.Helpers;
using HRM.Domain.Entities;
using MassTransit;
using NhanSuMoi.HopDong;

namespace HRM.Application.Services
{
    public class TaiKhoanService : ITaiKhoanService
    {
        private readonly IDonViCongViec _donViCongViec;
        private readonly ICacheService _cacheService;
        private readonly IPublishEndpoint _phatSuKien;
        private readonly DongBoQuyenDuAnService? _dongBoQuyen;

        public TaiKhoanService(IDonViCongViec donViCongViec, ICacheService cacheService,
            IPublishEndpoint phatSuKien, DongBoQuyenDuAnService? dongBoQuyen = null)
        {
            _donViCongViec = donViCongViec;
            _cacheService = cacheService;
            _phatSuKien = phatSuKien;
            _dongBoQuyen = dongBoQuyen;
        }

        public async Task<TaoTaiKhoanResponse> TaoTaiKhoanAsync(TaoTaiKhoanRequest request, string currentUserRole)
        {
            //  Authorization validation at service layer (defense in depth)
            if (!RoleConstants.IsAdmin(currentUserRole))
            {
                throw new UnauthorizedAccessException("Chỉ quản trị viên mới có quyền tạo tài khoản.");
            }

            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();

            // 1. Kiểm tra trùng lặp Tên đăng nhập hoặc Email
            var existings = await taiKhoanRepo.GetAsync(
                x => !x.DaXoa && (x.TenDangNhap == request.TenDangNhap || x.Email == request.Email)
            );

            if (existings.Any(x => x.TenDangNhap == request.TenDangNhap))
            {
                throw new LoiNghiepVuException(409, "Tên đăng nhập đã tồn tại.");
            }

            if (existings.Any(x => x.Email == request.Email))
            {
                throw new LoiNghiepVuException(409, "Email đã được sử dụng.");
            }

            // 2. Kiểm tra độ phức tạp và Hash mật khẩu bằng BCrypt
            PasswordHelper.KiemTraDoPhucTap(request.MatKhau);
            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.MatKhau);

            // 3. Khởi tạo Entity TaiKhoan mới
            var taiKhoanMoi = new TaiKhoan
            {
                TenDangNhap = request.TenDangNhap,
                MatKhauHash = hashedPassword,
                Email = request.Email,
                TrangThai = true,
                LaDangNhapLanDau = true,
                NgayTao = DateTime.UtcNow
            };

            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();

            // Xử lý VaiTro
            if (request.VaiTroIds != null && request.VaiTroIds.Any())
            {
                await XuLyVaiTro(taiKhoanMoi, request.VaiTroIds, vaiTroRepo, currentUserRole);
            }
            else if (request.ChucVuId.HasValue)
            {
                await XuLyVaiTroTuChucVu(taiKhoanMoi, request.ChucVuId.Value, vaiTroRepo, currentUserRole);
            }

            // Lưu tài khoản
            await taiKhoanRepo.AddAsync(taiKhoanMoi);

            // Tạo Nhân viên liên kết và lưu cùng tài khoản/outbox trong một lần SaveChanges.
            await TaoNhanVienAsync(taiKhoanMoi.Id, request);
            if (_dongBoQuyen != null)
            {
                await _dongBoQuyen.PhatSuKienThayDoiAsync("TaoTaiKhoan");
                await _donViCongViec.SaveChangesAsync();
            }

            return new TaoTaiKhoanResponse
            {
                Id = taiKhoanMoi.Id,
                TenDangNhap = taiKhoanMoi.TenDangNhap,
                Email = taiKhoanMoi.Email,
                NgayTao = taiKhoanMoi.NgayTao
            };
        }

        public async Task<TaiKhoanChiTietResponse> LayChiTietTaiKhoanAsync(Guid taiKhoanId)
        {
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();

            var taiKhoans = await taiKhoanRepo.GetAsync(t => t.Id == taiKhoanId, t => t.TaiKhoan_VaiTros);
            var taiKhoan = taiKhoans.FirstOrDefault();
            if (taiKhoan == null || taiKhoan.DaXoa)
            {
                throw new LoiNghiepVuException(404, "Tài khoản không tồn tại hoặc đã bị xóa.");
            }

            var vaiTros = await vaiTroRepo.GetAllAsync();
            var roleNames = taiKhoan.TaiKhoan_VaiTros
                .Select(tv => vaiTros.FirstOrDefault(v => v.Id == tv.VaiTroId)?.TenVaiTro ?? "")
                .Where(name => !string.IsNullOrEmpty(name))
                .ToList();

            var nhanViens = await nhanVienRepo.GetAsync(nv => nv.TaiKhoanId == taiKhoanId);
            var nhanVien = nhanViens.FirstOrDefault();

            return new TaiKhoanChiTietResponse
            {
                Id = taiKhoan.Id,
                TenDangNhap = taiKhoan.TenDangNhap,
                Email = taiKhoan.Email,
                TrangThai = taiKhoan.TrangThai,
                LaDangNhapLanDau = taiKhoan.LaDangNhapLanDau,
                NgayTao = taiKhoan.NgayTao,
                NgayCapNhat = taiKhoan.NgayCapNhat,
                SoLanDangNhapSai = taiKhoan.SoLanDangNhapSai,
                ThoiGianKhoa = taiKhoan.ThoiGianKhoa,
                VaiTros = roleNames,
                NhanVienId = nhanVien?.Id,
                TenNhanVien = nhanVien?.HoTen,
                MaNhanVien = nhanVien?.MaNhanVien
            };
        }

        public async Task<IEnumerable<DanhSachTaiKhoanResponse>> LayDanhSachTaiKhoanAsync()
        {
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();

            var taiKhoans = await taiKhoanRepo.GetAsync(tk => !tk.DaXoa, tk => tk.TaiKhoan_VaiTros);
            var vaiTros = await vaiTroRepo.GetAllAsync();
            var nhanViens = await nhanVienRepo.GetAllAsync();

            var result = new List<DanhSachTaiKhoanResponse>();

            foreach (var tk in taiKhoans)
            {
                var roleNames = tk.TaiKhoan_VaiTros
                    .Select(tv => vaiTros.FirstOrDefault(v => v.Id == tv.VaiTroId)?.TenVaiTro ?? "")
                    .Where(name => !string.IsNullOrEmpty(name))
                    .ToList();

                var nv = nhanViens.FirstOrDefault(n => n.TaiKhoanId == tk.Id);

                result.Add(new DanhSachTaiKhoanResponse
                {
                    Id = tk.Id,
                    TenDangNhap = tk.TenDangNhap,
                    Email = tk.Email,
                    TrangThai = tk.TrangThai,
                    NgayTao = tk.NgayTao,
                    NgayCapNhat = tk.NgayCapNhat,
                    VaiTros = roleNames,
                    MaNhanVien = nv?.MaNhanVien,
                    TenNhanVien = nv?.HoTen
                });
            }

            return result;
        }

        public async Task<SuaTaiKhoanResponse> SuaTaiKhoanAsync(Guid taiKhoanId, SuaTaiKhoanRequest request, string currentUserRole)
        {
            //  Authorization validation at service layer
            if (!RoleConstants.IsAdmin(currentUserRole))
            {
                throw new UnauthorizedAccessException("Chỉ quản trị viên mới có quyền chỉnh sửa tài khoản.");
            }

            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();

            var taiKhoans = await taiKhoanRepo.GetAsync(t => t.Id == taiKhoanId, t => t.TaiKhoan_VaiTros);
            var taiKhoan = taiKhoans.FirstOrDefault();
            if (taiKhoan == null || taiKhoan.DaXoa)
            {
                throw new LoiNghiepVuException(404, "Tài khoản không tồn tại hoặc đã bị xóa.");
            }

            if (taiKhoan.LaAdminGoc && request.VaiTroIds?.Count > 0)
            {
                var admin = await vaiTroRepo.GetAsync(v => v.MaVaiTro == "ADMIN" && !v.DaXoa);
                if (!admin.Any(v => request.VaiTroIds.Contains(v.Id)))
                    throw new LoiNghiepVuException(409, "Không được hạ quyền Admin gốc.");
            }

            // Kiểm tra Email trùng lặp
            if (taiKhoan.Email != request.Email)
            {
                var existingEmail = await taiKhoanRepo.GetAsync(tk => tk.Email == request.Email && tk.Id != taiKhoanId);
                if (existingEmail.Any())
                {
                    throw new LoiNghiepVuException(409, "Email đã được sử dụng bởi tài khoản khác.");
                }
            }

            taiKhoan.Email = request.Email;
            taiKhoan.TrangThai = request.TrangThai;
            taiKhoan.NgayCapNhat = DateTime.UtcNow;

            // Cập nhật vai trò
            if (!taiKhoan.LaAdminGoc && request.VaiTroIds != null && request.VaiTroIds.Any())
            {
                taiKhoan.TaiKhoan_VaiTros.Clear();
                await XuLyVaiTro(taiKhoan, request.VaiTroIds, vaiTroRepo, currentUserRole);
            }

            await taiKhoanRepo.UpdateAsync(taiKhoan);
            await _donViCongViec.SaveChangesAsync();
            if (_dongBoQuyen != null)
            {
                await _dongBoQuyen.PhatSuKienThayDoiAsync("SuaTaiKhoan");
                await _donViCongViec.SaveChangesAsync();
            }

            // Xóa cache xác thực tài khoản để cập nhật quyền mới
            await XoaCacheTaiKhoanAsync(taiKhoan.TenDangNhap, taiKhoan.Email);

            return new SuaTaiKhoanResponse
            {
                Id = taiKhoan.Id,
                TenDangNhap = taiKhoan.TenDangNhap,
                Email = taiKhoan.Email,
                TrangThai = taiKhoan.TrangThai,
                NgayCapNhat = taiKhoan.NgayCapNhat ?? DateTime.UtcNow
            };
        }

        public async Task<XoaTaiKhoanResponse> XoaTaiKhoanAsync(Guid taiKhoanId, string currentUserRole)
        {
            //  Authorization validation at service layer
            if (!RoleConstants.IsAdmin(currentUserRole))
            {
                throw new UnauthorizedAccessException("Chỉ quản trị viên mới có quyền xóa tài khoản.");
            }

            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();

            var taiKhoan = await taiKhoanRepo.GetByIdAsync(taiKhoanId);
            if (taiKhoan == null)
            {
                throw new LoiNghiepVuException(404, "Tài khoản không tồn tại.");
            }

            // Xóa hồ sơ nhân viên tương ứng nếu có
            if (taiKhoan.LaAdminGoc)
                throw new LoiNghiepVuException(409, "Không được xóa tài khoản Admin gốc.");
            var nhanViens = await nhanVienRepo.GetAsync(nv => nv.TaiKhoanId == taiKhoanId);
            foreach (var nv in nhanViens)
            {
                await nhanVienRepo.DeleteAsync(nv);
            }

            // Xóa vĩnh viễn tài khoản khỏi DB
            await taiKhoanRepo.DeleteAsync(taiKhoan);
            await _donViCongViec.SaveChangesAsync();
            if (_dongBoQuyen != null)
            {
                await _dongBoQuyen.PhatSuKienThayDoiAsync("XoaTaiKhoan");
                await _donViCongViec.SaveChangesAsync();
            }

            // Xóa cache Redis
            await XoaCacheTaiKhoanAsync(taiKhoan.TenDangNhap, taiKhoan.Email);

            return new XoaTaiKhoanResponse
            {
                Id = taiKhoanId,
                TenDangNhap = taiKhoan.TenDangNhap,
                DaXoa = true,
                NgayXoa = DateTime.UtcNow
            };
        }

        public async Task<DoiMatKhauResponse> DoiMatKhauAsync(Guid taiKhoanId, DoiMatKhauRequest request)
        {
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();

            var taiKhoan = await taiKhoanRepo.GetByIdAsync(taiKhoanId);
            if (taiKhoan == null || taiKhoan.DaXoa)
            {
                throw new LoiNghiepVuException(404, "Tài khoản không tồn tại hoặc đã bị xóa.");
            }

            if (!BCrypt.Net.BCrypt.Verify(request.MatKhauCu, taiKhoan.MatKhauHash))
            {
                throw new LoiNghiepVuException(400, "Mật khẩu cũ không chính xác.");
            }

            // 2. Kiểm tra độ phức tạp mật khẩu
            PasswordHelper.KiemTraDoPhucTap(request.MatKhauMoi);

            string newHashedPassword = BCrypt.Net.BCrypt.HashPassword(request.MatKhauMoi);

            taiKhoan.MatKhauHash = newHashedPassword;
            taiKhoan.LaDangNhapLanDau = false;
            taiKhoan.NgayCapNhat = DateTime.UtcNow;

            await taiKhoanRepo.UpdateAsync(taiKhoan);
            await _donViCongViec.SaveChangesAsync();
            if (_dongBoQuyen != null)
            {
                await _dongBoQuyen.PhatSuKienThayDoiAsync("SuaTaiKhoan");
                await _donViCongViec.SaveChangesAsync();
            }

            // Xóa cache xác thực tài khoản
            await XoaCacheTaiKhoanAsync(taiKhoan.TenDangNhap, taiKhoan.Email);

            return new DoiMatKhauResponse
            {
                TaiKhoanId = taiKhoan.Id,
                ThanhCong = true,
                TenDangNhap = taiKhoan.TenDangNhap,
                NgayCapNhat = taiKhoan.NgayCapNhat ?? DateTime.UtcNow
            };
        }

        public async Task<TaoTaiKhoanResponse> ResetMatKhauAsync(Guid taiKhoanId, string newPassword, string currentUserRole)
        {
            //  Authorization validation at service layer
            if (!RoleConstants.IsAdminOrHR(currentUserRole))
            {
                throw new UnauthorizedAccessException("Chỉ Admin hoặc HR mới có quyền reset mật khẩu.");
            }

            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();

            var taiKhoan = await taiKhoanRepo.GetByIdAsync(taiKhoanId);
            if (taiKhoan == null || taiKhoan.DaXoa)
            {
                throw new LoiNghiepVuException(404, "Tài khoản không tồn tại hoặc đã bị xóa.");
            }

            PasswordHelper.KiemTraDoPhucTap(newPassword);
            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(newPassword);

            taiKhoan.MatKhauHash = hashedPassword;
            taiKhoan.LaDangNhapLanDau = true;
            taiKhoan.NgayCapNhat = DateTime.UtcNow;

            await taiKhoanRepo.UpdateAsync(taiKhoan);
            await _donViCongViec.SaveChangesAsync();
            if (_dongBoQuyen != null)
            {
                await _dongBoQuyen.PhatSuKienThayDoiAsync("SuaTaiKhoan");
                await _donViCongViec.SaveChangesAsync();
            }

            // Xóa cache xác thực tài khoản
            await XoaCacheTaiKhoanAsync(taiKhoan.TenDangNhap, taiKhoan.Email);

            return new TaoTaiKhoanResponse
            {
                Id = taiKhoan.Id,
                TenDangNhap = taiKhoan.TenDangNhap,
                Email = taiKhoan.Email,
                NgayTao = taiKhoan.NgayTao
            };
        }

        // Helper methods
        private async Task XuLyVaiTro(TaiKhoan taiKhoan, List<Guid> vaiTroIds, IKhoLuuChung<VaiTro> vaiTroRepo, string currentUserRole)
        {
            foreach (var vaiTroId in vaiTroIds)
            {
                var vaiTro = await vaiTroRepo.GetByIdAsync(vaiTroId);
                if (vaiTro == null)
                {
                    throw new LoiNghiepVuException(404, $"Không tìm thấy vai trò với ID: {vaiTroId}");
                }

                bool isManager = KiemTraQuyenQuanLy(currentUserRole);
                if (isManager && !LaNhanVienRole(vaiTro.TenVaiTro))
                {
                    throw new UnauthorizedAccessException("Bạn chỉ có quyền gán vai trò Nhân viên (User).");
                }

                taiKhoan.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro
                {
                    TaiKhoanId = taiKhoan.Id,
                    VaiTroId = vaiTroId
                });
            }
        }

        private async Task XuLyVaiTroTuChucVu(TaiKhoan taiKhoan, Guid chucVuId, IKhoLuuChung<VaiTro> vaiTroRepo, string currentUserRole)
        {
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();
            var chucVu = await chucVuRepo.GetByIdAsync(chucVuId);
            if (chucVu != null)
            {
                string targetRoleCode = "STAFF";
                if (chucVu.TenChucVu.IndexOf("Giám Đốc", StringComparison.OrdinalIgnoreCase) >= 0)
                    targetRoleCode = "ADMIN";
                else if (chucVu.TenChucVu.IndexOf("Trưởng", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         chucVu.TenChucVu.IndexOf("Quản Lý", StringComparison.OrdinalIgnoreCase) >= 0)
                    targetRoleCode = "MANAGER";

                bool isManager = KiemTraQuyenQuanLy(currentUserRole);
                if (isManager && targetRoleCode != "STAFF")
                {
                    throw new UnauthorizedAccessException("Bạn chỉ có quyền tạo tài khoản với vai trò Nhân viên (User).");
                }

                var vaiTros = await vaiTroRepo.GetAsync(v => v.MaVaiTro == targetRoleCode);
                var vaiTro = vaiTros.FirstOrDefault();
                if (vaiTro != null)
                {
                    taiKhoan.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro
                    {
                        TaiKhoanId = taiKhoan.Id,
                        VaiTroId = vaiTro.Id
                    });
                }
            }
        }

        private async Task TaoNhanVienAsync(Guid taiKhoanId, TaoTaiKhoanRequest request)
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();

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

            var nhanVienMoi = new NhanVien
            {
                TaiKhoanId = taiKhoanId,
                MaNhanVien = maNhanVien,
                HoTen = string.IsNullOrWhiteSpace(request.HoTen) ? "Chưa cập nhật" : request.HoTen,
                NgayVaoLam = DateTime.UtcNow,
                NgaySinh = request.NgaySinh ?? DateTime.UtcNow.AddYears(-18),
                GioiTinh = request.GioiTinh,
                SoDienThoai = request.SoDienThoai ?? string.Empty,
                DiaChi = request.DiaChi ?? string.Empty,
                QueQuan = request.QueQuan,
                TrinhDoHocVan = request.TrinhDoHocVan,
                CCCD = request.CCCD,
                DanToc = request.DanToc,
                PhongBanId = request.PhongBanId,
                TrangThaiLamViec = HRM.Domain.Enums.TrangThaiLamViec.DangLamViec,
                NgayTao = DateTime.UtcNow
            };

            if (request.ChucVuId.HasValue)
            {
                nhanVienMoi.ChucVuId = request.ChucVuId.Value;
            }
            else
            {
                var chucVuRepo = _donViCongViec.Repository<ChucVu>();
                var chucVus = await chucVuRepo.GetAllAsync();
                nhanVienMoi.ChucVuId = chucVus.FirstOrDefault()?.Id ?? Guid.Empty;
            }

            await nhanVienRepo.AddAsync(nhanVienMoi);
            await _phatSuKien.Publish(new NhanSuThayDoiEvent(Guid.NewGuid(), 1, DateTime.UtcNow,
                nhanVienMoi.Id, "Tao", [nhanVienMoi.Id], nhanVienMoi.Id.ToString()));
            await _donViCongViec.SaveChangesAsync();
        }

        private bool KiemTraQuyenAdmin(string currentUserRole)
        {
            return currentUserRole.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                   currentUserRole.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) ||
                   currentUserRole.Equals("Quản trị viên", StringComparison.OrdinalIgnoreCase);
        }

        private bool KiemTraQuyenAdminHoacNhanSu(string currentUserRole)
        {
            return KiemTraQuyenAdmin(currentUserRole) ||
                   currentUserRole.Equals("HR", StringComparison.OrdinalIgnoreCase) ||
                   currentUserRole.Equals("Nhân sự", StringComparison.OrdinalIgnoreCase);
        }

        private bool KiemTraQuyenQuanLy(string currentUserRole)
        {
            return currentUserRole.Equals("Manager", StringComparison.OrdinalIgnoreCase) ||
                   currentUserRole.Equals("Quản lý", StringComparison.OrdinalIgnoreCase);
        }

        private bool LaNhanVienRole(string roleName)
        {
            return roleName.Equals("User", StringComparison.OrdinalIgnoreCase) ||
                   roleName.Equals("Nhân viên", StringComparison.OrdinalIgnoreCase);
        }

        // Xóa cache tài khoản trên Redis khi có thay đổi mật khẩu, vai trò hoặc trạng thái
        private async Task XoaCacheTaiKhoanAsync(string tenDangNhap, string? email = null)
        {
            try
            {
                if (!string.IsNullOrEmpty(tenDangNhap))
                {
                    await _cacheService.XoaAsync($"auth_account:{tenDangNhap.ToLowerInvariant()}");
                }
                if (!string.IsNullOrEmpty(email))
                {
                    await _cacheService.XoaAsync($"auth_account:{email.ToLowerInvariant()}");
                }
            }
            catch { }
        }
    }
}
