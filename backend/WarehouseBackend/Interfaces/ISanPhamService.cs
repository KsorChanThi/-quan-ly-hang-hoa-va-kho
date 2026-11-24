using WarehouseBackend.DTOs;
using WarehouseBackend.Models;

namespace WarehouseBackend.Interfaces;

public interface ISanPhamService
{
    Task<TrangSanPham?> LayDanhSachAsync(BoLocSanPham boLoc);
    Task<PhanHoiSanPham?> LayTheoIdAsync(int id);
    Task<IReadOnlyList<LuaChonSanPham>> LayDanhSachDangKinhDoanhAsync();
    Task<PhanHoiThaoTacSanPham> TaoSanPhamAsync(TaoSanPham yeuCau);
    Task<PhanHoiThaoTacSanPham> CapNhatAsync(int id, ThongTinSanPham yeuCau);
    Task<PhanHoiThaoTacSanPham> ThayDoiTrangThaiAsync(int id, TrangThaiSanPham trangThai);
    Task<PhanHoiThaoTacSanPham> CapNhatHinhAnhAsync(int id, Stream duLieu, long kichThuoc);
    Task<PhanHoiThaoTacSanPham> XoaHinhAnhAsync(int id);
    Task<AnhSanPham?> LayHinhAnhAsync(int id);
}

public record AnhSanPham(Stream DuLieu, string KieuNoiDung);

public interface ILuuAnhSanPham
{
    Task<string?> LuuAsync(Stream duLieu, long kichThuoc);
    AnhSanPham? Mo(string maAnh);
    void Xoa(string maAnh);
}
