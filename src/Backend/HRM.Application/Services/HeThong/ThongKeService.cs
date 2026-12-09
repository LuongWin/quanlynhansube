using System;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.DTOs.ThongKe;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using HRM.Domain.Enums;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ ThongKeService.
/// </summary>
namespace HRM.Application.Services
{
    /// <summary>
    /// Dịch vụ tính toán và tổng hợp các chỉ số thống kê hệ thống
    /// </summary>
    public class ThongKeService : IThongKeService
    {
        private readonly IDonViCongViec _donViCongViec;

        public ThongKeService(IDonViCongViec donViCongViec)
        {
            _donViCongViec = donViCongViec;
        }

        /// <summary>
        /// Lấy các chỉ số thống kê tổng quan doanh nghiệp phục vụ trang Dashboard Quản lý
        /// </summary>
        public async Task<ThongKeTongQuanResponse> LayThongKeTongQuanAsync(Guid taiKhoanId)
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var donTuRepo = _donViCongViec.Repository<DonTu>();
            var duAnRepo = _donViCongViec.Repository<DuAn>();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();

            var now = DateTime.UtcNow;
            var dauThangHienTai = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var motNgayToi = now.AddDays(1); // Cấu hình mặc định: Báo trước 1 ngày

            // 1. Tổng nhân viên đang hoạt động
            var tongNhanVien = await nhanVienRepo.CountAsync(nv => !nv.DaXoa && nv.TrangThaiLamViec != TrangThaiLamViec.DaNghi);

            // 2. Nhân viên mới trong tháng
            var nhanVienMoiTrongThang = await nhanVienRepo.CountAsync(nv => !nv.DaXoa && nv.NgayTao >= dauThangHienTai);

            // 3. Đơn từ chờ xét duyệt (Toàn bộ hoặc theo người duyệt)
            var donTuChoDuyet = await donTuRepo.CountAsync(dt => !dt.DaXoa && dt.TrangThaiDon == TrangThaiDon.ChoXetDuyet);

            // 4. Dự án đang thực hiện / khởi tạo
            var duAnDangThucHien = await duAnRepo.CountAsync(da => !da.DaXoa && (da.TrangThaiDuAn == TrangThaiDuAn.DangThucHien || da.TrangThaiDuAn == TrangThaiDuAn.KhoiTao));

            // 5. Dự án đã hoàn thành
            var duAnHoanThanh = await duAnRepo.CountAsync(da => !da.DaXoa && da.TrangThaiDuAn == TrangThaiDuAn.HoanThanh);

            // 6. Dự án sắp đến hạn (hạn chót trong vòng 1 ngày tới hoặc đã quá hạn mà chưa hoàn thành)
            var duAnSapDenHan = await duAnRepo.CountAsync(da => !da.DaXoa && 
                (da.TrangThaiDuAn == TrangThaiDuAn.DangThucHien || da.TrangThaiDuAn == TrangThaiDuAn.KhoiTao) && 
                da.NgayKetThucDuKien.HasValue && 
                da.NgayKetThucDuKien.Value <= motNgayToi);

            // 7. Tổng số phòng ban
            var tongPhongBan = await phongBanRepo.CountAsync(pb => !pb.DaXoa);

            // 8. Tổng số chức vụ
            var tongChucVu = await chucVuRepo.CountAsync(cv => !cv.DaXoa);

            return new ThongKeTongQuanResponse
            {
                TongNhanVien = tongNhanVien,
                NhanVienMoiTrongThang = nhanVienMoiTrongThang,
                DonTuChoDuyet = donTuChoDuyet,
                DuAnDangThucHien = duAnDangThucHien,
                DuAnHoanThanh = duAnHoanThanh,
                DuAnSapDenHan = duAnSapDenHan,
                TongPhongBan = tongPhongBan,
                TongChucVu = tongChucVu
            };
        }

        /// <summary>
        /// Lấy dữ liệu Lịch biểu & Sự kiện sắp tới cá nhân hóa theo từng tài khoản
        /// </summary>
        public async Task<LichBieuSuKienResponse> LayLichBieuVaSuKienAsync(Guid taiKhoanId)
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var giaoViecRepo = _donViCongViec.Repository<GiaoViec>();
            var duAnRepo = _donViCongViec.Repository<DuAn>();
            var donTuRepo = _donViCongViec.Repository<DonTu>();
            var phongHopRepo = _donViCongViec.Repository<PhongHop>();

            var response = new LichBieuSuKienResponse();
            var now = DateTime.UtcNow;
            var today = now.Date;

            // 1. Tìm thông tin nhân viên từ TaiKhoanId
            var currentNhanViens = await nhanVienRepo.GetAsync(nv => !nv.DaXoa && nv.TaiKhoanId == taiKhoanId);
            var currentNhanVien = currentNhanViens.FirstOrDefault();

            // 2. Lấy công việc của tôi (tasks)
            if (currentNhanVien != null)
            {
                var nhanVienId = currentNhanVien.Id;
                var myTasks = await giaoViecRepo.GetAsync(
                    gv => !gv.DaXoa && (gv.NguoiNhanViecId == nhanVienId || gv.NguoiGiaoViecId == nhanVienId) && gv.TrangThaiViec != TrangThaiViec.DaDong,
                    gv => gv.DuAn!
                );

                response.DanhSachCongViecCuaToi = myTasks.Select(gv => new CongViecLichDto
                {
                    Id = gv.Id,
                    TieuDe = gv.TieuDe,
                    NgayHanChot = gv.NgayHanChot,
                    TrangThaiViec = gv.TrangThaiViec,
                    MucDoUuTien = gv.MucDoUuTien,
                    TenDuAn = gv.DuAn?.TenDuAn,
                    DuAnId = gv.DuAnId,
                    IsNguoiThucHien = gv.NguoiNhanViecId == nhanVienId
                }).OrderBy(t => t.NgayHanChot).ToList();

                // 3. Lấy dự án mà tôi tham gia
                var myProjects = await duAnRepo.GetAsync(
                    da => !da.DaXoa && da.TrangThaiDuAn != TrangThaiDuAn.HoanThanh && da.TrangThaiDuAn != TrangThaiDuAn.Huy,
                    da => da.ThanhVienDuAns
                );

                response.DanhSachDuAnCuaToi = myProjects
                    .Where(da => da.NguoiTaoId == nhanVienId || da.ThanhVienDuAns.Any(tv => !tv.DaXoa && tv.NhanVienId == nhanVienId))
                    .Select(da => {
                        var myMember = da.ThanhVienDuAns.FirstOrDefault(tv => !tv.DaXoa && tv.NhanVienId == nhanVienId);
                        var role = da.NguoiTaoId == nhanVienId ? "Quản lý / Người tạo" : (myMember?.VaiTro == VaiTroDuAn.PM ? "Project Manager" : "Thành viên");
                        return new DuAnLichDto
                        {
                            Id = da.Id,
                            TenDuAn = da.TenDuAn,
                            NgayBatDau = da.NgayBatDau,
                            NgayKetThucDuKien = da.NgayKetThucDuKien,
                            TrangThaiDuAn = (int)da.TrangThaiDuAn,
                            VaiTroCuaToi = role
                        };
                    }).ToList();
            }

            // 4. Lấy danh sách nhân viên nghỉ phép hôm nay
            var donNghiPhep = await donTuRepo.GetAsync(
                dt => !dt.DaXoa && dt.TrangThaiDon == TrangThaiDon.DaDuyet && dt.TuNgay.Date <= today && dt.DenNgay.Date >= today,
                new string[] { "NhanVien", "NhanVien.PhongBan", "NhanVien.ChucVu" }
            );

            response.DanhSachNghiHomNay = donNghiPhep.Select(dt => new NhanVienNghiPhepDto
            {
                NhanVienId = dt.NhanVienId,
                HoTen = dt.NhanVien?.HoTen ?? "Nhân viên",
                MaNhanVien = dt.NhanVien?.MaNhanVien ?? "",
                AnhDaiDien = dt.NhanVien?.AnhDaiDien,
                TenPhongBan = dt.NhanVien?.PhongBan?.TenPhongBan,
                TenChucVu = dt.NhanVien?.ChucVu?.TenChucVu,
                LoaiDon = dt.LoaiDon,
                TenLoaiDon = dt.LoaiDon switch
                {
                    LoaiDon.NghiPhep => "Nghỉ phép năm",
                    LoaiDon.NghiOm => "Nghỉ ốm",
                    LoaiDon.NghiKhongLuong => "Nghỉ không lương",
                    LoaiDon.CongTac => "Đi công tác",
                    LoaiDon.NghiCheDo => "Nghỉ chế độ",
                    _ => "Nghỉ phép"
                },
                TuNgay = dt.TuNgay,
                DenNgay = dt.DenNgay,
                LyDo = dt.LyDo
            }).ToList();

            // 5. Sinh nhật & Kỷ niệm thâm niên
            var allEmployees = await nhanVienRepo.GetAsync(
                nv => !nv.DaXoa && nv.TrangThaiLamViec != TrangThaiLamViec.DaNghi,
                nv => nv.PhongBan!
            );

            var listSinhNhatKyNiem = new List<SinhNhatKyNiemDto>();
            foreach (var emp in allEmployees)
            {
                // Sinh nhật
                if (emp.NgaySinh != default)
                {
                    var sinhNhatNamNay = new DateTime(now.Year, emp.NgaySinh.Month, Math.Min(emp.NgaySinh.Day, DateTime.DaysInMonth(now.Year, emp.NgaySinh.Month)));
                    var diffDays = (sinhNhatNamNay.Date - today).TotalDays;
                    if (diffDays >= -1 && diffDays <= 14) // Từ hôm qua đến 14 ngày tới
                    {
                        listSinhNhatKyNiem.Add(new SinhNhatKyNiemDto
                        {
                            NhanVienId = emp.Id,
                            TaiKhoanId = emp.TaiKhoanId,
                            HoTen = emp.HoTen,
                            MaNhanVien = emp.MaNhanVien,
                            AnhDaiDien = emp.AnhDaiDien,
                            TenPhongBan = emp.PhongBan?.TenPhongBan,
                            LoaiSuKien = "SinhNhat",
                            TieuDe = $"Sinh nhật {emp.HoTen}",
                            NgayDienRa = sinhNhatNamNay,
                            IsHomNay = sinhNhatNamNay.Date == today
                        });
                    }
                }

                // Kỷ niệm thâm niên (>= 1 năm)
                if (emp.NgayVaoLam != default && emp.NgayVaoLam.Year < now.Year)
                {
                    var kyNiemNamNay = new DateTime(now.Year, emp.NgayVaoLam.Month, Math.Min(emp.NgayVaoLam.Day, DateTime.DaysInMonth(now.Year, emp.NgayVaoLam.Month)));
                    var diffDays = (kyNiemNamNay.Date - today).TotalDays;
                    if (diffDays >= 0 && diffDays <= 14)
                    {
                        var soNam = now.Year - emp.NgayVaoLam.Year;
                        if (soNam >= 1)
                        {
                            listSinhNhatKyNiem.Add(new SinhNhatKyNiemDto
                            {
                                NhanVienId = emp.Id,
                                TaiKhoanId = emp.TaiKhoanId,
                                HoTen = emp.HoTen,
                                MaNhanVien = emp.MaNhanVien,
                                AnhDaiDien = emp.AnhDaiDien,
                                TenPhongBan = emp.PhongBan?.TenPhongBan,
                                LoaiSuKien = "KyNiemThamNien",
                                TieuDe = $"Kỷ niệm {soNam} năm gắn bó cùng công ty",
                                NgayDienRa = kyNiemNamNay,
                                SoNamThamNien = soNam,
                                IsHomNay = kyNiemNamNay.Date == today
                            });
                        }
                    }
                }
            }
            response.DanhSachSinhNhatKyNiem = listSinhNhatKyNiem.OrderBy(x => x.NgayDienRa).ToList();

            // 6. Sự kiện công ty & Lịch phòng họp
            var phongHops = await phongHopRepo.GetAsync(
                ph => !ph.DaXoa && ph.TrangThai != TrangThaiPhongHop.DaHuy && ph.ThoiGianBatDau.Date >= today.AddDays(-1) && ph.ThoiGianBatDau.Date <= today.AddDays(30)
            );

            var suKienList = phongHops.Select(ph => new SuKienCongTyDto
            {
                Id = ph.Id,
                TieuDe = $"Họp: {ph.TenPhong} ({ph.MaPhong})",
                ThoiGianBatDau = ph.ThoiGianBatDau,
                ThoiGianKetThuc = ph.ThoiGianKetThuc,
                DiaDiem = ph.TenPhong,
                LoaiSuKien = "LichHop",
                MoTa = "Lịch họp nội bộ",
                IsHomNay = ph.ThoiGianBatDau.Date == today
            }).ToList();

            if (now.Month == 8 || now.Month == 9)
            {
                suKienList.Add(new SuKienCongTyDto
                {
                    Id = null,
                    TieuDe = "Kỳ nghỉ Lễ Quốc Khánh 02/09",
                    ThoiGianBatDau = new DateTime(now.Year, 9, 2),
                    ThoiGianKetThuc = new DateTime(now.Year, 9, 3),
                    DiaDiem = "Toàn quốc",
                    LoaiSuKien = "NgayLe",
                    MoTa = "Nghỉ lễ theo quy định Nhà nước",
                    IsHomNay = (today.Month == 9 && (today.Day == 2 || today.Day == 3))
                });
            }

            response.DanhSachSuKien = suKienList.OrderBy(x => x.ThoiGianBatDau).ToList();

            return response;
        }
    }
}

