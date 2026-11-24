using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Models;

public enum TrangThaiSanPham
{
    BanNhap = 0,
    DangKinhDoanh = 1,
    TamNgung = 2,
    DaNgungKinhDoanh = 3
}

[Index(nameof(MaSanPham), IsUnique = true)] // Đảm bảo rằng MaSanPham là duy nhất trong cơ sở dữ liệu
public class SanPham
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string MaSanPham { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string TenSanPham { get; set; } = string.Empty;

    public int IdDanhMuc { get; set; }
    [ForeignKey(nameof(IdDanhMuc))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public DanhMuc DanhMuc { get; set; } = null!;

    public int IdDonViTinh { get; set; }
    [ForeignKey(nameof(IdDonViTinh))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public DonViTinh DonViTinh { get; set; } = null!;

    [Column(TypeName = "decimal(18,2)")] // Tránh cảnh báo mất độ chính xác của EF Core
    [Range(0, double.MaxValue, ErrorMessage = "Giá nhập không được âm")]
    public decimal GiaNhap { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue, ErrorMessage = "Giá bán không được âm")]
    public decimal GiaBan { get; set; }

    [Range(0, 10000, ErrorMessage = "Số lượng tồn kho tối thiểu phải nằm trong khoảng từ 0 đến 10000")]
    public int TonKhoToiThieu { get; set; }

    [MaxLength(1000)]
    public string? MoTa { get; set; }

    public TrangThaiSanPham TrangThai { get; set; } = TrangThaiSanPham.BanNhap;

    public DateTime NgayTao { get; set; } = DateTime.UtcNow;

    public DateTime? NgayCapNhat { get; set; }

    [MaxLength(500)]
    public string? HinhAnh { get; set; }
    public TonKho? TonKho { get; set; } // Tham chiếu đến thực thể TonKho, có thể null nếu chưa có tồn kho;
    public ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; } = new List<ChiTietPhieuNhap>();
    public ICollection<ChiTietPhieuXuat> ChiTietPhieuXuats { get; set; } = new List<ChiTietPhieuXuat>();
}