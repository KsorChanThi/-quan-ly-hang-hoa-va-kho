using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;

namespace WarehouseBackend.Configurations;

internal static class CauHinhDatabase
{
    public static void DangKyCauHinhDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        // WarehouseDb dùng SQL Server và lấy chuỗi kết nối Default từ cấu hình môi trường.
        services.AddDbContext<WarehouseDb>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Default")));
    }
}
