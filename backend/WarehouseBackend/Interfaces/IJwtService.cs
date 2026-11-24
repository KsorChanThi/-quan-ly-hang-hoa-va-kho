using WarehouseBackend.Models;

namespace WarehouseBackend.Interfaces;

public interface IJwtService
{
    string GenerateToken(TaiKhoan taiKhoan);
    bool KiemTraDauXacThuc(TaiKhoan taiKhoan, string? dauXacThuc);
}
