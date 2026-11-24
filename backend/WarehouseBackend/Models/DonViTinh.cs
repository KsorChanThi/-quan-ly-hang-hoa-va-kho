using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
namespace WarehouseBackend.Models;


[Index(nameof(MaDonViTinh), IsUnique = true)] // Đảm bảo rằng MaDonViTinh là duy nhất trong cơ sở dữ liệu
public class DonViTinh
{

    [Key]
    public int Id { get; set; }
    [Required]
    [MaxLength(100)]
    public string MaDonViTinh { get; set; } = string.Empty;
    [Required]
    [MaxLength(200)]
    public string TenDonViTinh { get; set; } = string.Empty;
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime? NgayCapNhat { get; set; }
    public bool TrangThai { get; set; } = true; // true: đang hoạt động, false: đã ngừng hoạt động
    public ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>(); // tham chiếu ngược lại từ DonViTinh đến các sản phẩm thuộc đơn vị tính này
}