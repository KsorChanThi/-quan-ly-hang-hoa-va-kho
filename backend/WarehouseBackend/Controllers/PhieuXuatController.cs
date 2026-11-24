using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Controllers;

[ApiController]
[Authorize]
[Route("api/exports")]
public sealed class PhieuXuatController(IPhieuXuatService service) : ControllerBase
{
    private const string VaiTroXuLy = "Admin,ThuKho";

    private NguoiThucHienXuat Nguoi => new(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        User.IsInRole("Admin") || User.IsInRole("ThuKho"));

    [HttpGet]
    public async Task<IActionResult> LayDanhSachAsync([FromQuery] BoLocPhieuXuat boLoc) =>
        await service.LayDanhSachAsync(boLoc) is { } ds ? Ok(ds) : LoiTaiKhoan.DuLieuSai();

    [HttpGet("eligible-products")]
    public async Task<IActionResult> LaySanPhamPhuHopAsync([FromQuery] LoaiLyDoXuat? loaiLyDoXuat) =>
        await service.LaySanPhamPhuHopAsync(loaiLyDoXuat) is { } ds ? Ok(ds) : LoiTaiKhoan.DuLieuSai();

    [HttpGet("{id:int}")]
    public async Task<IActionResult> LayTheoIdAsync(int id) =>
        await service.LayTheoIdAsync(id) is { } phieu ? Ok(phieu) : KhongTimThay();

    [HttpPost]
    public async Task<IActionResult> TaoAsync([FromBody] NoiDungXuat yeuCau)
    {
        var kq = await service.TaoPhieuXuatAsync(Nguoi, yeuCau);
        return kq.TrangThai == KetQuaXuat.ThanhCong
            ? CreatedAtAction("LayTheoId", new { id = kq.DuLieu!.Phieu.Id }, kq.DuLieu)
            : TraKetQua(kq);
    }

    [HttpPut("{id:int}")]
    public Task<IActionResult> CapNhatAsync(int id, [FromBody] NoiDungXuat yeuCau) =>
        ThucHienAsync(() => service.CapNhatPhieuXuatAsync(id, Nguoi, yeuCau));

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = VaiTroXuLy)]
    public Task<IActionResult> DuyetAsync(int id) =>
        ThucHienAsync(() => service.DuyetPhieuXuatAsync(id, Nguoi));

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = VaiTroXuLy)]
    public Task<IActionResult> TuChoiAsync(int id, [FromBody] LyDoXuLyXuat yeuCau) =>
        ThucHienAsync(() => service.TuChoiPhieuXuatAsync(id, Nguoi, yeuCau.LyDo));

    [HttpPost("{id:int}/cancel")]
    public Task<IActionResult> HuyAsync(int id, [FromBody] LyDoXuLyXuat yeuCau) =>
        ThucHienAsync(() => service.HuyPhieuXuatAsync(id, Nguoi, yeuCau.LyDo));

    private async Task<IActionResult> ThucHienAsync(Func<Task<KetQuaPhieuXuat>> thucHien)
    {
        try { return TraKetQua(await thucHien()); }
        catch (DbUpdateConcurrencyException)
        {
            // Rowversion bảo vệ thêm trước thao tác không đi qua khóa nghiệp vụ.
            return TraKetQua(new(KetQuaXuat.PhienBanCu));
        }
    }

    private static ObjectResult KhongTimThay() => LoiTaiKhoan.Tao(404, "EXPORT_NOT_FOUND", "Không tìm thấy phiếu xuất.");

    private IActionResult TraKetQua(KetQuaPhieuXuat kq) => kq.TrangThai switch
    {
        KetQuaXuat.ThanhCong => Ok(kq.DuLieu),
        KetQuaXuat.DuLieuSai => LoiTaiKhoan.DuLieuSai(),
        KetQuaXuat.KhongTimThay => KhongTimThay(),
        KetQuaXuat.KhongCoQuyen => LoiTaiKhoan.KhongCoQuyen(),
        KetQuaXuat.DaXuLy => LoiTaiKhoan.Tao(409, "EXPORT_ALREADY_PROCESSED", "Phiếu xuất đã được xử lý."),
        KetQuaXuat.PhienBanCu => LoiTaiKhoan.Tao(409, "STALE_EXPORT_VERSION", "Nội dung phiếu đã thay đổi. Hãy tải lại phiếu."),
        KetQuaXuat.SanPhamKhongHopLe => LoiTaiKhoan.Tao(409, "INVALID_PRODUCT", "Sản phẩm không tồn tại hoặc không phù hợp với lý do xuất."),
        KetQuaXuat.ThieuBanGhiTon => LoiTaiKhoan.Tao(409, "MISSING_STOCK_RECORD", "Sản phẩm thiếu bản ghi tồn kho."),
        KetQuaXuat.KhongDuTon => Conflict(new { code = "INSUFFICIENT_STOCK", message = "Không đủ tồn kho để xuất.", thieuTon = kq.ThieuTon }),
        _ => LoiTaiKhoan.LoiHeThong()
    };
}
