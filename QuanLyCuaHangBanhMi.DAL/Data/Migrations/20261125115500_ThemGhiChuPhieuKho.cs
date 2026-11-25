using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using QuanLyCuaHangBanhMi.Data;

#nullable disable

namespace QuanLyCuaHangBanhMi.Data.Migrations
{
    /// <summary>
    /// Phiếu nhập và phiếu điều chuyển dùng người lập / ghi chú trong màn kho,
    /// nhưng script tạo bảng gốc không có các cột này.
    /// </summary>
    [DbContext(typeof(BanhMiDbContext))]
    [Migration("20261125115500_ThemGhiChuPhieuKho")]
    public partial class ThemGhiChuPhieuKho : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH(N'dbo.Phieu_DieuChuyen', N'GhiChu') IS NULL
    ALTER TABLE dbo.Phieu_DieuChuyen ADD GhiChu NVARCHAR(255) NULL;

IF COL_LENGTH(N'dbo.Phieu_NhapHang', N'GhiChu') IS NULL
    ALTER TABLE dbo.Phieu_NhapHang ADD GhiChu NVARCHAR(255) NULL;

IF COL_LENGTH(N'dbo.Phieu_NhapHang', N'NguoiLap') IS NULL
    ALTER TABLE dbo.Phieu_NhapHang ADD NguoiLap INT NULL;

IF OBJECT_ID(N'dbo.FK_PN_NguoiLap', N'F') IS NULL
    ALTER TABLE dbo.Phieu_NhapHang ADD CONSTRAINT FK_PN_NguoiLap
        FOREIGN KEY (NguoiLap) REFERENCES dbo.NhanVien (MaNhanVien);

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Phieu_NhapHang_NguoiLap' AND object_id = OBJECT_ID(N'dbo.Phieu_NhapHang'))
    CREATE INDEX IX_Phieu_NhapHang_NguoiLap ON dbo.Phieu_NhapHang (NguoiLap);
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.FK_PN_NguoiLap', N'F') IS NOT NULL
    ALTER TABLE dbo.Phieu_NhapHang DROP CONSTRAINT FK_PN_NguoiLap;

IF EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Phieu_NhapHang_NguoiLap' AND object_id = OBJECT_ID(N'dbo.Phieu_NhapHang'))
    DROP INDEX IX_Phieu_NhapHang_NguoiLap ON dbo.Phieu_NhapHang;

IF COL_LENGTH(N'dbo.Phieu_NhapHang', N'NguoiLap') IS NOT NULL
    ALTER TABLE dbo.Phieu_NhapHang DROP COLUMN NguoiLap;

IF COL_LENGTH(N'dbo.Phieu_NhapHang', N'GhiChu') IS NOT NULL
    ALTER TABLE dbo.Phieu_NhapHang DROP COLUMN GhiChu;

IF COL_LENGTH(N'dbo.Phieu_DieuChuyen', N'GhiChu') IS NOT NULL
    ALTER TABLE dbo.Phieu_DieuChuyen DROP COLUMN GhiChu;
");
        }
    }
}
