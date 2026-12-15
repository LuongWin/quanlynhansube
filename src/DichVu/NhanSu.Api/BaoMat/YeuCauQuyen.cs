using HRM.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace HRM.Api.BaoMat;

public sealed record YeuCauQuyen(string MaChucNang, HoatDong HoatDong) : IAuthorizationRequirement;
