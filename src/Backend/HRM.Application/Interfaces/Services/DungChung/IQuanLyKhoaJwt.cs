using System.Collections.Generic;
using Microsoft.IdentityModel.Tokens;

namespace HRM.Application.Interfaces.Services;

public interface IQuanLyKhoaJwt
{
    SecurityKey LayKhoaKyHienTai();
    string LayKhoaKyChuoiHienTai();
    string LayKhoaKyIdHienTai();
    IEnumerable<SecurityKey> LayTatCaKhoaHopLe();
    void XoayVongKhoa();
}

public interface IJwtKeyManager : IQuanLyKhoaJwt
{
    string GetCurrentKey() => LayKhoaKyChuoiHienTai();
    SecurityKey GetCurrentSigningKey() => LayKhoaKyHienTai();
    string GetCurrentKeyId() => LayKhoaKyIdHienTai();
    IEnumerable<SecurityKey> GetAllKeys() => LayTatCaKhoaHopLe();
    IEnumerable<SecurityKey> GetAllValidKeys() => LayTatCaKhoaHopLe();
    void RotateKeys() => XoayVongKhoa();
}

