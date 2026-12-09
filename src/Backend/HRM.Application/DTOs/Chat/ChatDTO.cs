using System.Collections.Generic;
using System;

/// <summary>
/// NHIỆM VỤ FILE: Chứa toàn bộ các DTO phục vụ phân hệ Truyền thông / Chat Realtime (SignalR).
/// Bao gồm: DTO gửi tin nhắn văn bản, gửi tệp đính kèm, tạo nhóm chat, lịch sử tin nhắn cuộn ngược.
/// </summary>
namespace HRM.Application.DTOs.Chat
{
public class CuocTroChuyenDto
    {
        public Guid Id { get; set; }
        public int LoaiCuocTroChuyen { get; set; }
        public string TenCuocTroChuyen { get; set; } = string.Empty;
        public string? MieuTa { get; set; }
        public string? AnhDaiDien { get; set; }
        public string? NguoiTaoId { get; set; }
        public List<string> ThanhVienIds { get; set; } = new();
        public TinNhanResponse? TinNhanMoiNhat { get; set; }
        public int SoTinNhanChuaDoc { get; set; }
        public DateTime? NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
    }

public class GuiTinNhanRequest
    {
        public Guid CuocTroChuyenId { get; set; }
        public string NoiDung { get; set; } = string.Empty;
        public string LoaiNoiDung { get; set; } = "text";
        public string? FileUrl { get; set; }
        public string? FileName { get; set; }
        public long? FileSize { get; set; }
    }

public class TaoCuocTroChuyenNhomRequest
    {
        public string TenNhom { get; set; } = string.Empty;
        public List<string> ThanhVienIds { get; set; } = new();
        public string? MieuTa { get; set; }
        public string? AnhDaiDien { get; set; }
    }

public class TaoCuocTroChuyenTrucTiepRequest
    {
        public Guid ReceiverId { get; set; }
    }

public class ThemThanhVienNhomRequest
    {
        public List<string> ThanhVienIds { get; set; } = new();
    }

public class TinNhanResponse
    {
        public string Id { get; set; } = string.Empty;
        public Guid CuocTroChuyenId { get; set; }
        public Guid NguoiGuiId { get; set; }
        public string NoiDung { get; set; } = string.Empty; // Nội dung đã được giải mã
        public string LoaiNoiDung { get; set; } = string.Empty;
        public string? FileUrl { get; set; }
        public string? FileName { get; set; }
        public long? FileSize { get; set; }
        public DateTime ThoiGianGui { get; set; }
        public bool DaThuHoi { get; set; }
        public bool DaChinhSua { get; set; }
        public DateTime? NgayCapNhat { get; set; }
        public bool TuyenBoCuaToi { get; set; } // true nếu là tin nhắn của người đang đăng nhập
    }

public class UploadFileChatResponse
    {
        public string Url { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string ContentType { get; set; } = string.Empty;
    }
}

