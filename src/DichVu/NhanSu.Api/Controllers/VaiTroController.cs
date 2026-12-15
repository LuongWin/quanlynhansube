using System.Threading.Tasks;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers
{
    [Route("api/vai-tro")]
    [ApiController]
    [Authorize]
    public class VaiTroController : ControllerBase
    {
        private readonly IVaiTroService _vaiTroService;

        public VaiTroController(IVaiTroService vaiTroService)
        {
            _vaiTroService = vaiTroService;
        }

        /// <summary>
        /// API lấy dữ liệu: LayDanhSachVaiTro
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> LayDanhSachVaiTro()
        {
            var danhSach = await _vaiTroService.LayDanhSachVaiTroAsync();
            return Ok(danhSach);
        }
    }
}
