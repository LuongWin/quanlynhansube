using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chung;
using HRM.Application.DTOs.DuAn;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Application.Events;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using MassTransit;
/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ DuAnService.
/// </summary>
namespace HRM.Application.Services
{
    public class DuAnService : IDuAnService
    {
        private readonly IDonViCongViec _donViCongViec;
        private readonly ICurrentUserService _currentUserService;
        private readonly IPublishEndpoint _publishEndpoint;

        public DuAnService(IDonViCongViec donViCongViec, ICurrentUserService currentUserService, IPublishEndpoint publishEndpoint)
        {
            _donViCongViec = donViCongViec;
            _currentUserService = currentUserService;
            _publishEndpoint = publishEndpoint;
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: IsSystemAdmin
        /// </summary>
        private bool IsSystemAdmin(ClaimsPrincipal user)
        {
            if (user == null) return false;
            return user.Claims.Any(c => c.Type == ClaimTypes.Role && 
                (c.Value.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("Director", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("DIRECTOR", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Contains("Quản trị", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: GetNhanVienIdFromUser
        /// </summary>
        private Guid GetNhanVienIdFromUser(ClaimsPrincipal user)
        {
            var empIdClaim = user.Claims.FirstOrDefault(c => c.Type == "NhanVienId" || c.Type == "EmployeeId")?.Value;
            if (!string.IsNullOrEmpty(empIdClaim) && Guid.TryParse(empIdClaim, out var empId))
            {
                return empId;
            }

            var userIdClaim = user.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier || c.Type == "sub")?.Value;
            if (!string.IsNullOrEmpty(userIdClaim) && Guid.TryParse(userIdClaim, out var userId))
            {
                var nvList = _donViCongViec.Repository<NhanVien>().GetAsync(x => x.TaiKhoanId == userId && !x.DaXoa).Result;
                var nv = nvList.FirstOrDefault();
                if (nv != null) return nv.Id;
            }

            return Guid.Empty;
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: EnsureIsProjectManagerAsync
        /// </summary>
        private async Task EnsureIsProjectManagerAsync(Guid duAnId, Guid nhanVienId, ClaimsPrincipal user)
        {
            // Chỉ Quản trị viên tối cao / Giám đốc mới có quyền can thiệp vào mọi dự án
            if (IsSystemAdmin(user))
            {
                return;
            }

            var duAn = await _donViCongViec.Repository<DuAn>().GetByIdAsync(duAnId);
            if (duAn != null && nhanVienId != Guid.Empty && duAn.NguoiTaoId == nhanVienId)
            {
                return;
            }

            var tvRepo = _donViCongViec.Repository<ThanhVienDuAn>();
            var tvs = await tvRepo.GetAsync(x => x.DuAnId == duAnId && x.NhanVienId == nhanVienId && !x.DaXoa);
            var thanhVien = tvs.FirstOrDefault();

            if (thanhVien == null || (thanhVien.VaiTro != VaiTroDuAn.PM && thanhVien.VaiTro != VaiTroDuAn.TeamLead))
            {
                throw new UnauthorizedAccessException("Bạn không có quyền thực hiện thao tác này. Chỉ PM, Team Lead hoặc Người tạo dự án mới có thể chỉnh sửa.");
            }
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachDuAnAsync
        /// </summary>
        public async Task<IEnumerable<DuAnDto>> LayDanhSachDuAnAsync(ClaimsPrincipal user)
        {
            var duAnRepo = _donViCongViec.Repository<DuAn>();
            var isSysAdmin = IsSystemAdmin(user);

            IEnumerable<DuAn> projects;

            if (isSysAdmin)
            {
                projects = await duAnRepo.GetAsync(x => !x.DaXoa);
            }
            else
            {
                var empId = GetNhanVienIdFromUser(user);
                var tvRepo = _donViCongViec.Repository<ThanhVienDuAn>();
                
                // 1. Lấy các dự án mà user là thành viên
                var tvs = await tvRepo.GetAsync(x => x.NhanVienId == empId && !x.DaXoa, x => x.DuAn);
                var memberProjects = tvs.Where(x => x.DuAn != null && !x.DuAn.DaXoa).Select(x => x.DuAn!).ToList();

                // 2. Lấy các dự án do chính user này tạo
                var createdProjects = empId != Guid.Empty
                    ? (await duAnRepo.GetAsync(x => x.NguoiTaoId == empId && !x.DaXoa)).ToList()
                    : new List<DuAn>();
                
                // 3. Lấy các dự án Công khai (Public)
                var publicProjects = (await duAnRepo.GetAsync(x => x.LoaiDuAn == LoaiDuAn.Public && !x.DaXoa)).ToList();
                
                // Kết hợp (không trùng lặp)
                projects = memberProjects
                    .UnionBy(createdProjects, x => x.Id)
                    .UnionBy(publicProjects, x => x.Id)
                    .ToList();
            }

            return projects.Select(x => new DuAnDto
            {
                Id = x.Id,
                TenDuAn = x.TenDuAn,
                MoTa = x.MoTa,
                NgayBatDau = x.NgayBatDau,
                NgayKetThucDuKien = x.NgayKetThucDuKien,
                NgayKetThucThucTe = x.NgayKetThucThucTe,
                TrangThaiDuAn = x.TrangThaiDuAn,
                LoaiDuAn = x.LoaiDuAn
            });
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayChiTietDuAnAsync
        /// </summary>
        public async Task<DuAnDto> LayChiTietDuAnAsync(Guid id, ClaimsPrincipal user)
        {
            var duAnRepo = _donViCongViec.Repository<DuAn>();
            var projects = await duAnRepo.GetAsync(x => x.Id == id && !x.DaXoa);
            var project = projects.FirstOrDefault();

            if (project == null)
            {
                throw new KeyNotFoundException("Không tìm thấy dự án.");
            }

            var dto = new DuAnDto
            {
                Id = project.Id,
                TenDuAn = project.TenDuAn,
                MoTa = project.MoTa,
                NgayBatDau = project.NgayBatDau,
                NgayKetThucDuKien = project.NgayKetThucDuKien,
                NgayKetThucThucTe = project.NgayKetThucThucTe,
                TrangThaiDuAn = project.TrangThaiDuAn,
                LoaiDuAn = project.LoaiDuAn
            };

            // Lấy danh sách thành viên
            var members = await LayDanhSachThanhVienAsync(id);
            dto.DanhSachThanhVien = members.ToList();

            var isSysAdmin = IsSystemAdmin(user);
            var empId = GetNhanVienIdFromUser(user);
            var isCreator = empId != Guid.Empty && project.NguoiTaoId == empId;

            var tvRepo = _donViCongViec.Repository<ThanhVienDuAn>();
            var tvs = await tvRepo.GetAsync(x => x.DuAnId == id && x.NhanVienId == empId && !x.DaXoa);
            var tv = tvs.FirstOrDefault();

            if (isSysAdmin || isCreator)
            {
                dto.CurrentUserRole = "PM";
            }
            else if (tv != null)
            {
                dto.CurrentUserRole = tv.VaiTro.ToString();
            }
            else if (project.LoaiDuAn == LoaiDuAn.Public)
            {
                dto.CurrentUserRole = "Viewer";
            }
            else
            {
                // Dự án Private và User không phải thành viên -> Chặn truy cập
                throw new UnauthorizedAccessException("Dự án này được đặt ở chế độ Riêng tư (Private). Bạn không phải thành viên của dự án nên không thể truy cập.");
            }

            return dto;
        }

        /// <summary>
        /// Xử lý nghiệp vụ thêm mới: TaoDuAnAsync
        /// </summary>
        public async Task<DuAnDto> TaoDuAnAsync(TaoDuAnRequest request, ClaimsPrincipal user)
        {
            var userIdStr = user.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier || c.Type == "sub")?.Value;
            Guid? userId = null;
            if (Guid.TryParse(userIdStr, out var parsed)) userId = parsed;

            var empId = GetNhanVienIdFromUser(user);
            if (empId == Guid.Empty)
            {
                throw new InvalidOperationException("Tài khoản đăng nhập chưa được gắn với hồ sơ nhân viên.");
            }

            var nhanVien = await _donViCongViec.Repository<NhanVien>().GetByIdAsync(empId);
            if (nhanVien == null || nhanVien.DaXoa)
            {
                throw new InvalidOperationException("Không tìm thấy hồ sơ nhân viên đang hoạt động để tạo dự án.");
            }

            var duAn = new DuAn
            {
                TenDuAn = request.TenDuAn,
                MoTa = request.MoTa,
                NgayBatDau = request.NgayBatDau,
                NgayKetThucDuKien = request.NgayKetThucDuKien,
                TrangThaiDuAn = request.TrangThaiDuAn,
                LoaiDuAn = request.LoaiDuAn,
                NguoiTaoId = empId
            };

            await _donViCongViec.BeginTransactionAsync();
            try
            {
                await _donViCongViec.Repository<DuAn>().AddAsync(duAn);

                // Tự động thêm người tạo làm Project Manager trong bảng ThanhVienDuAn
                var thanhVien = new ThanhVienDuAn
                {
                    DuAnId = duAn.Id,
                    NhanVienId = empId,
                    VaiTro = VaiTroDuAn.PM,
                    NgayTao = DateTime.UtcNow,
                    NguoiTaoId = userId
                };
                await _donViCongViec.Repository<ThanhVienDuAn>().AddAsync(thanhVien);
                await _donViCongViec.SaveChangesAsync();

                await _donViCongViec.CommitTransactionAsync();
            }
            catch
            {
                await _donViCongViec.RollbackTransactionAsync();
                throw;
            }

            return new DuAnDto
            {
                Id = duAn.Id,
                TenDuAn = duAn.TenDuAn,
                MoTa = duAn.MoTa,
                NgayBatDau = duAn.NgayBatDau,
                NgayKetThucDuKien = duAn.NgayKetThucDuKien,
                TrangThaiDuAn = duAn.TrangThaiDuAn,
                LoaiDuAn = duAn.LoaiDuAn,
                CurrentUserRole = "PM"
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ cập nhật: CapNhatDuAnAsync
        /// </summary>
        public async Task<DuAnDto> CapNhatDuAnAsync(Guid id, CapNhatDuAnRequest request, ClaimsPrincipal user)
        {
            var empId = GetNhanVienIdFromUser(user);
            await EnsureIsProjectManagerAsync(id, empId, user);

            var duAnRepo = _donViCongViec.Repository<DuAn>();
            var projects = await duAnRepo.GetAsync(x => x.Id == id && !x.DaXoa);
            var project = projects.FirstOrDefault();

            if (project == null)
            {
                throw new KeyNotFoundException("Không tìm thấy dự án.");
            }

            project.TenDuAn = request.TenDuAn;
            project.MoTa = request.MoTa;
            project.NgayBatDau = request.NgayBatDau;
            project.NgayKetThucDuKien = request.NgayKetThucDuKien;
            project.NgayKetThucThucTe = request.NgayKetThucThucTe;
            project.TrangThaiDuAn = request.TrangThaiDuAn;
            project.LoaiDuAn = request.LoaiDuAn;

            await duAnRepo.UpdateAsync(project);
            await _donViCongViec.SaveChangesAsync();

            return await LayChiTietDuAnAsync(id, user);
        }

        /// <summary>
        /// Xử lý nghiệp vụ cập nhật: CapNhatVaiTroThanhVienAsync
        /// </summary>
        public async Task CapNhatVaiTroThanhVienAsync(Guid duAnId, Guid nhanVienId, int vaiTroDuAn, ClaimsPrincipal user)
        {
            var empId = GetNhanVienIdFromUser(user);
            await EnsureIsProjectManagerAsync(duAnId, empId, user);

            var tvRepo = _donViCongViec.Repository<ThanhVienDuAn>();
            var tvs = await tvRepo.GetAsync(x => x.DuAnId == duAnId && x.NhanVienId == nhanVienId && !x.DaXoa);
            var member = tvs.FirstOrDefault();

            if (member == null)
            {
                throw new KeyNotFoundException("Không tìm thấy thành viên trong dự án.");
            }

            member.VaiTro = (VaiTroDuAn)vaiTroDuAn;
            await tvRepo.UpdateAsync(member);
            await _donViCongViec.SaveChangesAsync();
        }

        /// <summary>
        /// Xử lý nghiệp vụ xóa dữ liệu: XoaDuAnAsync
        /// </summary>
        public async Task XoaDuAnAsync(Guid id, ClaimsPrincipal user)
        {
            var empId = GetNhanVienIdFromUser(user);
            await EnsureIsProjectManagerAsync(id, empId, user);

            var duAnRepo = _donViCongViec.Repository<DuAn>();
            var projects = await duAnRepo.GetAsync(x => x.Id == id && !x.DaXoa);
            var project = projects.FirstOrDefault();

            if (project == null)
            {
                throw new KeyNotFoundException("Không tìm thấy dự án.");
            }

            project.DaXoa = true;
            await duAnRepo.UpdateAsync(project);
            await _donViCongViec.SaveChangesAsync();
        }

        /// <summary>
        /// Xử lý nghiệp vụ thêm mới: ThemThanhVienAsync
        /// </summary>
        public async Task ThemThanhVienAsync(Guid duAnId, ThemThanhVienRequest request, ClaimsPrincipal user)
        {
            var empId = GetNhanVienIdFromUser(user);
            await EnsureIsProjectManagerAsync(duAnId, empId, user);

            var requestedIds = request.NhanVienIds.Distinct().ToList();

            // 1. Validate NhanVien existence and status
            var nvRepo = _donViCongViec.Repository<NhanVien>();
            var validEmployees = await nvRepo.GetAsync(x => requestedIds.Contains(x.Id) && !x.DaXoa && x.TrangThaiLamViec == TrangThaiLamViec.DangLamViec);
            
            if (validEmployees.Count() != requestedIds.Count)
            {
                throw new InvalidOperationException("Danh sách nhân viên có chứa ID không hợp lệ hoặc đã nghỉ việc.");
            }

            var tvRepo = _donViCongViec.Repository<ThanhVienDuAn>();
            
            // 2. Check if any are already members
            var existingTvs = await tvRepo.GetAsync(x => x.DuAnId == duAnId && requestedIds.Contains(x.NhanVienId) && !x.DaXoa);
            if (existingTvs.Any())
            {
                throw new InvalidOperationException("Danh sách chứa nhân viên đã tham gia dự án.");
            }

            var userIdStr = user.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
            Guid? userId = null;
            if (Guid.TryParse(userIdStr, out var parsed)) userId = parsed;

            await _donViCongViec.BeginTransactionAsync();
            try
            {
                var newMembers = requestedIds.Select(nhanVienId => new ThanhVienDuAn
                {
                    DuAnId = duAnId,
                    NhanVienId = nhanVienId,
                    VaiTro = request.VaiTroDuAn,
                    NguoiTaoId = userId
                }).ToList();

                await tvRepo.AddRangeAsync(newMembers);
                
                await _donViCongViec.SaveChangesAsync();

                // Lấy tên dự án để gửi thông báo (có thể tối ưu bằng cách truy vấn trước)
                var daRepo = _donViCongViec.Repository<DuAn>();
                var currentProject = await daRepo.GetByIdAsync(duAnId);

                // Publish Event vào Outbox (Sẽ được lưu cùng 1 Transaction với SaveChanges ở trên)
                await _publishEndpoint.Publish(new ThanhVienDuAnMoiEvent 
                {
                    DuAnId = duAnId,
                    TenDuAn = currentProject?.TenDuAn ?? "Dự án mới",
                    NhanVienIds = requestedIds,
                    NguoiThemId = userId
                });

                await _donViCongViec.CommitTransactionAsync();
            }
            catch (Exception ex)
            {
                await _donViCongViec.RollbackTransactionAsync();
                
                // Try to detect unique constraint violation
                if (ex.InnerException != null && (ex.InnerException.Message.Contains("UNIQUE") || ex.InnerException.Message.Contains("duplicate key")))
                {
                    throw new InvalidOperationException("Một số nhân viên đã có trong dự án (vi phạm Unique Constraint).", ex);
                }
                
                throw;
            }
        }

        /// <summary>
        /// Xử lý nghiệp vụ xóa dữ liệu: XoaThanhVienAsync
        /// </summary>
        public async Task XoaThanhVienAsync(Guid duAnId, Guid nhanVienId, ClaimsPrincipal user)
        {
            var empId = GetNhanVienIdFromUser(user);
            await EnsureIsProjectManagerAsync(duAnId, empId, user);

            var tvRepo = _donViCongViec.Repository<ThanhVienDuAn>();
            var tvs = await tvRepo.GetAsync(x => x.DuAnId == duAnId && x.NhanVienId == nhanVienId && !x.DaXoa);
            var tv = tvs.FirstOrDefault();

            if (tv == null)
            {
                throw new KeyNotFoundException("Không tìm thấy thành viên trong dự án.");
            }

            // Soft delete
            tv.DaXoa = true;
            await tvRepo.UpdateAsync(tv);
            await _donViCongViec.SaveChangesAsync();
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachThanhVienAsync
        /// </summary>
        public async Task<IEnumerable<ThanhVienDuAnDto>> LayDanhSachThanhVienAsync(Guid duAnId)
        {
            var tvRepo = _donViCongViec.Repository<ThanhVienDuAn>();
            // Note: In real app, we need to include NhanVien and ChucVu to get their names.
            // But generic repository GetAsync allows Include via string or expression.
            // For simplicity, let's just get them.
            var tvs = await tvRepo.GetAsync(x => x.DuAnId == duAnId && !x.DaXoa, new[] { "NhanVien", "NhanVien.ChucVu" });

            return tvs.Select(x => new ThanhVienDuAnDto
            {
                Id = x.Id,
                DuAnId = x.DuAnId,
                NhanVienId = x.NhanVienId,
                MaNhanVien = x.NhanVien?.MaNhanVien ?? "",
                HoTen = x.NhanVien?.HoTen ?? "",
                VaiTro = (int)x.VaiTro,
                NgayThamGia = x.NgayTao
            });
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachNhanVienCoTheThemAsync
        /// </summary>
        public async Task<PhanTrangResponse<NhanVienCoTheThemDto>> LayDanhSachNhanVienCoTheThemAsync(Guid duAnId, string? search, int page, int pageSize)
        {
            var tvRepo = _donViCongViec.Repository<ThanhVienDuAn>();
            var existingTvs = await tvRepo.GetAsync(x => x.DuAnId == duAnId && !x.DaXoa);
            var existingMemberIds = existingTvs.Select(x => x.NhanVienId).ToHashSet();

            var nvRepo = _donViCongViec.Repository<NhanVien>();
            var query = await nvRepo.GetAsync(x => !x.DaXoa && x.TrangThaiLamViec == TrangThaiLamViec.DangLamViec && !existingMemberIds.Contains(x.Id), x => x.ChucVu!, x => x.PhongBan!);
            
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();
                query = query.Where(x => x.HoTen.ToLower().Contains(search) || x.MaNhanVien.ToLower().Contains(search)).ToList();
            }

            var totalCount = query.Count();
            var pagedData = query.OrderBy(x => x.HoTen)
                                 .Skip((page - 1) * pageSize)
                                 .Take(pageSize)
                                 .Select(x => new NhanVienCoTheThemDto
                                 {
                                     Id = x.Id,
                                     MaNhanVien = x.MaNhanVien,
                                     HoTen = x.HoTen,
                                     TenChucVu = x.ChucVu?.TenChucVu ?? "",
                                     TenPhongBan = x.PhongBan?.TenPhongBan ?? "",
                                     AnhDaiDien = x.AnhDaiDien
                                 }).ToList();

            return new PhanTrangResponse<NhanVienCoTheThemDto>
            {
                TongSoDong = totalCount,
                TrangHienTai = page,
                SoDongTrenTrang = pageSize,
                DanhSach = pagedData
            };
        }
    }
}

