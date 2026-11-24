using System.ComponentModel.DataAnnotations;

namespace WarehouseBackend.DTOs;

public record YeuCauDoiMatKhau(
    [Required, MaxLength(128)] string MatKhauHienTai,
    [Required, MinLength(8), MaxLength(128)] string MatKhauMoi
);

public enum TrangThaiDoiMatKhau
{
    ThanhCong,
    PhienKhongHopLe,
    SaiMatKhauHienTai,
    MatKhauMoiKhongHopLe
}

public record KetQuaDoiMatKhau(
    TrangThaiDoiMatKhau TrangThai,
    PhanHoiDangNhap? DuLieu = null
);
