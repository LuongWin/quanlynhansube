using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System;

namespace HRM.Application.DTOs.CuocGoi
{
public class CuocGoiResponse
    {
        public Guid Id { get; set; }
        public string MaPhong { get; set; } = string.Empty;
        public string TenPhong { get; set; } = string.Empty;
        public string TrangThai { get; set; } = string.Empty;
        public DateTime NgayTao { get; set; }
        public Guid? NguoiTaoId { get; set; }
    }

    public class IceServerResponse
    {
        public List<string> Urls { get; set; } = new();
        public string? Username { get; set; }
        public string? Credential { get; set; }
    }

    public class WebRtcConfigResponse
    {
        public List<IceServerResponse> IceServers { get; set; } = new();
    }

public class TaoCuocGoiRequest
    {
        [MaxLength(100, ErrorMessage = "Tên phòng không được vượt quá 100 ký tự")]
        [RegularExpression(@"^[^<>]*$", ErrorMessage = "Tên phòng chứa ký tự không hợp lệ")]
        public string TenPhong { get; set; } = string.Empty;

        public Guid? NguoiTaoId { get; set; }
    }
}

