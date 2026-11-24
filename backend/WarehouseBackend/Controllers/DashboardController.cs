using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Controllers;

[ApiController]
[Authorize(Roles = "Admin,ThuKho,NhanVienKho")]
[Route("api/dashboard")]
public sealed class DashboardController(IDashboardService service) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> LayTongQuanAsync(CancellationToken huy) => Ok(await service.LayThongKeTongQuanAsync(huy));

    [HttpGet("activity")]
    public async Task<IActionResult> LayHoatDongAsync([FromQuery] BoLocKyBaoCao loc, CancellationToken huy) =>
        await service.LayBieuDoHoatDongAsync(loc, huy) is { } data ? Ok(data)
            : LoiTaiKhoan.Tao(400, "INVALID_REPORT_PERIOD", "Kỳ báo cáo không hợp lệ. Chọn tối đa 366 ngày.");

    [HttpGet("recent-activities")]
    public async Task<IActionResult> LayGanDayAsync(CancellationToken huy) => Ok(await service.LayHoatDongGanDayAsync(huy));
}
