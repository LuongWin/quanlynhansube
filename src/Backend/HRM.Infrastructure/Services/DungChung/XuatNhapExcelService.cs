using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using HRM.Application.DTOs.Excel;
using HRM.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ XuatNhapExcelService.
/// </summary>
namespace HRM.Infrastructure.Services
{
    /// <summary>
    /// Triển khai dịch vụ Xuất và Nhập bảng tính Excel (.xlsx) chuẩn hóa dùng chung toàn hệ thống
    /// </summary>
    public class XuatNhapExcelService : IXuatNhapExcelService
    {
        private readonly ILogger<XuatNhapExcelService> _logger;

        // Bảng màu thiết kế chuẩn doanh nghiệp
        private readonly XLColor _mauNenTieuDeChinh = XLColor.FromArgb(30, 41, 59); // Slate 800
        private readonly XLColor _mauNenHeader = XLColor.FromArgb(37, 99, 235);    // Blue 600
        private readonly XLColor _mauChuTrang = XLColor.White;
        private readonly XLColor _mauVien = XLColor.FromArgb(226, 232, 240);       // Slate 200
        private readonly XLColor _mauNenDongChan = XLColor.FromArgb(248, 250, 252); // Slate 50

        public XuatNhapExcelService(ILogger<XuatNhapExcelService> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Xuất danh sách đối tượng T bất kỳ ra mảng byte file Excel (.xlsx)
        /// </summary>
        public byte[] XuatDanhSachRaExcel<T>(
            IEnumerable<T> danhSach,
            List<CauHinhCotExcel<T>> cauHinhCots,
            string tenSheet = "DuLieu",
            string? tieuDeBang = null)
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add(string.IsNullOrWhiteSpace(tenSheet) ? "DuLieu" : tenSheet);

            int dongHienTai = 1;

            // 1. Tiêu đề lớn đầu bảng (nếu có)
            if (!string.IsNullOrWhiteSpace(tieuDeBang))
            {
                worksheet.Cell(dongHienTai, 1).Value = tieuDeBang.ToUpper();
                var rangeTieuDe = worksheet.Range(dongHienTai, 1, dongHienTai, cauHinhCots.Count);
                rangeTieuDe.Merge();
                rangeTieuDe.Style.Font.Bold = true;
                rangeTieuDe.Style.Font.FontSize = 16;
                rangeTieuDe.Style.Font.FontColor = _mauChuTrang;
                rangeTieuDe.Style.Fill.BackgroundColor = _mauNenTieuDeChinh;
                rangeTieuDe.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                rangeTieuDe.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                worksheet.Row(dongHienTai).Height = 36;
                dongHienTai += 2; // Cách 1 dòng trống
            }

            // 2. Dòng Tiêu đề các cột (Header)
            int dongHeader = dongHienTai;
            for (int i = 0; i < cauHinhCots.Count; i++)
            {
                var cot = cauHinhCots[i];
                var cell = worksheet.Cell(dongHeader, i + 1);
                cell.Value = cot.TieuDe;
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontSize = 11;
                cell.Style.Font.FontColor = _mauChuTrang;
                cell.Style.Fill.BackgroundColor = _mauNenHeader;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = _mauVien;
            }
            worksheet.Row(dongHeader).Height = 28;
            dongHienTai++;

            // 3. Đổ dữ liệu các dòng
            int soThuTuDongDuLieu = 0;
            foreach (var item in danhSach)
            {
                soThuTuDongDuLieu++;
                for (int i = 0; i < cauHinhCots.Count; i++)
                {
                    var cot = cauHinhCots[i];
                    var cell = worksheet.Cell(dongHienTai, i + 1);
                    var giaTri = cot.LayGiaTri(item);

                    if (giaTri != null)
                    {
                        if (giaTri is DateTime dt)
                        {
                            cell.Value = dt;
                            cell.Style.DateFormat.Format = cot.DinhDang ?? "dd/MM/yyyy";
                            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        }
                        else if (giaTri is int || giaTri is long || giaTri is short)
                        {
                            cell.Value = Convert.ToInt64(giaTri);
                            if (!string.IsNullOrEmpty(cot.DinhDang)) cell.Style.NumberFormat.Format = cot.DinhDang;
                            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        }
                        else if (giaTri is double || giaTri is decimal || giaTri is float)
                        {
                            cell.Value = Convert.ToDouble(giaTri);
                            if (!string.IsNullOrEmpty(cot.DinhDang)) cell.Style.NumberFormat.Format = cot.DinhDang;
                            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        }
                        else if (giaTri is bool b)
                        {
                            cell.Value = b ? "Có" : "Không";
                            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        }
                        else
                        {
                            cell.Value = giaTri.ToString();
                            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                        }
                    }
                    else
                    {
                        cell.Value = string.Empty;
                    }

                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = _mauVien;

                    // Xen kẽ màu nền dòng chẵn
                    if (soThuTuDongDuLieu % 2 == 0)
                    {
                        cell.Style.Fill.BackgroundColor = _mauNenDongChan;
                    }
                }
                worksheet.Row(dongHienTai).Height = 22;
                dongHienTai++;
            }

            // 4. Căn chỉnh độ rộng cột
            for (int i = 0; i < cauHinhCots.Count; i++)
            {
                var cot = cauHinhCots[i];
                if (cot.DoRong.HasValue)
                {
                    worksheet.Column(i + 1).Width = cot.DoRong.Value;
                }
                else
                {
                    worksheet.Column(i + 1).AdjustToContents(8.0, 50.0);
                }
            }

            using var memoryStream = new MemoryStream();
            workbook.SaveAs(memoryStream);
            return memoryStream.ToArray();
        }

        /// <summary>
        /// Tạo file Excel mẫu (.xlsx) phục vụ người dùng tải về điền dữ liệu
        /// </summary>
        public byte[] TaoFileMauExcel(
            List<string> tieuDeCots,
            List<string>? dongMauHuongDan = null,
            string tenSheet = "FileMau")
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add(string.IsNullOrWhiteSpace(tenSheet) ? "FileMau" : tenSheet);

            // 1. Dòng Header
            for (int i = 0; i < tieuDeCots.Count; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = tieuDeCots[i];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontSize = 11;
                cell.Style.Font.FontColor = _mauChuTrang;
                cell.Style.Fill.BackgroundColor = _mauNenHeader;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = _mauVien;
            }
            worksheet.Row(1).Height = 28;

            // 2. Dòng ví dụ / hướng dẫn
            if (dongMauHuongDan != null && dongMauHuongDan.Count > 0)
            {
                for (int i = 0; i < dongMauHuongDan.Count; i++)
                {
                    var cell = worksheet.Cell(2, i + 1);
                    cell.Value = dongMauHuongDan[i];
                    cell.Style.Font.Italic = true;
                    cell.Style.Font.FontColor = XLColor.FromArgb(100, 116, 139); // Slate 500
                    cell.Style.Fill.BackgroundColor = XLColor.FromArgb(241, 245, 249);
                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = _mauVien;
                }
                worksheet.Row(2).Height = 24;
            }

            worksheet.Columns().AdjustToContents(12.0, 50.0);

            using var memoryStream = new MemoryStream();
            workbook.SaveAs(memoryStream);
            return memoryStream.ToArray();
        }

        /// <summary>
        /// Đọc và phân tích file Excel import nhân viên
        /// </summary>
        public List<NhanVienExcelImportDto> DocDanhSachNhanVienTuExcel(
            Stream fileStream,
            out List<ChiTietLoiDongExcel> loiDocFile)
        {
            var danhSach = new List<NhanVienExcelImportDto>();
            loiDocFile = new List<ChiTietLoiDongExcel>();

            try
            {
                using var workbook = new XLWorkbook(fileStream);
                var worksheet = workbook.Worksheet(1);
                var rows = worksheet.RangeUsed()?.RowsUsed()?.ToList();

                if (rows == null || rows.Count <= 1)
                {
                    loiDocFile.Add(new ChiTietLoiDongExcel
                    {
                        SoDong = 0,
                        TruongLoi = "TepTin",
                        ThongDiepLoi = "File Excel không có dữ liệu hoặc chỉ có dòng tiêu đề."
                    });
                    return danhSach;
                }

                // Dòng 1 là tiêu đề cột. Dữ liệu bắt đầu từ dòng 2
                // Nếu dòng 2 là dòng hướng dẫn (chứa từ "Ví dụ" hoặc "vd"), bỏ qua sang dòng 3
                int batDauTuDong = 2;
                var oDauDong2 = rows[1].Cell(1).GetString().Trim();
                if (oDauDong2.StartsWith("Ví dụ", StringComparison.OrdinalIgnoreCase) ||
                    oDauDong2.StartsWith("VD", StringComparison.OrdinalIgnoreCase) ||
                    oDauDong2.Contains("(Ví dụ)", StringComparison.OrdinalIgnoreCase))
                {
                    batDauTuDong = 3;
                }

                for (int r = batDauTuDong - 1; r < rows.Count; r++)
                {
                    var row = rows[r];
                    int soDongThucTe = row.RowNumber();

                    // Đọc các cột theo thứ tự chuẩn template
                    // Cột 1: Họ và tên (Bắt buộc)
                    // Cột 2: Email (Bắt buộc)
                    // Cột 3: Số điện thoại (Bắt buộc)
                    // Cột 4: CCCD / CMND (Bắt buộc)
                    // Cột 5: Giới tính
                    // Cột 6: Ngày sinh (dd/MM/yyyy)
                    // Cột 7: Quê quán
                    // Cột 8: Địa chỉ
                    // Cột 9: Tên Phòng ban
                    // Cột 10: Tên Chức vụ
                    // Cột 11: Trình độ học vấn
                    // Cột 12: Ngày vào làm (dd/MM/yyyy)

                    var hoTen = row.Cell(1).GetString().Trim();
                    var email = row.Cell(2).GetString().Trim();
                    var soDienThoai = row.Cell(3).GetString().Trim();
                    var cccd = row.Cell(4).GetString().Trim();
                    var gioiTinh = row.Cell(5).GetString().Trim();
                    var ngaySinhStr = row.Cell(6).GetString().Trim();
                    var queQuan = row.Cell(7).GetString().Trim();
                    var diaChi = row.Cell(8).GetString().Trim();
                    var phongBan = row.Cell(9).GetString().Trim();
                    var chucVu = row.Cell(10).GetString().Trim();
                    var trinhDo = row.Cell(11).GetString().Trim();
                    var ngayVaoLamStr = row.Cell(12).GetString().Trim();

                    // Nếu toàn bộ dòng trống thì bỏ qua
                    if (string.IsNullOrWhiteSpace(hoTen) && string.IsNullOrWhiteSpace(email) && 
                        string.IsNullOrWhiteSpace(soDienThoai) && string.IsNullOrWhiteSpace(cccd))
                    {
                        continue;
                    }

                    bool dongHopLe = true;

                    // 1. Kiểm tra Họ tên
                    if (string.IsNullOrWhiteSpace(hoTen))
                    {
                        loiDocFile.Add(new ChiTietLoiDongExcel
                        {
                            SoDong = soDongThucTe,
                            TruongLoi = "Họ và tên",
                            GiaTriDauVao = hoTen,
                            ThongDiepLoi = "Họ và tên không được để trống."
                        });
                        dongHopLe = false;
                    }

                    // 2. Kiểm tra Email
                    if (string.IsNullOrWhiteSpace(email))
                    {
                        loiDocFile.Add(new ChiTietLoiDongExcel
                        {
                            SoDong = soDongThucTe,
                            TruongLoi = "Email",
                            GiaTriDauVao = email,
                            ThongDiepLoi = "Email không được để trống."
                        });
                        dongHopLe = false;
                    }
                    else if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    {
                        loiDocFile.Add(new ChiTietLoiDongExcel
                        {
                            SoDong = soDongThucTe,
                            TruongLoi = "Email",
                            GiaTriDauVao = email,
                            ThongDiepLoi = "Định dạng email không hợp lệ."
                        });
                        dongHopLe = false;
                    }

                    // 3. Kiểm tra Số điện thoại
                    if (string.IsNullOrWhiteSpace(soDienThoai))
                    {
                        loiDocFile.Add(new ChiTietLoiDongExcel
                        {
                            SoDong = soDongThucTe,
                            TruongLoi = "Số điện thoại",
                            GiaTriDauVao = soDienThoai,
                            ThongDiepLoi = "Số điện thoại không được để trống."
                        });
                        dongHopLe = false;
                    }
                    else if (!Regex.IsMatch(soDienThoai, @"^0\d{9,10}$"))
                    {
                        loiDocFile.Add(new ChiTietLoiDongExcel
                        {
                            SoDong = soDongThucTe,
                            TruongLoi = "Số điện thoại",
                            GiaTriDauVao = soDienThoai,
                            ThongDiepLoi = "Số điện thoại phải bắt đầu bằng 0 và có 10-11 chữ số."
                        });
                        dongHopLe = false;
                    }

                    // 4. Kiểm tra CCCD
                    if (string.IsNullOrWhiteSpace(cccd))
                    {
                        loiDocFile.Add(new ChiTietLoiDongExcel
                        {
                            SoDong = soDongThucTe,
                            TruongLoi = "CCCD",
                            GiaTriDauVao = cccd,
                            ThongDiepLoi = "Số CCCD không được để trống."
                        });
                        dongHopLe = false;
                    }
                    else if (!Regex.IsMatch(cccd, @"^\d{9,12}$"))
                    {
                        loiDocFile.Add(new ChiTietLoiDongExcel
                        {
                            SoDong = soDongThucTe,
                            TruongLoi = "CCCD",
                            GiaTriDauVao = cccd,
                            ThongDiepLoi = "Số CCCD phải gồm từ 9 đến 12 chữ số."
                        });
                        dongHopLe = false;
                    }

                    // Parse Ngày sinh
                    DateTime? ngaySinh = null;
                    if (!string.IsNullOrWhiteSpace(ngaySinhStr))
                    {
                        if (row.Cell(6).TryGetValue<DateTime>(out var dtCell))
                        {
                            ngaySinh = dtCell;
                        }
                        else if (DateTime.TryParseExact(ngaySinhStr, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "MM/dd/yyyy" }, 
                            CultureInfo.InvariantCulture, DateTimeStyles.None, out var dtParsed))
                        {
                            ngaySinh = dtParsed;
                        }
                    }

                    // Parse Ngày vào làm
                    DateTime? ngayVaoLam = null;
                    if (!string.IsNullOrWhiteSpace(ngayVaoLamStr))
                    {
                        if (row.Cell(12).TryGetValue<DateTime>(out var dtCell))
                        {
                            ngayVaoLam = dtCell;
                        }
                        else if (DateTime.TryParseExact(ngayVaoLamStr, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "MM/dd/yyyy" }, 
                            CultureInfo.InvariantCulture, DateTimeStyles.None, out var dtParsed))
                        {
                            ngayVaoLam = dtParsed;
                        }
                    }

                    if (dongHopLe)
                    {
                        danhSach.Add(new NhanVienExcelImportDto
                        {
                            SoDong = soDongThucTe,
                            HoTen = hoTen,
                            Email = email,
                            SoDienThoai = soDienThoai,
                            Cccd = cccd,
                            GioiTinh = string.IsNullOrWhiteSpace(gioiTinh) ? "Nam" : gioiTinh,
                            NgaySinh = ngaySinh,
                            QueQuan = string.IsNullOrWhiteSpace(queQuan) ? null : queQuan,
                            DiaChi = string.IsNullOrWhiteSpace(diaChi) ? null : diaChi,
                            TenPhongBan = string.IsNullOrWhiteSpace(phongBan) ? null : phongBan,
                            TenChucVu = string.IsNullOrWhiteSpace(chucVu) ? null : chucVu,
                            TrinhDoHocVan = string.IsNullOrWhiteSpace(trinhDo) ? "Đại học" : trinhDo,
                            NgayVaoLam = ngayVaoLam ?? DateTime.UtcNow
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đọc file Excel: {Message}", ex.Message);
                loiDocFile.Add(new ChiTietLoiDongExcel
                {
                    SoDong = 0,
                    TruongLoi = "TepTin",
                    ThongDiepLoi = $"Lỗi định dạng file Excel: {ex.Message}"
                });
            }

            return danhSach;
        }
    }
}

