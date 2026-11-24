using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;

namespace WarehouseBackend.Configurations;

internal static class CauHinhApi
{
    public static void DangKyCauHinhApi(this IServiceCollection services)
    {
        // Swagger và khám phá API
        // Đăng ký Controller và thông tin endpoint để Swagger tạo tài liệu cho API.
        services.AddControllers();
        // Trả cùng cấu trúc lỗi cho dữ liệu sai khi ASP.NET Core chưa gọi vào Controller.
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(new
            {
                code = "INVALID_INPUT",
                message = "Dữ liệu gửi lên không hợp lệ.",
                errors = context.ModelState.Where(entry => entry.Value?.Errors.Count > 0)
                    .ToDictionary(entry => entry.Key, entry => entry.Value!.Errors.Select(error => error.ErrorMessage))
            });
        });
        services.AddEndpointsApiExplorer();
        // Khai báo HTTP Bearer để Swagger UI gửi JWT qua header Authorization khi thử API.
        services.AddSwaggerGen(c =>
        {
            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                In = ParameterLocation.Header,
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });
    }
}
