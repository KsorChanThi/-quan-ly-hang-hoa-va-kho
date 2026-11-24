using Microsoft.AspNetCore.Mvc;
using WarehouseBackend.Controllers;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using Xunit;

namespace WarehouseBackend.Tests;

[Trait("Loai", "Unit")]
public class KiemThuAuthController
{
    // Stub chỉ trả kết quả nghiệp vụ, không chạy HTTP pipeline hoặc truy vấn DB.
    private sealed class AuthGia(KetQuaDangNhap ketQua) : IAuthService
    {
        public Task<KetQuaDangNhap> DangNhapAsync(YeuCauDangNhap yeuCau) => Task.FromResult(ketQua);
        public Task<KetQuaDoiMatKhau> DoiMatKhauAsync(int id, YeuCauDoiMatKhau yeuCau) => throw new NotSupportedException();
    }

    [Theory]
    [InlineData(TrangThaiDangNhap.SaiMatKhau, 401)]
    [InlineData(TrangThaiDangNhap.TaiKhoanKhongTonTai, 401)]
    [InlineData(TrangThaiDangNhap.TaiKhoanBiKhoa, 403)]
    [InlineData(TrangThaiDangNhap.DuLieuKhongHopLe, 400)]
    public async Task DangNhap_AnhXaHttp(TrangThaiDangNhap trangThai, int status)
    {
        var controller = new AuthController(new AuthGia(new(trangThai)), null!);
        var result = Assert.IsAssignableFrom<ObjectResult>(await controller.DangNhap(new("test", "test")));
        Assert.Equal(status, result.StatusCode);
    }

    [Fact]
    public async Task DangNhap_ThanhCong_TraDungDto()
    {
        var dto = new PhanHoiDangNhap(1, "test", "Test", "test@example.com", "Admin", "fake-token", true);
        var controller = new AuthController(new AuthGia(new(TrangThaiDangNhap.ThanhCong, dto)), null!);
        var result = Assert.IsType<OkObjectResult>(await controller.DangNhap(new("test", "test")));
        Assert.Same(dto, result.Value);
    }
}
