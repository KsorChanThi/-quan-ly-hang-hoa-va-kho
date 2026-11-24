using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Controllers;

[ApiController]
[Route("api/taikhoan")]
[Authorize(Roles = "Admin")]
public class TaiKhoanController(ITaiKhoanService taiKhoanService) : ControllerBase
{
    private int AdminId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> LayDanhSachAsync([FromQuery] BoLocTaiKhoan boLoc)
    {
        var ds = await taiKhoanService.LayDanhSachAsync(boLoc);
        return ds is null ? LoiTaiKhoan.DuLieuSai() : Ok(ds);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> LayTheoIdAsync(int id)
    {
        var tk = await taiKhoanService.LayTheoIdAsync(id);
        return tk is null ? LoiTaiKhoan.KhongTimThay() : Ok(tk);
    }

    [HttpPost]
    public async Task<IActionResult> TaoTaiKhoanAsync([FromBody] YeuCauTaoTaiKhoan yeuCau)
    {
        var kq = await taiKhoanService.TaoTaiKhoanAsync(yeuCau, AdminId);
        return kq.TrangThai switch
        {
            TrangThaiTaoTaiKhoan.ThanhCong => StatusCode(201, kq.DuLieu),
            TrangThaiTaoTaiKhoan.TrungTenDangNhap => LoiTaiKhoan.Tao(409, "DUPLICATE_USERNAME", "Tên đăng nhập đã tồn tại."),
            TrangThaiTaoTaiKhoan.TrungEmail => LoiTaiKhoan.TrungEmail(),
            TrangThaiTaoTaiKhoan.MatKhauKhongHopLe => LoiTaiKhoan.MatKhauSai(),
            TrangThaiTaoTaiKhoan.VaiTroKhongHopLe => LoiTaiKhoan.Tao(400, "INVALID_ROLE", "Vai trò không hợp lệ."),
            TrangThaiTaoTaiKhoan.DuLieuKhongHopLe => LoiTaiKhoan.DuLieuSai(),
            TrangThaiTaoTaiKhoan.KhongCoQuyen => LoiTaiKhoan.KhongCoQuyen(),
            _ => LoiTaiKhoan.LoiHeThong()
        };
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> CapNhatAsync(int id, [FromBody] YeuCauCapNhatTaiKhoan yeuCau) =>
        LoiTaiKhoan.TraKetQua(await taiKhoanService.CapNhatAsync(AdminId, id, yeuCau));

    [HttpPatch("{id:int}/lock")]
    public async Task<IActionResult> KhoaAsync(int id) =>
        LoiTaiKhoan.TraKetQua(await taiKhoanService.KhoaTaiKhoanAsync(AdminId, id));

    [HttpPatch("{id:int}/unlock")]
    public async Task<IActionResult> MoKhoaAsync(int id) =>
        LoiTaiKhoan.TraKetQua(await taiKhoanService.MoKhoaTaiKhoanAsync(AdminId, id));

    [HttpPost("{id:int}/reset-password")]
    public async Task<IActionResult> DatLaiMatKhauAsync(int id, [FromBody] YeuCauDatLaiMatKhau yeuCau) =>
        LoiTaiKhoan.TraKetQua(await taiKhoanService.DatLaiMatKhauAsync(AdminId, id, yeuCau));
}

// Dùng cùng mã lỗi cho quản lý tài khoản và cập nhật hồ sơ cá nhân.
internal static class LoiTaiKhoan
{
    public static ObjectResult Tao(int status, string code, string message) =>
        new(new { code, message }) { StatusCode = status };

    public static ObjectResult DuLieuSai() => Tao(400, "INVALID_INPUT", "Thông tin hoặc bộ lọc không hợp lệ.");
    public static ObjectResult KhongTimThay() => Tao(404, "ACCOUNT_NOT_FOUND", "Không tìm thấy tài khoản.");
    public static ObjectResult TrungEmail() => Tao(409, "DUPLICATE_EMAIL", "Email đã được sử dụng.");
    public static ObjectResult MatKhauSai() => Tao(400, "INVALID_PASSWORD",
        "Mật khẩu phải có từ 8 đến 128 ký tự, gồm chữ hoa, chữ thường và chữ số.");
    public static ObjectResult KhongCoQuyen() => Tao(403, "FORBIDDEN", "Bạn không có quyền thực hiện thao tác.");
    public static ObjectResult LoiHeThong() => Tao(500, "INTERNAL_ERROR", "Đã xảy ra lỗi hệ thống.");

    public static ObjectResult TraKetQua(KetQuaTaiKhoan kq) => kq.TrangThai switch
    {
        TrangThaiTaiKhoan.ThanhCong => new OkObjectResult(kq.DuLieu),
        TrangThaiTaiKhoan.KhongTimThay => KhongTimThay(),
        TrangThaiTaiKhoan.DuLieuKhongHopLe => DuLieuSai(),
        TrangThaiTaiKhoan.TrungEmail => TrungEmail(),
        TrangThaiTaiKhoan.MatKhauKhongHopLe => MatKhauSai(),
        TrangThaiTaiKhoan.TuKhoa => Tao(409, "CANNOT_LOCK_SELF", "Bạn không thể tự khóa tài khoản."),
        TrangThaiTaiKhoan.AdminCuoiCung => Tao(409, "LAST_ACTIVE_ADMIN", "Phải giữ ít nhất một Admin đang hoạt động."),
        TrangThaiTaiKhoan.TuDatLaiMatKhau => Tao(409, "CANNOT_RESET_SELF", "Hãy dùng chức năng đổi mật khẩu cá nhân."),
        TrangThaiTaiKhoan.KhongCoQuyen => KhongCoQuyen(),
        _ => LoiHeThong()
    };
}
