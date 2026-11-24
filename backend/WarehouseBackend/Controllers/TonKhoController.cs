using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Controllers;

[ApiController]
[Authorize]
[Route("api/inventory")]
public sealed class TonKhoController(ITonKhoService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> LayDanhSachAsync([FromQuery] BoLocTonKho loc, CancellationToken huy) =>
        await service.LayDanhSachTonKhoAsync(loc, huy) is { } ds ? Ok(ds) : LoiTaiKhoan.DuLieuSai();

    [HttpGet("{productId:int}")]
    public async Task<IActionResult> LayChiTietAsync(int productId, CancellationToken huy) =>
        await service.LayChiTietTonKhoAsync(productId, huy) is { } sp ? Ok(sp) : KhongTimThay();

    [HttpGet("summary")]
    public async Task<IActionResult> LayThongKeAsync(CancellationToken huy) => Ok(await service.LayThongKeTonKhoAsync(huy));

    [HttpGet("alerts")]
    public async Task<IActionResult> LayCanhBaoAsync([FromQuery] BoLocCanhBao loc, CancellationToken huy) =>
        await service.LayDanhSachCanhBaoAsync(loc, huy) is { } ds ? Ok(ds) : LoiTaiKhoan.DuLieuSai();

    [HttpGet("history")]
    public Task<IActionResult> LayLichSuAsync([FromQuery] BoLocBienDong loc, CancellationToken huy) =>
        TraLichSuAsync(loc, null, huy);

    [HttpGet("{productId:int}/history")]
    public Task<IActionResult> LayLichSuSanPhamAsync(int productId, [FromQuery] BoLocBienDong loc, CancellationToken huy) =>
        TraLichSuAsync(loc, productId, huy);

    private async Task<IActionResult> TraLichSuAsync(BoLocBienDong loc, int? id, CancellationToken huy)
    {
        var kq = await service.LayLichSuBienDongAsync(loc, id, huy);
        if (kq is null) return LoiTaiKhoan.DuLieuSai();
        return kq.TimThay ? Ok(kq.TrangDuLieu) : KhongTimThay();
    }

    private static ObjectResult KhongTimThay() =>
        LoiTaiKhoan.Tao(404, "PRODUCT_NOT_FOUND", "Không tìm thấy sản phẩm.");
}
