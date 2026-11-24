using System.Text.Json.Serialization;
using WarehouseBackend.Models;

namespace WarehouseBackend.DTOs;

public enum TinhTrangTonKho { HetHang, TonThap, DuHang, BatThuong }
public enum LoiDuLieuTonKho { ThieuBanGhi, TonAm, NguongSai }
public record BoLocTonKho(string? TimKiem, int? IdDanhMuc, TrangThaiSanPham? TrangThai,
    TinhTrangTonKho? TinhTrang, int Trang = 1, int KichThuoc = 10);
public record BoLocCanhBao(string? TimKiem, int? IdDanhMuc, TinhTrangTonKho? TinhTrang,
    int Trang = 1, int KichThuoc = 10);
public record BoLocBienDong(string? TimKiem, int? SanPhamId, string? MaChungTu, LoaiBienDongKho? LoaiBienDong,
    int? NguoiThucHienId, DateOnly? TuNgay, DateOnly? DenNgay, int Trang = 1, int KichThuoc = 10);
public record TrangDuLieuKho<T>(IReadOnlyList<T> DuLieu, int TongKetQua, int Trang, int KichThuoc);

public class PhanHoiTonKho
{
    public int Id { get; init; }
    public required string Ma { get; init; }
    public required string Ten { get; init; }
    public int IdDanhMuc { get; init; }
    public required string TenDanhMuc { get; init; }
    public required string DonViTinh { get; init; }
    public int? SoLuongTonKho { get; init; }
    public int TonKhoToiThieu { get; init; }
    public DateTime? NgayCapNhat { get; init; }
    public TrangThaiSanPham TrangThai { get; init; }
    public TinhTrangTonKho TinhTrang { get; init; }
    public LoiDuLieuTonKho? LoiDuLieu { get; init; }
    public bool ThuocPhamViCanhBao => TrangThai == TrangThaiSanPham.DangKinhDoanh;
}

public record ThongKeTonKho(int TongSanPham, int DangKinhDoanh, int DuHang, int TonThap, int HetHang,
    int TongCanhBao, int BatThuongDangKinhDoanh, int TongBatThuong);
public record ChungTuBienDong(int Id, string Ma, LoaiBienDongKho Loai, LoaiPhieuNhap? LoaiPhieuNhap);
public record PhanHoiBienDong([property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] long Id,
    int SanPhamId, string MaSanPham, string TenSanPham, string DonViTinh, LoaiBienDongKho LoaiBienDong,
    int SoLuongThayDoi, int TonTruoc, int TonSau, DateTime ThoiGian, int NguoiThucHienId,
    string NguoiThucHien, ChungTuBienDong? ChungTu, string? GhiChu);
public record KetQuaLichSuKho(bool TimThay, TrangDuLieuKho<PhanHoiBienDong>? TrangDuLieu);
