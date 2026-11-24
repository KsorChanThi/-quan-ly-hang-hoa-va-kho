using WarehouseBackend.Models;

namespace WarehouseBackend.DTOs;

public record NguoiThucHienXuat(int Id, bool CoQuyenXuLy);
public record DongXuat(int SanPhamId, int SoLuong, string? GhiChu);
public record NoiDungXuat(LoaiLyDoXuat? LoaiLyDoXuat, string? LyDoChiTiet, string? GhiChu,
    IReadOnlyList<DongXuat?>? ChiTiet, byte[]? PhienBan = null);
public record LyDoXuLyXuat(string? LyDo);
public record BoLocPhieuXuat(string? TimKiem, LoaiLyDoXuat? LoaiLyDoXuat,
    TrangThaiPhieuXuat? TrangThai, DateOnly? TuNgay, DateOnly? DenNgay, int Trang = 1, int KichThuoc = 10);
public record DinhDanhXuat(int Id, string Ten);
public record PhanHoiPhieuXuat(int Id, string MaPhieuXuat, LoaiLyDoXuat LoaiLyDoXuat,
    TrangThaiPhieuXuat TrangThai, DinhDanhXuat NguoiLap, DateTime NgayLap, DateTime? NgayCapNhat, int SoDong);
public record PhanHoiDongXuat(int SanPhamId, string Ma, string Ten, string DonViTinh, int SoLuong, string? GhiChu);
public record ChiTietXuatKho(PhanHoiPhieuXuat Phieu, DinhDanhXuat? NguoiXuLy, DinhDanhXuat? NguoiHuy,
    DateTime? NgayXuLy, DateTime? NgayHuy, string? GhiChu, string? LyDoChiTiet, string? LyDoTuChoi, string? LyDoHuy,
    byte[] PhienBan, IReadOnlyList<PhanHoiDongXuat> ChiTiet);
public record ThongKeXuat(TrangThaiPhieuXuat TrangThai, int SoLuong);
public record TrangPhieuXuat(IReadOnlyList<PhanHoiPhieuXuat> DuLieu, int TongKetQua, int Trang, int KichThuoc, IReadOnlyList<ThongKeXuat> ThongKe);
public record LuaChonSanPhamXuat(int Id, string Ma, string Ten, string DonViTinh, TrangThaiSanPham TrangThai, int SoLuongTonKho);
public record ThieuTonXuat(int SanPhamId, string Ma, string Ten, int YeuCau, int HienCo);
public enum KetQuaXuat
{
    ThanhCong, DuLieuSai, KhongTimThay, KhongCoQuyen, DaXuLy, PhienBanCu, SanPhamKhongHopLe, ThieuBanGhiTon, KhongDuTon
}
public record KetQuaPhieuXuat(KetQuaXuat TrangThai, ChiTietXuatKho? DuLieu = null, IReadOnlyList<ThieuTonXuat>? ThieuTon = null);
