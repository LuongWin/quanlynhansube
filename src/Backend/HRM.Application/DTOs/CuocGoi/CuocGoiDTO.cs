using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System;

/// <summary>
/// NHIỆM VỤ FILE: Chứa toàn bộ các DTO phục vụ phân hệ Cuộc Gọi Trực Tuyến WebRTC.
/// Bao gồm: DTO tạo phòng gọi, tham gia phòng, truyền tín hiệu SDP/ICE Candidate và kết thúc cuộc gọi.
/// </summary>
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

/// <summary>
    /// Thông tin máy chủ STUN/TURN ICE
    /// </summary>
    public class IceServerResponse
    {
        public List<string> Urls { get; set; } = new();
        public string? Username { get; set; }
        public string? Credential { get; set; }
    }

    /// <summary>
    /// Cấu hình WebRTC trả về cho client
    /// </summary>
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

