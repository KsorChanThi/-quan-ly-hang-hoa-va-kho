using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WarehouseBackend.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DanhMucs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaDanhMuc = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TenDanhMuc = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TrangThai = table.Column<bool>(type: "bit", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DanhMucs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DonViTinhs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaDonViTinh = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TenDonViTinh = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TrangThai = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DonViTinhs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NhaCungCaps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNhaCungCap = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TenNhaCungCap = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MaSoThue = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SoDienThoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DiaChi = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    NguoiLienHe = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TrangThai = table.Column<bool>(type: "bit", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhaCungCaps", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TaiKhoans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenDangNhap = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MatKhauHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SoDienThoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VaiTro = table.Column<int>(type: "int", nullable: false),
                    TrangThai = table.Column<bool>(type: "bit", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaiKhoans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SanPhams",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaSanPham = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TenSanPham = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IdDanhMuc = table.Column<int>(type: "int", nullable: false),
                    IdDonViTinh = table.Column<int>(type: "int", nullable: false),
                    GiaNhap = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GiaBan = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TonKhoToiThieu = table.Column<int>(type: "int", nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HinhAnh = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SanPhams", x => x.Id);
                    table.CheckConstraint("CK_SanPham_GiaBan", "[GiaBan] >= 0");
                    table.CheckConstraint("CK_SanPham_GiaNhap", "[GiaNhap] >= 0");
                    table.CheckConstraint("CK_SanPham_TonKhoToiThieu", "[TonKhoToiThieu] BETWEEN 0 AND 10000");
                    table.ForeignKey(
                        name: "FK_SanPhams_DanhMucs_IdDanhMuc",
                        column: x => x.IdDanhMuc,
                        principalTable: "DanhMucs",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SanPhams_DonViTinhs_IdDonViTinh",
                        column: x => x.IdDonViTinh,
                        principalTable: "DonViTinhs",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PhieuNhaps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaPhieuNhap = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LoaiPhieuNhap = table.Column<int>(type: "int", nullable: false),
                    NhaCungCapId = table.Column<int>(type: "int", nullable: true),
                    NguoiLapId = table.Column<int>(type: "int", nullable: false),
                    NguoiXuLyId = table.Column<int>(type: "int", nullable: true),
                    NguoiHuyId = table.Column<int>(type: "int", nullable: true),
                    NgayLap = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayXuLy = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NgayHuy = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    TongTien = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LyDoTuChoi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LyDoHuy = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PhienBan = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhieuNhaps", x => x.Id);
                    table.CheckConstraint("CK_PhieuNhap_TongTien", "[TongTien] >= 0");
                    table.ForeignKey(
                        name: "FK_PhieuNhaps_NhaCungCaps_NhaCungCapId",
                        column: x => x.NhaCungCapId,
                        principalTable: "NhaCungCaps",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PhieuNhaps_TaiKhoans_NguoiHuyId",
                        column: x => x.NguoiHuyId,
                        principalTable: "TaiKhoans",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PhieuNhaps_TaiKhoans_NguoiLapId",
                        column: x => x.NguoiLapId,
                        principalTable: "TaiKhoans",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PhieuNhaps_TaiKhoans_NguoiXuLyId",
                        column: x => x.NguoiXuLyId,
                        principalTable: "TaiKhoans",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PhieuXuats",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaPhieuXuat = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LoaiLyDoXuat = table.Column<int>(type: "int", nullable: false),
                    LyDoChiTiet = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    NguoiLapId = table.Column<int>(type: "int", nullable: false),
                    NguoiXuLyId = table.Column<int>(type: "int", nullable: true),
                    NguoiHuyId = table.Column<int>(type: "int", nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    NgayLap = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayXuLy = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NgayHuy = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GhiChu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LyDoTuChoi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LyDoHuy = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PhienBan = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhieuXuats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhieuXuats_TaiKhoans_NguoiHuyId",
                        column: x => x.NguoiHuyId,
                        principalTable: "TaiKhoans",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PhieuXuats_TaiKhoans_NguoiLapId",
                        column: x => x.NguoiLapId,
                        principalTable: "TaiKhoans",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PhieuXuats_TaiKhoans_NguoiXuLyId",
                        column: x => x.NguoiXuLyId,
                        principalTable: "TaiKhoans",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TonKhos",
                columns: table => new
                {
                    IdSanPham = table.Column<int>(type: "int", nullable: false),
                    SoLuongTonKho = table.Column<int>(type: "int", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TonKhos", x => x.IdSanPham);
                    table.CheckConstraint("CK_TonKho_SoLuong", "[SoLuongTonKho] >= 0");
                    table.ForeignKey(
                        name: "FK_TonKhos_SanPhams_IdSanPham",
                        column: x => x.IdSanPham,
                        principalTable: "SanPhams",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ChiTietPhieuNhaps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PhieuNhapId = table.Column<int>(type: "int", nullable: false),
                    SanPhamId = table.Column<int>(type: "int", nullable: false),
                    SoLuong = table.Column<int>(type: "int", nullable: false),
                    DonGia = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ThanhTien = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietPhieuNhaps", x => x.Id);
                    table.CheckConstraint("CK_CTPN_DonGia", "[DonGia] >= 0");
                    table.CheckConstraint("CK_CTPN_SoLuong", "[SoLuong] > 0");
                    table.CheckConstraint("CK_CTPN_ThanhTien", "[ThanhTien] >= 0");
                    table.ForeignKey(
                        name: "FK_ChiTietPhieuNhaps_PhieuNhaps_PhieuNhapId",
                        column: x => x.PhieuNhapId,
                        principalTable: "PhieuNhaps",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ChiTietPhieuNhaps_SanPhams_SanPhamId",
                        column: x => x.SanPhamId,
                        principalTable: "SanPhams",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ChiTietPhieuXuats",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PhieuXuatId = table.Column<int>(type: "int", nullable: false),
                    SanPhamId = table.Column<int>(type: "int", nullable: false),
                    SoLuong = table.Column<int>(type: "int", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietPhieuXuats", x => x.Id);
                    table.CheckConstraint("CK_CTPX_SoLuong", "[SoLuong] > 0");
                    table.ForeignKey(
                        name: "FK_ChiTietPhieuXuats_PhieuXuats_PhieuXuatId",
                        column: x => x.PhieuXuatId,
                        principalTable: "PhieuXuats",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ChiTietPhieuXuats_SanPhams_SanPhamId",
                        column: x => x.SanPhamId,
                        principalTable: "SanPhams",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LichSuBienDongKhos",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SanPhamId = table.Column<int>(type: "int", nullable: false),
                    LoaiBienDong = table.Column<int>(type: "int", nullable: false),
                    PhieuNhapId = table.Column<int>(type: "int", nullable: true),
                    PhieuXuatId = table.Column<int>(type: "int", nullable: true),
                    SoLuongThayDoi = table.Column<int>(type: "int", nullable: false),
                    TonTruoc = table.Column<int>(type: "int", nullable: false),
                    TonSau = table.Column<int>(type: "int", nullable: false),
                    NguoiThucHienId = table.Column<int>(type: "int", nullable: false),
                    ThoiGian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichSuBienDongKhos", x => x.Id);
                    table.CheckConstraint("CK_LSBDK_ThayDoi", "[TonSau] = [TonTruoc] + [SoLuongThayDoi]");
                    table.CheckConstraint("CK_LSBDK_Ton", "[TonTruoc] >= 0 AND [TonSau] >= 0");
                    table.ForeignKey(
                        name: "FK_LichSuBienDongKhos_PhieuNhaps_PhieuNhapId",
                        column: x => x.PhieuNhapId,
                        principalTable: "PhieuNhaps",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LichSuBienDongKhos_PhieuXuats_PhieuXuatId",
                        column: x => x.PhieuXuatId,
                        principalTable: "PhieuXuats",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LichSuBienDongKhos_SanPhams_SanPhamId",
                        column: x => x.SanPhamId,
                        principalTable: "SanPhams",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LichSuBienDongKhos_TaiKhoans_NguoiThucHienId",
                        column: x => x.NguoiThucHienId,
                        principalTable: "TaiKhoans",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietPhieuNhaps_PhieuNhapId_SanPhamId",
                table: "ChiTietPhieuNhaps",
                columns: new[] { "PhieuNhapId", "SanPhamId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietPhieuNhaps_SanPhamId",
                table: "ChiTietPhieuNhaps",
                column: "SanPhamId");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietPhieuXuats_PhieuXuatId_SanPhamId",
                table: "ChiTietPhieuXuats",
                columns: new[] { "PhieuXuatId", "SanPhamId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietPhieuXuats_SanPhamId",
                table: "ChiTietPhieuXuats",
                column: "SanPhamId");

            migrationBuilder.CreateIndex(
                name: "IX_DanhMucs_MaDanhMuc",
                table: "DanhMucs",
                column: "MaDanhMuc",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DonViTinhs_MaDonViTinh",
                table: "DonViTinhs",
                column: "MaDonViTinh",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LichSuBienDongKhos_NguoiThucHienId",
                table: "LichSuBienDongKhos",
                column: "NguoiThucHienId");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuBienDongKhos_PhieuNhapId",
                table: "LichSuBienDongKhos",
                column: "PhieuNhapId");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuBienDongKhos_PhieuXuatId",
                table: "LichSuBienDongKhos",
                column: "PhieuXuatId");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuBienDongKhos_SanPhamId_ThoiGian",
                table: "LichSuBienDongKhos",
                columns: new[] { "SanPhamId", "ThoiGian" });

            migrationBuilder.CreateIndex(
                name: "IX_NhaCungCaps_MaNhaCungCap",
                table: "NhaCungCaps",
                column: "MaNhaCungCap",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhieuNhaps_MaPhieuNhap",
                table: "PhieuNhaps",
                column: "MaPhieuNhap",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhieuNhaps_NguoiHuyId",
                table: "PhieuNhaps",
                column: "NguoiHuyId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuNhaps_NguoiLapId",
                table: "PhieuNhaps",
                column: "NguoiLapId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuNhaps_NguoiXuLyId",
                table: "PhieuNhaps",
                column: "NguoiXuLyId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuNhaps_NhaCungCapId",
                table: "PhieuNhaps",
                column: "NhaCungCapId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuXuats_MaPhieuXuat",
                table: "PhieuXuats",
                column: "MaPhieuXuat",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhieuXuats_NguoiHuyId",
                table: "PhieuXuats",
                column: "NguoiHuyId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuXuats_NguoiLapId",
                table: "PhieuXuats",
                column: "NguoiLapId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuXuats_NguoiXuLyId",
                table: "PhieuXuats",
                column: "NguoiXuLyId");

            migrationBuilder.CreateIndex(
                name: "IX_SanPhams_IdDanhMuc",
                table: "SanPhams",
                column: "IdDanhMuc");

            migrationBuilder.CreateIndex(
                name: "IX_SanPhams_IdDonViTinh",
                table: "SanPhams",
                column: "IdDonViTinh");

            migrationBuilder.CreateIndex(
                name: "IX_SanPhams_MaSanPham",
                table: "SanPhams",
                column: "MaSanPham",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoans_Email",
                table: "TaiKhoans",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoans_TenDangNhap",
                table: "TaiKhoans",
                column: "TenDangNhap",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChiTietPhieuNhaps");

            migrationBuilder.DropTable(
                name: "ChiTietPhieuXuats");

            migrationBuilder.DropTable(
                name: "LichSuBienDongKhos");

            migrationBuilder.DropTable(
                name: "TonKhos");

            migrationBuilder.DropTable(
                name: "PhieuNhaps");

            migrationBuilder.DropTable(
                name: "PhieuXuats");

            migrationBuilder.DropTable(
                name: "SanPhams");

            migrationBuilder.DropTable(
                name: "NhaCungCaps");

            migrationBuilder.DropTable(
                name: "TaiKhoans");

            migrationBuilder.DropTable(
                name: "DanhMucs");

            migrationBuilder.DropTable(
                name: "DonViTinhs");
        }
    }
}
