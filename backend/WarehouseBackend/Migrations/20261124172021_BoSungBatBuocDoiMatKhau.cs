using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WarehouseBackend.Migrations
{
    /// <inheritdoc />
    public partial class BoSungBatBuocDoiMatKhau : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "BatBuocDoiMatKhau",
                table: "TaiKhoans",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BatBuocDoiMatKhau",
                table: "TaiKhoans");
        }
    }
}
