using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Models;

// Đảm bảo trên cùng 1 phiếu nhập, mỗi sản phẩm chỉ xuất hiện 1 dòng (tùy chọn)
[Index(nameof(PhieuNhapId), nameof(SanPhamId), IsUnique = true)]
public class ChiTietPhieuNhap
{
    [Key]
    public int Id { get; set; }

    public int PhieuNhapId { get; set; }
    [ForeignKey(nameof(PhieuNhapId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public PhieuNhap PhieuNhap { get; set; } = null!;

    public int SanPhamId { get; set; }
    [ForeignKey(nameof(SanPhamId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public SanPham SanPham { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Số lượng nhập phải lớn hơn 0")]
    public int SoLuong { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue, ErrorMessage = "Đơn giá không được âm")]
    public decimal DonGia { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue, ErrorMessage = "Thành tiền không được âm")]
    public decimal ThanhTien { get; set; }

    [MaxLength(250)]
    public string? GhiChu { get; set; }
}