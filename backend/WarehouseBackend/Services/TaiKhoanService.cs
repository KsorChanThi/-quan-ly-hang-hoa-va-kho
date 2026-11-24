using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public class TaiKhoanService(
    WarehouseDb warehouseDb, IPasswordHasher<TaiKhoan> passwordHasher) : ITaiKhoanService
{
    public async Task<DanhSachTaiKhoan?> LayDanhSachAsync(BoLocTaiKhoan boLoc)
    {
        if (boLoc.Trang < 1 || boLoc.KichThuoc is < 1 or > 100
            || (long)(boLoc.Trang - 1) * boLoc.KichThuoc > int.MaxValue
            || boLoc.TimKiem?.Length > 256
            || (boLoc.VaiTro is { } vaiTro && !Enum.IsDefined(vaiTro)))
        {
            return null;
        }

        var tatCa = warehouseDb.TaiKhoans.AsNoTracking();
        var thongKe = await tatCa.GroupBy(tk => tk.TrangThai)
            .Select(nhom => new { HoatDong = nhom.Key, SoLuong = nhom.Count() }).ToListAsync();
        int dangHoatDong = thongKe.SingleOrDefault(nhom => nhom.HoatDong)?.SoLuong ?? 0;
        int biKhoa = thongKe.SingleOrDefault(nhom => !nhom.HoatDong)?.SoLuong ?? 0;
        var truyVan = tatCa;
        if (boLoc.TimKiem?.Trim() is { Length: > 0 } tuKhoa)
        {
            truyVan = truyVan.Where(tk => tk.TenDangNhap.Contains(tuKhoa)
                || tk.HoTen.Contains(tuKhoa) || tk.Email.Contains(tuKhoa));
        }
        if (boLoc.VaiTro is { } vaiTroLoc)
        {
            truyVan = truyVan.Where(tk => tk.VaiTro == vaiTroLoc);
        }
        if (boLoc.TrangThai is { } trangThai)
        {
            truyVan = truyVan.Where(tk => tk.TrangThai == trangThai);
        }

        var tong = await truyVan.CountAsync();
        var ds = await truyVan.OrderBy(tk => tk.Id)
            .Skip((boLoc.Trang - 1) * boLoc.KichThuoc).Take(boLoc.KichThuoc).ToListAsync();
        return new(ds.Select(TaoPhanHoi).ToList(), tong, boLoc.Trang, boLoc.KichThuoc,
            dangHoatDong + biKhoa, dangHoatDong, biKhoa);
    }

    public async Task<PhanHoiTaiKhoan?> LayTheoIdAsync(int id)
    {
        var taiKhoan = await warehouseDb.TaiKhoans.AsNoTracking().SingleOrDefaultAsync(tk => tk.Id == id);
        return taiKhoan is null ? null : TaoPhanHoi(taiKhoan);
    }

    public async Task<KetQuaTaoTaiKhoan> TaoTaiKhoanAsync(YeuCauTaoTaiKhoan yeuCau, int? adminId = null)
    {
        // Seed Admin đầu tiên thực hiện trong giao dịch riêng và chưa có người cấp tài khoản.
        if (adminId is null)
            return await TaoMoiAsync(yeuCau);

        await using var giaoDich = await warehouseDb.Database.BeginTransactionAsync();
        await KhoaGiaoDichAsync();
        if (!await LaAdminDuQuyenAsync(adminId.Value))
            return new(TrangThaiTaoTaiKhoan.KhongCoQuyen);

        var ketQua = await TaoMoiAsync(yeuCau);
        if (ketQua.TrangThai == TrangThaiTaoTaiKhoan.ThanhCong)
            await giaoDich.CommitAsync();
        return ketQua;
    }

    private async Task<KetQuaTaoTaiKhoan> TaoMoiAsync(YeuCauTaoTaiKhoan yeuCau)
    {
        if (!TextHopLe(yeuCau.TenDangNhap, 100) || !HoSoHopLe(yeuCau.HoTen, yeuCau.Email, yeuCau.SoDienThoai))
            return new(TrangThaiTaoTaiKhoan.DuLieuKhongHopLe);
        if (!Enum.IsDefined(yeuCau.VaiTro))
            return new(TrangThaiTaoTaiKhoan.VaiTroKhongHopLe);
        if (!QuyTacMatKhau.HopLe(yeuCau.MatKhau))
            return new(TrangThaiTaoTaiKhoan.MatKhauKhongHopLe);

        var taiKhoan = new TaiKhoan
        {
            TenDangNhap = yeuCau.TenDangNhap.Trim(),
            VaiTro = yeuCau.VaiTro,
            TrangThai = true,
            BatBuocDoiMatKhau = true,
            PhienBanXacThuc = Guid.NewGuid()
        };
        GanHoSo(taiKhoan, new(yeuCau.HoTen, yeuCau.Email, yeuCau.SoDienThoai));
        if (await warehouseDb.TaiKhoans.AnyAsync(tk => tk.TenDangNhap == taiKhoan.TenDangNhap))
            return new(TrangThaiTaoTaiKhoan.TrungTenDangNhap);
        if (await TrungEmailAsync(taiKhoan))
            return new(TrangThaiTaoTaiKhoan.TrungEmail);

        taiKhoan.MatKhauHash = passwordHasher.HashPassword(taiKhoan, yeuCau.MatKhau);
        warehouseDb.TaiKhoans.Add(taiKhoan);
        try
        {
            await warehouseDb.SaveChangesAsync();
            return new(TrangThaiTaoTaiKhoan.ThanhCong, TaoPhanHoi(taiKhoan));
        }
        catch (DbUpdateException ex) when (LaLoiTrung(ex))
        {
            warehouseDb.Entry(taiKhoan).State = EntityState.Detached;
            // Phân loại theo index của SQL Server để phản hồi đúng khi hai yêu cầu ghi cùng lúc.
            return new(ex.InnerException!.Message.Contains("IX_TaiKhoans_TenDangNhap", StringComparison.Ordinal)
                ? TrangThaiTaoTaiKhoan.TrungTenDangNhap : TrangThaiTaoTaiKhoan.TrungEmail);
        }
    }

    public Task<KetQuaTaiKhoan> CapNhatAsync(int adminId, int id, YeuCauCapNhatTaiKhoan yeuCau)
    {
        if (yeuCau.VaiTro is not { } vaiTro || !Enum.IsDefined(vaiTro))
            return Task.FromResult(new KetQuaTaiKhoan(TrangThaiTaiKhoan.DuLieuKhongHopLe));
        return CapNhatHoSoVaVaiTroAsync(adminId, id, new(yeuCau.HoTen, yeuCau.Email, yeuCau.SoDienThoai), vaiTro);
    }

    public Task<KetQuaTaiKhoan> CapNhatHoSoAsync(int id, YeuCauCapNhatHoSo yeuCau) =>
        CapNhatHoSoVaVaiTroAsync(null, id, yeuCau, null);

    public Task<KetQuaTaiKhoan> KhoaTaiKhoanAsync(int adminId, int id) =>
        DoiTrangThaiAsync(adminId, id, false);

    public Task<KetQuaTaiKhoan> MoKhoaTaiKhoanAsync(int adminId, int id) =>
        DoiTrangThaiAsync(adminId, id, true);

    public Task<KetQuaTaiKhoan> DatLaiMatKhauAsync(int adminId, int id, YeuCauDatLaiMatKhau yeuCau)
    {
        if (adminId == id)
            return Task.FromResult(new KetQuaTaiKhoan(TrangThaiTaiKhoan.TuDatLaiMatKhau));
        if (!QuyTacMatKhau.HopLe(yeuCau.MatKhau))
            return Task.FromResult(new KetQuaTaiKhoan(TrangThaiTaiKhoan.MatKhauKhongHopLe));

        return GhiAsync(adminId, id, taiKhoan =>
        {
            taiKhoan.MatKhauHash = passwordHasher.HashPassword(taiKhoan, yeuCau.MatKhau);
            taiKhoan.BatBuocDoiMatKhau = true;
            taiKhoan.PhienBanXacThuc = Guid.NewGuid();
            return Task.FromResult(TrangThaiTaiKhoan.ThanhCong);
        });
    }

    private Task<KetQuaTaiKhoan> CapNhatHoSoVaVaiTroAsync(
        int? adminId, int id, YeuCauCapNhatHoSo yeuCau, VaiTroTaiKhoan? vaiTro)
    {
        if (!HoSoHopLe(yeuCau.HoTen, yeuCau.Email, yeuCau.SoDienThoai))
            return Task.FromResult(new KetQuaTaiKhoan(TrangThaiTaiKhoan.DuLieuKhongHopLe));

        return GhiAsync(adminId, id, async taiKhoan =>
        {
            if (vaiTro is { } vaiTroMoi && vaiTroMoi != taiKhoan.VaiTro)
            {
                if (await LaAdminCuoiAsync(taiKhoan))
                    return TrangThaiTaiKhoan.AdminCuoiCung;
                taiKhoan.VaiTro = vaiTroMoi;
                taiKhoan.PhienBanXacThuc = Guid.NewGuid();
            }

            GanHoSo(taiKhoan, yeuCau);
            return await TrungEmailAsync(taiKhoan) ? TrangThaiTaiKhoan.TrungEmail : TrangThaiTaiKhoan.ThanhCong;
        });
    }

    private Task<KetQuaTaiKhoan> DoiTrangThaiAsync(int adminId, int id, bool trangThai)
    {
        if (!trangThai && adminId == id)
            return Task.FromResult(new KetQuaTaiKhoan(TrangThaiTaiKhoan.TuKhoa));

        return GhiAsync(adminId, id, async taiKhoan =>
        {
            if (taiKhoan.TrangThai == trangThai)
                return TrangThaiTaiKhoan.ThanhCong;
            if (!trangThai && await LaAdminCuoiAsync(taiKhoan))
                return TrangThaiTaiKhoan.AdminCuoiCung;

            taiKhoan.TrangThai = trangThai;
            taiKhoan.PhienBanXacThuc = Guid.NewGuid();
            return TrangThaiTaiKhoan.ThanhCong;
        });
    }

    private async Task<KetQuaTaiKhoan> GhiAsync(
        int? adminId, int id, Func<TaiKhoan, Task<TrangThaiTaiKhoan>> capNhat)
    {
        await using var giaoDich = await warehouseDb.Database.BeginTransactionAsync();

        await KhoaGiaoDichAsync();
        if (adminId is { } nguoiThucHien && !await LaAdminDuQuyenAsync(nguoiThucHien))
            return new(TrangThaiTaiKhoan.KhongCoQuyen);

        var taiKhoan = await warehouseDb.TaiKhoans.SingleOrDefaultAsync(tk => tk.Id == id);
        if (taiKhoan is null)
            return new(TrangThaiTaiKhoan.KhongTimThay);
        if (adminId is null && (!taiKhoan.TrangThai || taiKhoan.BatBuocDoiMatKhau))
            return new(TrangThaiTaiKhoan.KhongCoQuyen);

        var trangThai = await capNhat(taiKhoan);
        if (trangThai != TrangThaiTaiKhoan.ThanhCong)
        {
            warehouseDb.Entry(taiKhoan).State = EntityState.Detached;
            return new(trangThai);
        }

        taiKhoan.NgayCapNhat = DateTime.UtcNow;
        try
        {
            await warehouseDb.SaveChangesAsync();
            await giaoDich.CommitAsync();
            return new(trangThai, TaoPhanHoi(taiKhoan));
        }
        catch (DbUpdateException ex) when (LaLoiTrung(ex))
        {
            warehouseDb.Entry(taiKhoan).State = EntityState.Detached;
            return new(TrangThaiTaiKhoan.TrungEmail);
        }
    }

    private async Task KhoaGiaoDichAsync()
    {
        // Khóa giao dịch dùng chung giữa các tiến trình API. Kiểm tra Admin cuối cùng và ghi
        // quyền hoặc trạng thái trong cùng vùng khóa để hai yêu cầu không thể cùng vượt kiểm tra.
        await warehouseDb.Database.ExecuteSqlRawAsync("""
            DECLARE @ketQua int;
            EXEC @ketQua = sys.sp_getapplock @Resource = N'Warehouse.TaiKhoan',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @ketQua < 0 THROW 51000, 'Khong the khoa giao dich tai khoan.', 1;
            """);
    }

    private Task<bool> LaAdminDuQuyenAsync(int id) =>
        warehouseDb.TaiKhoans.AnyAsync(tk =>
            tk.Id == id && tk.TrangThai && !tk.BatBuocDoiMatKhau && tk.VaiTro == VaiTroTaiKhoan.Admin);

    private async Task<bool> LaAdminCuoiAsync(TaiKhoan taiKhoan) =>
        taiKhoan.TrangThai && taiKhoan.VaiTro == VaiTroTaiKhoan.Admin
        && !await warehouseDb.TaiKhoans.AnyAsync(tk =>
            tk.Id != taiKhoan.Id && tk.TrangThai && tk.VaiTro == VaiTroTaiKhoan.Admin);

    private Task<bool> TrungEmailAsync(TaiKhoan taiKhoan) =>
        warehouseDb.TaiKhoans.AnyAsync(tk => tk.Id != taiKhoan.Id && tk.Email == taiKhoan.Email);

    private static bool LaLoiTrung(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 };

    private static void GanHoSo(TaiKhoan taiKhoan, YeuCauCapNhatHoSo yeuCau)
    {
        taiKhoan.HoTen = yeuCau.HoTen.Trim();
        taiKhoan.Email = yeuCau.Email.Trim();
        taiKhoan.SoDienThoai = yeuCau.SoDienThoai.Trim();
    }

    private static bool HoSoHopLe(string hoTen, string email, string soDienThoai) =>
        TextHopLe(hoTen, 200) && TextHopLe(email, 256) && TextHopLe(soDienThoai, 20)
        && new EmailAddressAttribute().IsValid(email.Trim()) && new PhoneAttribute().IsValid(soDienThoai.Trim());

    private static bool TextHopLe(string? giaTri, int doDai) =>
        !string.IsNullOrWhiteSpace(giaTri) && giaTri.Trim().Length <= doDai;

    private static PhanHoiTaiKhoan TaoPhanHoi(TaiKhoan tk) => new(
        tk.Id, tk.TenDangNhap, tk.HoTen, tk.Email, tk.SoDienThoai,
        tk.VaiTro.ToString(), tk.TrangThai, tk.BatBuocDoiMatKhau, tk.NgayTao, tk.NgayCapNhat);
}
