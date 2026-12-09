using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chung;
using HRM.Application.DTOs.ThongBao;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using HRM.Domain.Enums;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ ThongBaoChungService.
/// </summary>
namespace HRM.Application.Services
{
    public class ThongBaoChungService : IThongBaoChungService
    {
        private readonly IDonViCongViec _donViCongViec;
        private readonly ICurrentUserService _currentUserService;
        private readonly IEnumerable<IRecipientResolver> _resolvers;

        public ThongBaoChungService(
            IDonViCongViec donViCongViec,
            ICurrentUserService currentUserService,
            IEnumerable<IRecipientResolver> resolvers)
        {
            _donViCongViec = donViCongViec;
            _currentUserService = currentUserService;
            _resolvers = resolvers;
        }

        /// <summary>
        /// Thực hiện nghiệp vụ: GuiThongBaoAsync
        /// </summary>
        public async Task GuiThongBaoAsync(GuiThongBaoRequest request)
        {
            var resolver = _resolvers.FirstOrDefault(r => r.SupportedType == request.LoaiDoiTuong);
            if (resolver == null)
            {
                throw new NotSupportedException($"Không tìm thấy Resolver cho loại đối tượng: {request.LoaiDoiTuong}");
            }

            // 1. Lấy danh sách người nhận (và tự kiểm tra quyền)
            var recipientIds = await resolver.ResolveRecipientsAsync(request.DoiTuongIds);

            // Loại bỏ người gửi khỏi danh sách nhận (nếu có)
            var senderId = _currentUserService.NhanVienId;
            if (senderId.HasValue)
            {
                recipientIds.Remove(senderId.Value);
            }

            // 2. Bắt đầu Transaction
            await _donViCongViec.BeginTransactionAsync();
            try
            {
                var thongBao = new ThongBao
                {
                    TieuDe = request.TieuDe,
                    NoiDung = request.NoiDung,
                    LoaiThongBao = LoaiThongBao.HeThong,
                    NguoiTaoId = _currentUserService.UserId,
                    DuAnId = request.LoaiDoiTuong == LoaiDoiTuongNhan.DuAn && request.DoiTuongIds?.Count == 1 ? request.DoiTuongIds.First() : null,
                    PhongBanId = request.LoaiDoiTuong == LoaiDoiTuongNhan.PhongBan && request.DoiTuongIds?.Count == 1 ? request.DoiTuongIds.First() : null
                };

                await _donViCongViec.Repository<ThongBao>().AddAsync(thongBao);
                await _donViCongViec.SaveChangesAsync(); // Cần Save để sinh ID cho ThongBao

                var tbnnRepo = _donViCongViec.Repository<ThongBaoNguoiNhan>();
                foreach (var id in recipientIds)
                {
                    var tbnn = new ThongBaoNguoiNhan
                    {
                        ThongBaoId = thongBao.Id,
                        NhanVienId = id,
                        DaDoc = false
                    };
                    await tbnnRepo.AddAsync(tbnn);
                }

                await _donViCongViec.SaveChangesAsync();
                await _donViCongViec.CommitTransactionAsync();
            }
            catch
            {
                await _donViCongViec.RollbackTransactionAsync();
                throw;
            }
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachThongBaoTheoBoLocAsync
        /// </summary>
        public async Task<PhanTrangResponse<ThongBaoCaNhanDto>> LayDanhSachThongBaoTheoBoLocAsync(Guid? duAnId, Guid? phongBanId, int trang = 1, int soLuong = 10)
        {
            // 1. Validation: Từ chối nếu truyền đồng thời cả duAnId và phongBanId
            if (duAnId.HasValue && phongBanId.HasValue)
            {
                throw new ArgumentException("Không thể lọc đồng thời cả dự án và phòng ban.");
            }

            var empId = _currentUserService.NhanVienId ?? _currentUserService.UserId;
            var isManagement = _currentUserService.Roles.Any(r => 
                r.Equals("Admin", StringComparison.OrdinalIgnoreCase) || 
                r.Equals("Manager", StringComparison.OrdinalIgnoreCase));

            // 2. Anti-IDOR Security Checks
            if (duAnId.HasValue && !isManagement)
            {
                if (!empId.HasValue)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền truy cập dự án này.");
                }

                var tvRepo = _donViCongViec.Repository<ThanhVienDuAn>();
                var tvs = await tvRepo.GetAsync(x => x.DuAnId == duAnId.Value && x.NhanVienId == empId.Value && !x.DaXoa);
                if (!tvs.Any())
                {
                    throw new UnauthorizedAccessException("Bạn không phải thành viên của dự án này.");
                }
            }

            if (phongBanId.HasValue && !isManagement)
            {
                if (!empId.HasValue)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền truy cập phòng ban này.");
                }

                var nvRepo = _donViCongViec.Repository<NhanVien>();
                var emp = await nvRepo.GetByIdAsync(empId.Value);
                if (emp == null || emp.PhongBanId != phongBanId.Value)
                {
                    throw new UnauthorizedAccessException("Bạn không thuộc phòng ban này.");
                }
            }

            // 3. Query Database
            var repo = _donViCongViec.Repository<ThongBao>();
            IEnumerable<ThongBao> thongBaos;

            if (duAnId.HasValue)
            {
                thongBaos = await repo.GetAsync(t => t.DuAnId == duAnId.Value && !t.DaXoa);
            }
            else if (phongBanId.HasValue)
            {
                thongBaos = await repo.GetAsync(t => t.PhongBanId == phongBanId.Value && !t.DaXoa);
            }
            else
            {
                thongBaos = await repo.GetAsync(t => t.DuAnId == null && t.PhongBanId == null && !t.DaXoa);
            }

            var sortedList = thongBaos.OrderByDescending(t => t.NgayTao).ToList();
            var totalCount = sortedList.Count;

            // Load tên người tạo
            var creatorIds = sortedList.Select(t => t.NguoiTaoId).Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
            var nhanViens = await _donViCongViec.Repository<NhanVien>().GetAsync(n => creatorIds.Contains(n.Id));
            var creatorDict = nhanViens.ToDictionary(n => n.Id, n => n.HoTen);

            var items = sortedList.Skip((trang - 1) * soLuong).Take(soLuong).Select(t => new ThongBaoCaNhanDto
            {
                Id = t.Id,
                ThongBaoId = t.Id,
                TieuDe = t.TieuDe,
                NoiDung = t.NoiDung,
                NgayTao = t.NgayTao,
                DaDoc = true,
                TenNguoiGui = (t.NguoiTaoId.HasValue && creatorDict.TryGetValue(t.NguoiTaoId.Value, out var name)) 
                    ? name 
                    : "Quản lý / Hệ thống",
                LoaiThongBao = t.LoaiThongBao,
                DuAnId = t.DuAnId,
                PhongBanId = t.PhongBanId
            }).ToList();

            return new PhanTrangResponse<ThongBaoCaNhanDto>
            {
                DanhSach = items,
                TongSoDong = totalCount,
                TrangHienTai = trang,
                SoDongTrenTrang = soLuong
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachLichSuGuiAsync
        /// </summary>
        public async Task<PhanTrangResponse<ThongBaoLichSuDto>> LayDanhSachLichSuGuiAsync(int trang = 1, int soLuong = 10)
        {
            var senderId = _currentUserService.UserId;

            
            var thongBaos = await _donViCongViec.Repository<ThongBao>()
                .GetAsync(t => t.NguoiTaoId == senderId && !t.DaXoa, t => t.ThongBaoNguoiNhans);
                
            var sortedList = thongBaos.OrderByDescending(t => t.NgayTao).ToList();
            
            var totalCount = sortedList.Count;
            var items = sortedList.Skip((trang - 1) * soLuong).Take(soLuong).Select(t => new ThongBaoLichSuDto
            {
                Id = t.Id,
                TieuDe = t.TieuDe,
                NoiDung = t.NoiDung,
                ThoiGianGui = t.NgayTao,
                SoNguoiNhan = t.ThongBaoNguoiNhans.Count
            }).ToList();

            return new PhanTrangResponse<ThongBaoLichSuDto>
            {
                DanhSach = items,
                TongSoDong = totalCount,
                TrangHienTai = trang,
                SoDongTrenTrang = soLuong
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachThongBaoCuaToiAsync
        /// </summary>
        public async Task<PhanTrangResponse<ThongBaoCaNhanDto>> LayDanhSachThongBaoCuaToiAsync(int trang = 1, int soLuong = 10)
        {
            var empId = _currentUserService.NhanVienId ?? _currentUserService.UserId;
            if (!empId.HasValue)
            {
                return new PhanTrangResponse<ThongBaoCaNhanDto>
                {
                    DanhSach = new List<ThongBaoCaNhanDto>(),
                    TongSoDong = 0,
                    TrangHienTai = trang,
                    SoDongTrenTrang = soLuong
                };
            }

            var tbnns = await _donViCongViec.Repository<ThongBaoNguoiNhan>()
                .GetAsync(t => t.NhanVienId == empId.Value && !t.DaXoa, t => t.ThongBao!);

            var sortedList = tbnns
                .Where(t => t.ThongBao != null && !t.ThongBao.DaXoa)
                .OrderByDescending(t => t.NgayTao)
                .ToList();

            var totalCount = sortedList.Count;

            // Tải tên người tạo cho danh sách thông báo
            var creatorIds = sortedList.Select(t => t.ThongBao!.NguoiTaoId).Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
            var nhanViens = await _donViCongViec.Repository<NhanVien>().GetAsync(n => creatorIds.Contains(n.Id));
            var creatorDict = nhanViens.ToDictionary(n => n.Id, n => n.HoTen);

            var items = sortedList.Skip((trang - 1) * soLuong).Take(soLuong).Select(t => new ThongBaoCaNhanDto
            {
                Id = t.Id,
                ThongBaoId = t.ThongBaoId,
                TieuDe = t.ThongBao?.TieuDe ?? string.Empty,
                NoiDung = t.ThongBao?.NoiDung ?? string.Empty,
                NgayTao = t.NgayTao,
                DaDoc = t.DaDoc,
                NgayDoc = t.NgayDoc,
                TenNguoiGui = (t.ThongBao?.NguoiTaoId.HasValue == true && creatorDict.TryGetValue(t.ThongBao.NguoiTaoId.Value, out var name)) 
                    ? name 
                    : "Hệ thống",
                LoaiThongBao = t.ThongBao?.LoaiThongBao ?? LoaiThongBao.HeThong,
                DuAnId = t.ThongBao?.DuAnId,
                PhongBanId = t.ThongBao?.PhongBanId
            }).ToList();

            return new PhanTrangResponse<ThongBaoCaNhanDto>
            {
                DanhSach = items,
                TongSoDong = totalCount,
                TrangHienTai = trang,
                SoDongTrenTrang = soLuong
            };
        }

        /// <summary>
        /// Thực hiện nghiệp vụ: DemSoLuongChuaDocAsync
        /// </summary>
        public async Task<int> DemSoLuongChuaDocAsync()
        {
            var empId = _currentUserService.NhanVienId ?? _currentUserService.UserId;
            if (!empId.HasValue) return 0;

            var unreadList = await _donViCongViec.Repository<ThongBaoNguoiNhan>()
                .GetAsync(t => t.NhanVienId == empId.Value && !t.DaDoc && !t.DaXoa);

            return unreadList.Count;
        }

        /// <summary>
        /// Thực hiện nghiệp vụ: DanhDauDaDocAsync
        /// </summary>
        public async Task<bool> DanhDauDaDocAsync(Guid id)
        {
            var empId = _currentUserService.NhanVienId ?? _currentUserService.UserId;
            if (!empId.HasValue) return false;

            var repo = _donViCongViec.Repository<ThongBaoNguoiNhan>();
            var tbnns = await repo.GetAsync(t => t.Id == id && t.NhanVienId == empId.Value && !t.DaXoa);
            var tbnn = tbnns.FirstOrDefault();

            if (tbnn == null) return false;

            tbnn.DaDoc = true;
            tbnn.NgayDoc = DateTime.UtcNow;

            await repo.UpdateAsync(tbnn);
            await _donViCongViec.SaveChangesAsync();

            return true;
        }

        /// <summary>
        /// Thực hiện nghiệp vụ: DanhDauDaDocTatCaAsync
        /// </summary>
        public async Task<int> DanhDauDaDocTatCaAsync()
        {
            var empId = _currentUserService.NhanVienId ?? _currentUserService.UserId;
            if (!empId.HasValue) return 0;

            var repo = _donViCongViec.Repository<ThongBaoNguoiNhan>();
            var unreadList = await repo.GetAsync(t => t.NhanVienId == empId.Value && !t.DaDoc && !t.DaXoa);

            var count = unreadList.Count;
            if (count == 0) return 0;

            foreach (var item in unreadList)
            {
                item.DaDoc = true;
                item.NgayDoc = DateTime.UtcNow;
                await repo.UpdateAsync(item);
            }

            await _donViCongViec.SaveChangesAsync();
            return count;
        }
    }
}


