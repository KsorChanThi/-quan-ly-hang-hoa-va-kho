namespace WarehouseBackend.DTOs;

// Các kết quả có thể xảy ra khi đăng nhập
public enum TrangThaiDangNhap
{
    ThanhCong,
    TaiKhoanKhongTonTai,
    TaiKhoanBiKhoa,
    SaiMatKhau,
    DuLieuKhongHopLe
}

public record KetQuaDangNhap(
    TrangThaiDangNhap TrangThai,
    PhanHoiDangNhap? DuLieu = null
);