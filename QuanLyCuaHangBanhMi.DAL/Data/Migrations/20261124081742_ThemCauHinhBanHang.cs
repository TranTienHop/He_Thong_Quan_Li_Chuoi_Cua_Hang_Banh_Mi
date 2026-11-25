using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyCuaHangBanhMi.Data.Migrations
{
    /// <inheritdoc />
    public partial class ThemCauHinhBanHang : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CauHinh_BanHang",
                columns: table => new
                {
                    MaCauHinh = table.Column<int>(type: "int", nullable: false),
                    TienTichMotDiem = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TienMotDiemDoi = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PhiShipNoiBoMacDinh = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHinhBanHang", x => x.MaCauHinh);
                    table.CheckConstraint("CK_CauHinhBanHang_MotDong", "[MaCauHinh] = 1");
                    table.CheckConstraint("CK_CauHinhBanHang_PhiShip", "[PhiShipNoiBoMacDinh] >= 0");
                    table.CheckConstraint("CK_CauHinhBanHang_TienDoi", "[TienMotDiemDoi] > 0");
                    table.CheckConstraint("CK_CauHinhBanHang_TienTich", "[TienTichMotDiem] > 0");
                });

            migrationBuilder.InsertData(
                table: "CauHinh_BanHang",
                columns: new[] { "MaCauHinh", "PhiShipNoiBoMacDinh", "TienMotDiemDoi", "TienTichMotDiem" },
                values: new object[] { 1, 15000m, 1000m, 10000m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CauHinh_BanHang");
        }
    }
}
