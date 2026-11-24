using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Models;

public enum LoaiLyDoXuat
{
    BoSungQuay = 0,    // Xuất bổ sung ra quầy bán hàng
    HangHong = 1,      // Xuất hủy hàng hư hỏng, hết hạn
    SuDungNoiBo = 2,   // Xuất sử dụng nội bộ
    Khac = 3           // Lý do khác (bắt buộc nhập chi tiết)
}

public enum TrangThaiPhieuXuat
{
    ChoDuyet = 0,      // Chờ duyệt (chưa trừ tồn kho)
    DaDuyet = 1,       // Đã duyệt (đã trừ tồn kho)
    TuChoi = 2,        // Từ chối duyệt
    DaHuy = 3          // Đã hủy phiếu
}

[Index(nameof(MaPhieuXuat), IsUnique = true)]
public class PhieuXuat
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string MaPhieuXuat { get; set; } = string.Empty;

    // 1. Nhóm lý do chính (dùng để lọc và thống kê báo cáo)
    public LoaiLyDoXuat LoaiLyDoXuat { get; set; } = LoaiLyDoXuat.BoSungQuay;

    // 2. Diễn giải cụ thể do nhân viên tự nhập (VD: "Xuất cho quầy 2", "Hỏng do ngập nước")
    [MaxLength(250)]
    public string? LyDoChiTiet { get; set; }

    // Tài khoản tạo phiếu
    public int NguoiLapId { get; set; }

    // Tài khoản duyệt hoặc từ chối phiếu
    public int? NguoiXuLyId { get; set; }

    // Tài khoản hủy phiếu
    public int? NguoiHuyId { get; set; }

    // Trạng thái phiếu xuất
    public TrangThaiPhieuXuat TrangThai { get; set; } = TrangThaiPhieuXuat.ChoDuyet;

    // Thời điểm tạo phiếu
    public DateTime NgayLap { get; set; } = DateTime.UtcNow;

    // Thời điểm chỉnh sửa nội dung gần nhất, null nếu chưa từng sửa.
    public DateTime? NgayCapNhat { get; set; }

    // Thời điểm duyệt hoặc từ chối
    public DateTime? NgayXuLy { get; set; }

    // Thời điểm hủy phiếu
    public DateTime? NgayHuy { get; set; }

    // Ghi chú bổ sung chung cho phiếu
    [MaxLength(500)]
    public string? GhiChu { get; set; }

    // Lý do từ chối phiếu
    [MaxLength(500)]
    public string? LyDoTuChoi { get; set; }

    // Lý do hủy phiếu
    [MaxLength(500)]
    public string? LyDoHuy { get; set; }

    // SQL Server tự cập nhật giá trị rowversion để chống xung đột đồng thời
    [Timestamp]
    public byte[] PhienBan { get; set; } = Array.Empty<byte>();

    // Navigation properties đến các tài khoản
    [ForeignKey(nameof(NguoiLapId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public TaiKhoan NguoiLap { get; set; } = null!;

    [ForeignKey(nameof(NguoiXuLyId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public TaiKhoan? NguoiXuLy { get; set; }

    [ForeignKey(nameof(NguoiHuyId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public TaiKhoan? NguoiHuy { get; set; }

    // Một phiếu xuất có nhiều dòng chi tiết
    public ICollection<ChiTietPhieuXuat> ChiTietPhieuXuats { get; set; } = new List<ChiTietPhieuXuat>();
    // Một phiếu xuất có nhiều dòng lịch sử biến động kho
    public ICollection<LichSuBienDongKho> LichSuBienDongKhos { get; set; } = new List<LichSuBienDongKho>();
}