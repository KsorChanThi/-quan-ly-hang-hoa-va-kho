using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Models;

[Index(nameof(MaNhaCungCap), IsUnique = true)]
public class NhaCungCap
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string MaNhaCungCap { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)] // Tên công ty thực tế hay dài (VD: Công ty TNHH Thương mại và Dịch vụ...), để 150-200 cho thoải mái
    public string TenNhaCungCap { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? MaSoThue { get; set; }

    [MaxLength(20)]
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
    public string? SoDienThoai { get; set; }

    [MaxLength(100)]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
    public string? Email { get; set; }

    [MaxLength(250)]
    public string? DiaChi { get; set; }

    [MaxLength(100)]
    public string? NguoiLienHe { get; set; }

    public bool TrangThai { get; set; } = true; // true: Đang hợp tác, false: Ngừng hợp tác

    public DateTime NgayTao { get; set; } = DateTime.UtcNow;

    public DateTime? NgayCapNhat { get; set; }

    // Navigation property: 1 Nhà cung cấp có nhiều Phiếu nhập
    public ICollection<PhieuNhap> PhieuNhaps { get; set; } = new List<PhieuNhap>();
}