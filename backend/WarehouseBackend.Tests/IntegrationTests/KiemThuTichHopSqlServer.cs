using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Models;
using WarehouseBackend.Services;
using Xunit;
using Xunit.Abstractions;

namespace WarehouseBackend.Tests;

public class KiemThuTichHopSqlServer(ITestOutputHelper dauRa)
{
    [SqlServerFact]
    [Trait("Loai", "Integration")]
    public async Task NhapDauKy_XuatDongThoi_VaLichSuTonKho()
    {
        // Luôn tạo database riêng với GUID; không dùng appsettings hoặc database demo/chính.
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("WAREHOUSE_TEST_SQLSERVER")!);
        if (!string.IsNullOrEmpty(cs.AttachDBFilename) ||
            (!string.IsNullOrEmpty(cs.InitialCatalog) && !cs.InitialCatalog.Equals("master", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Cấu hình SQL thử nghiệm phải trỏ đến master hoặc bỏ Database, và không dùng AttachDBFilename.");

        cs.InitialCatalog = "Warehouse_XUnit_" + Guid.NewGuid().ToString("N");
        cs.AttachDBFilename = "";
        var options = new DbContextOptionsBuilder<WarehouseDb>().UseSqlServer(cs.ConnectionString).Options;
        await using var db = new WarehouseDb(options);
        dauRa.WriteLine($"Database SQL thử nghiệm: {cs.InitialCatalog}");
        await db.Database.MigrateAsync();
        // Giữ database riêng sau test để có thể đối chiếu lỗi; không gọi EnsureDeleted.
        var tk = new TaiKhoan { TenDangNhap = "test", HoTen = "Test", Email = "test@example.com", SoDienThoai = "0901234567", MatKhauHash = "not-a-login", VaiTro = VaiTroTaiKhoan.Admin };
        var dm = new DanhMuc { MaDanhMuc = "DM", TenDanhMuc = "Danh mục" };
        var dvt = new DonViTinh { MaDonViTinh = "DVT", TenDonViTinh = "Hộp" };
        db.AddRange(tk, dm, dvt);
        await db.SaveChangesAsync();
        var spService = new SanPhamService(db, null!, NullLogger<SanPhamService>.Instance);
        var tao = await spService.TaoSanPhamAsync(new("SP", "Sữa", dm.Id, dvt.Id, 5000, 6000, 30, null));
        Assert.Equal(KetQuaSanPham.ThanhCong, tao.KetQua);
        var id = tao.DuLieu!.Id;
        Assert.Equal(0, tao.DuLieu.SoLuongTonKho);
        Assert.Equal(KetQuaSanPham.ThanhCong, (await spService.ThayDoiTrangThaiAsync(id, TrangThaiSanPham.DangKinhDoanh)).KetQua);
        db.ChangeTracker.Clear();
        var nhap = new PhieuNhapService(db);
        var nguoiNhap = new NguoiThucHienNhap(tk.Id, true);
        var yeuCau = new TaoPhieuNhap(LoaiPhieuNhap.NhapDauKy, null, null, [new(id, 100, 5000, null)]);
        var pn = await nhap.TaoPhieuNhapAsync(nguoiNhap, yeuCau);
        Assert.Equal(KetQuaNhap.ThanhCong, pn.TrangThai);
        Assert.Equal(500000m, pn.DuLieu!.Phieu.TongTien);
        Assert.Equal(0, await db.TonKhos.Where(t => t.IdSanPham == id).Select(t => t.SoLuongTonKho).SingleAsync());
        db.ChangeTracker.Clear();
        Assert.Equal(KetQuaNhap.ThanhCong, (await nhap.DuyetPhieuNhapAsync(pn.DuLieu.Phieu.Id, nguoiNhap)).TrangThai);
        db.ChangeTracker.Clear();
        Assert.Equal(KetQuaNhap.DaXuLy, (await nhap.DuyetPhieuNhapAsync(pn.DuLieu.Phieu.Id, nguoiNhap)).TrangThai);
        db.ChangeTracker.Clear();
        Assert.Equal(KetQuaNhap.KhongDuDieuKienDauKy, (await nhap.TaoPhieuNhapAsync(nguoiNhap, yeuCau)).TrangThai);
        var xuat = new PhieuXuatService(db);
        var nguoiXuat = new NguoiThucHienXuat(tk.Id, true);
        var ycXuat = new NoiDungXuat(LoaiLyDoXuat.BoSungQuay, null, null, [new(id, 70, null)]);
        var px1 = await xuat.TaoPhieuXuatAsync(nguoiXuat, ycXuat);
        var px2 = await xuat.TaoPhieuXuatAsync(nguoiXuat, ycXuat);
        Assert.Equal(KetQuaXuat.ThanhCong, px1.TrangThai);
        Assert.Equal(KetQuaXuat.ThanhCong, px2.TrangThai);
        Assert.Equal(100, await db.TonKhos.Where(t => t.IdSanPham == id).Select(t => t.SoLuongTonKho).SingleAsync());
        // Hai DbContext độc lập mô phỏng hai request đồng thời.
        async Task<KetQuaPhieuXuat> Duyet(int phieuId)
        {
            await using var context = new WarehouseDb(options);
            return await new PhieuXuatService(context).DuyetPhieuXuatAsync(phieuId, nguoiXuat);
        }
        var kq = await Task.WhenAll(Duyet(px1.DuLieu!.Phieu.Id), Duyet(px2.DuLieu!.Phieu.Id));
        Assert.Single(kq, x => x.TrangThai == KetQuaXuat.ThanhCong);
        Assert.Single(kq, x => x.TrangThai == KetQuaXuat.KhongDuTon);
        db.ChangeTracker.Clear();
        Assert.Equal(30, await db.TonKhos.Where(t => t.IdSanPham == id).Select(t => t.SoLuongTonKho).SingleAsync());
        Assert.Equal(1, await db.PhieuXuats.CountAsync(x => x.TrangThai == TrangThaiPhieuXuat.ChoDuyet));
        var lichSu = await db.LichSuBienDongKhos.Where(x => x.SanPhamId == id).OrderBy(x => x.Id).ToListAsync();
        Assert.Equal(2, lichSu.Count);
        Assert.Equal(100, lichSu[0].SoLuongThayDoi);
        Assert.Equal(-70, lichSu[1].SoLuongThayDoi);
        Assert.All(lichSu, x => Assert.Equal(x.TonTruoc + x.SoLuongThayDoi, x.TonSau));
        var ton = await new TonKhoService(db, NullLogger<TonKhoService>.Instance).LayChiTietTonKhoAsync(id, default);
        Assert.Equal(TinhTrangTonKho.TonThap, ton!.TinhTrang);
        await KiemTraGiaoDichAsync(db, id);

        // Hai loại chứng từ dùng hai context, cùng cập nhật một dòng tồn kho.
        var ncc = new NhaCungCap { MaNhaCungCap = "NCC", TenNhaCungCap = "Nhà cung cấp" };
        db.NhaCungCaps.Add(ncc);
        await db.SaveChangesAsync();
        var phieuNhapThem = await nhap.TaoPhieuNhapAsync(nguoiNhap,
            new(LoaiPhieuNhap.NhapNcc, ncc.Id, null, [new(id, 5, 5000, null)]));
        var phieuXuatThem = await xuat.TaoPhieuXuatAsync(nguoiXuat,
            new(LoaiLyDoXuat.BoSungQuay, null, null, [new(id, 10, null)]));
        Assert.Equal(KetQuaNhap.ThanhCong, phieuNhapThem.TrangThai);
        Assert.Equal(KetQuaXuat.ThanhCong, phieuXuatThem.TrangThai);
        await using var contextNhap = new WarehouseDb(options);
        var duyetNhap = new PhieuNhapService(contextNhap).DuyetPhieuNhapAsync(phieuNhapThem.DuLieu!.Phieu.Id, nguoiNhap);
        var duyetXuat = Duyet(phieuXuatThem.DuLieu!.Phieu.Id);
        await Task.WhenAll(duyetNhap, duyetXuat);
        Assert.Equal(KetQuaNhap.ThanhCong, (await duyetNhap).TrangThai);
        Assert.Equal(KetQuaXuat.ThanhCong, (await duyetXuat).TrangThai);
        Assert.Equal(25, await db.TonKhos.Where(x => x.IdSanPham == id).Select(x => x.SoLuongTonKho).SingleAsync());
        var cuoi = await db.LichSuBienDongKhos.Where(x => x.SanPhamId == id).OrderBy(x => x.Id).ToListAsync();
        Assert.Equal(4, cuoi.Count);
        Assert.Equal(25, cuoi[^1].TonSau);
        for (int i = 1; i < cuoi.Count; i++)
            Assert.Equal(cuoi[i - 1].TonSau, cuoi[i].TonTruoc);
    }

    private static async Task KiemTraGiaoDichAsync(WarehouseDb db, int sanPhamId)
    {
        await using (var giaoDich = await db.Database.BeginTransactionAsync())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.TonKhos SET SoLuongTonKho = 31 WHERE IdSanPham = {sanPhamId}");
            var loi = await Assert.ThrowsAsync<SqlException>(() =>
                db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.TonKhos SET SoLuongTonKho = -1 WHERE IdSanPham = {sanPhamId}"));
            Assert.Equal(547, loi.Number);
            Assert.Contains("CK_TonKho_SoLuong", loi.Message);
            await giaoDich.RollbackAsync();
        }

        Assert.Equal(30, await db.TonKhos.Where(x => x.IdSanPham == sanPhamId).Select(x => x.SoLuongTonKho).SingleAsync());
    }
}
