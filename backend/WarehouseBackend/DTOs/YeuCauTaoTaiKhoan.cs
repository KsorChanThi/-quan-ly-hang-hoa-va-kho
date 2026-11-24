using System.ComponentModel.DataAnnotations;
using WarehouseBackend.Models;

namespace WarehouseBackend.DTOs;

public record YeuCauTaoTaiKhoan(

    [Required]
    [MaxLength(100)]
    string TenDangNhap,

    [Required]
    [MinLength(8)]
    [MaxLength(128)]
    string MatKhau,

    [Required]
    [MaxLength(200)]
    string HoTen,

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    string Email,

    [Required]
    [Phone]
    [MaxLength(20)]
    string SoDienThoai,

    [EnumDataType(typeof(VaiTroTaiKhoan))]
    VaiTroTaiKhoan VaiTro
);