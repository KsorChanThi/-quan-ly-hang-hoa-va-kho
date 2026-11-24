using WarehouseBackend.DTOs;

namespace WarehouseBackend.Interfaces;

public interface ITaiKhoanService
{
    Task<DanhSachTaiKhoan?> LayDanhSachAsync(BoLocTaiKhoan boLoc);
    Task<PhanHoiTaiKhoan?> LayTheoIdAsync(int id);
    Task<KetQuaTaoTaiKhoan> TaoTaiKhoanAsync(YeuCauTaoTaiKhoan yeuCau, int? adminId = null);
    Task<KetQuaTaiKhoan> CapNhatAsync(int adminId, int id, YeuCauCapNhatTaiKhoan yeuCau);
    Task<KetQuaTaiKhoan> CapNhatHoSoAsync(int id, YeuCauCapNhatHoSo yeuCau);
    Task<KetQuaTaiKhoan> KhoaTaiKhoanAsync(int adminId, int id);
    Task<KetQuaTaiKhoan> MoKhoaTaiKhoanAsync(int adminId, int id);
    Task<KetQuaTaiKhoan> DatLaiMatKhauAsync(int adminId, int id, YeuCauDatLaiMatKhau yeuCau);
}
