using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Controllers;

[ApiController]
[Authorize(Roles = "Admin,ThuKho")]
[Route("api/reports")]
public sealed class BaoCaoController(IBaoCaoService service, IXuatExcelService excel) : ControllerBase
{
    private const string KieuExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("{loai}")]
    public Task<IActionResult> LayAsync(string loai, [FromQuery] BoLocBaoCao loc, CancellationToken huy) =>
        TraBaoCaoAsync(loai, loc, false, huy);

    [HttpGet("{loai}/excel")]
    public Task<IActionResult> XuatAsync(string loai, [FromQuery] BoLocBaoCao loc, CancellationToken huy) =>
        TraBaoCaoAsync(loai, loc, true, huy);

    private async Task<IActionResult> TraBaoCaoAsync(string loai, BoLocBaoCao loc, bool xuatExcel, CancellationToken huy)
    {
        var ketQua = await service.LayBaoCaoAsync(loai, loc, xuatExcel, huy);
        if (ketQua.DuLieu is not { } baoCao)
            return LoiTaiKhoan.Tao(ketQua.MaLoi == "REPORT_NOT_FOUND" ? 404 : 400, ketQua.MaLoi!, ketQua.ThongBao!);
        if (!xuatExcel) return Ok(baoCao);
        var (noiDung, tenTep) = excel.TaoTep(loai, baoCao, huy);
        return File(noiDung, KieuExcel, tenTep);
    }
}
