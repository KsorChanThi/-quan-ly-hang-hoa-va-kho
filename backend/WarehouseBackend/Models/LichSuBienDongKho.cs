using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Models;

public enum LoaiBienDongKho
{
    Nhap = 0,         // Nhập kho (tăng tồn)
    Xuat = 1,         // Xuất kho (giảm tồn)
    DieuChinh = 2     // Kiểm kê / điều chỉnh chênh lệch (dự phòng mở rộng sau này)
}

// Đánh Index kép giúp lọc lịch sử thẻ kho của 1 sản phẩm theo thời gian cực nhanh
[Index(nameof(SanPhamId), nameof(ThoiGian))]
public class LichSuBienDongKho
{
    // Khóa chính kiểu long vì lịch sử phát sinh liên tục qua nhiều năm
    [Key]
    public long Id { get; set; }

    // Sản phẩm có sự thay đổi số lượng tồn
    public int SanPhamId { get; set; }

    // Loại biến động: Nhap hoặc Xuat
    public LoaiBienDongKho LoaiBienDong { get; set; }

    // Phiếu nhập gây ra biến động (null nếu là xuất kho)
    public int? PhieuNhapId { get; set; }

    // Phiếu xuất gây ra biến động (null nếu là nhập kho)
    public int? PhieuXuatId { get; set; }

    // Số lượng thay đổi có dấu: Dương (+) nếu Nhập, Âm (-) nếu Xuất
    // Lưu ý: Không gắn [Range(0, ...)] vì giá trị có thể âm
    public int SoLuongThayDoi { get; set; }

    // Số lượng tồn trước khi thực hiện nghiệp vụ (không được âm)
    [Range(0, int.MaxValue, ErrorMessage = "Tồn trước không được âm")]
    public int TonTruoc { get; set; }

    // Số lượng tồn sau khi thực hiện nghiệp vụ (không được âm)
    [Range(0, int.MaxValue, ErrorMessage = "Tồn sau không được âm")]
    public int TonSau { get; set; }

    // Tài khoản duyệt phiếu và làm phát sinh biến động
    public int NguoiThucHienId { get; set; }

    // Thời điểm ghi nhận biến động
    public DateTime ThoiGian { get; set; } = DateTime.UtcNow;

    // Ghi chú nhanh nếu cần đối soát (tùy chọn)
    [MaxLength(250)]
    public string? GhiChu { get; set; }

    // Navigation properties
    [ForeignKey(nameof(SanPhamId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public SanPham SanPham { get; set; } = null!;

    [ForeignKey(nameof(PhieuNhapId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public PhieuNhap? PhieuNhap { get; set; }

    [ForeignKey(nameof(PhieuXuatId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public PhieuXuat? PhieuXuat { get; set; }

    [ForeignKey(nameof(NguoiThucHienId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public TaiKhoan NguoiThucHien { get; set; } = null!;
}