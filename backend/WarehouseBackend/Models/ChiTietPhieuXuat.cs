using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Models;

// Đảm bảo trên cùng 1 phiếu xuất, mỗi sản phẩm chỉ xuất hiện 1 dòng duy nhất
[Index(nameof(PhieuXuatId), nameof(SanPhamId), IsUnique = true)]
public class ChiTietPhieuXuat
{
    // Khóa chính, định danh duy nhất của dòng chi tiết
    [Key]
    public int Id { get; set; }

    // Khóa ngoại đến phiếu xuất chứa dòng chi tiết này
    public int PhieuXuatId { get; set; }

    // Khóa ngoại đến sản phẩm được xuất
    public int SanPhamId { get; set; }

    // Số lượng sản phẩm cần xuất (bắt buộc lớn hơn 0)
    [Range(1, int.MaxValue, ErrorMessage = "Số lượng xuất phải lớn hơn 0")]
    public int SoLuong { get; set; }

    // Ghi chú riêng cho từng dòng sản phẩm (tùy chọn)
    [MaxLength(250)]
    public string? GhiChu { get; set; }

    // Navigation property đến phiếu xuất
    [ForeignKey(nameof(PhieuXuatId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public PhieuXuat PhieuXuat { get; set; } = null!;

    // Navigation property đến sản phẩm
    [ForeignKey(nameof(SanPhamId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public SanPham SanPham { get; set; } = null!;
}