using Microsoft.AspNetCore.Mvc;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Controllers;

[Route("api/units")]
public sealed class DonViTinhController(IDonViTinhService service)
    : DanhBaController(service, "Đơn vị tính vẫn được sản phẩm đang kinh doanh sử dụng.")
{
}
