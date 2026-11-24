using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
namespace WarehouseBackend.Models;


[Index(nameof(MaDanhMuc), IsUnique = true)] // Đảm bảo rằng MaDanhMuc là duy nhất trong cơ sở dữ liệu
public class DanhMuc
{
    [Key]
  public int Id { get; set; }
  [Required]
  [MaxLength(100)]
  public string MaDanhMuc { get; set; } = string.Empty;
  [Required]
  [MaxLength(200)]
  public string TenDanhMuc { get; set; } = string.Empty;
  [MaxLength(1000)]
  public string? MoTa { get; set; }
  public DateTime NgayTao { get; set; } = DateTime.UtcNow;
  public bool TrangThai { get; set; } = true; // true: đang hoạt động, false: đã ngừng hoạt động
    public DateTime? NgayCapNhat { get; set; }
    public ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>(); // tham chiếu ngược lại từ DanhMuc đến các sản phẩm thuộc danh mục này
}