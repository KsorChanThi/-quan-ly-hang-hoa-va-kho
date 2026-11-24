using WarehouseBackend.Models;

namespace WarehouseBackend.DTOs;

public record BoLocKyBaoCao(DateOnly? TuNgay, DateOnly? DenNgay, string? Ky);
public record KyBaoCao(DateOnly TuNgay, DateOnly DenNgay, DateTime BatDauUtc, DateTime KetThucUtc);
public record TongQuanDashboard(ThongKeTonKho TonKho, int NhapChoDuyet, int XuatChoDuyet,
    IReadOnlyList<PhanHoiTonKho> CanhBao);
public record MocHoatDong(DateOnly Ngay, int SoPhieuNhap, int SoPhieuXuat);
public record HoatDongDashboard(KyBaoCao Ky, bool TheoThang, int SoPhieuNhap, int SoPhieuXuat,
    decimal GiaTriNhap, decimal GiaTriNhapNcc, decimal GiaTriNhapDauKy, IReadOnlyList<MocHoatDong> BieuDo);
