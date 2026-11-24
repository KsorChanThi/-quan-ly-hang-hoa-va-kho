using System.ComponentModel.DataAnnotations;
namespace WarehouseBackend.DTOs;
 public record YeuCauDangNhap([Required] string TenDangNhap, [Required] string MatKhau);
