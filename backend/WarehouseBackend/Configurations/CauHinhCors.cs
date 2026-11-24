namespace WarehouseBackend.Configurations;

internal static class CauHinhCors
{
    public const string ChinhSachFrontend = "Frontend";

    public static void DangKyCauHinhCors(this IServiceCollection services)
    {
        // CORS
        // Cho phép các origin phát triển đã cấu hình gửi yêu cầu và header Authorization đến API.
        services.AddCors(options => options.AddPolicy(ChinhSachFrontend, policy => policy
            .WithOrigins("http://localhost:5500", "http://127.0.0.1:5500", "http://localhost:4200")
            .WithExposedHeaders("Content-Disposition").AllowAnyHeader()
            .AllowAnyMethod()));
    }
}
