using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Services;

namespace WarehouseBackend.Controllers;

[ApiController]
[Authorize]
[Route("api/products")]
public sealed class SanPhamController(ISanPhamService service) : ControllerBase
{
    private const string VaiTroQuanLy = "Admin,ThuKho";

    [HttpGet]
    public async Task<IActionResult> LayDanhSachAsync([FromQuery] BoLocSanPham boLoc)
    {
        var ds = await service.LayDanhSachAsync(boLoc);
        return ds is null ? LoiTaiKhoan.DuLieuSai() : Ok(ds);
    }

    [HttpGet("active")]
    public async Task<IActionResult> LayDangKinhDoanhAsync() => Ok(await service.LayDanhSachDangKinhDoanhAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> LayTheoIdAsync(int id)
    {
        var sp = await service.LayTheoIdAsync(id);
        return sp is null ? KhongTimThay() : Ok(sp);
    }

    [HttpPost]
    [Authorize(Roles = VaiTroQuanLy)]
    public async Task<IActionResult> TaoAsync([FromBody] TaoSanPham yeuCau)
    {
        var ketQua = await service.TaoSanPhamAsync(yeuCau);
        return ketQua.KetQua == KetQuaSanPham.ThanhCong
            ? CreatedAtAction("LayTheoId", new { id = ketQua.DuLieu!.Id }, ketQua.DuLieu)
            : TraKetQua(ketQua);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroQuanLy)]
    public async Task<IActionResult> CapNhatAsync(int id, [FromBody] ThongTinSanPham yeuCau) =>
        TraKetQua(await service.CapNhatAsync(id, yeuCau));

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = VaiTroQuanLy)]
    public async Task<IActionResult> ThayDoiTrangThaiAsync(int id, [FromBody] DoiTrangThaiSanPham yeuCau) =>
        yeuCau.TrangThai is { } tt ? TraKetQua(await service.ThayDoiTrangThaiAsync(id, tt)) : LoiTaiKhoan.DuLieuSai();

    [HttpGet("{id:int}/image")]
    public async Task<IActionResult> LayAnhAsync(int id)
    {
        var anh = await service.LayHinhAnhAsync(id);
        if (anh is null) return LoiTaiKhoan.Tao(404, "IMAGE_NOT_FOUND", "Không tìm thấy ảnh sản phẩm.");
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(anh.DuLieu, anh.KieuNoiDung);
    }

    [HttpPut("{id:int}/image")]
    [Authorize(Roles = VaiTroQuanLy)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(LuuAnhSanPham.KichThuocToiDa + 65536)]
    public async Task<IActionResult> CapNhatAnhAsync(int id, IFormFile? hinhAnh)
    {
        if (hinhAnh is null) return TraKetQua(new(KetQuaSanPham.AnhKhongHopLe));
        await using var duLieu = hinhAnh.OpenReadStream();
        return TraKetQua(await service.CapNhatHinhAnhAsync(id, duLieu, hinhAnh.Length));
    }

    [HttpDelete("{id:int}/image")]
    [Authorize(Roles = VaiTroQuanLy)]
    public async Task<IActionResult> XoaAnhAsync(int id) => TraKetQua(await service.XoaHinhAnhAsync(id));

    private static ObjectResult KhongTimThay() =>
        LoiTaiKhoan.Tao(404, "PRODUCT_NOT_FOUND", "Không tìm thấy sản phẩm.");

    private IActionResult TraKetQua(PhanHoiThaoTacSanPham ketQua) => ketQua.KetQua switch
    {
        KetQuaSanPham.ThanhCong => Ok(ketQua.DuLieu),
        KetQuaSanPham.DuLieuSai => LoiTaiKhoan.DuLieuSai(),
        KetQuaSanPham.KhongTimThay => KhongTimThay(),
        KetQuaSanPham.TrungMa => LoiTaiKhoan.Tao(409, "DUPLICATE_CODE", "Mã sản phẩm đã tồn tại."),
        KetQuaSanPham.LienKetKhongHoatDong => LoiTaiKhoan.Tao(409, "INACTIVE_REFERENCE", "Danh mục và đơn vị tính được chọn phải tồn tại và đang hoạt động."),
        KetQuaSanPham.DonViTinhBiKhoa => LoiTaiKhoan.Tao(409, "UNIT_IN_USE", "Sản phẩm đã có lịch sử nhập xuất hoặc còn tồn kho."),
        KetQuaSanPham.TrangThaiKhongHopLe => LoiTaiKhoan.Tao(409, "INVALID_TRANSITION", "Không thể chuyển sang trạng thái này."),
        KetQuaSanPham.ConTonKho => LoiTaiKhoan.Tao(409, "STOCK_REMAINS", "Sản phẩm vẫn còn tồn kho."),
        KetQuaSanPham.CoPhieuChoDuyet => LoiTaiKhoan.Tao(409, "PENDING_RECEIPT", "Sản phẩm còn phiếu nhập hoặc xuất chờ duyệt."),
        KetQuaSanPham.AnhKhongHopLe => LoiTaiKhoan.Tao(400, "INVALID_IMAGE", "Chọn ảnh JPEG, PNG hoặc WebP hợp lệ, tối đa 5 MB và 16 triệu pixel."),
        _ => LoiTaiKhoan.LoiHeThong()
    };
}
