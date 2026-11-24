using WarehouseBackend.DTOs;

namespace WarehouseBackend.Interfaces;

public interface IDanhBaService
{
    Task<TrangDanhBa?> LayDanhSachAsync(BoLocDanhBa boLoc);
    Task<PhanHoiDanhBa?> LayTheoIdAsync(int id);
    Task<IReadOnlyList<LuaChonDanhBa>> LayDangHoatDongAsync();
    Task<KetQuaDanhBa> TaoAsync(YeuCauTaoDanhBa yeuCau);
    Task<KetQuaDanhBa> CapNhatAsync(int id, YeuCauCapNhatDanhBa yeuCau);
    Task<KetQuaDanhBa> ThayDoiTrangThaiAsync(int id, bool trangThai);
}

public interface IDanhMucService : IDanhBaService { }
public interface IDonViTinhService : IDanhBaService { }
public interface INhaCungCapService : IDanhBaService { }
