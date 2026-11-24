using WarehouseBackend.DTOs;

namespace WarehouseBackend.Interfaces;

public interface IPhieuNhapService
{
    Task<TrangPhieuNhap?> LayDanhSachAsync(BoLocPhieuNhap boLoc);
    Task<ChiTietNhapKho?> LayTheoIdAsync(int id);
    Task<KetQuaPhieuNhap> TaoPhieuNhapAsync(NguoiThucHienNhap nguoi, TaoPhieuNhap yeuCau);
    Task<KetQuaPhieuNhap> CapNhatPhieuNhapAsync(int id, NguoiThucHienNhap nguoi, SuaPhieuNhap yeuCau);
    Task<KetQuaPhieuNhap> DuyetPhieuNhapAsync(int id, NguoiThucHienNhap nguoi);
    Task<KetQuaPhieuNhap> TuChoiPhieuNhapAsync(int id, NguoiThucHienNhap nguoi, string? lyDo);
    Task<KetQuaPhieuNhap> HuyPhieuNhapAsync(int id, NguoiThucHienNhap nguoi, string? lyDo);
}
