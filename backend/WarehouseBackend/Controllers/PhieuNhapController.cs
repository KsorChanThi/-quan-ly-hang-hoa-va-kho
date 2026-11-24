using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Controllers;

[ApiController]
[Authorize]
[Route("api/imports")]
public sealed class PhieuNhapController(IPhieuNhapService service) : ControllerBase
{
    private const string VaiTroXuLy = "Admin,ThuKho";

    private NguoiThucHienNhap Nguoi => new(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        User.IsInRole("Admin") || User.IsInRole("ThuKho"));

    [HttpGet]
    public async Task<IActionResult> LayDanhSachAsync([FromQuery] BoLocPhieuNhap boLoc) =>
        await service.LayDanhSachAsync(boLoc) is { } ds ? Ok(ds) : LoiTaiKhoan.DuLieuSai();

    [HttpGet("{id:int}")]
    public async Task<IActionResult> LayTheoIdAsync(int id) =>
        await service.LayTheoIdAsync(id) is { } phieu ? Ok(phieu) : KhongTimThay();

    [HttpPost]
    public async Task<IActionResult> TaoAsync([FromBody] TaoPhieuNhap yeuCau)
    {
        var kq = await service.TaoPhieuNhapAsync(Nguoi, yeuCau);
        return kq.TrangThai == KetQuaNhap.ThanhCong
            ? CreatedAtAction("LayTheoId", new { id = kq.DuLieu!.Phieu.Id }, kq.DuLieu)
            : TraKetQua(kq);
    }

    [HttpPut("{id:int}")]
    public Task<IActionResult> CapNhatAsync(int id, [FromBody] SuaPhieuNhap yeuCau) =>
        ThucHienAsync(() => service.CapNhatPhieuNhapAsync(id, Nguoi, yeuCau));

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = VaiTroXuLy)]
    public Task<IActionResult> DuyetAsync(int id) =>
        ThucHienAsync(() => service.DuyetPhieuNhapAsync(id, Nguoi));

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = VaiTroXuLy)]
    public Task<IActionResult> TuChoiAsync(int id, [FromBody] LyDoXuLyNhap yeuCau) =>
        ThucHienAsync(() => service.TuChoiPhieuNhapAsync(id, Nguoi, yeuCau.LyDo));

    [HttpPost("{id:int}/cancel")]
    public Task<IActionResult> HuyAsync(int id, [FromBody] LyDoXuLyNhap yeuCau) =>
        ThucHienAsync(() => service.HuyPhieuNhapAsync(id, Nguoi, yeuCau.LyDo));

    private async Task<IActionResult> ThucHienAsync(Func<Task<KetQuaPhieuNhap>> thucHien)
    {
        try { return TraKetQua(await thucHien()); }
        catch (DbUpdateConcurrencyException)
        {
            // Rowversion bảo vệ thêm trước thao tác không đi qua khóa nghiệp vụ.
            return TraKetQua(new(KetQuaNhap.PhienBanCu));
        }
    }

    private static ObjectResult KhongTimThay() => LoiTaiKhoan.Tao(404, "IMPORT_NOT_FOUND", "Không tìm thấy phiếu nhập.");

    private IActionResult TraKetQua(KetQuaPhieuNhap kq) => kq.TrangThai switch
    {
        KetQuaNhap.ThanhCong => Ok(kq.DuLieu),
        KetQuaNhap.DuLieuSai => LoiTaiKhoan.DuLieuSai(),
        KetQuaNhap.KhongTimThay => KhongTimThay(),
        KetQuaNhap.KhongCoQuyen => LoiTaiKhoan.KhongCoQuyen(),
        KetQuaNhap.DaXuLy => LoiTaiKhoan.Tao(409, "IMPORT_ALREADY_PROCESSED", "Phiếu nhập đã được xử lý."),
        KetQuaNhap.PhienBanCu => LoiTaiKhoan.Tao(409, "STALE_IMPORT_VERSION", "Nội dung phiếu đã thay đổi. Hãy tải lại phiếu."),
        KetQuaNhap.NhaCungCapKhongHopLe => LoiTaiKhoan.Tao(409, "INVALID_SUPPLIER", "Nhà cung cấp phải tồn tại và đang hoạt động."),
        KetQuaNhap.SanPhamKhongHopLe => LoiTaiKhoan.Tao(409, "INVALID_PRODUCT", "Mỗi sản phẩm phải tồn tại và đang kinh doanh."),
        KetQuaNhap.KhongDuDieuKienDauKy => LoiTaiKhoan.Tao(409, "OPENING_STOCK_NOT_ALLOWED", "Sản phẩm không còn đủ điều kiện nhập đầu kỳ."),
        KetQuaNhap.ThieuTonKho => LoiTaiKhoan.Tao(409, "MISSING_STOCK_RECORD", "Thiếu bản ghi tồn kho. Cần kiểm tra dữ liệu sản phẩm."),
        KetQuaNhap.VuotGioiHanTonKho => LoiTaiKhoan.Tao(409, "STOCK_LIMIT_EXCEEDED", "Số lượng sau nhập vượt giới hạn tồn kho."),
        _ => LoiTaiKhoan.LoiHeThong()
    };
}
