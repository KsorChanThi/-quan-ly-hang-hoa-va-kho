
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Models;

namespace WarehouseBackend.Data;

public class WarehouseDb(DbContextOptions<WarehouseDb> options)
    : DbContext(options)
{
    // 1. Sản phẩm, danh mục và đơn vị tính
    public DbSet<SanPham> SanPhams => Set<SanPham>();
    public DbSet<DanhMuc> DanhMucs => Set<DanhMuc>();
    public DbSet<DonViTinh> DonViTinhs => Set<DonViTinh>();

    // 2. Tồn kho và lịch sử biến động
    public DbSet<TonKho> TonKhos => Set<TonKho>();
    public DbSet<LichSuBienDongKho> LichSuBienDongKhos
        => Set<LichSuBienDongKho>();

    // 3. Nhà cung cấp
    public DbSet<NhaCungCap> NhaCungCaps => Set<NhaCungCap>();

    // 4. Nhập kho
    public DbSet<PhieuNhap> PhieuNhaps => Set<PhieuNhap>();
    public DbSet<ChiTietPhieuNhap> ChiTietPhieuNhaps
        => Set<ChiTietPhieuNhap>();

    // 5. Xuất kho
    public DbSet<PhieuXuat> PhieuXuats => Set<PhieuXuat>();
    public DbSet<ChiTietPhieuXuat> ChiTietPhieuXuats
        => Set<ChiTietPhieuXuat>();

    // 6. Tài khoản
    public DbSet<TaiKhoan> TaiKhoans => Set<TaiKhoan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Mã, tên và mã số thuế dùng đối chiếu không phân biệt chữ hoa thường.
        modelBuilder.Entity<DanhMuc>().Property(muc => muc.MaDanhMuc).UseCollation("Latin1_General_100_CI_AS");
        modelBuilder.Entity<DanhMuc>().Property(muc => muc.TenDanhMuc).UseCollation("Latin1_General_100_CI_AS");
        modelBuilder.Entity<DanhMuc>().HasIndex(muc => muc.TenDanhMuc).IsUnique();
        modelBuilder.Entity<DonViTinh>().Property(muc => muc.MaDonViTinh).UseCollation("Latin1_General_100_CI_AS");
        modelBuilder.Entity<DonViTinh>().Property(muc => muc.TenDonViTinh).UseCollation("Latin1_General_100_CI_AS");
        modelBuilder.Entity<DonViTinh>().HasIndex(muc => muc.TenDonViTinh).IsUnique();
        modelBuilder.Entity<NhaCungCap>().Property(muc => muc.MaNhaCungCap).UseCollation("Latin1_General_100_CI_AS");
        modelBuilder.Entity<NhaCungCap>().Property(muc => muc.MaSoThue).UseCollation("Latin1_General_100_CI_AS");
        modelBuilder.Entity<NhaCungCap>().HasIndex(muc => muc.MaSoThue).IsUnique().HasFilter("[MaSoThue] IS NOT NULL AND [MaSoThue] <> N''");


        // Giữ unique index hiện tại và áp dụng so sánh không phân biệt hoa thường.
        modelBuilder.Entity<TaiKhoan>().Property(tk => tk.TenDangNhap).UseCollation("Latin1_General_100_CI_AS");
        modelBuilder.Entity<TaiKhoan>().Property(tk => tk.Email).UseCollation("Latin1_General_100_CI_AS");

        // Giữ unique index mã sản phẩm và so sánh mã không phân biệt hoa thường.
        modelBuilder.Entity<SanPham>().Property(sp => sp.MaSanPham).UseCollation("Latin1_General_100_CI_AS");

        // Không cho phép tồn kho âm.
        modelBuilder.Entity<TonKho>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_TonKho_SoLuong",
                "[SoLuongTonKho] >= 0"));

        // Giá nhập, giá bán và mức tồn tối thiểu không âm.
        modelBuilder.Entity<SanPham>()
            .ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_SanPham_GiaNhap",
                    "[GiaNhap] >= 0");

                t.HasCheckConstraint(
                    "CK_SanPham_GiaBan",
                    "[GiaBan] >= 0");

                t.HasCheckConstraint(
                    "CK_SanPham_TonKhoToiThieu",
                    "[TonKhoToiThieu] BETWEEN 0 AND 10000");
            });

        // Chi tiết phiếu nhập:
        // Số lượng phải dương, đơn giá và thành tiền không âm.
        modelBuilder.Entity<ChiTietPhieuNhap>()
            .ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_CTPN_SoLuong",
                    "[SoLuong] > 0");

                t.HasCheckConstraint(
                    "CK_CTPN_DonGia",
                    "[DonGia] >= 0");

                t.HasCheckConstraint(
                    "CK_CTPN_ThanhTien",
                    "[ThanhTien] >= 0");
            });

        // Chi tiết phiếu xuất:
        // Không cho xuất số lượng bằng 0 hoặc âm.
        modelBuilder.Entity<ChiTietPhieuXuat>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_CTPX_SoLuong",
                "[SoLuong] > 0"));

        // Tổng tiền phiếu nhập không âm.
        modelBuilder.Entity<PhieuNhap>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_PhieuNhap_TongTien",
                "[TongTien] >= 0"));

        // Lịch sử biến động phải nhất quán về số lượng.
        modelBuilder.Entity<LichSuBienDongKho>()
            .ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_LSBDK_Ton",
                    "[TonTruoc] >= 0 AND [TonSau] >= 0");

                t.HasCheckConstraint(
                    "CK_LSBDK_ThayDoi",
                    "[TonSau] = [TonTruoc] + [SoLuongThayDoi]");
            });
    }
}
