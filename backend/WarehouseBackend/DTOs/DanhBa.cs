using System.ComponentModel.DataAnnotations;

namespace WarehouseBackend.DTOs;

public record BoLocDanhBa(string? TimKiem, bool? TrangThai, int Trang = 1, int KichThuoc = 10);
public record YeuCauTrangThaiDanhBa([Required] bool? TrangThai);
public record TrangDanhBa(IReadOnlyList<PhanHoiDanhBa> DuLieu, int TongKetQua, int Trang, int KichThuoc);
public record LuaChonDanhBa(int Id, string Ma, string Ten);

public record YeuCauCapNhatDanhBa(
    string? Ten, string? MoTa, string? MaSoThue, string? SoDienThoai,
    string? Email, string? DiaChi, string? NguoiLienHe);
public record YeuCauTaoDanhBa(
    string? Ma, string? Ten, string? MoTa, string? MaSoThue, string? SoDienThoai,
    string? Email, string? DiaChi, string? NguoiLienHe)
{
    public YeuCauCapNhatDanhBa ThongTin() => new(Ten, MoTa, MaSoThue, SoDienThoai, Email, DiaChi, NguoiLienHe);
}

public class PhanHoiDanhBa
{
    public int Id { get; init; }
    public required string Ma { get; init; }
    public required string Ten { get; init; }
    public bool TrangThai { get; init; }
    public DateTime NgayTao { get; init; }
    public DateTime? NgayCapNhat { get; init; }
    public string? MoTa { get; init; }
    public string? MaSoThue { get; init; }
    public string? SoDienThoai { get; init; }
    public string? Email { get; init; }
    public string? DiaChi { get; init; }
    public string? NguoiLienHe { get; init; }
}

public enum TrangThaiDanhBa
{
    ThanhCong,
    DuLieuSai,
    KhongTimThay,
    TrungMa,
    TrungTen,
    TrungMaSoThue,
    DangSuDung
}

public record KetQuaDanhBa(TrangThaiDanhBa TrangThai, PhanHoiDanhBa? DuLieu = null);
