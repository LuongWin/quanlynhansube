using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Enums;

namespace HRM.Application.Interfaces.Services;

public interface IXuLyNguoiNhan
{
    LoaiDoiTuongNhan LoaiHoTro { get; }
    Task<List<Guid>> GiaiQuyetNguoiNhanAsync(List<Guid> doiTuongIds);
}

public interface IRecipientResolver : IXuLyNguoiNhan
{
    LoaiDoiTuongNhan SupportedType { get; }
    Task<List<Guid>> ResolveRecipientsAsync(List<Guid> doiTuongIds);

    LoaiDoiTuongNhan IXuLyNguoiNhan.LoaiHoTro => SupportedType;
    Task<List<Guid>> IXuLyNguoiNhan.GiaiQuyetNguoiNhanAsync(List<Guid> doiTuongIds) => ResolveRecipientsAsync(doiTuongIds);
}

