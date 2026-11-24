namespace WarehouseBackend.Middlewares;

internal static class LoiApiMiddleware
{
    // Giữ chung cấu trúc phản hồi khi API gặp ngoại lệ ngoài dự kiến.
    public static IApplicationBuilder DungXuLyLoiApi(this IApplicationBuilder app) =>
        app.UseExceptionHandler(ungDungLoi => ungDungLoi.Run(async context =>
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "INTERNAL_ERROR",
                message = "Đã xảy ra lỗi hệ thống."
            });
        }));
}
