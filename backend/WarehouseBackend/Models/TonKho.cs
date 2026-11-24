using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Models;

public class TonKho
{
    [Key] // Vừa làm khóa chính (1 Sản phẩm chỉ có 1 dòng tồn kho), vừa làm khóa ngoại
    public int IdSanPham { get; set; }

    [ForeignKey(nameof(IdSanPham))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public SanPham SanPham { get; set; } = null!;

    [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn kho không được âm")]
    public int SoLuongTonKho { get; set; } = 0;

    public DateTime NgayCapNhat { get; set; } = DateTime.UtcNow;

    [Timestamp] // Bắt buộc phải có để EF Core tự động bật cơ chế chống xung đột đồng thời
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}