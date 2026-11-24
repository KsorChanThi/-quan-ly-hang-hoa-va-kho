using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Data;

internal static class KhoaNghiepVuKho
{
    // Lấy khóa ứng dụng ngay sau khi mở giao dịch, trước khi đọc hoặc khóa hàng nghiệp vụ.
    // Phiếu nhập, xuất và các thao tác tồn kho sau này phải theo cùng thứ tự.
    public static async Task LayAsync(WarehouseDb db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @ketQua int;
            EXEC @ketQua = sys.sp_getapplock @Resource = N'Warehouse.NghiepVuKho',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @ketQua < 0 THROW 51001, 'Khong lay duoc khoa nghiep vu kho.', 1;
            """);
    }
}
