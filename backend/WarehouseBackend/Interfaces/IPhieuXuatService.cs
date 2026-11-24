using WarehouseBackend.DTOs;
using WarehouseBackend.Models;

namespace WarehouseBackend.Interfaces;

public interface IPhieuXuatService
{
    Task<TrangPhieuXuat?> LayDanhSachAsync(BoLocPhieuXuat boLoc);
    Task<IReadOnlyList<LuaChonSanPhamXuat>?> LaySanPhamPhuHopAsync(LoaiLyDoXuat? loaiLyDoXuat);
    Task<ChiTietXuatKho?> LayTheoIdAsync(int id);
    Task<KetQuaPhieuXuat> TaoPhieuXuatAsync(NguoiThucHienXuat nguoi, NoiDungXuat yeuCau);
    Task<KetQuaPhieuXuat> CapNhatPhieuXuatAsync(int id, NguoiThucHienXuat nguoi, NoiDungXuat yeuCau);
    Task<KetQuaPhieuXuat> DuyetPhieuXuatAsync(int id, NguoiThucHienXuat nguoi);
    Task<KetQuaPhieuXuat> TuChoiPhieuXuatAsync(int id, NguoiThucHienXuat nguoi, string? lyDo);
    Task<KetQuaPhieuXuat> HuyPhieuXuatAsync(int id, NguoiThucHienXuat nguoi, string? lyDo);
}
