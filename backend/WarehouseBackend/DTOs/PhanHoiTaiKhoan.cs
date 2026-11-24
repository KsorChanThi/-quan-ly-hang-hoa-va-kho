namespace WarehouseBackend.DTOs;

public record PhanHoiTaiKhoan(
    int Id,
    string TenDangNhap,
    string HoTen,
    string Email,
    string SoDienThoai,
    string VaiTro,
    bool TrangThai,
    bool BatBuocDoiMatKhau,
    DateTime NgayTao,
    DateTime? NgayCapNhat
);