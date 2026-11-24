using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    // Dịch vụ xử lý nghiệp vụ xác thực
    private readonly IAuthService _authService;
    private readonly ITaiKhoanService _taiKhoanService;

    // Nhận dịch vụ xác thực thông qua Dependency Injection
    public AuthController(IAuthService authService, ITaiKhoanService taiKhoanService)
    {
        _authService = authService;
        _taiKhoanService = taiKhoanService;
    }

    // API: POST /api/auth/login
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> DangNhap(
        [FromBody] YeuCauDangNhap yeuCauDangNhap)
    {
        // Gọi Service để xử lý nghiệp vụ đăng nhập
        var ketQua = await _authService
            .DangNhapAsync(yeuCauDangNhap);

        // Chuyển kết quả nghiệp vụ thành HTTP Response
        switch (ketQua.TrangThai)
        {
            case TrangThaiDangNhap.ThanhCong:
                return Ok(ketQua.DuLieu);

            case TrangThaiDangNhap.DuLieuKhongHopLe:
                return BadRequest(new
                {
                    message = "Dữ liệu đăng nhập không hợp lệ."
                });

            case TrangThaiDangNhap.TaiKhoanKhongTonTai:
            case TrangThaiDangNhap.SaiMatKhau:
                return Unauthorized(new
                {
                    code = "INVALID_CREDENTIALS",
                    message = "Tên đăng nhập hoặc mật khẩu không chính xác."
                });

            case TrangThaiDangNhap.TaiKhoanBiKhoa:
                return StatusCode(403, new
                {
                    code = "ACCOUNT_LOCKED",
                    message = "Tài khoản đã bị khóa. Vui lòng liên hệ quản trị viên."
                });

            default:
                return StatusCode(500, new
                {
                    message = "Đã xảy ra lỗi hệ thống."
                });
        }
    }

    // Chỉ dùng ID của phiên đã xác thực để đọc hoặc sửa hồ sơ.
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> LayHoSoAsync()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var hoSo = await _taiKhoanService.LayTheoIdAsync(id);
        return hoSo is null ? LoiTaiKhoan.KhongTimThay() : Ok(hoSo);
    }

    [HttpPut("me")]
    [Authorize]
    public async Task<IActionResult> CapNhatHoSoAsync([FromBody] YeuCauCapNhatHoSo yeuCau)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return LoiTaiKhoan.TraKetQua(await _taiKhoanService.CapNhatHoSoAsync(id, yeuCau));
    }

    [HttpPost("change-password")]
    [Authorize]
    [ChoPhepDoiMatKhau]
    public async Task<IActionResult> DoiMatKhauAsync([FromBody] YeuCauDoiMatKhau yeuCau)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var taiKhoanId))
        {
            return Unauthorized();
        }

        var ketQua = await _authService.DoiMatKhauAsync(taiKhoanId, yeuCau);
        return ketQua.TrangThai switch
        {
            TrangThaiDoiMatKhau.ThanhCong => Ok(ketQua.DuLieu),
            TrangThaiDoiMatKhau.PhienKhongHopLe => Unauthorized(),
            TrangThaiDoiMatKhau.SaiMatKhauHienTai => BadRequest(new
            {
                code = "INVALID_CURRENT_PASSWORD",
                message = "Mật khẩu hiện tại không đúng."
            }),
            TrangThaiDoiMatKhau.MatKhauMoiKhongHopLe => BadRequest(new
            {
                code = "INVALID_NEW_PASSWORD",
                message = "Mật khẩu mới phải khác mật khẩu hiện tại và có từ 8 đến 128 ký tự, gồm chữ hoa, chữ thường và chữ số."
            }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class ChoPhepDoiMatKhauAttribute : Attribute
{
}
