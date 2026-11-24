using WarehouseBackend.DTOs;

namespace WarehouseBackend.Interfaces;

public interface IBaoCaoService
{
    Task<KetQuaBaoCao> LayBaoCaoAsync(string loai, BoLocBaoCao loc, bool xuatExcel, CancellationToken huy);
}
