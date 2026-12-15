using System;
using System.Threading.Tasks;
using HRM.Domain.Enums;

namespace HRM.Application.Interfaces.Services;

public interface IXuLyNguoiDuyet
{
    Task<Guid?> TimNguoiDuyetAsync(Guid nhanVienId, LoaiDon? loaiDon = null);
}

public interface IApproverResolver : IXuLyNguoiDuyet
{
    Task<Guid?> GetApproverIdAsync(Guid nhanVienId) => TimNguoiDuyetAsync(nhanVienId);
    Task<Guid?> GetApproverIdAsync(Guid nhanVienId, LoaiDon loaiDon) => TimNguoiDuyetAsync(nhanVienId, loaiDon);
    Task<Guid?> ResolveApproverAsync(Guid employeeId, LoaiDon leaveType) => TimNguoiDuyetAsync(employeeId, leaveType);
}

