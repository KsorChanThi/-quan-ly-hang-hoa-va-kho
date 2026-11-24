using WarehouseBackend.Models;

namespace WarehouseBackend.DTOs;

public record BoLocBaoCao(DateOnly? TuNgay, DateOnly? DenNgay, string? Ky, string? TimKiem, string? MaPhieu,
    int? IdDanhMuc, int? NhaCungCapId, LoaiPhieuNhap? LoaiNhap, LoaiLyDoXuat? LyDoXuat,
    TrangThaiSanPham? TrangThai, TinhTrangTonKho? TinhTrang, string? CheDo, int Trang = 1, int KichThuoc = 20);
public record CotBaoCao(string TieuDe, string Kieu = "text");
public record DongBaoCao(object?[] GiaTri, int? PhieuId = null);
public record BangBaoCao(string Ten, string TieuDe, IReadOnlyList<CotBaoCao> Cot, IReadOnlyList<DongBaoCao> DuLieu,
    int TongKetQua);
public record ChiSoBaoCao(string Ten, decimal GiaTri, string Kieu = "number");
public record PhanHoiBaoCao(string TieuDe, KyBaoCao? Ky, DateTimeOffset ThoiDiem, int Trang, int KichThuoc,
    IReadOnlyList<string> BoLoc, IReadOnlyList<ChiSoBaoCao> ThongKe, IReadOnlyList<BangBaoCao> Bang);
public record KetQuaBaoCao(PhanHoiBaoCao? DuLieu, string? MaLoi = null, string? ThongBao = null);
