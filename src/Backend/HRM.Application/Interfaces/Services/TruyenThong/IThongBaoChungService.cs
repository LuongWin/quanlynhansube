using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chung;
using HRM.Application.DTOs.ThongBao;

namespace HRM.Application.Interfaces.Services
{
    public interface IThongBaoChungService
    {
        Task GuiThongBaoAsync(GuiThongBaoRequest request);
        Task<PhanTrangResponse<ThongBaoCaNhanDto>> LayDanhSachThongBaoTheoBoLocAsync(Guid? duAnId, Guid? phongBanId, int trang = 1, int soLuong = 10);
        Task<PhanTrangResponse<ThongBaoLichSuDto>> LayDanhSachLichSuGuiAsync(int trang = 1, int soLuong = 10);
        Task<PhanTrangResponse<ThongBaoCaNhanDto>> LayDanhSachThongBaoCuaToiAsync(int trang = 1, int soLuong = 10);
        Task<int> DemSoLuongChuaDocAsync();
        Task<bool> DanhDauDaDocAsync(Guid id);
        Task<int> DanhDauDaDocTatCaAsync();
    }
}

