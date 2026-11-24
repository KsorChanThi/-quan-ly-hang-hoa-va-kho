using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Models;
using WarehouseBackend.Services;
using Xunit;

namespace WarehouseBackend.Tests;

// Không cấu hình provider: các nhánh kiểm tra đầu vào phải kết thúc trước khi truy cập DB.
[Trait("Loai", "Unit")]
public class KiemThuNghiepVu
{
    private static WarehouseDb TaoDb() => new(new DbContextOptionsBuilder<WarehouseDb>().Options);

    [Theory]
    [InlineData("", "abc")]
    [InlineData("admin", "")]
    [InlineData("  ", "abc")]
    [InlineData("admin", "  ")]
    public async Task DangNhap_ThieuDuLieu(string ten, string matKhau)
    {
        await using var db = TaoDb();
        var service = new AuthService(db, new PasswordHasher<TaiKhoan>(), null!);
        Assert.Equal(TrangThaiDangNhap.DuLieuKhongHopLe, (await service.DangNhapAsync(new(ten, matKhau))).TrangThai);
    }

    [Theory]
    [InlineData("abc12345")]
    [InlineData("ABC12345")]
    [InlineData("Abcdefgh")]
    [InlineData("Abc1234")]
    public async Task TaoTaiKhoan_MatKhauYeu(string matKhau)
    {
        await using var db = TaoDb();
        var service = new TaiKhoanService(db, new PasswordHasher<TaiKhoan>());
        var kq = await service.TaoTaiKhoanAsync(new("test", matKhau, "Test User", "test@example.com", "0901234567", VaiTroTaiKhoan.NhanVienKho));
        Assert.Equal(TrangThaiTaoTaiKhoan.MatKhauKhongHopLe, kq.TrangThai);
    }

    [Theory]
    [InlineData("", "Sữa", 1, 1, 0, 0, 0)]
    [InlineData("SP", " ", 1, 1, 0, 0, 0)]
    [InlineData("SP", "Sữa", 0, 1, 0, 0, 0)]
    [InlineData("SP", "Sữa", 1, 0, 0, 0, 0)]
    [InlineData("SP", "Sữa", 1, 1, -1, 0, 0)]
    [InlineData("SP", "Sữa", 1, 1, 0, -1, 0)]
    [InlineData("SP", "Sữa", 1, 1, 0, 0, -1)]
    [InlineData("SP", "Sữa", 1, 1, 0, 0, 10001)]
    public async Task TaoSanPham_DuLieuSai(string ma, string ten, int dm, int dvt, int giaNhap, int giaBan, int nguong)
    {
        await using var db = TaoDb();
        var service = new SanPhamService(db, null!, NullLogger<SanPhamService>.Instance);
        Assert.Equal(KetQuaSanPham.DuLieuSai, (await service.TaoSanPhamAsync(new(ma, ten, dm, dvt, giaNhap, giaBan, nguong, null))).KetQua);
    }

    [Theory]
    [InlineData("", "Danh mục")]
    [InlineData("DM", " ")]
    public async Task TaoDanhMuc_DuLieuSai(string ma, string ten)
    {
        await using var db = TaoDb();
        Assert.Equal(TrangThaiDanhBa.DuLieuSai, (await new DanhMucService(db).TaoAsync(new(ma, ten, null, null, null, null, null, null))).TrangThai);
    }

    [Fact]
    public async Task NhaCungCap_EmailSai()
    {
        await using var db = TaoDb();
        Assert.Equal(TrangThaiDanhBa.DuLieuSai, (await new NhaCungCapService(db).TaoAsync(new("NCC", "Nhà cung cấp", null, null, null, "invalid", null, null))).TrangThai);
    }

    [Fact]
    public async Task NhanVien_KhongDuocDuyetNhapXuat()
    {
        await using var db = TaoDb();
        Assert.Equal(KetQuaNhap.KhongCoQuyen, (await new PhieuNhapService(db).DuyetPhieuNhapAsync(1, new(1, false))).TrangThai);
        Assert.Equal(KetQuaXuat.KhongCoQuyen, (await new PhieuXuatService(db).DuyetPhieuXuatAsync(1, new(1, false))).TrangThai);
    }

    [Fact]
    public async Task NhanVien_KhongDuocNhapDauKy()
    {
        await using var db = TaoDb();
        Assert.Equal(KetQuaNhap.KhongCoQuyen, (await new PhieuNhapService(db).TaoPhieuNhapAsync(new(1, false), new(LoaiPhieuNhap.NhapDauKy, null, null, [new(1, 10, 5000, null)]))).TrangThai);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task HuyVaTuChoi_PhaiCoLyDo(string? lyDo)
    {
        await using var db = TaoDb();
        var nhap = new PhieuNhapService(db);
        var xuat = new PhieuXuatService(db);
        Assert.Equal(KetQuaNhap.DuLieuSai, (await nhap.HuyPhieuNhapAsync(1, new(1, true), lyDo)).TrangThai);
        Assert.Equal(KetQuaNhap.DuLieuSai, (await nhap.TuChoiPhieuNhapAsync(1, new(1, true), lyDo)).TrangThai);
        Assert.Equal(KetQuaXuat.DuLieuSai, (await xuat.HuyPhieuXuatAsync(1, new(1, true), lyDo)).TrangThai);
        Assert.Equal(KetQuaXuat.DuLieuSai, (await xuat.TuChoiPhieuXuatAsync(1, new(1, true), lyDo)).TrangThai);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public async Task PhanTrang_KhongHopLe(int trang, int kichThuoc)
    {
        await using var db = TaoDb();
        Assert.Null(await new SanPhamService(db, null!, NullLogger<SanPhamService>.Instance).LayDanhSachAsync(new(null, null, null, null, trang, kichThuoc)));
        Assert.Null(await new DanhMucService(db).LayDanhSachAsync(new(null, null, trang, kichThuoc)));
        Assert.Null(await new PhieuNhapService(db).LayDanhSachAsync(new(null, null, null, null, null, null, trang, kichThuoc)));
        Assert.Null(await new PhieuXuatService(db).LayDanhSachAsync(new(null, null, null, null, null, trang, kichThuoc)));
        Assert.Null(await new TonKhoService(db, NullLogger<TonKhoService>.Instance).LayDanhSachTonKhoAsync(new(null, null, null, null, trang, kichThuoc), default));
    }
}
