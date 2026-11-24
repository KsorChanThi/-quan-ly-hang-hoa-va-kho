using Microsoft.AspNetCore.Mvc;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Controllers;

[Route("api/suppliers")]
public sealed class NhaCungCapController(INhaCungCapService service)
    : DanhBaController(service, "Nhà cung cấp vẫn còn phiếu nhập chờ duyệt.")
{
}
