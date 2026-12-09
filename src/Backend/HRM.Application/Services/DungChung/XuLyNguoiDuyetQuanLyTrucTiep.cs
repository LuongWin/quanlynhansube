using System;
using System.Threading.Tasks;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using HRM.Domain.Enums;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ XuLyNguoiDuyetQuanLyTrucTiep.
/// </summary>
namespace HRM.Application.Services;

public class XuLyNguoiDuyetQuanLyTrucTiep : IXuLyNguoiDuyet, IApproverResolver
{
    private readonly IDonViCongViec _donViCongViec;

    public XuLyNguoiDuyetQuanLyTrucTiep(IDonViCongViec donViCongViec)
    {
        _donViCongViec = donViCongViec;
    }

    public async Task<Guid?> TimNguoiDuyetAsync(Guid nhanVienId, LoaiDon? loaiDon = null)
    {
        var nhanVienRepo = _donViCongViec.LayKhoLuu<NhanVien>();
        var nhanVien = await nhanVienRepo.LayTheoIdAsync(nhanVienId);
        if (nhanVien == null) return null;

        if (nhanVien.QuanLyTrucTiepId.HasValue)
        {
            return nhanVien.QuanLyTrucTiepId.Value;
        }

        if (nhanVien.PhongBanId.HasValue)
        {
            var phongBanRepo = _donViCongViec.LayKhoLuu<PhongBan>();
            var phongBan = await phongBanRepo.LayTheoIdAsync(nhanVien.PhongBanId.Value);
            if (phongBan != null && phongBan.TruongPhongId.HasValue && phongBan.TruongPhongId.Value != nhanVienId)
            {
                return phongBan.TruongPhongId.Value;
            }
        }

        return null;
    }

    public Task<Guid?> GetApproverIdAsync(Guid nhanVienId) => TimNguoiDuyetAsync(nhanVienId);
    public Task<Guid?> GetApproverIdAsync(Guid nhanVienId, LoaiDon loaiDon) => TimNguoiDuyetAsync(nhanVienId, loaiDon);
    public Task<Guid?> ResolveApproverAsync(Guid employeeId, LoaiDon leaveType) => TimNguoiDuyetAsync(employeeId, leaveType);
}

public class DirectManagerApproverResolver : XuLyNguoiDuyetQuanLyTrucTiep
{
    public DirectManagerApproverResolver(IDonViCongViec donViCongViec) : base(donViCongViec) { }
}

