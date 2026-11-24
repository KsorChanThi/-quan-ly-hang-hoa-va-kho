namespace WarehouseBackend.DTOs;

public record PhanHoiDangNhap(
    int Id,
    string TenDangNhap,
    string HoTen,
    string Email,
    string VaiTro,
    string Token,
    bool BatBuocDoiMatKhau
);
