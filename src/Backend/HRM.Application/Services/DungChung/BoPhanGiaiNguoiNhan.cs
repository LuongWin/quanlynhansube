using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using HRM.Domain.Enums;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ BoPhanGiaiNguoiNhan.
/// </summary>
namespace HRM.Application.Services
{
    /// <summary>
    /// Bộ phân giải người nhận thông báo theo Dự án
    /// </summary>
    public class BoPhanGiaiNguoiNhanDuAn : IRecipientResolver
    {
        private readonly IDonViCongViec _donViCongViec;
        private readonly ICurrentUserService _currentUserService;

        public BoPhanGiaiNguoiNhanDuAn(IDonViCongViec donViCongViec, ICurrentUserService currentUserService)
        {
            _donViCongViec = donViCongViec;
            _currentUserService = currentUserService;
        }

        public LoaiDoiTuongNhan SupportedType => LoaiDoiTuongNhan.DuAn;

        /// <summary>
        /// Thực hiện nghiệp vụ: ResolveRecipientsAsync
        /// </summary>
        public async Task<List<Guid>> ResolveRecipientsAsync(List<Guid> doiTuongIds)
        {
            if (doiTuongIds == null || !doiTuongIds.Any()) return new List<Guid>();

            var roles = _currentUserService.Roles;
            var isSysAdmin = roles.Contains("Admin") || roles.Contains("HR") || roles.Contains("ADMIN");
            var currentUserId = _currentUserService.UserId;
            var currentEmployeeId = _currentUserService.NhanVienId ?? currentUserId;

            var members = await _donViCongViec.Repository<ThanhVienDuAn>()
                .GetAsync(t => !t.DaXoa && doiTuongIds.Contains(t.DuAnId));

            if (!isSysAdmin)
            {
                var pmProjectIds = members
                    .Where(t => t.NhanVienId == currentEmployeeId && t.VaiTro == VaiTroDuAn.PM)
                    .Select(t => t.DuAnId)
                    .Distinct()
                    .ToList();

                if (pmProjectIds.Count != doiTuongIds.Count)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền gửi thông báo tới dự án mà bạn không phải là Project Manager.");
                }
            }

            return members.Select(t => t.NhanVienId).Distinct().ToList();
        }
    }

    /// <summary>
    /// Bộ phân giải người nhận thông báo theo Phòng ban
    /// </summary>
    public class BoPhanGiaiNguoiNhanPhongBan : IRecipientResolver
    {
        private readonly IDonViCongViec _donViCongViec;
        private readonly ICurrentUserService _currentUserService;

        public BoPhanGiaiNguoiNhanPhongBan(IDonViCongViec donViCongViec, ICurrentUserService currentUserService)
        {
            _donViCongViec = donViCongViec;
            _currentUserService = currentUserService;
        }

        public LoaiDoiTuongNhan SupportedType => LoaiDoiTuongNhan.PhongBan;

        /// <summary>
        /// Thực hiện nghiệp vụ: ResolveRecipientsAsync
        /// </summary>
        public async Task<List<Guid>> ResolveRecipientsAsync(List<Guid> doiTuongIds)
        {
            if (doiTuongIds == null || !doiTuongIds.Any()) return new List<Guid>();

            var vaiTros = _currentUserService.Roles;
            var laQuanTri = vaiTros.Any(vaiTro =>
                vaiTro.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                vaiTro.Equals("HR", StringComparison.OrdinalIgnoreCase) ||
                vaiTro.Equals("Director", StringComparison.OrdinalIgnoreCase) ||
                vaiTro.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) ||
                vaiTro.Contains("Quản trị", StringComparison.OrdinalIgnoreCase) ||
                vaiTro.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase));

            var cacPhongBan = await _donViCongViec.Repository<PhongBan>()
                .GetAsync(phongBan => doiTuongIds.Contains(phongBan.Id) && !phongBan.DaXoa);
            if (cacPhongBan.Count != doiTuongIds.Distinct().Count())
            {
                throw new ArgumentException("Danh sách có chứa phòng ban không tồn tại hoặc đã ngừng sử dụng.");
            }

            if (!laQuanTri && (!_currentUserService.NhanVienId.HasValue ||
                cacPhongBan.Any(phongBan => phongBan.TruongPhongId != _currentUserService.NhanVienId)))
            {
                throw new UnauthorizedAccessException("Chỉ quản trị viên, nhân sự, giám đốc hoặc trưởng phòng của các phòng ban đã chọn mới được gửi thông báo.");
            }

            var nhanViens = await _donViCongViec.Repository<NhanVien>()
                .GetAsync(nv => !nv.DaXoa && nv.PhongBanId.HasValue && doiTuongIds.Contains(nv.PhongBanId.Value));

            return nhanViens.Select(nv => nv.Id).Distinct().ToList();
        }
    }

    /// <summary>
    /// Bộ phân giải người nhận thông báo toàn công ty
    /// </summary>
    public class BoPhanGiaiNguoiNhanToanCongTy : IRecipientResolver
    {
        private readonly IDonViCongViec _donViCongViec;
        private readonly ICurrentUserService _currentUserService;

        public BoPhanGiaiNguoiNhanToanCongTy(IDonViCongViec donViCongViec, ICurrentUserService currentUserService)
        {
            _donViCongViec = donViCongViec;
            _currentUserService = currentUserService;
        }

        public LoaiDoiTuongNhan SupportedType => LoaiDoiTuongNhan.ToanCongTy;

        /// <summary>
        /// Thực hiện nghiệp vụ: ResolveRecipientsAsync
        /// </summary>
        public async Task<List<Guid>> ResolveRecipientsAsync(List<Guid> doiTuongIds)
        {
            var vaiTros = _currentUserService.Roles;
            var laQuanTri = vaiTros.Any(vaiTro =>
                vaiTro.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                vaiTro.Equals("HR", StringComparison.OrdinalIgnoreCase) ||
                vaiTro.Equals("Director", StringComparison.OrdinalIgnoreCase) ||
                vaiTro.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) ||
                vaiTro.Contains("Quản trị", StringComparison.OrdinalIgnoreCase) ||
                vaiTro.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase));

            if (!laQuanTri)
            {
                throw new UnauthorizedAccessException("Chỉ quản trị viên, nhân sự hoặc giám đốc mới được gửi thông báo toàn công ty.");
            }

            var nhanViens = await _donViCongViec.Repository<NhanVien>().GetAsync(nv => !nv.DaXoa);
            return nhanViens.Select(nv => nv.Id).Distinct().ToList();
        }
    }
}

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ BoPhanGiaiNguoiNhan.
/// </summary>
namespace HRM.Application.Services.RecipientResolvers
{
    public class DuAnRecipientResolver : HRM.Application.Services.BoPhanGiaiNguoiNhanDuAn
    {
        public DuAnRecipientResolver(IDonViCongViec donViCongViec, ICurrentUserService currentUserService) : base(donViCongViec, currentUserService) { }
    }
    public class PhongBanRecipientResolver : HRM.Application.Services.BoPhanGiaiNguoiNhanPhongBan
    {
        public PhongBanRecipientResolver(IDonViCongViec donViCongViec, ICurrentUserService currentUserService) : base(donViCongViec, currentUserService) { }
    }
    public class ToanCongTyRecipientResolver : HRM.Application.Services.BoPhanGiaiNguoiNhanToanCongTy
    {
        public ToanCongTyRecipientResolver(IDonViCongViec donViCongViec, ICurrentUserService currentUserService) : base(donViCongViec, currentUserService) { }
    }
}

