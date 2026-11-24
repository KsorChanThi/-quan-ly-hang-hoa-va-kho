using Microsoft.AspNetCore.Identity;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;
using WarehouseBackend.Services;

namespace WarehouseBackend.Configurations;

internal static class CauHinhDichVu
{
    public static void DangKyCauHinhDichVu(this IServiceCollection services)
    {
        // Dependency Injection
        // Các dịch vụ xác thực dùng phạm vi từng yêu cầu, cùng phạm vi với WarehouseDb.
        // PasswordHasher xử lý băm và xác minh mật khẩu cho Model TaiKhoan.
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPasswordHasher<TaiKhoan>, PasswordHasher<TaiKhoan>>();
        services.AddScoped<ITaiKhoanService, TaiKhoanService>();

        // Đăng ký dịch vụ danh mục, đơn vị tính và nhà cung cấp theo phạm vi mỗi yêu cầu.
        services.AddScoped<IDanhMucService, DanhMucService>();
        services.AddScoped<IDonViTinhService, DonViTinhService>();
        services.AddScoped<INhaCungCapService, NhaCungCapService>();

        // Tách nghiệp vụ sản phẩm và nơi lưu ảnh để có thể thay thế khi kiểm thử.
        services.AddScoped<ISanPhamService, SanPhamService>();
        services.AddScoped<ILuuAnhSanPham, LuuAnhSanPham>();
        // Dịch vụ phiếu nhập thực hiện xử lý chứng từ, tồn kho và lịch sử trong cùng giao dịch.
        services.AddScoped<IPhieuNhapService, PhieuNhapService>();
        // Dịch vụ xuất dùng khóa nghiệp vụ kho chung với nhập kho và sản phẩm.
        services.AddScoped<IPhieuXuatService, PhieuXuatService>();
        // Truy vấn tồn kho, lịch sử và cảnh báo theo dữ liệu hiện tại.
        services.AddScoped<TonKhoService>();
        services.AddScoped<ITonKhoService>(sp => sp.GetRequiredService<TonKhoService>());
        // Dùng chung đồng hồ và quy tắc UTC+7 cho Dashboard, truy vấn báo cáo và Excel.
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddSingleton<ThoiGianBaoCao>();
        // Dashboard và báo cáo đọc dữ liệu kho; bộ tạo Excel chỉ định dạng dữ liệu đã truy vấn.
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IBaoCaoService, BaoCaoService>();
        services.AddSingleton<IXuatExcelService, XuatExcelService>();
    }
}
