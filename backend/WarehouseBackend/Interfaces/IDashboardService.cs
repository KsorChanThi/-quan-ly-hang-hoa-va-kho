using WarehouseBackend.DTOs;

namespace WarehouseBackend.Interfaces;

public interface IDashboardService
{
    Task<TongQuanDashboard> LayThongKeTongQuanAsync(CancellationToken huy);
    Task<HoatDongDashboard?> LayBieuDoHoatDongAsync(BoLocKyBaoCao loc, CancellationToken huy);
    Task<TrangDuLieuKho<PhanHoiBienDong>> LayHoatDongGanDayAsync(CancellationToken huy);
}
