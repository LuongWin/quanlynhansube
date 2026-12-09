using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.DTOs.DonTu;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using HRM.Domain.Events;
using MassTransit;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ DonTuService.
/// </summary>
namespace HRM.Application.Services
{
    public class DonTuService : IDonTuService
    {
        private readonly IDonViCongViec _donViCongViec;
        private readonly IApproverResolver _approverResolver;
        private readonly ITaiKhoanService _taiKhoanService;
        private readonly IPublishEndpoint _publishEndpoint;

        public DonTuService(
            IDonViCongViec donViCongViec, 
            IApproverResolver approverResolver, 
            ITaiKhoanService taiKhoanService,
            IPublishEndpoint publishEndpoint)
        {
            _donViCongViec = donViCongViec;
            _approverResolver = approverResolver;
            _taiKhoanService = taiKhoanService;
            _publishEndpoint = publishEndpoint;
        }

        /// <summary>
        /// Xử lý nghiệp vụ thêm mới: TaoDonTuAsync
        /// </summary>
        public async Task<DonTuResponse> TaoDonTuAsync(Guid nhanVienId, TaoDonTuRequest request)
        {
            if (request.DenNgay.Date < request.TuNgay.Date)
                throw new Exception("Ngày kết thúc không được nhỏ hơn ngày bắt đầu.");

            Guid? nguoiDuyetId = await _approverResolver.GetApproverIdAsync(nhanVienId);
            
            //  DEBUG: Log để debug
            Console.WriteLine($"[TaoDonTuAsync] NhanVienId (người gửi): {nhanVienId}");
            Console.WriteLine($"[TaoDonTuAsync] NguoiDuyetId (người duyệt): {nguoiDuyetId}");
            
            //  CRITICAL: Lấy TaiKhoanId của người duyệt TRƯỚC KHI TẠO DonTu
            Guid? taiKhoanIdNguoiDuyet = null;
            if (nguoiDuyetId.HasValue)
            {
                var nguoiDuyet = await _donViCongViec.Repository<NhanVien>().GetByIdAsync(nguoiDuyetId.Value);
                taiKhoanIdNguoiDuyet = nguoiDuyet?.TaiKhoanId;
                
                Console.WriteLine($"[TaoDonTuAsync] NguoiDuyet: {nguoiDuyet?.HoTen}");
                Console.WriteLine($"[TaoDonTuAsync] TaiKhoanIdNguoiDuyet: {taiKhoanIdNguoiDuyet}");
                
                //  Validate: TaiKhoanId KHÔNG ĐƯỢC NULL
                if (taiKhoanIdNguoiDuyet == null || taiKhoanIdNguoiDuyet == Guid.Empty)
                {
                    Console.WriteLine($"[TaoDonTuAsync]  CRITICAL: TaiKhoanId của người duyệt ({nguoiDuyet?.HoTen}) là NULL!");
                    throw new Exception($"Người duyệt '{nguoiDuyet?.HoTen}' không có tài khoản. Vui lòng liên hệ Quản trị viên để kích hoạt tài khoản.");
                }
            }
            else
            {
                Console.WriteLine($"[TaoDonTuAsync]  NguoiDuyetId là NULL - không tìm thấy người duyệt!");
                throw new Exception("Không tìm thấy người duyệt cho yêu cầu này. Vui lòng kiểm tra cấu hình phòng ban.");
            }
            
            var donTu = new DonTu
            {
                NhanVienId = nhanVienId,
                NguoiDuyetId = nguoiDuyetId,  //  Gán người duyệt (Trưởng phòng hoặc Direct Manager)
                TaiKhoanIdNguoiDuyet = taiKhoanIdNguoiDuyet,  //  NEW: Gán TaiKhoanId để SignalR gửi được
                LoaiDon = request.LoaiDon,
                TuNgay = request.TuNgay,
                DenNgay = request.DenNgay,
                LyDo = request.LyDo,
                TrangThaiDon = TrangThaiDon.ChoXetDuyet  //  FIXED: Luôn "Chờ xét duyệt" (không auto-approve)
            };

            await _donViCongViec.Repository<DonTu>().AddAsync(donTu);
            await _donViCongViec.SaveChangesAsync();

            //  NEW: Publish event để gửi SignalR notification real-time
            if (nguoiDuyetId.HasValue)
            {
                try
                {
                    var nhanVien = await _donViCongViec.Repository<NhanVien>().GetByIdAsync(nhanVienId);

                    Console.WriteLine($"[TaoDonTuAsync] Publishing DonTuMoiEvent...");
                    Console.WriteLine($"[TaoDonTuAsync] DonTuId: {donTu.Id}");
                    
                    await _publishEndpoint.Publish(new DonTuMoiEvent
                    {
                        DonTuId = donTu.Id,
                        NhanVienId = nhanVienId,
                        TenNhanVien = nhanVien?.HoTen ?? "",
                        MaNhanVien = nhanVien?.MaNhanVien ?? "",
                        NguoiDuyetId = nguoiDuyetId.Value,
                        TaiKhoanIdNguoiDuyet = taiKhoanIdNguoiDuyet,  //  Dùng variable đã validate
                        LoaiDon = request.LoaiDon.ToString(),
                        TuNgay = request.TuNgay,
                        DenNgay = request.DenNgay,
                        LyDo = request.LyDo,
                        TrangThai = "ChoXetDuyet",
                        NgayTao = donTu.NgayTao
                    });
                    
                    Console.WriteLine($"[TaoDonTuAsync]  Event published successfully!");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[TaoDonTuAsync]  Lỗi khi publish event: {ex.Message}");
                    throw;  //  FIXED: Throw lỗi để client biết vấn đề
                }
            }

            return await GetDonTuResponseAsync(donTu.Id);
        }

        /// <summary>
        /// Xử lý nghiệp vụ phê duyệt đơn từ / công việc
        /// </summary>
        public async Task<DonTuResponse> DuyetDonTuAsync(Guid id, Guid nguoiDuyetId, DuyetDonTuRequest request)
        {
            var repo = _donViCongViec.Repository<DonTu>();
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();

            var donTu = await repo.GetByIdAsync(id);

            if (donTu == null || donTu.DaXoa)
                throw new Exception("Không tìm thấy đơn từ.");

            // Kiểm tra xem người duyệt có phải là Giám đốc / Admin không
            bool isDirectorOrAdmin = false;
            var nhanVien = await nhanVienRepo.GetByIdAsync(nguoiDuyetId);
            if (nhanVien != null && nhanVien.TaiKhoanId != Guid.Empty)
            {
                var tkList = await taiKhoanRepo.GetAsync(t => t.Id == nhanVien.TaiKhoanId, t => t.TaiKhoan_VaiTros);
                var tk = tkList.FirstOrDefault();
                if (tk != null)
                {
                    var allVaiTros = await vaiTroRepo.GetAllAsync();
                    var userRoleIds = tk.TaiKhoan_VaiTros.Select(x => x.VaiTroId).ToList();
                    isDirectorOrAdmin = allVaiTros.Any(v => userRoleIds.Contains(v.Id) &&
                        (v.MaVaiTro == "DIRECTOR" || v.MaVaiTro == "ADMIN" ||
                         (v.TenVaiTro != null && (v.TenVaiTro.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase) ||
                                                  v.TenVaiTro.Contains("Director", StringComparison.OrdinalIgnoreCase) ||
                                                  v.TenVaiTro.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
                                                  v.TenVaiTro.Contains("Quản trị", StringComparison.OrdinalIgnoreCase)))));
                }
            }

            if (donTu.NguoiDuyetId != nguoiDuyetId && !isDirectorOrAdmin)
            {
                throw new Exception("Bạn không có quyền duyệt đơn này.");
            }

            if (donTu.TrangThaiDon != TrangThaiDon.ChoXetDuyet)
                throw new Exception("Đơn này đã được xử lý hoặc đã hủy.");

            if (request.TrangThai == TrangThaiDon.ChoXetDuyet)
                throw new Exception("Trạng thái duyệt không hợp lệ.");

            donTu.TrangThaiDon = request.TrangThai;
            donTu.NgayDuyet = DateTime.UtcNow;
            donTu.GhiChuCuaNguoiDuyet = request.GhiChu;

            await repo.UpdateAsync(donTu);
            await _donViCongViec.SaveChangesAsync();

            return await GetDonTuResponseAsync(id);
        }

        /// <summary>
        /// Thực hiện nghiệp vụ: HuyDonTuAsync
        /// </summary>
        public async Task<bool> HuyDonTuAsync(Guid id, Guid nhanVienId)
        {
            var repo = _donViCongViec.Repository<DonTu>();
            var donTu = await repo.GetByIdAsync(id);

            if (donTu == null || donTu.DaXoa)
                throw new Exception("Không tìm thấy đơn từ.");

            if (donTu.NhanVienId != nhanVienId)
                throw new Exception("Bạn không có quyền hủy đơn này.");

            if (donTu.TrangThaiDon != TrangThaiDon.ChoXetDuyet)
                throw new Exception("Chỉ có thể hủy đơn đang ở trạng thái Chờ xét duyệt.");

            donTu.TrangThaiDon = TrangThaiDon.DaHuy;
            await repo.UpdateAsync(donTu);
            await _donViCongViec.SaveChangesAsync();

            return true;
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachCuaToiAsync
        /// </summary>
        public async Task<IEnumerable<DonTuResponse>> LayDanhSachCuaToiAsync(Guid nhanVienId, int trang, int soLuong)
        {
            var repo = _donViCongViec.Repository<DonTu>();
            var all = await repo.GetAsync(x => x.NhanVienId == nhanVienId && !x.DaXoa);
            var list = all.OrderByDescending(x => x.NgayTao)
                          .Skip((trang - 1) * soLuong)
                          .Take(soLuong)
                          .ToList();

            var responses = new List<DonTuResponse>();
            foreach (var item in list)
            {
                responses.Add(await GetDonTuResponseAsync(item.Id));
            }
            return responses;
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachChoToiDuyetAsync
        /// </summary>
        public async Task<IEnumerable<DonTuResponse>> LayDanhSachChoToiDuyetAsync(Guid nguoiDuyetId, int trang, int soLuong)
        {
            var repo = _donViCongViec.Repository<DonTu>();
            var nhanVienRepo = _donViCongViec.Repository<NhanVien>();
            var taiKhoanRepo = _donViCongViec.Repository<TaiKhoan>();
            var vaiTroRepo = _donViCongViec.Repository<VaiTro>();

            // Kiểm tra xem người duyệt có phải là Giám đốc / Admin không
            bool isDirectorOrAdmin = false;
            var nhanVien = await nhanVienRepo.GetByIdAsync(nguoiDuyetId);
            if (nhanVien != null && nhanVien.TaiKhoanId != Guid.Empty)
            {
                var tkList = await taiKhoanRepo.GetAsync(t => t.Id == nhanVien.TaiKhoanId, t => t.TaiKhoan_VaiTros);
                var tk = tkList.FirstOrDefault();
                if (tk != null)
                {
                    var allVaiTros = await vaiTroRepo.GetAllAsync();
                    var userRoleIds = tk.TaiKhoan_VaiTros.Select(x => x.VaiTroId).ToList();
                    isDirectorOrAdmin = allVaiTros.Any(v => userRoleIds.Contains(v.Id) &&
                        (v.MaVaiTro == "DIRECTOR" || v.MaVaiTro == "ADMIN" ||
                         (v.TenVaiTro != null && (v.TenVaiTro.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase) ||
                                                  v.TenVaiTro.Contains("Director", StringComparison.OrdinalIgnoreCase) ||
                                                  v.TenVaiTro.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
                                                  v.TenVaiTro.Contains("Quản trị", StringComparison.OrdinalIgnoreCase)))));
                }
            }

            Console.WriteLine($"[LayDanhSachChoToiDuyetAsync] NguoiDuyetId: {nguoiDuyetId}, IsDirectorOrAdmin: {isDirectorOrAdmin}");

            IEnumerable<DonTu> all;
            if (isDirectorOrAdmin)
            {
                // Giám đốc / Admin có thể xem tất cả các đơn được gán cho mình HOẶC tất cả đơn chờ duyệt của công ty
                all = await repo.GetAsync(x => !x.DaXoa && (x.NguoiDuyetId == nguoiDuyetId || isDirectorOrAdmin));
            }
            else
            {
                // Trưởng phòng / Quản lý thông thường chỉ xem đơn được chỉ định cho mình
                all = await repo.GetAsync(x => x.NguoiDuyetId == nguoiDuyetId && !x.DaXoa);
            }

            Console.WriteLine($"[LayDanhSachChoToiDuyetAsync] Tìm thấy {all.Count()} đơn");

            var list = all.OrderByDescending(x => x.NgayTao)
                          .Skip((trang - 1) * soLuong)
                          .Take(soLuong)
                          .ToList();

            var responses = new List<DonTuResponse>();
            foreach (var item in list)
            {
                responses.Add(await GetDonTuResponseAsync(item.Id));
            }
            return responses;
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: GetDonTuResponseAsync
        /// </summary>
        private async Task<DonTuResponse> GetDonTuResponseAsync(Guid id)
        {
            var repo = _donViCongViec.Repository<DonTu>();
            var donList = await repo.GetAsync(x => x.Id == id, x => x.NhanVien!, x => x.NguoiDuyet!);
            var don = donList.FirstOrDefault();
            
            if (don == null) return null!;

            string tenPhongBan = "";
            bool laQuanLy = false;
            string? tenChucVu = null;

            if (don.NhanVien != null)
            {
                if (don.NhanVien.PhongBanId.HasValue)
                {
                    var pbRepo = _donViCongViec.Repository<PhongBan>();
                    var pb = await pbRepo.GetByIdAsync(don.NhanVien.PhongBanId.Value);
                    if (pb != null)
                    {
                        tenPhongBan = pb.TenPhongBan;
                        if (pb.TruongPhongId.HasValue && pb.TruongPhongId.Value == don.NhanVien.Id)
                        {
                            laQuanLy = true;
                        }
                    }
                }

                if (don.NhanVien.ChucVuId != Guid.Empty)
                {
                    var cvRepo = _donViCongViec.Repository<ChucVu>();
                    var cv = await cvRepo.GetByIdAsync(don.NhanVien.ChucVuId);
                    if (cv != null)
                    {
                        tenChucVu = cv.TenChucVu;
                        if (cv.TenChucVu.Contains("Trưởng", StringComparison.OrdinalIgnoreCase) ||
                            cv.TenChucVu.Contains("Quản lý", StringComparison.OrdinalIgnoreCase) ||
                            cv.TenChucVu.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase) ||
                            cv.TenChucVu.Contains("Leader", StringComparison.OrdinalIgnoreCase) ||
                            cv.TenChucVu.Contains("Manager", StringComparison.OrdinalIgnoreCase))
                        {
                            laQuanLy = true;
                        }
                    }
                }

                if (don.NhanVien.TaiKhoanId != Guid.Empty && !laQuanLy)
                {
                    var tkRepo = _donViCongViec.Repository<TaiKhoan>();
                    var tkList = await tkRepo.GetAsync(t => t.Id == don.NhanVien.TaiKhoanId, t => t.TaiKhoan_VaiTros);
                    var tk = tkList.FirstOrDefault();
                    if (tk != null)
                    {
                        var vtRepo = _donViCongViec.Repository<VaiTro>();
                        var allRoles = await vtRepo.GetAllAsync();
                        var roleIds = tk.TaiKhoan_VaiTros.Select(x => x.VaiTroId).ToList();
                        laQuanLy = allRoles.Any(r => roleIds.Contains(r.Id) && 
                            (r.MaVaiTro == "MANAGER" || r.MaVaiTro == "DIRECTOR" || r.MaVaiTro == "ADMIN" ||
                             (r.TenVaiTro != null && (r.TenVaiTro.Contains("Quản lý", StringComparison.OrdinalIgnoreCase) ||
                                                      r.TenVaiTro.Contains("Trưởng phòng", StringComparison.OrdinalIgnoreCase) ||
                                                      r.TenVaiTro.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase)))));
                    }
                }
            }

            return new DonTuResponse
            {
                Id = don.Id,
                NhanVienId = don.NhanVienId,
                TenNhanVien = don.NhanVien?.HoTen ?? "",
                MaNhanVien = don.NhanVien?.MaNhanVien ?? "",
                TenPhongBan = tenPhongBan,
                TenChucVu = tenChucVu,
                LaQuanLy = laQuanLy,
                NguoiDuyetId = don.NguoiDuyetId,
                TenNguoiDuyet = don.NguoiDuyet?.HoTen,
                LoaiDon = don.LoaiDon.ToString(),
                TuNgay = don.TuNgay,
                DenNgay = don.DenNgay,
                LyDo = don.LyDo,
                TrangThaiDon = don.TrangThaiDon.ToString(),
                NgayDuyet = don.NgayDuyet,
                GhiChuCuaNguoiDuyet = don.GhiChuCuaNguoiDuyet,
                NgayTao = don.NgayTao
            };
        }
    }
}



