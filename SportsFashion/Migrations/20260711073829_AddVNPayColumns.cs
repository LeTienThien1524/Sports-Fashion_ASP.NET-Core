using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportsFashion.Migrations
{
    /// <inheritdoc />
    public partial class AddVNPayColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MaGiaoDich",
                table: "DonHang",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NgayThanhToan",
                table: "DonHang",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaGiaoDich",
                table: "DonHang");

            migrationBuilder.DropColumn(
                name: "NgayThanhToan",
                table: "DonHang");
        }
    }
}
