using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public class AuthService(
    WarehouseDb warehouseDb,
    IPasswordHasher<TaiKhoan> passwordHasher,
    IJwtService jwtService) : IAuthService
{
    public async Task<KetQuaDangNhap> DangNhapAsync(YeuCauDangNhap yeuCauDangNhap)
    {
        if (string.IsNullOrWhiteSpace(yeuCauDangNhap.TenDangNhap)
            || string.IsNullOrWhiteSpace(yeuCauDangNhap.MatKhau))
        {
            return new(TrangThaiDangNhap.DuLieuKhongHopLe);
        }

        var taiKhoan = await warehouseDb.TaiKhoans.AsNoTracking()
            .FirstOrDefaultAsync(tk => tk.TenDangNhap == yeuCauDangNhap.TenDangNhap.Trim());

        if (taiKhoan is null)
        {
            return new(TrangThaiDangNhap.TaiKhoanKhongTonTai);
        }

        // Chỉ tiết lộ tình trạng khóa cho người đã chứng minh biết mật khẩu.
        if (!XacMinhMatKhau(taiKhoan, yeuCauDangNhap.MatKhau))
        {
            return new(TrangThaiDangNhap.SaiMatKhau);
        }

        return taiKhoan.TrangThai
            ? new(TrangThaiDangNhap.ThanhCong, TaoPhanHoi(taiKhoan))
            : new(TrangThaiDangNhap.TaiKhoanBiKhoa);
    }

    public async Task<KetQuaDoiMatKhau> DoiMatKhauAsync(int taiKhoanId, YeuCauDoiMatKhau yeuCau)
    {
        var taiKhoan = await warehouseDb.TaiKhoans.AsNoTracking()
            .SingleOrDefaultAsync(tk => tk.Id == taiKhoanId && tk.TrangThai);

        if (taiKhoan is null)
        {
            return new(TrangThaiDoiMatKhau.PhienKhongHopLe);
        }

        if (!XacMinhMatKhau(taiKhoan, yeuCau.MatKhauHienTai))
        {
            return new(TrangThaiDoiMatKhau.SaiMatKhauHienTai);
        }

        if (!QuyTacMatKhau.HopLe(yeuCau.MatKhauMoi) || XacMinhMatKhau(taiKhoan, yeuCau.MatKhauMoi))
        {
            return new(TrangThaiDoiMatKhau.MatKhauMoiKhongHopLe);
        }

        var matKhauHashMoi = passwordHasher.HashPassword(taiKhoan, yeuCau.MatKhauMoi);
        var ngayCapNhat = DateTime.UtcNow;

        // Điều kiện cập nhật ngăn hai yêu cầu cùng ghi đè một mật khẩu hoặc dùng quyền cũ.
        var soDong = await warehouseDb.TaiKhoans
            .Where(tk => tk.Id == taiKhoanId && tk.TrangThai && tk.VaiTro == taiKhoan.VaiTro
                && tk.PhienBanXacThuc == taiKhoan.PhienBanXacThuc && tk.MatKhauHash == taiKhoan.MatKhauHash)
            .ExecuteUpdateAsync(capNhat => capNhat
                .SetProperty(tk => tk.MatKhauHash, matKhauHashMoi)
                .SetProperty(tk => tk.BatBuocDoiMatKhau, false)
                .SetProperty(tk => tk.NgayCapNhat, ngayCapNhat));

        if (soDong != 1)
        {
            return new(TrangThaiDoiMatKhau.PhienKhongHopLe);
        }

        taiKhoan.MatKhauHash = matKhauHashMoi;
        taiKhoan.BatBuocDoiMatKhau = false;
        return new(TrangThaiDoiMatKhau.ThanhCong, TaoPhanHoi(taiKhoan));
    }

    private bool XacMinhMatKhau(TaiKhoan taiKhoan, string matKhau) =>
        passwordHasher.VerifyHashedPassword(taiKhoan, taiKhoan.MatKhauHash, matKhau)
            != PasswordVerificationResult.Failed;

    private PhanHoiDangNhap TaoPhanHoi(TaiKhoan taiKhoan) => new(
        taiKhoan.Id,
        taiKhoan.TenDangNhap,
        taiKhoan.HoTen,
        taiKhoan.Email,
        taiKhoan.VaiTro.ToString(),
        jwtService.GenerateToken(taiKhoan),
        taiKhoan.BatBuocDoiMatKhau
    );
}
