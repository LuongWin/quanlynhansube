using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using HRM.Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn QuanLyKhoaJwt trong hệ thống HRM.
/// </summary>
namespace HRM.Infrastructure.Security;

public class QuanLyKhoaJwt : IQuanLyKhoaJwt, IJwtKeyManager
{
    private readonly IConfiguration _configuration;
    private readonly string _defaultKey;

    public QuanLyKhoaJwt(IConfiguration configuration)
    {
        _configuration = configuration;
        _defaultKey = _configuration["Jwt:Key"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(_defaultKey))
            throw new InvalidOperationException("Chưa cấu hình khóa JWT riêng. Chạy Scripts/KhoiTaoMoiTruong.ps1 trước.");
    }

    public SecurityKey LayKhoaKyHienTai() => new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_defaultKey)) { KeyId = "default-key-id" };
    public string LayKhoaKyChuoiHienTai() => _defaultKey;
    public string LayKhoaKyIdHienTai() => "default-key-id";
    public IEnumerable<SecurityKey> LayTatCaKhoaHopLe() => new List<SecurityKey> { LayKhoaKyHienTai() };
    /// <summary>
    /// Thực thi phương thức: XoayVongKhoa
    /// </summary>
    public void XoayVongKhoa() { }

    public string GetCurrentKey() => LayKhoaKyChuoiHienTai();
    public SecurityKey GetCurrentSigningKey() => LayKhoaKyHienTai();
    public string GetCurrentKeyId() => LayKhoaKyIdHienTai();
    public IEnumerable<SecurityKey> GetAllValidKeys() => LayTatCaKhoaHopLe();
    /// <summary>
    /// Thực thi phương thức: RotateKeys
    /// </summary>
    public void RotateKeys() => XoayVongKhoa();
}

public class JwtKeyManager : QuanLyKhoaJwt
{
    public JwtKeyManager(IConfiguration configuration) : base(configuration) { }
}

