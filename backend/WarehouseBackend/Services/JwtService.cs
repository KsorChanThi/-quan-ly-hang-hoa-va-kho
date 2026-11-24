using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public class JwtService(IConfiguration configuration) : IJwtService
{
    public const string ClaimDauXacThuc = "auth_stamp";

    public string GenerateToken(TaiKhoan taiKhoan)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, taiKhoan.Id.ToString(CultureInfo.InvariantCulture)),
            new Claim(ClaimTypes.Name, taiKhoan.TenDangNhap),
            new Claim(ClaimTypes.Role, taiKhoan.VaiTro.ToString()),
            new Claim(ClaimDauXacThuc, Convert.ToHexString(TaoDauXacThuc(taiKhoan)))
        };

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(configuration.GetValue<int>("Jwt:ExpireMinutes")),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(LayKhoa()), SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public bool KiemTraDauXacThuc(TaiKhoan taiKhoan, string? dauXacThuc)
    {
        return dauXacThuc is not null && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(dauXacThuc),
            Encoding.UTF8.GetBytes(Convert.ToHexString(TaoDauXacThuc(taiKhoan))));
    }

    // Dấu xác thực thay đổi khi mật khẩu đổi và không đưa mật khẩu băm vào JWT.
    private byte[] TaoDauXacThuc(TaiKhoan taiKhoan) =>
        HMACSHA256.HashData(LayKhoa(), Encoding.UTF8.GetBytes($"{taiKhoan.PhienBanXacThuc:N}:{taiKhoan.MatKhauHash}"));

    private byte[] LayKhoa() => Encoding.UTF8.GetBytes(
        configuration["Jwt:Key"] ?? throw new InvalidOperationException("Thiếu Jwt:Key."));
}
