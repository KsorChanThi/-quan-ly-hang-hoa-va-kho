using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Middlewares;

namespace WarehouseBackend.Services;

internal static class XacThucPhienJwt
{
    public static async Task KiemTraAsync(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
        {
            context.Fail("Phiên không hợp lệ.");
            return;
        }

        // Đối chiếu với dữ liệu hiện tại để từ chối phiên khi tài khoản bị khóa,
        // quyền thay đổi hoặc dấu xác thực không còn khớp sau khi đổi mật khẩu.
        var services = context.HttpContext.RequestServices;
        var db = services.GetRequiredService<WarehouseDb>();
        var taiKhoan = await db.TaiKhoans.AsNoTracking()
            .SingleOrDefaultAsync(tk => tk.Id == id, context.HttpContext.RequestAborted);

        var jwt = services.GetRequiredService<IJwtService>();
        if (taiKhoan is not { TrangThai: true }
            || principal.FindFirstValue(ClaimTypes.Role) != taiKhoan.VaiTro.ToString()
            || !jwt.KiemTraDauXacThuc(taiKhoan, principal.FindFirstValue(JwtService.ClaimDauXacThuc)))
        {
            context.Fail("Phiên không còn hiệu lực.");
            return;
        }

        // Chuyển trạng thái từ database cho middleware giới hạn phiên dùng mật khẩu tạm.
        context.HttpContext.Items[BatBuocDoiMatKhauMiddleware.KhoaTrangThai] = taiKhoan.BatBuocDoiMatKhau;
    }
}
