using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.DTOs.GiaoViec;
using HRM.Application.Helpers;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using Microsoft.Extensions.Logging;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ GiaoViecService.
/// </summary>
namespace HRM.Application.Services
{
    public class GiaoViecService : IGiaoViecService
    {
        private readonly IDonViCongViec _donViCongViec;
        private readonly IEmailService _emailService;
        private readonly ILogger<GiaoViecService> _logger;

        public GiaoViecService(
            IDonViCongViec donViCongViec,
            IEmailService emailService,
            ILogger<GiaoViecService> logger)
        {
            _donViCongViec = donViCongViec;
            _emailService = emailService;
            _logger = logger;
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: TaoThongBaoChoNhanVienAsync
        /// </summary>
        private async Task TaoThongBaoChoNhanVienAsync(Guid nhanVienId, string tieuDe, string noiDung, Guid? duAnId = null)
        {
            try
            {
                var thongBao = new ThongBao
                {
                    TieuDe = tieuDe,
                    NoiDung = noiDung,
                    LoaiThongBao = LoaiThongBao.HeThong,
                    DuAnId = duAnId
                };

                await _donViCongViec.Repository<ThongBao>().AddAsync(thongBao);

                var nguoiNhan = new ThongBaoNguoiNhan
                {
                    ThongBaoId = thongBao.Id,
                    NhanVienId = nhanVienId,
                    DaDoc = false
                };

                await _donViCongViec.Repository<ThongBaoNguoiNhan>().AddAsync(nguoiNhan);
                await _donViCongViec.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo thông báo cho nhân viên {NhanVienId}", nhanVienId);
            }
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: GuiEmailAnToanAsync
        /// </summary>
        private async Task GuiEmailAnToanAsync(string? email, string tieuDe, string noiDungHtml)
        {
            if (string.IsNullOrWhiteSpace(email)) return;
            try
            {
                await _emailService.SendEmailAsync(email, tieuDe, noiDungHtml);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể gửi email tới {Email}", email);
            }
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: LayEmailNhanVienAsync
        /// </summary>
        private async Task<string?> LayEmailNhanVienAsync(Guid nhanVienId)
        {
            var nvList = await _donViCongViec.Repository<NhanVien>().GetAsync(x => x.Id == nhanVienId && !x.DaXoa, x => x.TaiKhoan!);
            var nv = nvList.FirstOrDefault();
            return nv?.TaiKhoan?.Email;
        }

        /// <summary>
        /// Tạo task mới - PM/TeamLead giao task cho bất kỳ ai, Member tự tạo task cho mình
        /// </summary>
        public async Task<GiaoViecResponse> TaoGiaoViecAsync(Guid duAnId, Guid nguoiGiaoViecId, TaoGiaoViecRequest request)
        {
            var duAn = await _donViCongViec.Repository<DuAn>().GetByIdAsync(duAnId);
            if (duAn == null || duAn.DaXoa)
                throw new Exception("Không tìm thấy dự án.");

            var thanhVienGiaoViec = await _donViCongViec.Repository<ThanhVienDuAn>()
                .GetAsync(x => x.DuAnId == duAnId && x.NhanVienId == nguoiGiaoViecId && !x.DaXoa);
            
            var tvGiaoViec = thanhVienGiaoViec.FirstOrDefault();
            if (tvGiaoViec == null)
            {
                throw new UnauthorizedAccessException("Bạn không phải thành viên của dự án nên không thể tạo công việc.");
            }

            var isPMOrLead = tvGiaoViec.VaiTro == VaiTroDuAn.PM || tvGiaoViec.VaiTro == VaiTroDuAn.TeamLead;
            var isSelfAssign = request.NguoiNhanViecId == nguoiGiaoViecId;

            // Thành viên thông thường chỉ có thể tự tạo task cho chính mình
            if (!isPMOrLead && !isSelfAssign)
            {
                throw new UnauthorizedAccessException("Thành viên chỉ có thể tự tạo task cho bản thân. Chỉ PM hoặc Team Lead mới có quyền giao task cho thành viên khác.");
            }

            // Kiểm tra người nhận có trong dự án không
            var thanhVienNhanViec = await _donViCongViec.Repository<ThanhVienDuAn>()
                .GetAsync(x => x.DuAnId == duAnId && x.NhanVienId == request.NguoiNhanViecId && !x.DaXoa);
            
            var tvNhanViec = thanhVienNhanViec.FirstOrDefault();
            if (tvNhanViec == null)
            {
                throw new Exception("Người nhận việc không phải thành viên của dự án này.");
            }

            var giaoViec = new GiaoViec
            {
                DuAnId = duAnId,
                NguoiGiaoViecId = nguoiGiaoViecId,
                NguoiNhanViecId = request.NguoiNhanViecId,
                TieuDe = request.TieuDe,
                MoTa = request.MoTa,
                NgayBatDau = request.NgayBatDau,
                NgayHanChot = request.NgayHanChot,
                MucDoUuTien = request.MucDoUuTien,
                TrangThaiViec = TrangThaiViec.ChuaNhan
            };

            await _donViCongViec.Repository<GiaoViec>().AddAsync(giaoViec);
            await _donViCongViec.SaveChangesAsync();

            // Nếu giao task cho người khác, gửi thông báo và email
            if (!isSelfAssign)
            {
                var nguoiGiao = await _donViCongViec.Repository<NhanVien>().GetByIdAsync(nguoiGiaoViecId);
                var nguoiNhan = await _donViCongViec.Repository<NhanVien>().GetByIdAsync(request.NguoiNhanViecId);
                var tenNguoiGiao = nguoiGiao?.HoTen ?? "Quản lý";
                var tenNguoiNhan = nguoiNhan?.HoTen ?? "Bạn";

                await TaoThongBaoChoNhanVienAsync(
                    request.NguoiNhanViecId,
                    $"Bạn được giao nhiệm vụ mới: {giaoViec.TieuDe}",
                    $"{tenNguoiGiao} đã giao cho bạn công việc '{giaoViec.TieuDe}' trong dự án '{duAn.TenDuAn}'. Hạn chót: {giaoViec.NgayHanChot:dd/MM/yyyy}.",
                    duAnId
                );

                var emailNhan = await LayEmailNhanVienAsync(request.NguoiNhanViecId);
                if (!string.IsNullOrEmpty(emailNhan))
                {
                    var emailBody = $@"
                        <div style=""font-family: Arial, sans-serif; padding: 20px; line-height: 1.6; color: #333;"">
                            <h2 style=""color: #009a44;"">Thông Báo Phân Công Nhiệm Vụ Mới</h2>
                            <p>Xin chào <b>{tenNguoiNhan}</b>,</p>
                            <p>Bạn vừa được phân công một nhiệm vụ mới trong hệ thống HRM:</p>
                            <div style=""background: #f8fafc; border-left: 4px solid #009a44; padding: 15px; margin: 15px 0; border-radius: 4px;"">
                                <p style=""margin: 5px 0;""><b>Dự án:</b> {duAn.TenDuAn}</p>
                                <p style=""margin: 5px 0;""><b>Nhiệm vụ:</b> {giaoViec.TieuDe}</p>
                                <p style=""margin: 5px 0;""><b>Người giao việc:</b> {tenNguoiGiao}</p>
                                <p style=""margin: 5px 0;""><b>Hạn chót hoàn thành:</b> {giaoViec.NgayHanChot:dd/MM/yyyy}</p>
                                <p style=""margin: 5px 0;""><b>Mức độ ưu tiên:</b> {(request.MucDoUuTien == MucDoUuTien.Cao ? "Cao" : (request.MucDoUuTien == MucDoUuTien.TrungBinh ? "Trung bình" : "Thấp"))}</p>
                            </div>
                            <p><b>Mô tả chi tiết:</b></p>
                            <p style=""background: #f1f5f9; padding: 12px; border-radius: 6px;"">{giaoViec.MoTa}</p>
                            <p style=""margin-top: 20px;"">Vui lòng đăng nhập hệ thống để bấm <b>Nhận việc</b> và cập nhật tiến độ công việc.</p>
                            <hr style=""border: none; border-top: 1px solid #e2e8f0; margin: 20px 0;"" />
                            <p style=""font-size: 12px; color: #64748b;"">Đây là email tự động từ Hệ thống Quản trị Nhân sự HRM. Vui lòng không trả lời trực tiếp email này.</p>
                        </div>";

                    await GuiEmailAnToanAsync(emailNhan, $"[HRM] Bạn có nhiệm vụ mới: {giaoViec.TieuDe} (Dự án {duAn.TenDuAn})", emailBody);
                }
            }

            return await GetGiaoViecResponseAsync(giaoViec.Id, baoGomBaoCao: true);
        }

        /// <summary>
        /// Lấy danh sách task của thành viên (Tải nhẹ, không kèm nội dung báo cáo nén)
        /// </summary>
        public async Task<IEnumerable<GiaoViecResponse>> LayDanhSachGiaoViecCuaToiAsync(Guid nhanVienId, int trang, int soLuong)
        {
            var repo = _donViCongViec.Repository<GiaoViec>();
            var all = await repo.GetAsync(x => x.NguoiNhanViecId == nhanVienId && !x.DaXoa);
            
            var list = all.OrderByDescending(x => x.NgayTao)
                          .Skip((trang - 1) * soLuong)
                          .Take(soLuong)
                          .ToList();

            var responses = new List<GiaoViecResponse>();
            foreach (var item in list)
            {
                responses.Add(await GetGiaoViecResponseAsync(item.Id, baoGomBaoCao: false));
            }
            return responses;
        }

        /// <summary>
        /// Lấy danh sách task của dự án (Tải nhẹ, không kèm nội dung báo cáo nén để tối ưu tốc độ)
        /// </summary>
        public async Task<IEnumerable<GiaoViecResponse>> LayDanhSachGiaoViecDuAnAsync(Guid duAnId, int trang, int soLuong)
        {
            var repo = _donViCongViec.Repository<GiaoViec>();
            var all = await repo.GetAsync(x => x.DuAnId == duAnId && !x.DaXoa);
            
            var list = all.OrderByDescending(x => x.NgayTao)
                          .Skip((trang - 1) * soLuong)
                          .Take(soLuong)
                          .ToList();

            var responses = new List<GiaoViecResponse>();
            foreach (var item in list)
            {
                responses.Add(await GetGiaoViecResponseAsync(item.Id, baoGomBaoCao: false));
            }
            return responses;
        }

        /// <summary>
        /// Lấy thông tin chi tiết của 1 Task cụ thể On-Demand (Bao gồm giải nén toàn bộ Báo cáo kết quả công việc)
        /// </summary>
        public async Task<GiaoViecResponse> LayChiTietGiaoViecAsync(Guid giaoViecId)
        {
            var res = await GetGiaoViecResponseAsync(giaoViecId, baoGomBaoCao: true);
            if (res == null)
            {
                throw new Exception("Không tìm thấy công việc.");
            }
            return res;
        }

        /// <summary>
        /// Thay đổi trạng thái task (Nhận việc: ChuaNhan -> DangLam; Nộp báo cáo: DangLam -> DanhGia)
        /// </summary>
        public async Task<GiaoViecResponse> CapNhatTrangThaiAsync(Guid giaoViecId, Guid nhanVienId, CapNhatTrangThaiRequest request)
        {
            var repo = _donViCongViec.Repository<GiaoViec>();
            var giaoViec = await repo.GetByIdAsync(giaoViecId);

            if (giaoViec == null || giaoViec.DaXoa)
                throw new Exception("Không tìm thấy task.");

            // Kiểm tra quyền: Người nhận việc HOẶC PM/TeamLead của dự án
            var isAssignee = giaoViec.NguoiNhanViecId == nhanVienId;
            var isPMOrLead = false;

            if (giaoViec.DuAnId.HasValue)
            {
                var thanhVienList = await _donViCongViec.Repository<ThanhVienDuAn>()
                    .GetAsync(x => x.DuAnId == giaoViec.DuAnId.Value && x.NhanVienId == nhanVienId && !x.DaXoa);
                var tv = thanhVienList.FirstOrDefault();
                if (tv != null && (tv.VaiTro == VaiTroDuAn.PM || tv.VaiTro == VaiTroDuAn.TeamLead))
                {
                    isPMOrLead = true;
                }
            }

            if (!isAssignee && !isPMOrLead)
                throw new UnauthorizedAccessException("Bạn không có quyền thay đổi trạng thái của task này.");

            // Kiểm tra trạng thái hợp lệ
            if (request.TrangThaiMoi == TrangThaiViec.ChuaNhan)
                throw new Exception("Không thể quay lại trạng thái 'Chưa nhận'.");

            // Thành viên thông thường chỉ có quyền chuyển sang DangLam (Nhận việc) hoặc DanhGia (Nộp báo cáo)
            // Chỉ PM hoặc TeamLead mới có quyền duyệt sang HoanThanh hoặc DaDong
            if (!isPMOrLead && (request.TrangThaiMoi == TrangThaiViec.DaDong || request.TrangThaiMoi == TrangThaiViec.HoanThanh))
            {
                throw new UnauthorizedAccessException("Chỉ Project Manager mới có quyền Duyệt và Hoàn thành/Đóng task. Thành viên vui lòng nộp báo cáo để chuyển sang trạng thái Đánh giá (Chờ duyệt).");
            }

            var trangThaiCu = giaoViec.TrangThaiViec;
            giaoViec.TrangThaiViec = request.TrangThaiMoi;

            // Nếu có báo cáo kết quả kèm theo, nén GZip để lưu trữ tối ưu
            if (!string.IsNullOrWhiteSpace(request.BaoCaoKetQua))
            {
                giaoViec.BaoCaoKetQuaNen = NenDuLieuHelper.NenChuoi(request.BaoCaoKetQua);
            }

            if (request.TrangThaiMoi == TrangThaiViec.HoanThanh || request.TrangThaiMoi == TrangThaiViec.DanhGia)
            {
                giaoViec.NgayHoanThanh = DateTime.UtcNow;
            }

            await repo.UpdateAsync(giaoViec);
            await _donViCongViec.SaveChangesAsync();

            // Nếu thành viên chuyển sang 'DanhGia' (Gửi duyệt), gửi thông báo và email cho Người giao / PM
            if (request.TrangThaiMoi == TrangThaiViec.DanhGia && trangThaiCu != TrangThaiViec.DanhGia)
            {
                var duAn = giaoViec.DuAnId.HasValue ? await _donViCongViec.Repository<DuAn>().GetByIdAsync(giaoViec.DuAnId.Value) : null;
                var nguoiNhan = await _donViCongViec.Repository<NhanVien>().GetByIdAsync(giaoViec.NguoiNhanViecId);
                var nguoiGiao = await _donViCongViec.Repository<NhanVien>().GetByIdAsync(giaoViec.NguoiGiaoViecId);
                var tenNguoiNhan = nguoiNhan?.HoTen ?? "Thành viên";
                var tenDuAn = duAn?.TenDuAn ?? "Dự án";

                await TaoThongBaoChoNhanVienAsync(
                    giaoViec.NguoiGiaoViecId,
                    $"[Chờ Duyệt] Task '{giaoViec.TieuDe}' đã nộp báo cáo hoàn thành",
                    $"Thành viên {tenNguoiNhan} đã hoàn thành công việc '{giaoViec.TieuDe}' trong dự án '{tenDuAn}' và gửi yêu cầu duyệt.",
                    giaoViec.DuAnId
                );

                var emailGiao = await LayEmailNhanVienAsync(giaoViec.NguoiGiaoViecId);
                if (!string.IsNullOrEmpty(emailGiao))
                {
                    var emailBody = $@"
                        <div style=""font-family: Arial, sans-serif; padding: 20px; line-height: 1.6; color: #333;"">
                            <h2 style=""color: #2563eb;"">Báo Cáo Hoàn Thành Nhiệm Vụ - Chờ Duyệt</h2>
                            <p>Xin chào <b>{nguoiGiao?.HoTen ?? "Quản lý"}</b>,</p>
                            <p>Thành viên <b>{tenNguoiNhan}</b> đã hoàn thành nhiệm vụ và gửi yêu cầu đánh giá duyệt task:</p>
                            <div style=""background: #eff6ff; border-left: 4px solid #2563eb; padding: 15px; margin: 15px 0; border-radius: 4px;"">
                                <p style=""margin: 5px 0;""><b>Dự án:</b> {tenDuAn}</p>
                                <p style=""margin: 5px 0;""><b>Nhiệm vụ:</b> {giaoViec.TieuDe}</p>
                                <p style=""margin: 5px 0;""><b>Người thực hiện:</b> {tenNguoiNhan}</p>
                                <p style=""margin: 5px 0;""><b>Thời gian gửi:</b> {DateTime.UtcNow.AddHours(7):dd/MM/yyyy HH:mm}</p>
                            </div>
                            <p>Vui lòng đăng nhập hệ thống để đánh giá chất lượng và <b>Duyệt đóng task</b>.</p>
                        </div>";

                    await GuiEmailAnToanAsync(emailGiao, $"[HRM] Yêu cầu duyệt task: {giaoViec.TieuDe} ({tenNguoiNhan})", emailBody);
                }
            }

            return await GetGiaoViecResponseAsync(giaoViecId, baoGomBaoCao: true);
        }

        /// <summary>
        /// PM / TeamLead duyệt & đóng task (sau khi thành viên nộp báo cáo đánh giá)
        /// </summary>
        public async Task<GiaoViecResponse> DuyetVaDongTaskAsync(Guid giaoViecId, Guid pmId, DuyetVaDongTaskRequest request)
        {
            var repo = _donViCongViec.Repository<GiaoViec>();
            var giaoViec = await repo.GetByIdAsync(giaoViecId);

            if (giaoViec == null || giaoViec.DaXoa)
                throw new Exception("Không tìm thấy task.");

            // Kiểm tra quyền PM / TeamLead / Người giao việc có quyền duyệt không
            if (giaoViec.DuAnId.HasValue)
            {
                var thanhVienList = await _donViCongViec.Repository<ThanhVienDuAn>()
                    .GetAsync(x => x.DuAnId == giaoViec.DuAnId.Value && x.NhanVienId == pmId && !x.DaXoa);
                var tv = thanhVienList.FirstOrDefault();
                if (tv == null || (tv.VaiTro != VaiTroDuAn.PM && tv.VaiTro != VaiTroDuAn.TeamLead))
                {
                    throw new UnauthorizedAccessException("Chỉ Project Manager hoặc Team Lead của dự án mới có quyền duyệt và đóng task.");
                }
            }

            giaoViec.TrangThaiViec = TrangThaiViec.DaDong;
            giaoViec.DiemDanhGia = request.DiemDanhGia;
            giaoViec.NhanXetPM = request.NhanXet;
            if (!giaoViec.NgayHoanThanh.HasValue)
            {
                giaoViec.NgayHoanThanh = DateTime.UtcNow;
            }

            await repo.UpdateAsync(giaoViec);
            await _donViCongViec.SaveChangesAsync();

            // Gửi thông báo và email kết quả đánh giá cho người nhận việc
            var duAn = giaoViec.DuAnId.HasValue ? await _donViCongViec.Repository<DuAn>().GetByIdAsync(giaoViec.DuAnId.Value) : null;
            var nguoiNhan = await _donViCongViec.Repository<NhanVien>().GetByIdAsync(giaoViec.NguoiNhanViecId);
            var nguoiDuyet = await _donViCongViec.Repository<NhanVien>().GetByIdAsync(pmId);
            var tenDuAn = duAn?.TenDuAn ?? "Dự án";
            var tenNguoiDuyet = nguoiDuyet?.HoTen ?? "Project Manager";

            await TaoThongBaoChoNhanVienAsync(
                giaoViec.NguoiNhanViecId,
                $"[Hoàn Tất] Task '{giaoViec.TieuDe}' đã được PM duyệt đóng",
                $"Nhiệm vụ của bạn trong dự án '{tenDuAn}' đã được duyệt bởi {tenNguoiDuyet}.\nĐiểm đánh giá: {request.DiemDanhGia}/5 sao.\nNhận xét: {request.NhanXet}",
                giaoViec.DuAnId
            );

            var emailNhan = await LayEmailNhanVienAsync(giaoViec.NguoiNhanViecId);
            if (!string.IsNullOrEmpty(emailNhan))
            {
                var emailBody = $@"
                    <div style=""font-family: Arial, sans-serif; padding: 20px; line-height: 1.6; color: #333;"">
                        <h2 style=""color: #059669;"">Nhiệm Vụ Đã Được Duyệt & Hoàn Tất</h2>
                        <p>Xin chào <b>{nguoiNhan?.HoTen}</b>,</p>
                        <p>Nhiệm vụ của bạn trong dự án <b>{tenDuAn}</b> đã được quản lý duyệt và đóng:</p>
                        <div style=""background: #ecfdf5; border-left: 4px solid #059669; padding: 15px; margin: 15px 0; border-radius: 4px;"">
                            <p style=""margin: 5px 0;""><b>Dự án:</b> {tenDuAn}</p>
                            <p style=""margin: 5px 0;""><b>Nhiệm vụ:</b> {giaoViec.TieuDe}</p>
                            <p style=""margin: 5px 0;""><b>Người duyệt:</b> {tenNguoiDuyet}</p>
                            <p style=""margin: 5px 0;""><b>Điểm đánh giá:</b> <span style=""color: #f59e0b; font-weight: bold; font-size: 16px;"">{request.DiemDanhGia}  / 5</span></p>
                            <p style=""margin: 5px 0;""><b>Nhận xét:</b> {request.NhanXet}</p>
                        </div>
                        <p>Cảm ơn sự đóng góp và nỗ lực của bạn trong dự án!</p>
                    </div>";

                await GuiEmailAnToanAsync(emailNhan, $"[HRM] Kết quả duyệt task: {giaoViec.TieuDe} ({request.DiemDanhGia} sao)", emailBody);
            }

            return await GetGiaoViecResponseAsync(giaoViecId, baoGomBaoCao: true);
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: GetGiaoViecResponseAsync
        /// </summary>
        private async Task<GiaoViecResponse> GetGiaoViecResponseAsync(Guid id, bool baoGomBaoCao = false)
        {
            var repo = _donViCongViec.Repository<GiaoViec>();
            var giaoViecList = await repo.GetAsync(
                x => x.Id == id, 
                x => x.NguoiGiaoViec!, 
                x => x.NguoiNhanViec!, 
                x => x.DuAn!
            );
            
            var giaoViec = giaoViecList.FirstOrDefault();
            if (giaoViec == null) return null!;

            return new GiaoViecResponse
            {
                Id = giaoViec.Id,
                NguoiGiaoViecId = giaoViec.NguoiGiaoViecId,
                TenNguoiGiaoViec = giaoViec.NguoiGiaoViec?.HoTen ?? "",
                NguoiNhanViecId = giaoViec.NguoiNhanViecId,
                TenNguoiNhanViec = giaoViec.NguoiNhanViec?.HoTen ?? "",
                DuAnId = giaoViec.DuAnId,
                TenDuAn = giaoViec.DuAn?.TenDuAn ?? "",
                TieuDe = giaoViec.TieuDe,
                MoTa = giaoViec.MoTa,
                NgayBatDau = giaoViec.NgayBatDau,
                NgayHanChot = giaoViec.NgayHanChot,
                NgayHoanThanh = giaoViec.NgayHoanThanh,
                TrangThaiViec = giaoViec.TrangThaiViec.ToString(),
                MucDoUuTien = giaoViec.MucDoUuTien.ToString(),
                DiemDanhGia = giaoViec.DiemDanhGia,
                NhanXetPM = giaoViec.NhanXetPM,
                BaoCaoKetQua = baoGomBaoCao ? NenDuLieuHelper.GiaiNenChuoi(giaoViec.BaoCaoKetQuaNen) : null,
                CoBaoCao = giaoViec.BaoCaoKetQuaNen != null && giaoViec.BaoCaoKetQuaNen.Length > 0,
                NgayTao = giaoViec.NgayTao,
                NgayCapNhat = giaoViec.NgayCapNhat
            };
        }
    }
}


