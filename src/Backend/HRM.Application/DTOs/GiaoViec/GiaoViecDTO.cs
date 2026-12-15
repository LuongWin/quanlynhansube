using HRM.Domain.Enums;
using System.Text.Json.Serialization;
using System;

namespace HRM.Application.DTOs.GiaoViec
{
public class CapNhatTrangThaiRequest
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TrangThaiViec TrangThaiMoi { get; set; }

        public string? BaoCaoKetQua { get; set; }
    }

public class DuyetVaDongTaskRequest
    {
        public int DiemDanhGia { get; set; } // 1-5 sao
        public string? NhanXet { get; set; }
    }

public class GiaoViecResponse
    {
        public Guid Id { get; set; }
        public Guid NguoiGiaoViecId { get; set; }
        public string TenNguoiGiaoViec { get; set; } = string.Empty;
        public Guid NguoiNhanViecId { get; set; }
        public string TenNguoiNhanViec { get; set; } = string.Empty;
        public Guid? DuAnId { get; set; }
        public string TenDuAn { get; set; } = string.Empty;
        public string TieuDe { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public DateTime NgayBatDau { get; set; }
        public DateTime NgayHanChot { get; set; }
        public DateTime? NgayHoanThanh { get; set; }
        public string TrangThaiViec { get; set; } = string.Empty;
        public string MucDoUuTien { get; set; } = string.Empty;
        public int? DiemDanhGia { get; set; }
        public string? NhanXetPM { get; set; }
        public string? BaoCaoKetQua { get; set; }
        public bool CoBaoCao { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
    }

public class TaoGiaoViecRequest
    {
        public Guid NguoiNhanViecId { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public DateTime NgayBatDau { get; set; }
        public DateTime NgayHanChot { get; set; }
        public MucDoUuTien MucDoUuTien { get; set; } = MucDoUuTien.TrungBinh;
    }
}

