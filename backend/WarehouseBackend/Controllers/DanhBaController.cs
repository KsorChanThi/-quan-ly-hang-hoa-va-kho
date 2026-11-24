using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Controllers;

[ApiController]
[Authorize]
public abstract class DanhBaController(IDanhBaService service, string thongBaoDangSuDung) : ControllerBase
{
    private const string VaiTroQuanLy = "Admin,ThuKho";

    [HttpGet]
    public async Task<IActionResult> LayDanhSachAsync([FromQuery] BoLocDanhBa boLoc)
    {
        var danhSach = await service.LayDanhSachAsync(boLoc);
        return danhSach is null ? LoiTaiKhoan.DuLieuSai() : Ok(danhSach);
    }

    [HttpGet("active")]
    public async Task<IActionResult> LayDangHoatDongAsync() => Ok(await service.LayDangHoatDongAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> LayTheoIdAsync(int id)
    {
        var muc = await service.LayTheoIdAsync(id);
        return muc is null ? KhongTimThay() : Ok(muc);
    }

    [HttpPost]
    [Authorize(Roles = VaiTroQuanLy)]
    public async Task<IActionResult> TaoAsync([FromBody] YeuCauTaoDanhBa yeuCau)
    {
        var ketQua = await service.TaoAsync(yeuCau);
        return ketQua.TrangThai == TrangThaiDanhBa.ThanhCong
            ? CreatedAtAction("LayTheoId", new { id = ketQua.DuLieu!.Id }, ketQua.DuLieu)
            : TraKetQua(ketQua);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroQuanLy)]
    public async Task<IActionResult> CapNhatAsync(int id, [FromBody] YeuCauCapNhatDanhBa yeuCau) =>
        TraKetQua(await service.CapNhatAsync(id, yeuCau));

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = VaiTroQuanLy)]
    public async Task<IActionResult> ThayDoiTrangThaiAsync(int id, [FromBody] YeuCauTrangThaiDanhBa yeuCau) =>
        yeuCau.TrangThai is { } trangThai
            ? TraKetQua(await service.ThayDoiTrangThaiAsync(id, trangThai))
            : LoiTaiKhoan.DuLieuSai();

    private static ObjectResult KhongTimThay() => LoiTaiKhoan.Tao(404, "ITEM_NOT_FOUND", "Không tìm thấy đối tượng.");

    private IActionResult TraKetQua(KetQuaDanhBa ketQua) => ketQua.TrangThai switch
    {
        TrangThaiDanhBa.ThanhCong => Ok(ketQua.DuLieu),
        TrangThaiDanhBa.DuLieuSai => LoiTaiKhoan.DuLieuSai(),
        TrangThaiDanhBa.KhongTimThay => KhongTimThay(),
        TrangThaiDanhBa.TrungMa => LoiTaiKhoan.Tao(409, "DUPLICATE_CODE", "Mã đã tồn tại."),
        TrangThaiDanhBa.TrungTen => LoiTaiKhoan.Tao(409, "DUPLICATE_NAME", "Tên đã tồn tại."),
        TrangThaiDanhBa.TrungMaSoThue => LoiTaiKhoan.Tao(409, "DUPLICATE_TAX_CODE", "Mã số thuế đã tồn tại."),
        TrangThaiDanhBa.DangSuDung => LoiTaiKhoan.Tao(409, "ITEM_IN_USE", thongBaoDangSuDung),
        _ => LoiTaiKhoan.LoiHeThong()
    };
}
