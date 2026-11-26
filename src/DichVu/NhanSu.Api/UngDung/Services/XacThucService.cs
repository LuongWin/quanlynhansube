using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Google.Apis.Auth;
using HRM.Application.Constants;
using HRM.Application.DTOs.HeThong;
using HRM.Application.DTOs.XacThuc;
using HRM.Application.Exceptions;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using HRM.Application.Helpers;
using HRM.Application.Interfaces.Caching;
using Microsoft.IdentityModel.Tokens;

namespace HRM.Application.Services
{
    public class XacThucService : IXacThucService
    {
        private readonly IDonViCongViec _donViCongViec;
        private readonly IConfiguration _configuration;
        private readonly IDistributedCache _cache;
        private readonly IEmailService _emailService;
        private readonly IJwtKeyManager _jwtKeyManager;
        private readonly ICacheService _cacheService;

        public XacThucService(
            IDonViCongViec donViCongViec,
            IConfiguration configuration,
            IDistributedCache cache,
            IEmailService emailService,
            IJwtKeyManager jwtKeyManager,
            ICacheService cacheService)
        {
            _donViCongViec = donViCongViec;
            _configuration = configuration;
            _cache = cache;
            _emailService = emailService;
            _jwtKeyManager = jwtKeyManager;
            _cacheService = cacheService;
        }

        public async Task<DangKyResponse> DangKyAsync(DangKyRequest request)
        {
            var tenDangNhap = request.TenDangNhap.Trim();
            var email = request.Email.Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(email))
            {
                throw new LoiNghiepVuException(400, "Tên đăng nhập và email không được để trống.");
            }

            PasswordHelper.KiemTraDoPhucTap(request.MatKhau);

            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var daTonTai = await taiKhoanRepo.GetAsync(t =>
                !t.DaXoa && (t.TenDangNhap.ToLower() == tenDangNhap.ToLower() || t.Email.ToLower() == email));

            if (daTonTai.Any(t => string.Equals(t.TenDangNhap, tenDangNhap, StringComparison.OrdinalIgnoreCase)))
            {
                throw new LoiNghiepVuException(409, "Tên đăng nhập đã tồn tại.");
            }

            if (daTonTai.Any(t => string.Equals(t.Email, email, StringComparison.OrdinalIgnoreCase)))
            {
                throw new LoiNghiepVuException(409, "Email đã được sử dụng.");
            }

            // Luôn gán vai trò người dùng cơ bản, không cho người đăng ký tự cấp quyền quản trị.
            var vaiTroMacDinh = (await _donViCongViec.Repository<VaiTro>()
                .GetAsync(v => !v.DaXoa && v.MaVaiTro == HangSoVaiTro.USER))
                .FirstOrDefault();

            var taiKhoanMoi = new TaiKhoan
            {
                TenDangNhap = tenDangNhap,
                Email = email,
                MatKhauHash = BCrypt.Net.BCrypt.HashPassword(request.MatKhau),
                TrangThai = true,
                LaDangNhapLanDau = false,
                NgayTao = DateTime.UtcNow
            };

            if (vaiTroMacDinh != null)
            {
                taiKhoanMoi.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro
                {
                    TaiKhoanId = taiKhoanMoi.Id,
                    VaiTroId = vaiTroMacDinh.Id
                });
            }

            await taiKhoanRepo.AddAsync(taiKhoanMoi);
            await _donViCongViec.SaveChangesAsync();

            return new DangKyResponse
            {
                TaiKhoanId = taiKhoanMoi.Id,
                TenDangNhap = taiKhoanMoi.TenDangNhap,
                Email = taiKhoanMoi.Email,
                VaiTro = vaiTroMacDinh?.MaVaiTro ?? HangSoVaiTro.USER,
                NgayTao = taiKhoanMoi.NgayTao
            };
        }

        public async Task<DangNhapResponse> DangNhapAsync(DangNhapRequest request)
        {
            var loginIdentifier = request.TenDangNhap?.Trim() ?? string.Empty;
            var safeIdentifier = loginIdentifier.ToLowerInvariant();
            // Đọc dấu hiệu cố định từ DB để khóa Redis cũ không chặn quản trị gốc.
            var dsGoc = await _donViCongViec.Repository<TaiKhoan>().GetAsync(t =>
                t.LaAdminGoc && !t.DaXoa && (t.TenDangNhap == loginIdentifier || t.Email == loginIdentifier));
            var laAdminGoc = dsGoc.Any();

            // Kiểm tra khóa chống dò mật khẩu trên Redis.
            var rateLimitKey = $"login_lock:{safeIdentifier}";
            if (!laAdminGoc && await _cacheService.TonTaiAsync(rateLimitKey))
            {
                throw new Exception("Tài khoản đang bị khóa tạm thời do đăng nhập sai nhiều lần. Vui lòng thử lại sau 15 phút.");
            }

            // SQL quyết định mật khẩu, trạng thái và vai trò; không dùng cache xác thực.
            var taiKhoan = await LayThongTinTaiKhoanXacThucAsync(loginIdentifier);

            if (taiKhoan == null)
            {
                // Tăng số lần đăng nhập sai trên Redis
                var failCount = await _cacheService.TangGiaTriAsync($"login_fail:{safeIdentifier}", TimeSpan.FromMinutes(15));
                if (failCount >= 5)
                {
                    await _cacheService.LuuAsync(rateLimitKey, "1", TimeSpan.FromMinutes(15));
                }
                throw new Exception("Tên đăng nhập hoặc mật khẩu không chính xác.");
            }

            if (!laAdminGoc && taiKhoan.ThoiGianKhoa.HasValue && taiKhoan.ThoiGianKhoa.Value > DateTime.UtcNow)
            {
                await _cacheService.LuuAsync(rateLimitKey, "1", TimeSpan.FromMinutes(15));
                throw new Exception("Tài khoản đang bị khóa tạm thời do đăng nhập sai nhiều lần. Vui lòng thử lại sau.");
            }

            if (!laAdminGoc && !taiKhoan.TrangThai)
            {
                throw new Exception("Tài khoản đã bị vô hiệu hóa bởi Quản trị viên.");
            }

            // BƯỚC 3: KIỂM TRA MẬT KHẨU BCRYPT
            if (!BCrypt.Net.BCrypt.Verify(request.MatKhau, taiKhoan.MatKhauHash))
            {
                if (laAdminGoc)
                    throw new Exception("Tên đăng nhập hoặc mật khẩu không chính xác.");
                // Tăng số lần đăng nhập sai trên Redis
                var failCount = await _cacheService.TangGiaTriAsync($"login_fail:{safeIdentifier}", TimeSpan.FromMinutes(15));
                if (failCount >= 5)
                {
                    await _cacheService.LuuAsync(rateLimitKey, "1", TimeSpan.FromMinutes(15));
                }

                var sqlUpdate = @"
                    UPDATE TaiKhoan
                    SET
                        SoLanDangNhapSai = SoLanDangNhapSai + 1,
                        ThoiGianKhoa = CASE WHEN (SoLanDangNhapSai + 1) >= 5 THEN DATEADD(minute, 15, GETUTCDATE()) ELSE ThoiGianKhoa END
                    WHERE Id = {0}";

                await _donViCongViec.ExecuteSqlRawAsync(sqlUpdate, taiKhoan.TaiKhoanId);

                if (failCount >= 5)
                    throw new Exception("Tài khoản đang bị khóa tạm thời do đăng nhập sai nhiều lần. Vui lòng thử lại sau 15 phút.");
                else
                    throw new Exception("Tên đăng nhập hoặc mật khẩu không chính xác.");
            }

            // BƯỚC 4: ĐĂNG NHẬP THÀNH CÔNG -> Xóa vết brute-force trên Redis
            await _cacheService.XoaAsync($"login_fail:{safeIdentifier}");
            await _cacheService.XoaAsync(rateLimitKey);

            // Reset login attempts nếu trước đó có lỗi
            if (taiKhoan.SoLanDangNhapSai > 0 || taiKhoan.ThoiGianKhoa.HasValue)
            {
                var sqlReset = "UPDATE TaiKhoan SET SoLanDangNhapSai = 0, ThoiGianKhoa = NULL WHERE Id = {0}";
                await _donViCongViec.ExecuteSqlRawAsync(sqlReset, taiKhoan.TaiKhoanId);
            }

            var accessToken = TaoAccessToken(taiKhoan.TaiKhoanId, taiKhoan.TenDangNhap, taiKhoan.RoleStr, taiKhoan.NhanVienId ?? "", taiKhoan.PhongBanId);
            var refreshToken = TaoRefreshToken();

            var refreshExpDays = int.Parse(_configuration["Jwt:RefreshTokenExpirationDays"] ?? "7");
            var accessExpMins = int.Parse(_configuration["Jwt:AccessTokenExpirationMinutes"] ?? "15");

            // Lưu hash refresh token trong SQL để kiểm tra thu hồi và chống dùng lại.
            var hashedRt = BamhToken(refreshToken);
            var rt = new RefreshToken
            {
                TaiKhoanId = taiKhoan.TaiKhoanId,
                Token = hashedRt,
                NgayHetHan = DateTime.UtcNow.AddDays(refreshExpDays),
                NgayTao = DateTime.UtcNow
            };
            await _donViCongViec.Repository<RefreshToken>().AddAsync(rt);
            await _donViCongViec.SaveChangesAsync();


            return new DangNhapResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                TaiKhoanId = taiKhoan.TaiKhoanId.ToString(),
                NhanVienId = taiKhoan.NhanVienId ?? taiKhoan.TaiKhoanId.ToString(),
                HoTen = taiKhoan.HoTen ?? taiKhoan.TenDangNhap,
                VaiTro = taiKhoan.RoleStr,
                PhongBanId = taiKhoan.PhongBanId,
                TenPhongBan = taiKhoan.TenPhongBan,
                ThoiGianHetHan = DateTime.UtcNow.AddMinutes(accessExpMins)
            };
        }

        public async Task<DangNhapResponse> DangNhapGoogleAsync(GoogleLoginRequest request)
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings()
            {
                Audience = new List<string> { _configuration["GoogleAuth:ClientId"]! }
            };

            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(request.IdToken, settings);
            }
            catch (Exception)
            {
                throw new Exception("Google ID Token không hợp lệ.");
            }

            var email = payload.Email;

            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var accounts = await taiKhoanRepo.GetAsync(x => x.Email == email && !x.DaXoa, x => x.TaiKhoan_VaiTros, x => x.NhanVien);
            var taiKhoan = accounts.FirstOrDefault();

            if (taiKhoan == null)
            {
                throw new Exception("Tài khoản không tồn tại. Vui lòng liên hệ quản trị viên để đăng ký Email này.");
            }

            if (!taiKhoan.TrangThai)
            {
                throw new Exception("Tài khoản đã bị khóa.");
            }

            // Tải danh sách tên VaiTro trong một truy vấn duy nhất
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            var vaiTroNames = new List<string>();
            var vaiTroIds = taiKhoan.TaiKhoan_VaiTros.Select(tv => tv.VaiTroId).ToList();

            if (vaiTroIds.Any())
            {
                var vaiTros = await vaiTroRepo.GetAsync(x => vaiTroIds.Contains(x.Id));
                foreach (var vt in vaiTros)
                {
                    vaiTroNames.Add(vt.MaVaiTro);
                    vaiTroNames.Add(vt.TenVaiTro);
                    if (vt.MaVaiTro == "ADMIN") vaiTroNames.Add("Admin");
                    else if (vt.MaVaiTro == "DIRECTOR") vaiTroNames.Add("Director");
                    else if (vt.MaVaiTro == "MANAGER") vaiTroNames.Add("Manager");
                    else if (vt.MaVaiTro == "USER") vaiTroNames.Add("User");
                }
            }
            var roleStr = string.Join(",", vaiTroNames.Distinct());
            var nhanVienId = taiKhoan.NhanVien?.Id.ToString() ?? "";

            //  Lấy thông tin phòng ban của nhân viên
            string? phongBanId = null;
            string? tenPhongBan = null;
            if (taiKhoan.NhanVien != null && taiKhoan.NhanVien.PhongBanId.HasValue)
            {
                var phongBanRepo = _donViCongViec.Repository<PhongBan>();
                var phongBan = await phongBanRepo.GetByIdAsync(taiKhoan.NhanVien.PhongBanId.Value);

                if (phongBan != null)
                {
                    tenPhongBan = phongBan.TenPhongBan;
                    if (phongBan.TruongPhongId == taiKhoan.NhanVien.Id)
                    {
                        phongBanId = phongBan.Id.ToString();
                    }
                }
            }

            var accessToken = TaoAccessToken(taiKhoan, roleStr, nhanVienId, phongBanId);
            var refreshToken = TaoRefreshToken();

            var refreshExpDays = int.Parse(_configuration["Jwt:RefreshTokenExpirationDays"] ?? "7");
            var accessExpMins = int.Parse(_configuration["Jwt:AccessTokenExpirationMinutes"] ?? "15");

            // Lưu Refresh Token vào CSDL
            var rt = new RefreshToken
            {
                TaiKhoanId = taiKhoan.Id,
                Token = BamhToken(refreshToken),
                NgayHetHan = request.GhiNhoDangNhap ? DateTime.UtcNow.AddDays(refreshExpDays) : DateTime.UtcNow.AddDays(1),
                NgayTao = DateTime.UtcNow
            };
            await _donViCongViec.Repository<RefreshToken>().AddAsync(rt);
            await _donViCongViec.SaveChangesAsync();

            return new DangNhapResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                TaiKhoanId = taiKhoan.Id.ToString(),
                NhanVienId = taiKhoan.NhanVien?.Id.ToString() ?? taiKhoan.Id.ToString(),
                HoTen = taiKhoan.NhanVien?.HoTen ?? taiKhoan.TenDangNhap,
                VaiTro = roleStr,
                PhongBanId = phongBanId ?? taiKhoan.NhanVien?.PhongBanId?.ToString(),
                TenPhongBan = tenPhongBan,
                ThoiGianHetHan = DateTime.UtcNow.AddMinutes(accessExpMins)
            };
        }

        public async Task<DangNhapResponse> LamMoiTokenAsync(string refreshToken)
        {
            var hashedToken = BamhToken(refreshToken);
            var rtRepo = _donViCongViec.Repository<RefreshToken>();
            var rts = await rtRepo.GetAsync(x => x.Token == hashedToken);
            var rt = rts.FirstOrDefault();

            if (rt == null || rt.NgayThuHoi.HasValue || rt.NgayHetHan < DateTime.UtcNow)
            {
                throw new Exception("Refresh token không hợp lệ hoặc đã hết hạn.");
            }

            var taiKhoan = await _donViCongViec.Repository<TaiKhoan>().GetByIdAsync(rt.TaiKhoanId);
            if (taiKhoan == null || !taiKhoan.TrangThai || taiKhoan.DaXoa)
            {
                throw new Exception("Tài khoản không hợp lệ.");
            }

            var tkWithRoles = await _donViCongViec.Repository<TaiKhoan>().GetAsync(x => x.Id == taiKhoan.Id, x => x.TaiKhoan_VaiTros, x => x.NhanVien);
            var tk = tkWithRoles.First();

            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            var vaiTroNames = new List<string>();

            // Single query to load roles
            var vaiTroIds = tk.TaiKhoan_VaiTros.Select(tv => tv.VaiTroId).ToList();
            if (vaiTroIds.Any())
            {
                var vaiTros = await vaiTroRepo.GetAsync(x => vaiTroIds.Contains(x.Id));
                foreach (var vt in vaiTros)
                {
                    vaiTroNames.Add(vt.MaVaiTro);
                    vaiTroNames.Add(vt.TenVaiTro);
                    if (vt.MaVaiTro == "ADMIN") vaiTroNames.Add("Admin");
                    else if (vt.MaVaiTro == "DIRECTOR") vaiTroNames.Add("Director");
                    else if (vt.MaVaiTro == "MANAGER") vaiTroNames.Add("Manager");
                    else if (vt.MaVaiTro == "USER") vaiTroNames.Add("User");
                }
            }
            var roleStr = string.Join(",", vaiTroNames.Distinct());

            // Rotate token (atomic DB check)
            var sqlUpdate = "UPDATE RefreshToken SET NgayThuHoi = GETUTCDATE(), LyDoThuHoi = 'Replaced by new token' WHERE Id = {0} AND NgayThuHoi IS NULL";
            var rowsAffected = await _donViCongViec.ExecuteSqlRawAsync(sqlUpdate, rt.Id);

            if (rowsAffected == 0)
            {
                throw new Exception("Refresh token không hợp lệ hoặc đã bị sử dụng. Nếu bạn không thực hiện hành động này, mật khẩu có thể đã bị lộ.");
            }

            var nhanVienId = tk.NhanVien?.Id.ToString() ?? "";

            //  Kiểm tra nếu nhân viên là Trưởng phòng, lấy phongBanId
            string? phongBanId = null;
            if (tk.NhanVien != null && tk.NhanVien.PhongBanId.HasValue)
            {
                var phongBanRepo = _donViCongViec.Repository<PhongBan>();
                var phongBan = await phongBanRepo.GetByIdAsync(tk.NhanVien.PhongBanId.Value);

                if (phongBan != null && phongBan.TruongPhongId == tk.NhanVien.Id)
                {
                    phongBanId = phongBan.Id.ToString();
                }
            }

            var newAccessToken = TaoAccessToken(tk, roleStr, nhanVienId, phongBanId);
            var newRefreshToken = TaoRefreshToken();

            var refreshExpDays = int.Parse(_configuration["Jwt:RefreshTokenExpirationDays"] ?? "7");
            var accessExpMins = int.Parse(_configuration["Jwt:AccessTokenExpirationMinutes"] ?? "15");

            var newRt = new RefreshToken
            {
                TaiKhoanId = tk.Id,
                Token = BamhToken(newRefreshToken),
                NgayHetHan = DateTime.UtcNow.AddDays(refreshExpDays),
                NgayTao = DateTime.UtcNow
            };
            await rtRepo.AddAsync(newRt);
            await _donViCongViec.SaveChangesAsync();

            return new DangNhapResponse
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken,
                TaiKhoanId = tk.Id.ToString(),
                NhanVienId = tk.NhanVien?.Id.ToString() ?? tk.Id.ToString(),
                HoTen = tk.TenDangNhap,
                VaiTro = roleStr,
                ThoiGianHetHan = DateTime.UtcNow.AddMinutes(accessExpMins)
            };
        }

        public async Task DangXuatAsync(string accessToken, string refreshToken)
        {
            var handler = new JwtSecurityTokenHandler();
            if (!handler.CanReadToken(accessToken))
            {
                return;
            }

            // Thu hồi bền trước; lỗi Redis không được bỏ qua bước SQL.
            if (!string.IsNullOrEmpty(refreshToken))
            {
                var hashedRt = BamhToken(refreshToken);
                var sqlUpdate = "UPDATE RefreshToken SET NgayThuHoi = GETUTCDATE(), LyDoThuHoi = 'Logout' WHERE Token = {0} AND NgayThuHoi IS NULL";
                await _donViCongViec.ExecuteSqlRawAsync(sqlUpdate, hashedRt);
            }
            var expiryTime = handler.ReadJwtToken(accessToken).ValidTo - DateTime.UtcNow;
            if (expiryTime > TimeSpan.Zero)
            {
                // Lỗi ghi blacklist phải được trả ra, không báo đã thu hồi toàn bộ phiên.
                await _cache.SetStringAsync($"blacklist_{BamhToken(accessToken)}", "true",
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = expiryTime });
            }
        }

        public async Task QuenMatKhauAsync(QuenMatKhauRequest request)
        {
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var accounts = await taiKhoanRepo.GetAsync(x => x.Email == request.Email && !x.DaXoa);
            var taiKhoan = accounts.FirstOrDefault();

            if (taiKhoan == null)
            {
                // Không throw lỗi rõ ràng để tránh lộ thông tin email có tồn tại hay không
                return;
            }

            // Sinh mã OTP 6 số
            var otp = new Random().Next(100000, 999999).ToString();
            taiKhoan.OtpMaHoa = BCrypt.Net.BCrypt.HashPassword(otp);
            taiKhoan.OtpHetHan = DateTime.UtcNow.AddMinutes(10);

            await taiKhoanRepo.UpdateAsync(taiKhoan);
            await _donViCongViec.SaveChangesAsync();

            // Gửi email
            var subject = "Mã xác nhận Đặt lại mật khẩu";
            var body = $@"
                <h3>Yêu cầu đặt lại mật khẩu</h3>
                <p>Bạn (hoặc ai đó) vừa yêu cầu đặt lại mật khẩu cho tài khoản ứng với email này.</p>
                <p>Mã xác nhận (OTP) của bạn là: <strong>{otp}</strong></p>
                <p>Mã này sẽ hết hạn sau 10 phút. Nếu bạn không yêu cầu, vui lòng bỏ qua email này.</p>
            ";
            await _emailService.SendEmailAsync(taiKhoan.Email, subject, body);
        }

        public async Task DatLaiMatKhauAsync(DatLaiMatKhauRequest request)
        {
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var accounts = await taiKhoanRepo.GetAsync(x => x.Email == request.Email && !x.DaXoa);
            var taiKhoan = accounts.FirstOrDefault();

            if (taiKhoan == null || string.IsNullOrEmpty(taiKhoan.OtpMaHoa) || !taiKhoan.OtpHetHan.HasValue)
            {
                throw new Exception("Yêu cầu không hợp lệ. Vui lòng thử lại chức năng Quên mật khẩu.");
            }

            if (taiKhoan.OtpHetHan.Value < DateTime.UtcNow)
            {
                throw new Exception("Mã xác nhận đã hết hạn.");
            }

            if (!BCrypt.Net.BCrypt.Verify(request.Otp, taiKhoan.OtpMaHoa))
            {
                throw new Exception("Mã xác nhận không chính xác.");
            }

            PasswordHelper.KiemTraDoPhucTap(request.MatKhauMoi);

            taiKhoan.MatKhauHash = BCrypt.Net.BCrypt.HashPassword(request.MatKhauMoi);
            taiKhoan.OtpMaHoa = null;
            taiKhoan.OtpHetHan = null;
            taiKhoan.LaDangNhapLanDau = false;
            taiKhoan.SoLanDangNhapSai = 0;
            taiKhoan.ThoiGianKhoa = null;
            taiKhoan.NgayCapNhat = DateTime.UtcNow;

            await taiKhoanRepo.UpdateAsync(taiKhoan);
            await _donViCongViec.SaveChangesAsync();

        }

        public async Task DoiMatKhauAsync(Guid userId, HRM.Application.DTOs.TaiKhoan.DoiMatKhauRequest request)
        {
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();

            var taiKhoan = await taiKhoanRepo.GetByIdAsync(userId);
            if (taiKhoan == null || taiKhoan.DaXoa)
            {
                throw new Exception("Tài khoản không tồn tại hoặc đã bị xóa.");
            }

            if (!BCrypt.Net.BCrypt.Verify(request.MatKhauCu, taiKhoan.MatKhauHash))
            {
                throw new Exception("Mật khẩu cũ không chính xác.");
            }

            PasswordHelper.KiemTraDoPhucTap(request.MatKhauMoi);

            taiKhoan.MatKhauHash = BCrypt.Net.BCrypt.HashPassword(request.MatKhauMoi);
            taiKhoan.LaDangNhapLanDau = false;
            taiKhoan.NgayCapNhat = DateTime.UtcNow;

            await taiKhoanRepo.UpdateAsync(taiKhoan);
            await _donViCongViec.SaveChangesAsync();

        }

        // Luôn đọc SQL để không chấp nhận mật khẩu hoặc trạng thái tài khoản cũ.
        private async Task<TaiKhoanXacThucCacheDto?> LayThongTinTaiKhoanXacThucAsync(string loginIdentifier)
        {
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var accounts = await taiKhoanRepo.GetAsync(
                x => !x.DaXoa && (x.TenDangNhap == loginIdentifier || x.Email == loginIdentifier),
                x => x.TaiKhoan_VaiTros,
                x => x.NhanVien
            );
            var taiKhoan = accounts.FirstOrDefault();
            if (taiKhoan == null) return null;

            // Load VaiTrô
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            var vaiTroNames = new List<string>();
            var vaiTroIds = taiKhoan.TaiKhoan_VaiTros.Select(tv => tv.VaiTroId).ToList();
            if (vaiTroIds.Any())
            {
                var vaiTros = await vaiTroRepo.GetAsync(x => vaiTroIds.Contains(x.Id));
                foreach (var vt in vaiTros)
                {
                    vaiTroNames.Add(vt.MaVaiTro);
                    vaiTroNames.Add(vt.TenVaiTro);
                    if (vt.MaVaiTro == "ADMIN") vaiTroNames.Add("Admin");
                    else if (vt.MaVaiTro == "DIRECTOR") vaiTroNames.Add("Director");
                    else if (vt.MaVaiTro == "MANAGER") vaiTroNames.Add("Manager");
                    else if (vt.MaVaiTro == "USER") vaiTroNames.Add("User");
                }
            }
            var roleStr = string.Join(",", vaiTroNames.Distinct());

            // Load PhongBan
            string? phongBanId = null;
            string? tenPhongBan = null;
            if (taiKhoan.NhanVien != null && taiKhoan.NhanVien.PhongBanId.HasValue)
            {
                var phongBanRepo = _donViCongViec.Repository<PhongBan>();
                var phongBan = await phongBanRepo.GetByIdAsync(taiKhoan.NhanVien.PhongBanId.Value);
                if (phongBan != null)
                {
                    tenPhongBan = phongBan.TenPhongBan;
                    if (phongBan.TruongPhongId == taiKhoan.NhanVien.Id)
                    {
                        phongBanId = phongBan.Id.ToString();
                    }
                }
            }

            var dto = new TaiKhoanXacThucCacheDto
            {
                TaiKhoanId = taiKhoan.Id,
                TenDangNhap = taiKhoan.TenDangNhap,
                Email = taiKhoan.Email,
                MatKhauHash = taiKhoan.MatKhauHash,
                TrangThai = taiKhoan.TrangThai,
                SoLanDangNhapSai = taiKhoan.SoLanDangNhapSai,
                ThoiGianKhoa = taiKhoan.ThoiGianKhoa,
                NhanVienId = taiKhoan.NhanVien?.Id.ToString(),
                HoTen = taiKhoan.NhanVien?.HoTen ?? taiKhoan.TenDangNhap,
                PhongBanId = phongBanId ?? taiKhoan.NhanVien?.PhongBanId?.ToString(),
                TenPhongBan = tenPhongBan,
                RoleStr = roleStr
            };

            return dto;
        }

        private string TaoAccessToken(TaiKhoan taiKhoan, string vaiTro, string nhanVienId, string? phongBanId = null)
        {
            return TaoAccessToken(taiKhoan.Id, taiKhoan.TenDangNhap, vaiTro, nhanVienId, phongBanId);
        }

        private string TaoAccessToken(Guid taiKhoanId, string tenDangNhap, string vaiTro, string nhanVienId, string? phongBanId = null)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(LayJwtKey()));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var accessExpMins = int.Parse(_configuration["Jwt:AccessTokenExpirationMinutes"] ?? "15");

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, taiKhoanId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, taiKhoanId.ToString()),
                new Claim(ClaimTypes.Name, tenDangNhap),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            if (!string.IsNullOrEmpty(vaiTro))
            {
                var roles = vaiTro.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var r in roles)
                {
                    claims.Add(new Claim(ClaimTypes.Role, r.Trim()));
                }
            }

            if (!string.IsNullOrEmpty(nhanVienId))
            {
                //  Thêm NhanVienId claim (thay vì EmployeeId) để controller dùng được
                claims.Add(new Claim("NhanVienId", nhanVienId));
            }

            //  Thêm PhongBanId claim nếu nhân viên là Trưởng phòng
            if (!string.IsNullOrEmpty(phongBanId))
            {
                claims.Add(new Claim("PhongBanId", phongBanId));
            }

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(accessExpMins),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private string TaoRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        private string BamhToken(string token)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(token));
            return Convert.ToBase64String(bytes);
        }

        private string LayJwtKey()
        {
            return _jwtKeyManager.GetCurrentKey();
        }
    }
}
