using System.Data;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

internal static class KhoiTaoAdmin
{
    public static async Task ThucHienAsync(IServiceProvider services, IConfiguration configuration)
    {
        var cauHinh = configuration.GetSection("AdminKhoiTao");
        if (!cauHinh.Exists())
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WarehouseDb>();
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        // Giữ nguyên tài khoản đã có, kể cả khi mật khẩu khởi tạo còn trong cấu hình.
        if (await db.TaiKhoans.AnyAsync(tk => tk.VaiTro == VaiTroTaiKhoan.Admin))
        {
            return;
        }

        var taiKhoanService = scope.ServiceProvider.GetRequiredService<ITaiKhoanService>();
        var ketQua = await taiKhoanService.TaoTaiKhoanAsync(new(
            cauHinh["TenDangNhap"] ?? "",
            cauHinh["MatKhau"] ?? "",
            cauHinh["HoTen"] ?? "",
            cauHinh["Email"] ?? "",
            cauHinh["SoDienThoai"] ?? "",
            VaiTroTaiKhoan.Admin));

        if (ketQua.TrangThai != TrangThaiTaoTaiKhoan.ThanhCong)
        {
            throw new InvalidOperationException($"Không thể tạo Admin đầu tiên ({ketQua.TrangThai}).");
        }

        await giaoDich.CommitAsync();
    }
}
