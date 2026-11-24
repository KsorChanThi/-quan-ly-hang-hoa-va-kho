using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "TaiKhoan")]
public sealed class KiemThuTaiKhoanHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{

    private Task<System.Text.Json.JsonElement> Tao(string ten, string email, int status = 201, string? loi = null) =>
        Goi("POST", "taikhoan", new { tenDangNhap = ten, hoTen = ten, email, soDienThoai = "0901234567", matKhau = MatKhau, vaiTro = 0 }, status, loi);

    private static object HoSo(int vaiTro) => new { hoTen = "Ten moi", email = "moi@example.test", soDienThoai = "0901234567", vaiTro };
    [SqlServerFact]
    public async Task TC051_TaoVaBamMatKhau()
    {
        var kq = await Tao("nv", "nv@example.test");
        Assert.True(kq.GetProperty("batBuocDoiMatKhau").GetBoolean());
        Assert.False(kq.TryGetProperty("matKhauHash", out _));
        await using var db = MoDb();
        var tk = await db.TaiKhoans.SingleAsync(x => x.Id == Id(kq));
        Assert.NotEqual(MatKhau, tk.MatKhauHash);
        Assert.True(new PasswordHasher<TaiKhoan>().VerifyHashedPassword(tk, tk.MatKhauHash, MatKhau) != PasswordVerificationResult.Failed);
    }

    [SqlServerFact]
    public async Task TC052_TrungTenKhacHoaThuong()
    {
        await Tao("NhanVien", "nv@example.test");
        await Tao("nhanvien", "khac@example.test", 409, "DUPLICATE_USERNAME");
        await using var db = MoDb();
        Assert.Equal(1, await db.TaiKhoans.CountAsync(x => x.TenDangNhap == "nhanvien"));
    }

    [SqlServerFact]
    public async Task TC053_TrungEmail()
    {
        await Tao("nv1", "nv@example.test");
        await Tao("nv2", "NV@example.test", 409, "DUPLICATE_EMAIL");
    }

    [SqlServerFact]
    public async Task TC054_LocVaPhanTrang()
    {
        await TaoTaiKhoan("nv-a"); await TaoTaiKhoan("nv-b"); await TaoTaiKhoan("nv-c", khoa: true);
        var trang = await Goi("GET", "taikhoan?timKiem=nv-&vaiTro=0&trangThai=true&trang=2&kichThuoc=1");
        Assert.Equal(2, So(trang, "tongKetQua"));
        Assert.Equal(2, So(trang, "trang"));
        Assert.Equal("nv-b", Assert.Single(Dong(trang, "taiKhoan")).GetProperty("tenDangNhap").GetString());
    }

    [SqlServerFact]
    public async Task TC055_CapNhat()
    {
        var id = await TaoTaiKhoan("nv");
        await Goi("PUT", $"taikhoan/{id}", HoSo(0));
        var tk = await Goi("GET", $"taikhoan/{id}");
        Assert.Equal("Ten moi", tk.GetProperty("hoTen").GetString());
        Assert.Equal("nv", tk.GetProperty("tenDangNhap").GetString());
    }

    [SqlServerFact]
    public async Task TC056_KhongTuKhoa()
    {
        await Goi("PATCH", $"taikhoan/{AdminId}/lock", status: 409, maLoi: "CANNOT_LOCK_SELF");
        await Goi("GET", "auth/me");
    }

    [SqlServerFact]
    public async Task TC057_GiuAdminCuoi()
    {
        await Goi("PUT", $"taikhoan/{AdminId}", HoSo(0), 409, "LAST_ACTIVE_ADMIN");
        await Goi("GET", "taikhoan");
    }

    [SqlServerFact]
    public async Task TC058_KhoaMoKhongHoiSinhToken()
    {
        var id = await TaoTaiKhoan("nv");
        var cu = (await DangNhap("nv")).GetProperty("token").GetString();
        await Goi("PATCH", $"taikhoan/{id}/lock");
        await Goi("GET", "auth/me", status: 401, token: cu);
        await Goi("PATCH", $"taikhoan/{id}/unlock");
        await Goi("GET", "auth/me", status: 401, token: cu);
        var moi = (await DangNhap("nv")).GetProperty("token").GetString();
        await Goi("GET", "auth/me", token: moi);
    }

    [SqlServerFact]
    public async Task TC059_DatLaiMatKhau()
    {
        var id = await TaoTaiKhoan("nv");
        var cu = (await DangNhap("nv")).GetProperty("token").GetString();
        await Goi("POST", $"taikhoan/{id}/reset-password", new { matKhau = MatKhauMoi });
        await Goi("GET", "auth/me", status: 401, token: cu);
        await DangNhap("nv", status: 401, maLoi: "INVALID_CREDENTIALS");
        Assert.True((await DangNhap("nv", MatKhauMoi)).GetProperty("batBuocDoiMatKhau").GetBoolean());
        await using var db = MoDb();
        var tk = await db.TaiKhoans.SingleAsync(x => x.Id == id);
        Assert.NotEqual(MatKhauMoi, tk.MatKhauHash);
    }

    [SqlServerFact]
    public async Task TC060_DoiMatKhauThuHoiPhien()
    {
        var cu = Token;
        var moi = await Goi("POST", "auth/change-password", new { matKhauHienTai = MatKhau, matKhauMoi = MatKhauMoi });
        await Goi("GET", "auth/me", status: 401, token: cu);
        await DangNhap("admin-test", status: 401, maLoi: "INVALID_CREDENTIALS");
        await Goi("GET", "auth/me", token: moi.GetProperty("token").GetString());
    }

    [SqlServerFact]
    public async Task TC061_DoiMatKhauSaiMatKhauHienTai()
    {
        await Goi("POST", "auth/change-password", new { matKhauHienTai = MatKhauMoi, matKhauMoi = MatKhau }, 400, "INVALID_CURRENT_PASSWORD");
        await DangNhap("admin-test");
        await Goi("GET", "auth/me");
    }
}
