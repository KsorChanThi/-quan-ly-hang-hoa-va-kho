using WarehouseBackend.DTOs;

namespace WarehouseBackend.Interfaces;

public interface IXuatExcelService
{
    (Stream NoiDung, string TenTep) TaoTep(string loai, PhanHoiBaoCao baoCao, CancellationToken huy);
}
