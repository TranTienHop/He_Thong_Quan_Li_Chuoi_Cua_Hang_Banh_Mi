using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyCuaHangBanhMi.Data.Migrations
{
    /// <summary>
    /// Phân loại để Domain chọn lớp theo dữ liệu, không đoán theo tên nữa:
    /// DanhMuc.NhomMon (bánh mì mặn / ngọt / đồ uống) và NguyenLieu.LoaiThanhPhan + GiaThem (topping).
    /// Câu UPDATE gán loại cho dữ liệu mẫu; nguyên liệu tên lạ để NULL (dùng chung), quản lý sửa trên màn Nguyên liệu.
    /// </summary>
    public partial class ThemPhanLoaiThanhPhan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH(N'dbo.DanhMuc', N'NhomMon') IS NULL
    ALTER TABLE dbo.DanhMuc ADD NhomMon NVARCHAR(20) NOT NULL
        CONSTRAINT DF_DanhMuc_NhomMon DEFAULT (N'BanhMiMan');

IF COL_LENGTH(N'dbo.NguyenLieu', N'LoaiThanhPhan') IS NULL
    ALTER TABLE dbo.NguyenLieu ADD LoaiThanhPhan NVARCHAR(20) NULL;

IF COL_LENGTH(N'dbo.NguyenLieu', N'GiaThem') IS NULL
    ALTER TABLE dbo.NguyenLieu ADD GiaThem DECIMAL(18,2) NULL;
");
            // Tách lô: CHECK và UPDATE tham chiếu cột vừa thêm ở lô trên.
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.CK_DanhMuc_NhomMon', N'C') IS NULL
    ALTER TABLE dbo.DanhMuc ADD CONSTRAINT CK_DanhMuc_NhomMon
        CHECK (NhomMon IN (N'BanhMiMan', N'BanhMiNgot', N'DoUong'));

IF OBJECT_ID(N'dbo.CK_NL_LoaiThanhPhan', N'C') IS NULL
    ALTER TABLE dbo.NguyenLieu ADD CONSTRAINT CK_NL_LoaiThanhPhan
        CHECK (LoaiThanhPhan IN (N'Thit', N'RauCu', N'NuocSot', N'Cay', N'VoBanh', N'BaoBi', N'BanhNgot', N'PhaChe'));

IF OBJECT_ID(N'dbo.CK_NL_GiaThem', N'C') IS NULL
    ALTER TABLE dbo.NguyenLieu ADD CONSTRAINT CK_NL_GiaThem CHECK (GiaThem > 0);

-- Cùng luật code cũ dùng (bỏ dấu rồi tìm 'ngot' / 'nuoc', 'pha che', 'dong chai').
UPDATE dbo.DanhMuc SET NhomMon = N'BanhMiNgot'
WHERE TenDanhMuc COLLATE Latin1_General_CI_AI LIKE N'%ngot%';

UPDATE dbo.DanhMuc SET NhomMon = N'DoUong'
WHERE TenDanhMuc COLLATE Latin1_General_CI_AI LIKE N'%nuoc%'
   OR TenDanhMuc COLLATE Latin1_General_CI_AI LIKE N'%pha che%'
   OR TenDanhMuc COLLATE Latin1_General_CI_AI LIKE N'%dong chai%';

UPDATE nl SET LoaiThanhPhan = v.Loai, GiaThem = v.GiaThem
FROM dbo.NguyenLieu nl
JOIN (VALUES
    (N'Trứng cá tầm', N'Thit', NULL), (N'Pate gan', N'Thit', 5000), (N'Chà bông', N'Thit', 5000),
    (N'Thịt nguội (jambon)', N'Thit', NULL), (N'Chả lụa', N'Thit', NULL), (N'Thịt heo nướng', N'Thit', NULL),
    (N'Xá xíu', N'Thit', NULL), (N'Heo quay', N'Thit', NULL), (N'Thịt gà chín (xé / nướng)', N'Thit', NULL),
    (N'Thịt heo cầy (nấu sẵn)', N'Thit', NULL), (N'Cá hồi Na Uy phi lê', N'Thit', NULL),
    (N'Thịt bò Úc (thăn)', N'Thit', NULL), (N'Phô mai Mozzarella', N'Thit', 10000), (N'Xíu mại', N'Thit', NULL),
    (N'Xúc xích Đức', N'Thit', NULL),
    (N'Lá mơ', N'RauCu', NULL), (N'Ngò rí', N'RauCu', NULL), (N'Dưa leo', N'RauCu', NULL),
    (N'Đồ chua (cà rốt, củ cải)', N'RauCu', NULL), (N'Xà lách', N'RauCu', NULL), (N'Hành tây', N'RauCu', NULL),
    (N'Bơ sáp (quả bơ)', N'RauCu', NULL),
    (N'Tương cà', N'NuocSot', NULL), (N'Sốt mayonnaise', N'NuocSot', NULL), (N'Sốt tiêu đen', N'NuocSot', NULL),
    (N'Sốt cà chua (xíu mại)', N'NuocSot', NULL), (N'Mỡ hành', N'NuocSot', NULL), (N'Nước sốt bánh mì', N'NuocSot', NULL),
    (N'Ớt tươi', N'Cay', NULL), (N'Tương ớt', N'Cay', NULL), (N'Wasabi', N'Cay', NULL),
    (N'Vỏ bánh mì', N'VoBanh', NULL), (N'Vỏ bánh mì que', N'VoBanh', NULL),
    (N'Túi giấy kraft đựng bánh mì', N'BaoBi', NULL), (N'Hộp giấy kraft (cao cấp)', N'BaoBi', NULL),
    (N'Bánh mì matcha đậu đỏ (nhập Nhật)', N'BanhNgot', NULL),
    (N'Bánh mì socola hạnh nhân (nhập Nhật)', N'BanhNgot', NULL),
    (N'Bánh mì kem dừa nướng (nhập Nhật)', N'BanhNgot', NULL),
    (N'Trà đen', N'PhaChe', NULL), (N'Trà lài', N'PhaChe', NULL), (N'Tắc (quất)', N'PhaChe', NULL),
    (N'Đào ngâm', N'PhaChe', NULL), (N'Bí đao', N'PhaChe', NULL), (N'Đường phèn', N'PhaChe', NULL),
    (N'Lá dứa', N'PhaChe', NULL), (N'Thạch nha đam', N'PhaChe', NULL), (N'Đá viên', N'PhaChe', NULL),
    (N'Siro đào', N'PhaChe', NULL), (N'Ly nhựa PET 500ml', N'PhaChe', NULL), (N'Nắp ly cầu', N'PhaChe', NULL),
    (N'Ống hút giấy', N'PhaChe', NULL), (N'Coca-Cola (lon 320ml)', N'PhaChe', NULL),
    (N'Pepsi (lon 320ml)', N'PhaChe', NULL), (N'Red Bull (lon 250ml)', N'PhaChe', NULL),
    (N'Sting dâu (chai 330ml)', N'PhaChe', NULL), (N'Trà Ô Long Tea+ Plus (chai 450ml)', N'PhaChe', NULL),
    (N'Aquafina (chai 500ml)', N'PhaChe', NULL)
) AS v (Ten, Loai, GiaThem) ON nl.TenNguyenLieu = v.Ten
WHERE nl.LoaiThanhPhan IS NULL;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.CK_NL_GiaThem', N'C') IS NOT NULL ALTER TABLE dbo.NguyenLieu DROP CONSTRAINT CK_NL_GiaThem;
IF OBJECT_ID(N'dbo.CK_NL_LoaiThanhPhan', N'C') IS NOT NULL ALTER TABLE dbo.NguyenLieu DROP CONSTRAINT CK_NL_LoaiThanhPhan;
IF OBJECT_ID(N'dbo.CK_DanhMuc_NhomMon', N'C') IS NOT NULL ALTER TABLE dbo.DanhMuc DROP CONSTRAINT CK_DanhMuc_NhomMon;
IF OBJECT_ID(N'dbo.DF_DanhMuc_NhomMon', N'D') IS NOT NULL ALTER TABLE dbo.DanhMuc DROP CONSTRAINT DF_DanhMuc_NhomMon;
IF COL_LENGTH(N'dbo.NguyenLieu', N'GiaThem') IS NOT NULL ALTER TABLE dbo.NguyenLieu DROP COLUMN GiaThem;
IF COL_LENGTH(N'dbo.NguyenLieu', N'LoaiThanhPhan') IS NOT NULL ALTER TABLE dbo.NguyenLieu DROP COLUMN LoaiThanhPhan;
IF COL_LENGTH(N'dbo.DanhMuc', N'NhomMon') IS NOT NULL ALTER TABLE dbo.DanhMuc DROP COLUMN NhomMon;
");
        }
    }
}
