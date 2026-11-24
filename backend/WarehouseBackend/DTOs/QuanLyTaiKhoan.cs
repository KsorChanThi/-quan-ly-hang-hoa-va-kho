using WarehouseBackend.Models;

namespace WarehouseBackend.DTOs;

public record YeuCauCapNhatHoSo(string HoTen, string Email, string SoDienThoai);
public record YeuCauCapNhatTaiKhoan(string HoTen, string Email, string SoDienThoai, VaiTroTaiKhoan? VaiTro);
public record YeuCauDatLaiMatKhau(string MatKhau);
public record BoLocTaiKhoan(string? TimKiem, VaiTroTaiKhoan? VaiTro, bool? TrangThai, int Trang = 1, int KichThuoc = 10);

public record DanhSachTaiKhoan(
    IReadOnlyList<PhanHoiTaiKhoan> TaiKhoan, int TongKetQua, int Trang, int KichThuoc,
    int TongTaiKhoan, int DangHoatDong, int BiKhoa);

public enum TrangThaiTaiKhoan
{
    ThanhCong,
    KhongTimThay,
    DuLieuKhongHopLe,
    TrungEmail,
    TuKhoa,
    AdminCuoiCung,
    KhongCoQuyen,
    TuDatLaiMatKhau,
    MatKhauKhongHopLe
}

public record KetQuaTaiKhoan(TrangThaiTaiKhoan TrangThai, PhanHoiTaiKhoan? DuLieu = null);
