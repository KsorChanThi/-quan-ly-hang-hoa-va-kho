using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WarehouseBackend.Migrations
{
    /// <inheritdoc />
    public partial class ThoiDiemCapNhatPhieuNhap : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "NgayCapNhat",
                table: "PhieuNhaps",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NgayCapNhat",
                table: "PhieuNhaps");
        }
    }
}
