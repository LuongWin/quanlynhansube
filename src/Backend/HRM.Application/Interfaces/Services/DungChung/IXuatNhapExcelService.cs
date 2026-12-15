using System.Collections.Generic;
using System.IO;
using HRM.Application.DTOs.Excel;

namespace HRM.Application.Interfaces.Services
{
    public interface IXuatNhapExcelService
    {
        byte[] XuatDanhSachRaExcel<T>(
            IEnumerable<T> danhSach, 
            List<CauHinhCotExcel<T>> cauHinhCots, 
            string tenSheet = "DuLieu", 
            string? tieuDeBang = null);

        byte[] TaoFileMauExcel(
            List<string> tieuDeCots, 
            List<string>? dongMauHuongDan = null, 
            string tenSheet = "FileMau");

        List<NhanVienExcelImportDto> DocDanhSachNhanVienTuExcel(
            Stream fileStream, 
            out List<ChiTietLoiDongExcel> loiDocFile);
    }
}
