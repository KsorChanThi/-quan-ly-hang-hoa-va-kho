using Microsoft.AspNetCore.Authorization;
using WarehouseBackend.Controllers;

namespace WarehouseBackend.Middlewares;

internal static class BatBuocDoiMatKhauMiddleware
{
    internal const string KhoaTrangThai = "BatBuocDoiMatKhau";

    // Giới hạn phiên dùng mật khẩu tạm dựa trên trạng thái đã đọc khi xác thực JWT.
    public static IApplicationBuilder DungBatBuocDoiMatKhau(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var endpoint = context.GetEndpoint();
            if (context.Items[KhoaTrangThai] is true
                && endpoint?.Metadata.GetMetadata<IAllowAnonymous>() is null
                && endpoint?.Metadata.GetMetadata<ChoPhepDoiMatKhauAttribute>() is null)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new
                {
                    code = "PASSWORD_CHANGE_REQUIRED",
                    message = "Bạn phải đổi mật khẩu trước khi tiếp tục."
                });
                return;
            }

            await next(context);
        });
}
