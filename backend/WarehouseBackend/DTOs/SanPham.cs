using WarehouseBackend.Models;

namespace WarehouseBackend.DTOs;

public record ThongTinSanPham(string? Ten, int? IdDanhMuc, int? IdDonViTinh,
    decimal? GiaNhap, decimal? GiaBan, int? TonKhoToiThieu, string? MoTa);
public record TaoSanPham(string? Ma, string? Ten, int? IdDanhMuc, int? IdDonViTinh,
    decimal? GiaNhap, decimal? GiaBan, int? TonKhoToiThieu, string? MoTa)
    : ThongTinSanPham(Ten, IdDanhMuc, IdDonViTinh, GiaNhap, GiaBan, TonKhoToiThieu, MoTa);
public record DoiTrangThaiSanPham(TrangThaiSanPham? TrangThai);
public record BoLocSanPham(string? TimKiem, int? IdDanhMuc, int? IdDonViTinh,
    TrangThaiSanPham? TrangThai, int Trang = 1, int KichThuoc = 10);

public class PhanHoiSanPham
{
    public int Id { get; init; }
    public required string Ma { get; init; }
    public required string Ten { get; init; }
    public int IdDanhMuc { get; init; }
    public required string TenDanhMuc { get; init; }
    public int IdDonViTinh { get; init; }
    public required string TenDonViTinh { get; init; }
    public decimal GiaNhap { get; init; }
    public decimal GiaBan { get; init; }
    public int TonKhoToiThieu { get; init; }
    public int SoLuongTonKho { get; init; }
    public string? MoTa { get; init; }
    public TrangThaiSanPham TrangThai { get; init; }
    public string? HinhAnh { get; init; }
    public DateTime NgayTao { get; init; }
    public DateTime? NgayCapNhat { get; init; }
}

public record ThongKeTrangThaiSanPham(TrangThaiSanPham TrangThai, int SoLuong);
public record TrangSanPham(IReadOnlyList<PhanHoiSanPham> DuLieu, int TongKetQua, int Trang, int KichThuoc,
    IReadOnlyList<ThongKeTrangThaiSanPham> ThongKe);
public record LuaChonSanPham(int Id, string Ma, string Ten, int IdDonViTinh, string TenDonViTinh, int SoLuongTonKho);

public enum KetQuaSanPham
{
    ThanhCong, DuLieuSai, KhongTimThay, TrungMa, LienKetKhongHoatDong,
    DonViTinhBiKhoa, TrangThaiKhongHopLe, ConTonKho, CoPhieuChoDuyet, AnhKhongHopLe
}

public record PhanHoiThaoTacSanPham(KetQuaSanPham KetQua, PhanHoiSanPham? DuLieu = null);
