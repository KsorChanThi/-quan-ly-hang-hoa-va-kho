using Xunit;

namespace WarehouseBackend.Tests;

// Chỉ chạy khi người dùng chủ động cấu hình SQL Server thử nghiệm.
public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WAREHOUSE_TEST_SQLSERVER")))
            Skip = "Chưa cấu hình WAREHOUSE_TEST_SQLSERVER.";
    }
}
