using WarehouseBackend.Models;

namespace WarehouseBackend.DTOs;

public record NguoiThucHienNhap(int Id, bool CoQuyenXuLy);
public record DongNhap(int SanPhamId, int SoLuong, decimal? DonGia, string? GhiChu);
public record NoiDungNhap(int? NhaCungCapId, string? GhiChu, IReadOnlyList<DongNhap?>? ChiTiet);
public record TaoPhieuNhap(LoaiPhieuNhap? LoaiPhieuNhap, int? NhaCungCapId, string? GhiChu,
    IReadOnlyList<DongNhap?>? ChiTiet) : NoiDungNhap(NhaCungCapId, GhiChu, ChiTiet);
public record SuaPhieuNhap(int? NhaCungCapId, string? GhiChu, IReadOnlyList<DongNhap?>? ChiTiet,
    byte[]? PhienBan) : NoiDungNhap(NhaCungCapId, GhiChu, ChiTiet);
public record LyDoXuLyNhap(string? LyDo);

public record BoLocPhieuNhap(string? TimKiem, LoaiPhieuNhap? LoaiPhieuNhap,
    TrangThaiPhieuNhap? TrangThai, int? NhaCungCapId, DateOnly? TuNgay, DateOnly? DenNgay,
    int Trang = 1, int KichThuoc = 10);
public record LuaChonNhapKho(int Id, string Ten);
public record PhanHoiPhieuNhap(int Id, string MaPhieuNhap, LoaiPhieuNhap LoaiPhieuNhap,
    TrangThaiPhieuNhap TrangThai, LuaChonNhapKho? NhaCungCap, LuaChonNhapKho NguoiLap,
    DateTime NgayLap, DateTime? NgayCapNhat, decimal TongTien);
public record PhanHoiDongNhap(int SanPhamId, string Ma, string Ten, string DonViTinh,
    int SoLuong, decimal DonGia, decimal ThanhTien, string? GhiChu);
public record ChiTietNhapKho(PhanHoiPhieuNhap Phieu, LuaChonNhapKho? NguoiXuLy, LuaChonNhapKho? NguoiHuy,
    DateTime? NgayXuLy, DateTime? NgayHuy, string? GhiChu, string? LyDoTuChoi, string? LyDoHuy,
    byte[] PhienBan, IReadOnlyList<PhanHoiDongNhap> ChiTiet);
public record ThongKeNhap(TrangThaiPhieuNhap TrangThai, int SoLuong);
public record TrangPhieuNhap(IReadOnlyList<PhanHoiPhieuNhap> DuLieu, int TongKetQua, int Trang, int KichThuoc,
    IReadOnlyList<ThongKeNhap> ThongKe, decimal TongDaNhap);

public enum KetQuaNhap
{
    ThanhCong, DuLieuSai, KhongTimThay, KhongCoQuyen, DaXuLy, PhienBanCu,
    NhaCungCapKhongHopLe, SanPhamKhongHopLe, KhongDuDieuKienDauKy, ThieuTonKho, VuotGioiHanTonKho
}
public record KetQuaPhieuNhap(KetQuaNhap TrangThai, ChiTietNhapKho? DuLieu = null);
