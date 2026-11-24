using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using WarehouseBackend.Services;

namespace WarehouseBackend.Configurations;

internal static class CauHinhJwt
{
    public static void DangKyCauHinhJwt(this IServiceCollection services, IConfiguration configuration)
    {
        // JWT và phân quyền
        // Kiểm tra cấu hình lúc khởi động để phát hành và xác thực JWT bằng cùng khóa, issuer và audience.
        var jwtKey = configuration["Jwt:Key"];
        var jwtIssuer = configuration["Jwt:Issuer"];
        var jwtAudience = configuration["Jwt:Audience"];
        if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32
            || string.IsNullOrWhiteSpace(jwtIssuer) || string.IsNullOrWhiteSpace(jwtAudience)
            || configuration.GetValue<int>("Jwt:ExpireMinutes") <= 0)
        {
            throw new InvalidOperationException(
                "Cấu hình Jwt cần Key tối thiểu 32 byte, Issuer, Audience và ExpireMinutes dương.");
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Giữ nguyên tên claim khi phát hành để đọc đúng ID, tên và vai trò.
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtIssuer,
                    ValidAudience = jwtAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role,
                    // Dùng đúng thời điểm hết hạn ghi trong JWT.
                    ClockSkew = TimeSpan.Zero
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = XacThucPhienJwt.KiemTraAsync
                };
            });
        // Mặc định API yêu cầu đăng nhập. Các endpoint công khai khai báo AllowAnonymous.
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        });
    }
}
