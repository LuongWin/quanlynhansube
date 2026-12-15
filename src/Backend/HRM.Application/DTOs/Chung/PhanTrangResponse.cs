using System;
using System.Collections.Generic;

namespace HRM.Application.DTOs.Chung
{
    /// <typeparam name="T">Kiểu dữ liệu của danh sách phần tử</typeparam>
    public class PhanTrangResponse<T>
    {
        public int TongSoDong { get; set; }

        public int TrangHienTai { get; set; }

        public int SoDongTrenTrang { get; set; }

        public int TongSoTrang => SoDongTrenTrang > 0 ? (int)Math.Ceiling((double)TongSoDong / SoDongTrenTrang) : 0;

        public IEnumerable<T> DanhSach { get; set; } = new List<T>();

        public int TongToanBo { get; set; }

        public int SoLuongHoatDong { get; set; }

        public int SoLuongDaKhoa { get; set; }

        public int SoLuongQuanTriVien { get; set; }
    }
}

