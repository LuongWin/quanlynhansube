using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using HRM.Application.DTOs.HeThong;
using HRM.Application.Constants;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ CauHinhToChucService.
/// </summary>
namespace HRM.Application.Services
{
    public class CauHinhToChucService : ICauHinhToChucService
    {
        private readonly IDonViCongViec _donViCongViec;

        public CauHinhToChucService(IDonViCongViec donViCongViec)
        {
            _donViCongViec = donViCongViec;
        }

        /// <summary>
        /// Thực hiện nghiệp vụ: DongBoQuanLyTrucTiepAsync
        /// </summary>
        public async Task<bool> DongBoQuanLyTrucTiepAsync()
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();

            var allNhanViens = await nhanVienRepo.GetAsync(nv => !nv.DaXoa);
            var allPhongBans = await phongBanRepo.GetAsync(pb => !pb.DaXoa);
            var allChucVus = await chucVuRepo.GetAsync(cv => !cv.DaXoa);

            var danhSachNhanVien = allNhanViens.ToList();
            var danhSachPhongBan = allPhongBans.ToList();
            var danhSachChucVu = allChucVus.ToList();

            foreach (var nhanVien in danhSachNhanVien)
            {
                Guid? quanLyTrucTiepMoi = null;

                // 1. Kiểm tra ưu tiên theo Chức vụ quản lý (NhanVien -> TruongNhom)
                var chucVuHienTai = danhSachChucVu.FirstOrDefault(cv => cv.Id == nhanVien.ChucVuId);
                if (chucVuHienTai != null && chucVuHienTai.ChucVuQuanLyId.HasValue)
                {
                    // Tìm người đang giữ chức vụ quản lý ĐÓ trong CÙNG phòng ban
                    var nguoiQuanLyTheoChucVu = danhSachNhanVien.FirstOrDefault(nv => 
                        nv.ChucVuId == chucVuHienTai.ChucVuQuanLyId.Value && 
                        nv.PhongBanId == nhanVien.PhongBanId && 
                        nv.Id != nhanVien.Id);
                    
                    if (nguoiQuanLyTheoChucVu != null)
                    {
                        quanLyTrucTiepMoi = nguoiQuanLyTheoChucVu.Id;
                    }
                }

                // 2. Nếu không tìm thấy theo Chức vụ (hoặc chức vụ không cấu hình), gán theo Trưởng phòng
                if (!quanLyTrucTiepMoi.HasValue && nhanVien.PhongBanId.HasValue)
                {
                    var phongBan = danhSachPhongBan.FirstOrDefault(pb => pb.Id == nhanVien.PhongBanId.Value);
                    if (phongBan != null && phongBan.TruongPhongId.HasValue && phongBan.TruongPhongId.Value != nhanVien.Id)
                    {
                        quanLyTrucTiepMoi = phongBan.TruongPhongId.Value;
                    }
                }

                // Cập nhật nếu có thay đổi
                if (nhanVien.QuanLyTrucTiepId != quanLyTrucTiepMoi)
                {
                    nhanVien.QuanLyTrucTiepId = quanLyTrucTiepMoi;
                    nhanVien.NgayCapNhat = DateTime.UtcNow;
                    await nhanVienRepo.UpdateAsync(nhanVien);
                }
            }

            await _donViCongViec.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Thực hiện nghiệp vụ: PhanTichLogicVaiTroAsync
        /// </summary>
        public async Task<List<LoiLogicToChucDto>> PhanTichLogicVaiTroAsync()
        {
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var phongBanRepo = _donViCongViec.Repository<PhongBan>();
            var chucVuRepo = _donViCongViec.Repository<ChucVu>();
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();

            var allNhanViens = await nhanVienRepo.GetAsync(nv => !nv.DaXoa);
            var allPhongBans = await phongBanRepo.GetAsync(pb => !pb.DaXoa);
            var allChucVus = await chucVuRepo.GetAsync(cv => !cv.DaXoa);
            var allTaiKhoans = await taiKhoanRepo.GetAsync(tk => !tk.DaXoa, tk => tk.TaiKhoan_VaiTros);
            var allVaiTros = await vaiTroRepo.GetAsync(vt => !vt.DaXoa);

            var danhSachLoi = new List<LoiLogicToChucDto>();

            foreach (var nv in allNhanViens)
            {
                var tk = allTaiKhoans.FirstOrDefault(t => t.Id == nv.TaiKhoanId);
                if (tk == null)
                {
                    // Lỗi: Quản lý hoặc trưởng phòng nhưng chưa có tài khoản?
                    var cvCheck = allChucVus.FirstOrDefault(c => c.Id == nv.ChucVuId);
                    if (cvCheck != null && (cvCheck.TenChucVu.Contains("Trưởng", StringComparison.OrdinalIgnoreCase) || 
                                            cvCheck.TenChucVu.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase)))
                    {
                        danhSachLoi.Add(new LoiLogicToChucDto
                        {
                            NhanVienId = nv.Id,
                            HoTen = nv.HoTen,
                            TenChucVu = cvCheck.TenChucVu,
                            VaiTroHienTai = "NONE",
                            VaiTroDeXuat = "Manager / Admin",
                            MoTaLoi = "Chưa có tài khoản đăng nhập nhưng đang giữ chức vụ quản lý."
                        });
                    }
                    continue;
                }

                // Lấy Role hiện tại
                var tkVt = tk.TaiKhoan_VaiTros.ToList();
                var vaiTroIds = tkVt.Select(x => x.VaiTroId).ToList();
                var vaiTros = allVaiTros.Where(v => vaiTroIds.Contains(v.Id)).ToList();
                var tenVaiTros = vaiTros.Select(v => v.TenVaiTro).ToList();
                var vaiTroString = string.Join(", ", tenVaiTros);

                if (string.IsNullOrEmpty(vaiTroString)) vaiTroString = "NONE";

                string expectedRole = RoleConstants.USER;
                
                var chucVu = allChucVus.FirstOrDefault(c => c.Id == nv.ChucVuId);
                var tenChucVu = chucVu?.TenChucVu ?? "";
                
                var phongBan = allPhongBans.FirstOrDefault(p => p.Id == nv.PhongBanId);
                var tenPhongBan = phongBan?.TenPhongBan ?? "";

                // Logic String matching:
                if (tenChucVu.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase) || 
                    tenChucVu.Contains("Tổng giám đốc", StringComparison.OrdinalIgnoreCase) ||
                    tenChucVu.Contains("CEO", StringComparison.OrdinalIgnoreCase) ||
                    tenChucVu.Contains("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    expectedRole = RoleConstants.ADMIN;
                }
                // removed HR check
                else if (tenChucVu.Contains("Trưởng phòng", StringComparison.OrdinalIgnoreCase) ||
                         tenChucVu.Contains("Phó phòng", StringComparison.OrdinalIgnoreCase) ||
                         tenChucVu.Contains("Trưởng nhóm", StringComparison.OrdinalIgnoreCase) ||
                         tenChucVu.Contains("Quản lý", StringComparison.OrdinalIgnoreCase) ||
                         tenChucVu.Contains("Manager", StringComparison.OrdinalIgnoreCase) ||
                         (phongBan != null && phongBan.TruongPhongId == nv.Id))
                {
                    expectedRole = RoleConstants.MANAGER;
                }

                bool isError = false;
                string moTaLoi = "";

                if (expectedRole == RoleConstants.ADMIN && !tenVaiTros.Contains(RoleConstants.ADMIN))
                {
                    isError = true;
                    moTaLoi = "Under-privileged: Cấp Giám đốc nhưng chưa có quyền Admin.";
                }
                else if (expectedRole == RoleConstants.MANAGER && !tenVaiTros.Contains(RoleConstants.MANAGER) && !tenVaiTros.Contains(RoleConstants.ADMIN))
                {
                    isError = true;
                    moTaLoi = "Under-privileged: Trưởng phòng/Quản lý nhưng chưa có quyền Manager.";
                }
                else if (expectedRole == RoleConstants.USER)
                {
                    if (tenVaiTros.Contains(RoleConstants.ADMIN))
                    {
                        isError = true;
                        moTaLoi = "Over-privileged: Nhân viên bình thường nhưng có quyền Admin.";
                    }
                    else if (tenVaiTros.Contains(RoleConstants.MANAGER))
                    {
                        isError = true;
                        moTaLoi = "Over-privileged: Nhân viên bình thường nhưng có quyền Manager.";
                    }
                }

                if (isError)
                {
                    danhSachLoi.Add(new LoiLogicToChucDto
                    {
                        NhanVienId = nv.Id,
                        TaiKhoanId = tk.Id,
                        HoTen = nv.HoTen,
                        TenChucVu = tenChucVu,
                        TenPhongBan = tenPhongBan,
                        VaiTroHienTai = vaiTroString,
                        VaiTroDeXuat = expectedRole,
                        MoTaLoi = moTaLoi
                    });
                }
            }

            return danhSachLoi;
        }

        /// <summary>
        /// Thực hiện nghiệp vụ: DongBoVaiTroAsync
        /// </summary>
        public async Task<bool> DongBoVaiTroAsync(List<Guid> nhanVienIds)
        {
            var dsLoi = await PhanTichLogicVaiTroAsync();
            if (nhanVienIds != null && nhanVienIds.Any())
            {
                dsLoi = dsLoi.Where(x => nhanVienIds.Contains(x.NhanVienId)).ToList();
            }

            if (!dsLoi.Any()) return true;

            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();

            var allVaiTros = await vaiTroRepo.GetAsync(v => !v.DaXoa);
            var tkIdsToUpdate = dsLoi.Select(x => x.TaiKhoanId).ToList();
            var taiKhoansToUpdate = await taiKhoanRepo.GetAsync(tk => tkIdsToUpdate.Contains(tk.Id), tk => tk.TaiKhoan_VaiTros);

            foreach (var loi in dsLoi)
            {
                if (loi.TaiKhoanId == Guid.Empty) continue;

                // Tìm Role thực tế trong db
                var targetRole = allVaiTros.FirstOrDefault(v => string.Equals(v.TenVaiTro, loi.VaiTroDeXuat, StringComparison.OrdinalIgnoreCase));
                if (targetRole == null) continue;

                var tk = taiKhoansToUpdate.FirstOrDefault(x => x.Id == loi.TaiKhoanId);
                if (tk == null) continue;

                // Xóa vai trò cũ
                tk.TaiKhoan_VaiTros.Clear();

                // Add role mới
                tk.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro
                {
                    TaiKhoanId = tk.Id,
                    VaiTroId = targetRole.Id
                });

                await taiKhoanRepo.UpdateAsync(tk);
            }

            await _donViCongViec.SaveChangesAsync();
            return true;
        }
    }
}

