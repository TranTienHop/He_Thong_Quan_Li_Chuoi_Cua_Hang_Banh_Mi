using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyCuaHangBanhMi.Data.Migrations
{
    /// <inheritdoc />
    public partial class KiemKhoDeTrongThucTe : Migration
    {
        // ChenhLech là cột tính toán PERSISTED dựa trên SoLuongThucTe nên phải bỏ ra rồi tạo lại khi đổi cột.
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "ChenhLech", table: "ChiTiet_KiemKho");

            migrationBuilder.AlterColumn<decimal>(
                name: "SoLuongThucTe",
                table: "ChiTiet_KiemKho",
                type: "decimal(18,3)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)");

            migrationBuilder.AddColumn<decimal>(
                name: "ChenhLech",
                table: "ChiTiet_KiemKho",
                type: "decimal(19,3)",
                nullable: true,
                computedColumnSql: "([SoLuongThucTe]-[SoLuongHeThong])",
                stored: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "ChenhLech", table: "ChiTiet_KiemKho");

            migrationBuilder.Sql("UPDATE dbo.ChiTiet_KiemKho SET SoLuongThucTe = SoLuongHeThong WHERE SoLuongThucTe IS NULL;");

            migrationBuilder.AlterColumn<decimal>(
                name: "SoLuongThucTe",
                table: "ChiTiet_KiemKho",
                type: "decimal(18,3)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)",
                oldNullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ChenhLech",
                table: "ChiTiet_KiemKho",
                type: "decimal(19,3)",
                nullable: true,
                computedColumnSql: "([SoLuongThucTe]-[SoLuongHeThong])",
                stored: true);
        }
    }
}
