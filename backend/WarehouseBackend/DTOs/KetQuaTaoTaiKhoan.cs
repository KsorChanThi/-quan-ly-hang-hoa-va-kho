namespace WarehouseBackend.DTOs;

public enum TrangThaiTaoTaiKhoan
{
    ThanhCong,
    DuLieuKhongHopLe,
    TrungTenDangNhap,
    TrungEmail,
    MatKhauKhongHopLe,
    VaiTroKhongHopLe,
    KhongCoQuyen
}

public record KetQuaTaoTaiKhoan(
    TrangThaiTaoTaiKhoan TrangThai,
    PhanHoiTaiKhoan? DuLieu = null
);