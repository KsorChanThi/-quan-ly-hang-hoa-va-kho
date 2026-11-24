using WarehouseBackend.DTOs;

namespace WarehouseBackend.Interfaces;

public interface ITonKhoService
{
    Task<TrangDuLieuKho<PhanHoiTonKho>?> LayDanhSachTonKhoAsync(BoLocTonKho loc, CancellationToken huy);
    Task<PhanHoiTonKho?> LayChiTietTonKhoAsync(int id, CancellationToken huy);
    Task<ThongKeTonKho> LayThongKeTonKhoAsync(CancellationToken huy);
    Task<TrangDuLieuKho<PhanHoiTonKho>?> LayDanhSachCanhBaoAsync(BoLocCanhBao loc, CancellationToken huy);
    Task<KetQuaLichSuKho?> LayLichSuBienDongAsync(BoLocBienDong loc, int? sanPhamId, CancellationToken huy);
}
