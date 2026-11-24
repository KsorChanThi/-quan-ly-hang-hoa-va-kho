using WarehouseBackend.DTOs;

namespace WarehouseBackend.Interfaces;

public interface IAuthService
{
    Task<KetQuaDangNhap> DangNhapAsync(YeuCauDangNhap yeuCauDangNhap);
    Task<KetQuaDoiMatKhau> DoiMatKhauAsync(int taiKhoanId, YeuCauDoiMatKhau yeuCau);
}
