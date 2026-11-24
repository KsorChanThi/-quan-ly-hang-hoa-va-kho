using Microsoft.AspNetCore.Mvc;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Controllers;

[Route("api/categories")]
public sealed class DanhMucController(IDanhMucService service)
    : DanhBaController(service, "Danh mục vẫn được sản phẩm đang kinh doanh sử dụng.")
{
}
