using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Models;

public enum VaiTroTaiKhoan
{
    NhanVienKho = 0, // Chỉ được lập phiếu nhập/xuất
    ThuKho = 1,      // Được duyệt / từ chối / hủy phiếu
    Admin = 2        // Toàn quyền quản trị hệ thống
}

[Index(nameof(TenDangNhap), IsUnique = true)]
[Index(nameof(Email), IsUnique = true)]
public class TaiKhoan
{
    [Key]
    public int Id
    {
        get; set;
    }

    [Required]
    [MaxLength(100)]
    public string TenDangNhap { get; set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string MatKhauHash { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string HoTen { get; set; } = string.Empty;

    [Required]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
    [MaxLength(20)]
    public string SoDienThoai { get; set; } = string.Empty;

    public VaiTroTaiKhoan VaiTro { get; set; } = VaiTroTaiKhoan.NhanVienKho;

    public bool TrangThai { get; set; } = true; // true: Đang hoạt động, false: Đã khóa

    public DateTime NgayTao { get; set; } = DateTime.UtcNow;

    public DateTime? NgayCapNhat
    {
        get; set;
    }
    // Yêu cầu người dùng đổi mật khẩu tạm thời
    // Đổi dấu phiên khi khóa, mở khóa, đổi quyền hoặc đặt lại mật khẩu.
    public Guid PhienBanXacThuc { get; set; }

    public bool BatBuocDoiMatKhau { get; set; } = false;

    // Nối chính xác 3 danh sách với 3 thuộc tính tương ứng bên PhieuNhap
    [InverseProperty(nameof(PhieuNhap.NguoiLap))]
    public ICollection<PhieuNhap> PhieuNhaps { get; set; } = new List<PhieuNhap>();

    [InverseProperty(nameof(PhieuNhap.NguoiXuLy))]
    public ICollection<PhieuNhap> PhieuNhapsXuLy { get; set; } = new List<PhieuNhap>();

    [InverseProperty(nameof(PhieuNhap.NguoiHuy))]
    public ICollection<PhieuNhap> PhieuNhapsHuy { get; set; } = new List<PhieuNhap>();
    // Cac phieu xuat do tai khoan nay lap.
    [InverseProperty(nameof(PhieuXuat.NguoiLap))]
    public ICollection<PhieuXuat> PhieuXuatsDaLap
    {
        get; set;
    } = new List<PhieuXuat>();

    // Cac phieu xuat do tai khoan nay duyet hoac tu choi.
    [InverseProperty(nameof(PhieuXuat.NguoiXuLy))]
    public ICollection<PhieuXuat> PhieuXuatsDaXuLy
    {
        get; set;
    } = new List<PhieuXuat>();

    // Cac phieu xuat do tai khoan nay huy.
    [InverseProperty(nameof(PhieuXuat.NguoiHuy))]
    public ICollection<PhieuXuat> PhieuXuatsDaHuy
    {
        get; set;
    } = new List<PhieuXuat>();
    public ICollection<LichSuBienDongKho> LichSuBienDongKhos { get; set; } = new List<LichSuBienDongKho>();
}