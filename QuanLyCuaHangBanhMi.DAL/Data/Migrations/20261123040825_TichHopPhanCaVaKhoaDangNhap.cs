using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyCuaHangBanhMi.Data.Migrations
{
    /// <inheritdoc />
    public partial class TichHopPhanCaVaKhoaDangNhap : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "KhoaDen",
                table: "TaiKhoan",
                type: "datetime2(0)",
                precision: 0,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "SoLanDangNhapThatBai",
                table: "TaiKhoan",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0)
                .Annotation("Relational:DefaultConstraintName", "DF_TaiKhoan_SoLanDangNhapThatBai");

            migrationBuilder.CreateTable(
                name: "DanhMuc_CaLam",
                columns: table => new
                {
                    MaCaLam = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenCa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    GioBatDau = table.Column<TimeOnly>(type: "time(0)", precision: 0, nullable: false),
                    GioKetThuc = table.Column<TimeOnly>(type: "time(0)", precision: 0, nullable: false),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_DanhMuc_CaLam_DangHoatDong")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DanhMuc_CaLam", x => x.MaCaLam);
                    table.CheckConstraint("CK_DanhMuc_CaLam_GioKhacNhau", "[GioBatDau] <> [GioKetThuc]");
                });

            migrationBuilder.CreateTable(
                name: "LichPhanCa",
                columns: table => new
                {
                    MaLich = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaCaLam = table.Column<int>(type: "int", nullable: false),
                    MaNhanVien = table.Column<int>(type: "int", nullable: false),
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false),
                    NgayLam = table.Column<DateOnly>(type: "date", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "DaXep")
                        .Annotation("Relational:DefaultConstraintName", "DF_LichPhanCa_TrangThai"),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichPhanCa", x => x.MaLich);
                    table.CheckConstraint("CK_LichPhanCa_TrangThai", "[TrangThai] IN (N'DaXep', N'HoanThanh', N'Huy')");
                    table.ForeignKey(
                        name: "FK_LichPhanCa_CaLam",
                        column: x => x.MaCaLam,
                        principalTable: "DanhMuc_CaLam",
                        principalColumn: "MaCaLam");
                    table.ForeignKey(
                        name: "FK_LichPhanCa_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                    table.ForeignKey(
                        name: "FK_LichPhanCa_NhanVien",
                        column: x => x.MaNhanVien,
                        principalTable: "NhanVien",
                        principalColumn: "MaNhanVien");
                });

            migrationBuilder.CreateIndex(
                name: "UQ_DanhMuc_CaLam_MaCode",
                table: "DanhMuc_CaLam",
                column: "MaCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LichPhanCa_MaCaLam",
                table: "LichPhanCa",
                column: "MaCaLam");

            migrationBuilder.CreateIndex(
                name: "IX_LichPhanCa_MaChiNhanh",
                table: "LichPhanCa",
                column: "MaChiNhanh");

            migrationBuilder.CreateIndex(
                name: "IX_LichPhanCa_Ngay_ChiNhanh",
                table: "LichPhanCa",
                columns: new[] { "NgayLam", "MaChiNhanh" })
                .Annotation("SqlServer:Include", new[] { "MaNhanVien", "MaCaLam", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "UQ_LichPhanCa_NhanVien_Ca_Ngay",
                table: "LichPhanCa",
                columns: new[] { "MaNhanVien", "MaCaLam", "NgayLam" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LichPhanCa");

            migrationBuilder.DropTable(
                name: "DanhMuc_CaLam");

            migrationBuilder.DropColumn(
                name: "KhoaDen",
                table: "TaiKhoan");

            migrationBuilder.DropColumn(
                name: "SoLanDangNhapThatBai",
                table: "TaiKhoan")
                .Annotation("Relational:DefaultConstraintName", "DF_TaiKhoan_SoLanDangNhapThatBai");
        }
    }
}
