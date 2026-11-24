using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using WarehouseBackend.Models;
using WarehouseBackend.Services;
using Xunit;

namespace WarehouseBackend.Tests;

[Trait("Loai", "Unit")]
public class KiemThuJwt
{
    // Khóa ngẫu nhiên chỉ tồn tại trong bộ nhớ của test, không dùng User Secrets.
    [Fact]
    public void Jwt_ChuKyClaimsVaThuHoiPhien()
    {
        var khoa = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["Jwt:Key"] = khoa, ["Jwt:Issuer"] = "TestIssuer", ["Jwt:Audience"] = "TestAudience", ["Jwt:ExpireMinutes"] = "60" }).Build();
        var service = new JwtService(config);
        var tk = new TaiKhoan { Id = 42, TenDangNhap = "test", VaiTro = VaiTroTaiKhoan.ThuKho, MatKhauHash = "fake-hash", PhienBanXacThuc = Guid.NewGuid() };
        var token = service.GenerateToken(tk);
        var principal = new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = "TestIssuer", ValidateAudience = true, ValidAudience = "TestAudience",
            ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(khoa)), ValidateLifetime = true
        }, out _);
        Assert.Equal("42", principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        Assert.True(principal.IsInRole("ThuKho"));
        var dau = principal.FindFirst(JwtService.ClaimDauXacThuc)?.Value;
        Assert.True(service.KiemTraDauXacThuc(tk, dau));
        Assert.False(service.KiemTraDauXacThuc(tk, null));
        Assert.DoesNotContain("fake-hash", new JwtSecurityTokenHandler().ReadJwtToken(token).Payload.SerializeToJson());
        tk.MatKhauHash = "new-hash";
        Assert.False(service.KiemTraDauXacThuc(tk, dau));
        tk.MatKhauHash = "fake-hash";
        tk.PhienBanXacThuc = Guid.NewGuid();
        Assert.False(service.KiemTraDauXacThuc(tk, dau));
    }
}
