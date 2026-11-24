using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Models;

public enum LoaiPhieuNhap
{
    NhapNcc = 0,     // Nhập từ nhà cung cấp
    NhapDauKy = 1    // Nhập số dư đầu kỳ
}

public enum TrangThaiPhieuNhap
{
    ChoDuyet = 0,    // Chờ duyệt (chưa cộng tồn kho)
    DaDuyet = 1,     // Đã duyệt (đã cộng tồn kho)
    TuChoi = 2,      // Từ chối duyệt
    DaHuy = 3        // Đã hủy phiếu
}

[Index(nameof(MaPhieuNhap), IsUnique = true)]
public class PhieuNhap
{
    // Khóa chính của phiếu nhập
    [Key]
    public int Id { get; set; }

    // Mã phiếu nhập duy nhất, ví dụ: PN001
    [Required]
    [MaxLength(50)]
    public string MaPhieuNhap { get; set; } = string.Empty;

    // Loại phiếu nhập: NhapNcc hoặc NhapDauKy
    public LoaiPhieuNhap LoaiPhieuNhap { get; set; } = LoaiPhieuNhap.NhapNcc;

    // Nhà cung cấp có thể null nếu nhập số dư đầu kỳ
    public int? NhaCungCapId { get; set; }

    // Tài khoản tạo phiếu
    public int NguoiLapId { get; set; }

    // Tài khoản duyệt hoặc từ chối phiếu
    public int? NguoiXuLyId { get; set; }

    // Tài khoản hủy phiếu
    public int? NguoiHuyId { get; set; }

    // Thời điểm lập phiếu
    public DateTime NgayLap { get; set; } = DateTime.UtcNow;

    // Thời điểm chỉnh sửa nội dung gần nhất, null nếu chưa từng sửa.
    public DateTime? NgayCapNhat { get; set; }

    // Thời điểm duyệt hoặc từ chối
    public DateTime? NgayXuLy { get; set; }

    // Thời điểm hủy phiếu
    public DateTime? NgayHuy { get; set; }

    // Trạng thái phiếu: ChoDuyet, DaDuyet, TuChoi, DaHuy
    public TrangThaiPhieuNhap TrangThai { get; set; } = TrangThaiPhieuNhap.ChoDuyet;

    // Tổng giá trị của các dòng chi tiết
    [Column(TypeName = "decimal(18,2)")]
    [Range(0, double.MaxValue, ErrorMessage = "Tổng tiền không được âm")]
    public decimal TongTien { get; set; } = 0m;

    [MaxLength(500)]
    public string? GhiChu { get; set; }

    [MaxLength(500)]
    public string? LyDoTuChoi { get; set; }

    [MaxLength(500)]
    public string? LyDoHuy { get; set; }

    // Giá trị kiểm soát đồng thời do SQL Server tự quản lý
    [Timestamp]
    public byte[] PhienBan { get; set; } = Array.Empty<byte>();

    // Quan hệ với nhà cung cấp
    [ForeignKey(nameof(NhaCungCapId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public NhaCungCap? NhaCungCap { get; set; }

    // Quan hệ với các tài khoản
    [ForeignKey(nameof(NguoiLapId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public TaiKhoan NguoiLap { get; set; } = null!;

    [ForeignKey(nameof(NguoiXuLyId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public TaiKhoan? NguoiXuLy { get; set; }

    [ForeignKey(nameof(NguoiHuyId))]
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public TaiKhoan? NguoiHuy { get; set; }

    // Một phiếu nhập có nhiều dòng chi tiết
    public ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; } = new List<ChiTietPhieuNhap>();
    public ICollection<LichSuBienDongKho> LichSuBienDongKhos { get; set; } = new List<LichSuBienDongKho>();
}