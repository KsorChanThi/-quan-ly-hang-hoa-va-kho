using WarehouseBackend.Configurations;
using WarehouseBackend.Middlewares;
using WarehouseBackend.Services;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký Controller, lỗi validation và tài liệu Swagger.
builder.Services.DangKyCauHinhApi();
// Cấu hình WarehouseDb và các dịch vụ nghiệp vụ.
builder.Services.DangKyCauHinhDatabase(builder.Configuration);
builder.Services.DangKyCauHinhDichVu();
// Xác thực phiên JWT, phân quyền API và CORS của Frontend.
builder.Services.DangKyCauHinhJwt(builder.Configuration);
builder.Services.DangKyCauHinhCors();

var app = builder.Build();

// EF CLI chỉ làm việc với schema và không khởi tạo Admin.
if (!args.Contains("--ef-design-time"))
{
    await KhoiTaoAdmin.ThucHienAsync(app.Services, app.Configuration);
}

// Xử lý ngoại lệ toàn pipeline và phục vụ Swagger trước xác thực.
app.DungXuLyLoiApi();
app.UseSwagger();
app.UseSwaggerUI();

// Chọn endpoint để CORS và phân quyền đọc metadata. Preflight xử lý trước JWT.
app.UseRouting();
app.UseCors(CauHinhCors.ChinhSachFrontend);
app.UseAuthentication();
// Chặn mật khẩu tạm trước phân quyền để trả đúng PASSWORD_CHANGE_REQUIRED.
app.DungBatBuocDoiMatKhau();
app.UseAuthorization();
app.MapControllers();

app.Run();
