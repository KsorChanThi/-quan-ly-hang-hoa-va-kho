using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.IdentityModel.Tokens;
namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "BaoMat")]
public sealed class KiemThuBaoMatHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{

    private string KyLai(DateTime hetHan, string khoa)
    {
        var handler = new JwtSecurityTokenHandler();
        var cu = handler.ReadJwtToken(Token);
        return handler.WriteToken(new JwtSecurityToken(cu.Issuer, cu.Audiences.Single(), cu.Claims
            .Where(x => x.Type is not ("iss" or "aud" or "exp")), expires: hetHan, signingCredentials:
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(khoa)), SecurityAlgorithms.HmacSha256)));
    }
    [SqlServerFact]
    public async Task TC043_DangNhapThat()
    {
        var id = await TaoTaiKhoan("nhan-vien");
        var phien = await DangNhap("nhan-vien");
        Assert.Equal(id, Id(phien));
        Assert.Equal("NhanVienKho", phien.GetProperty("vaiTro").GetString());
        Assert.Equal(id, Id(await Goi("GET", "auth/me", token: phien.GetProperty("token").GetString())));
    }

    [SqlServerFact]
    public async Task TC044_MatKhauSai()
    {
        await TaoTaiKhoan("nhan-vien");
        await DangNhap("nhan-vien", MatKhauMoi, 401, "INVALID_CREDENTIALS");
    }

    [SqlServerFact]
    public async Task TC045_TaiKhoanBiKhoa()
    {
        await TaoTaiKhoan("nhan-vien", khoa: true);
        await DangNhap("nhan-vien", status: 403, maLoi: "ACCOUNT_LOCKED");
    }

    [SqlServerFact]
    public async Task TC046_PhienMatKhauTam()
    {
        await TaoTaiKhoan("tam", tam: true);
        var phien = await DangNhap("tam");
        Assert.True(phien.GetProperty("batBuocDoiMatKhau").GetBoolean());
        var moi = await Goi("POST", "auth/change-password", new { matKhauHienTai = MatKhau, matKhauMoi = MatKhauMoi }, token: phien.GetProperty("token").GetString());
        Assert.False(moi.GetProperty("batBuocDoiMatKhau").GetBoolean());
    }

    [SqlServerFact]
    public async Task TC047_JwtHetHan()
    {
        await Goi("GET", "auth/me", status: 401, token: KyLai(DateTime.UtcNow.AddMinutes(-5), MayChu.Khoa));
    }

    [SqlServerFact]
    public async Task TC048_JwtSaiChuKy()
    {
        var khoaKhac = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        await Goi("GET", "auth/me", status: 401, token: KyLai(DateTime.UtcNow.AddMinutes(10), khoaKhac));
    }

    [SqlServerFact]
    public async Task TC049_ChanNghiepVuKhiMatKhauTam()
    {
        await TaoTaiKhoan("tam", tam: true);
        var phien = await DangNhap("tam");
        await Goi("GET", "products", status: 403, maLoi: "PASSWORD_CHANGE_REQUIRED", token: phien.GetProperty("token").GetString());
    }

    [SqlServerFact]
    public async Task TC050_PhanQuyenBaVaiTro()
    {
        await TaoTaiKhoan("thu-kho", VaiTroTaiKhoan.ThuKho);
        await TaoTaiKhoan("nhan-vien");
        var thuKho = (await DangNhap("thu-kho")).GetProperty("token").GetString();
        var nv = (await DangNhap("nhan-vien")).GetProperty("token").GetString();
        await Goi("GET", "taikhoan");
        await Goi("GET", "taikhoan", status: 403, token: thuKho);
        await Goi("GET", "reports/inventory", token: thuKho);
        await Goi("GET", "reports/inventory", status: 403, token: nv);
        await Goi("GET", "dashboard/summary", token: nv);
        await Goi("POST", "categories", new { ma = "DM", ten = "Danh muc" }, status: 403, token: nv);
    }
}
