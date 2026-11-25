using Microsoft.EntityFrameworkCore.Migrations;
using QuanLyCuaHangBanhMi.Data.Migrations.Seed;

#nullable disable

namespace QuanLyCuaHangBanhMi.Data.Migrations
{
    /// <summary>
    /// Nạp dữ liệu mẫu tháng 9/2026 (Database/02_DuLieuMau.sql) vào database vừa tạo từ InitialCreate.
    /// Script tự mở và commit transaction riêng nên chạy ngoài transaction của EF.
    /// </summary>
    public partial class DuLieuMau : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(DuLieuMauScript.KhoiChinh(), suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Dữ liệu mẫu không gỡ tự động; muốn làm lại hãy xóa database rồi chạy lại migration.
        }
    }
}
