using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyCuaHangBanhMi.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CauHinh_HangThanhVien",
                columns: table => new
                {
                    MaHang = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenHang = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhanTramGiam = table.Column<decimal>(type: "decimal(5,2)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_Hang_Giam"),
                    DiemToiThieu = table.Column<int>(type: "int", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_Hang_Diem")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HangThanhVien", x => x.MaHang);
                    table.CheckConstraint("CK_Hang_Giam", "([PhanTramGiam]>=(0) AND [PhanTramGiam]<=(100))");
                });

            migrationBuilder.CreateTable(
                name: "ChiNhanh",
                columns: table => new
                {
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenChiNhanh = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LoaiChiNhanh = table.Column<byte>(type: "tinyint", nullable: false),
                    DiaChi = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    SoDienThoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_ChiNhanh_Active")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiNhanh", x => x.MaChiNhanh);
                    table.CheckConstraint("CK_ChiNhanh_Loai", "([LoaiChiNhanh]=(2) OR [LoaiChiNhanh]=(1))");
                });

            migrationBuilder.CreateTable(
                name: "DanhMuc",
                columns: table => new
                {
                    MaDanhMuc = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenDanhMuc = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_DanhMuc_Active")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DanhMuc", x => x.MaDanhMuc);
                });

            migrationBuilder.CreateTable(
                name: "DonVi",
                columns: table => new
                {
                    MaDonVi = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenDonVi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LoaiDonVi = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DonVi", x => x.MaDonVi);
                });

            migrationBuilder.CreateTable(
                name: "MenuChucNang",
                columns: table => new
                {
                    MaMenu = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MaMenuCha = table.Column<int>(type: "int", nullable: true),
                    TenHienThi = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MaForm = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Loai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Trang")
                        .Annotation("Relational:DefaultConstraintName", "DF_Menu_Loai"),
                    ThuTu = table.Column<int>(type: "int", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_Menu_ThuTu")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuChucNang", x => x.MaMenu);
                    table.ForeignKey(
                        name: "FK_Menu_Cha",
                        column: x => x.MaMenuCha,
                        principalTable: "MenuChucNang",
                        principalColumn: "MaMenu");
                });

            migrationBuilder.CreateTable(
                name: "NhaCungCap",
                columns: table => new
                {
                    MaNCC = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenNCC = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SoDienThoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DiaChi = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_NCC_Active")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhaCungCap", x => x.MaNCC);
                });

            migrationBuilder.CreateTable(
                name: "VaiTro",
                columns: table => new
                {
                    MaVaiTro = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenVaiTro = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VaiTro", x => x.MaVaiTro);
                });

            migrationBuilder.CreateTable(
                name: "KhachHang",
                columns: table => new
                {
                    MaKhachHang = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaHang = table.Column<int>(type: "int", nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SoDienThoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DiemHienTai = table.Column<int>(type: "int", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_KH_Diem"),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    TheNhan = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_KH_Active")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhachHang", x => x.MaKhachHang);
                    table.ForeignKey(
                        name: "FK_KhachHang_Hang",
                        column: x => x.MaHang,
                        principalTable: "CauHinh_HangThanhVien",
                        principalColumn: "MaHang");
                });

            migrationBuilder.CreateTable(
                name: "KhuyenMai",
                columns: table => new
                {
                    MaKhuyenMai = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenKhuyenMai = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LoaiGiam = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GiaTriGiam = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GiamToiDa = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    DonToiThieu = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_KM_DonToiThieu"),
                    MaChiNhanh = table.Column<int>(type: "int", nullable: true),
                    NgayBatDau = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    NgayKetThuc = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_KM_Active")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhuyenMai", x => x.MaKhuyenMai);
                    table.CheckConstraint("CK_KM_DonToiThieu", "([DonToiThieu]>=(0))");
                    table.CheckConstraint("CK_KM_GiamToiDa", "([GiamToiDa] IS NULL OR [GiamToiDa]>(0))");
                    table.CheckConstraint("CK_KM_GiaTri", "([GiaTriGiam]>(0) AND ([LoaiGiam]=N'SoTien' OR [GiaTriGiam]<=(100)))");
                    table.CheckConstraint("CK_KM_Loai", "([LoaiGiam]=N'SoTien' OR [LoaiGiam]=N'PhanTram')");
                    table.CheckConstraint("CK_KM_Ngay", "([NgayKetThuc]>[NgayBatDau])");
                    table.ForeignKey(
                        name: "FK_KhuyenMai_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                });

            migrationBuilder.CreateTable(
                name: "NhanVien",
                columns: table => new
                {
                    MaNhanVien = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ChucVu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SoDienThoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_NhanVien_Active")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhanVien", x => x.MaNhanVien);
                    table.ForeignKey(
                        name: "FK_NhanVien_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                });

            migrationBuilder.CreateTable(
                name: "ThietBi",
                columns: table => new
                {
                    MaThietBi = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false),
                    TenThietBi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LoaiThietBi = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SoLuong = table.Column<int>(type: "int", nullable: false, defaultValue: 1)
                        .Annotation("Relational:DefaultConstraintName", "DF_TB_SoLuong"),
                    NgayMua = table.Column<DateOnly>(type: "date", nullable: true),
                    DonGiaMua = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TinhTrang = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "DangDung")
                        .Annotation("Relational:DefaultConstraintName", "DF_TB_TinhTrang"),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThietBi", x => x.MaThietBi);
                    table.CheckConstraint("CK_ThietBi_Gia", "([DonGiaMua] IS NULL OR [DonGiaMua]>=(0))");
                    table.CheckConstraint("CK_ThietBi_Loai", "([LoaiThietBi]=N'NoiThat' OR [LoaiThietBi]=N'QuayThuNgan' OR [LoaiThietBi]=N'PhaChe' OR [LoaiThietBi]=N'BaoQuan' OR [LoaiThietBi]=N'BepNuong')");
                    table.CheckConstraint("CK_ThietBi_SoLuong", "([SoLuong]>(0))");
                    table.CheckConstraint("CK_ThietBi_TinhTrang", "([TinhTrang]=N'ThanhLy' OR [TinhTrang]=N'HuHong' OR [TinhTrang]=N'BaoTri' OR [TinhTrang]=N'DangDung')");
                    table.ForeignKey(
                        name: "FK_ThietBi_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                });

            migrationBuilder.CreateTable(
                name: "NguyenLieu",
                columns: table => new
                {
                    MaNguyenLieu = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenNguyenLieu = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MaDonViGoc = table.Column<int>(type: "int", nullable: false),
                    TonToiThieuCanhBao = table.Column<decimal>(type: "decimal(18,3)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_NL_TonMin"),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_NL_Active")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguyenLieu", x => x.MaNguyenLieu);
                    table.ForeignKey(
                        name: "FK_NguyenLieu_DonVi",
                        column: x => x.MaDonViGoc,
                        principalTable: "DonVi",
                        principalColumn: "MaDonVi");
                });

            migrationBuilder.CreateTable(
                name: "QuyDoi_DonVi",
                columns: table => new
                {
                    MaQuyDoi = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaDonViNguon = table.Column<int>(type: "int", nullable: false),
                    MaDonViDich = table.Column<int>(type: "int", nullable: false),
                    HeSo = table.Column<decimal>(type: "decimal(18,6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuyDoi_DonVi", x => x.MaQuyDoi);
                    table.CheckConstraint("CK_QuyDoi_HeSo", "([HeSo]>(0))");
                    table.CheckConstraint("CK_QuyDoi_KhacNhau", "([MaDonViNguon]<>[MaDonViDich])");
                    table.ForeignKey(
                        name: "FK_QuyDoi_Dich",
                        column: x => x.MaDonViDich,
                        principalTable: "DonVi",
                        principalColumn: "MaDonVi");
                    table.ForeignKey(
                        name: "FK_QuyDoi_Nguon",
                        column: x => x.MaDonViNguon,
                        principalTable: "DonVi",
                        principalColumn: "MaDonVi");
                });

            migrationBuilder.CreateTable(
                name: "SanPham",
                columns: table => new
                {
                    MaSanPham = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaDanhMuc = table.Column<int>(type: "int", nullable: false),
                    MaDonViBan = table.Column<int>(type: "int", nullable: false),
                    TenSanPham = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MaSKU = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LoaiSanPham = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "ThanhPham")
                        .Annotation("Relational:DefaultConstraintName", "DF_SP_Loai"),
                    BatBuocCongThuc = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_SP_CT"),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_SP_Active")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SanPham", x => x.MaSanPham);
                    table.CheckConstraint("CK_SanPham_ComboCT", "([LoaiSanPham]<>N'Combo' OR [BatBuocCongThuc]=(0))");
                    table.CheckConstraint("CK_SanPham_Loai", "([LoaiSanPham]=N'Combo' OR [LoaiSanPham]=N'KhongTruKho' OR [LoaiSanPham]=N'ThanhPham')");
                    table.ForeignKey(
                        name: "FK_SanPham_DanhMuc",
                        column: x => x.MaDanhMuc,
                        principalTable: "DanhMuc",
                        principalColumn: "MaDanhMuc");
                    table.ForeignKey(
                        name: "FK_SanPham_DonVi",
                        column: x => x.MaDonViBan,
                        principalTable: "DonVi",
                        principalColumn: "MaDonVi");
                });

            migrationBuilder.CreateTable(
                name: "Phieu_NhapHang",
                columns: table => new
                {
                    MaPhieuNhap = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false),
                    MaNCC = table.Column<int>(type: "int", nullable: false),
                    NgayDat = table.Column<DateOnly>(type: "date", nullable: false),
                    NgayNhan = table.Column<DateOnly>(type: "date", nullable: true),
                    TongTien = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_PN_Tong"),
                    DaThanhToan = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_PN_DaTT"),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "ChoNhap")
                        .Annotation("Relational:DefaultConstraintName", "DF_PN_TT"),
                    TrangThaiCongNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "ChuaTT")
                        .Annotation("Relational:DefaultConstraintName", "DF_PN_No")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Phieu_NhapHang", x => x.MaPhieuNhap);
                    table.ForeignKey(
                        name: "FK_PN_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                    table.ForeignKey(
                        name: "FK_PN_NCC",
                        column: x => x.MaNCC,
                        principalTable: "NhaCungCap",
                        principalColumn: "MaNCC");
                });

            migrationBuilder.CreateTable(
                name: "VaiTro_Menu",
                columns: table => new
                {
                    MaVaiTro = table.Column<int>(type: "int", nullable: false),
                    MaMenu = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VaiTro_Menu", x => new { x.MaVaiTro, x.MaMenu });
                    table.ForeignKey(
                        name: "FK_VaiTroMenu_Menu",
                        column: x => x.MaMenu,
                        principalTable: "MenuChucNang",
                        principalColumn: "MaMenu");
                    table.ForeignKey(
                        name: "FK_VaiTroMenu_VaiTro",
                        column: x => x.MaVaiTro,
                        principalTable: "VaiTro",
                        principalColumn: "MaVaiTro");
                });

            migrationBuilder.CreateTable(
                name: "NhatKy_CaLam",
                columns: table => new
                {
                    MaCa = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false),
                    MaNhanVien = table.Column<int>(type: "int", nullable: false),
                    GioMo = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    GioDong = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    TienDauCa = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_Ca_TienDau"),
                    TienCuoiCa = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TienHeThong = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TienThucDem = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "DangMo")
                        .Annotation("Relational:DefaultConstraintName", "DF_Ca_TrangThai"),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhatKy_CaLam", x => x.MaCa);
                    table.ForeignKey(
                        name: "FK_Ca_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                    table.ForeignKey(
                        name: "FK_Ca_NhanVien",
                        column: x => x.MaNhanVien,
                        principalTable: "NhanVien",
                        principalColumn: "MaNhanVien");
                });

            migrationBuilder.CreateTable(
                name: "Phieu_DieuChuyen",
                columns: table => new
                {
                    MaPhieu = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaKhoGui = table.Column<int>(type: "int", nullable: false),
                    MaKhoNhan = table.Column<int>(type: "int", nullable: false),
                    NgayGui = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    NgayNhan = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "ChoGui")
                        .Annotation("Relational:DefaultConstraintName", "DF_DC_TT"),
                    NguoiGui = table.Column<int>(type: "int", nullable: true),
                    NguoiNhan = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Phieu_DieuChuyen", x => x.MaPhieu);
                    table.CheckConstraint("CK_DC_KhacKho", "([MaKhoGui]<>[MaKhoNhan])");
                    table.ForeignKey(
                        name: "FK_DC_KhoGui",
                        column: x => x.MaKhoGui,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                    table.ForeignKey(
                        name: "FK_DC_KhoNhan",
                        column: x => x.MaKhoNhan,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                    table.ForeignKey(
                        name: "FK_DC_NguoiGui",
                        column: x => x.NguoiGui,
                        principalTable: "NhanVien",
                        principalColumn: "MaNhanVien");
                    table.ForeignKey(
                        name: "FK_DC_NguoiNhan",
                        column: x => x.NguoiNhan,
                        principalTable: "NhanVien",
                        principalColumn: "MaNhanVien");
                });

            migrationBuilder.CreateTable(
                name: "Phieu_HuyHaoHut",
                columns: table => new
                {
                    MaPhieu = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false),
                    NguoiLap = table.Column<int>(type: "int", nullable: false),
                    NgayLap = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_Huy_Ngay"),
                    LyDo = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Draft")
                        .Annotation("Relational:DefaultConstraintName", "DF_Huy_TT")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Phieu_HuyHaoHut", x => x.MaPhieu);
                    table.ForeignKey(
                        name: "FK_Huy_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                    table.ForeignKey(
                        name: "FK_Huy_NguoiLap",
                        column: x => x.NguoiLap,
                        principalTable: "NhanVien",
                        principalColumn: "MaNhanVien");
                });

            migrationBuilder.CreateTable(
                name: "Phieu_KiemKho",
                columns: table => new
                {
                    MaPhieu = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false),
                    NgayKiem = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_KK_Ngay"),
                    NguoiKiem = table.Column<int>(type: "int", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "DangKiem")
                        .Annotation("Relational:DefaultConstraintName", "DF_KK_TT"),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Phieu_KiemKho", x => x.MaPhieu);
                    table.ForeignKey(
                        name: "FK_KK_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                    table.ForeignKey(
                        name: "FK_KK_NguoiKiem",
                        column: x => x.NguoiKiem,
                        principalTable: "NhanVien",
                        principalColumn: "MaNhanVien");
                });

            migrationBuilder.CreateTable(
                name: "TaiKhoan",
                columns: table => new
                {
                    MaTaiKhoan = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNhanVien = table.Column<int>(type: "int", nullable: false),
                    MaVaiTro = table.Column<int>(type: "int", nullable: false),
                    TenDangNhap = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MatKhauBam = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_TaiKhoan_Active"),
                    LanDangNhapCuoi = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaiKhoan", x => x.MaTaiKhoan);
                    table.ForeignKey(
                        name: "FK_TaiKhoan_NhanVien",
                        column: x => x.MaNhanVien,
                        principalTable: "NhanVien",
                        principalColumn: "MaNhanVien");
                    table.ForeignKey(
                        name: "FK_TaiKhoan_VaiTro",
                        column: x => x.MaVaiTro,
                        principalTable: "VaiTro",
                        principalColumn: "MaVaiTro");
                });

            migrationBuilder.CreateTable(
                name: "NhatKy_Kho",
                columns: table => new
                {
                    MaNhatKy = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false),
                    MaNguyenLieu = table.Column<int>(type: "int", nullable: false),
                    LoaiGiaoDich = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SoLuongThayDoi = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    TonSau = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    MaNhanVien = table.Column<int>(type: "int", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_NK_Ngay"),
                    LoaiThamChieu = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    MaThamChieu = table.Column<int>(type: "int", nullable: true),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhatKy_Kho", x => x.MaNhatKy);
                    table.ForeignKey(
                        name: "FK_NK_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                    table.ForeignKey(
                        name: "FK_NK_NguyenLieu",
                        column: x => x.MaNguyenLieu,
                        principalTable: "NguyenLieu",
                        principalColumn: "MaNguyenLieu");
                    table.ForeignKey(
                        name: "FK_NK_NhanVien",
                        column: x => x.MaNhanVien,
                        principalTable: "NhanVien",
                        principalColumn: "MaNhanVien");
                });

            migrationBuilder.CreateTable(
                name: "TonKho_ChiNhanh",
                columns: table => new
                {
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false),
                    MaNguyenLieu = table.Column<int>(type: "int", nullable: false),
                    SoLuongTon = table.Column<decimal>(type: "decimal(18,3)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_Ton_SL"),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_Ton_Ngay")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TonKho_ChiNhanh", x => new { x.MaChiNhanh, x.MaNguyenLieu });
                    table.ForeignKey(
                        name: "FK_Ton_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                    table.ForeignKey(
                        name: "FK_Ton_NguyenLieu",
                        column: x => x.MaNguyenLieu,
                        principalTable: "NguyenLieu",
                        principalColumn: "MaNguyenLieu");
                });

            migrationBuilder.CreateTable(
                name: "Combo_ChiTiet",
                columns: table => new
                {
                    MaCombo = table.Column<int>(type: "int", nullable: false),
                    MaSanPham = table.Column<int>(type: "int", nullable: false),
                    SoLuong = table.Column<int>(type: "int", nullable: false, defaultValue: 1)
                        .Annotation("Relational:DefaultConstraintName", "DF_Combo_SoLuong")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Combo_ChiTiet", x => new { x.MaCombo, x.MaSanPham });
                    table.CheckConstraint("CK_Combo_KhacNhau", "([MaCombo]<>[MaSanPham])");
                    table.CheckConstraint("CK_Combo_SoLuong", "([SoLuong]>(0))");
                    table.ForeignKey(
                        name: "FK_Combo_Combo",
                        column: x => x.MaCombo,
                        principalTable: "SanPham",
                        principalColumn: "MaSanPham");
                    table.ForeignKey(
                        name: "FK_Combo_SanPham",
                        column: x => x.MaSanPham,
                        principalTable: "SanPham",
                        principalColumn: "MaSanPham");
                });

            migrationBuilder.CreateTable(
                name: "CongThuc",
                columns: table => new
                {
                    MaSanPham = table.Column<int>(type: "int", nullable: false),
                    MaNguyenLieu = table.Column<int>(type: "int", nullable: false),
                    SoLuongTrenMotPhan = table.Column<decimal>(type: "decimal(18,6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CongThuc", x => new { x.MaSanPham, x.MaNguyenLieu });
                    table.CheckConstraint("CK_CongThuc_SL", "([SoLuongTrenMotPhan]>(0))");
                    table.ForeignKey(
                        name: "FK_CongThuc_NguyenLieu",
                        column: x => x.MaNguyenLieu,
                        principalTable: "NguyenLieu",
                        principalColumn: "MaNguyenLieu");
                    table.ForeignKey(
                        name: "FK_CongThuc_SanPham",
                        column: x => x.MaSanPham,
                        principalTable: "SanPham",
                        principalColumn: "MaSanPham");
                });

            migrationBuilder.CreateTable(
                name: "SanPham_ChiNhanh",
                columns: table => new
                {
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false),
                    MaSanPham = table.Column<int>(type: "int", nullable: false),
                    GiaBan = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ConBan = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_SPCN_ConBan")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SanPham_ChiNhanh", x => new { x.MaChiNhanh, x.MaSanPham });
                    table.CheckConstraint("CK_SPCN_Gia", "([GiaBan]>=(0))");
                    table.ForeignKey(
                        name: "FK_SPCN_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                    table.ForeignKey(
                        name: "FK_SPCN_SanPham",
                        column: x => x.MaSanPham,
                        principalTable: "SanPham",
                        principalColumn: "MaSanPham");
                });

            migrationBuilder.CreateTable(
                name: "ChiTiet_NhapHang",
                columns: table => new
                {
                    MaChiTiet = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaPhieuNhap = table.Column<int>(type: "int", nullable: false),
                    MaNguyenLieu = table.Column<int>(type: "int", nullable: false),
                    SoLuong = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    DonGiaNhap = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ThanhTien = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTiet_NhapHang", x => x.MaChiTiet);
                    table.CheckConstraint("CK_CTNH_SL", "([SoLuong]>(0) AND [DonGiaNhap]>=(0))");
                    table.ForeignKey(
                        name: "FK_CTNH_NL",
                        column: x => x.MaNguyenLieu,
                        principalTable: "NguyenLieu",
                        principalColumn: "MaNguyenLieu");
                    table.ForeignKey(
                        name: "FK_CTNH_Phieu",
                        column: x => x.MaPhieuNhap,
                        principalTable: "Phieu_NhapHang",
                        principalColumn: "MaPhieuNhap");
                });

            migrationBuilder.CreateTable(
                name: "HoaDon",
                columns: table => new
                {
                    MaHoaDon = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaDonLocal = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MaChiNhanh = table.Column<int>(type: "int", nullable: false),
                    MaThuNgan = table.Column<int>(type: "int", nullable: false),
                    MaKhachHang = table.Column<int>(type: "int", nullable: true),
                    MaCa = table.Column<int>(type: "int", nullable: true),
                    MaKhuyenMai = table.Column<int>(type: "int", nullable: true),
                    NguonDon = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "POS")
                        .Annotation("Relational:DefaultConstraintName", "DF_HD_Nguon"),
                    LoaiDon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "TaiQuay")
                        .Annotation("Relational:DefaultConstraintName", "DF_HD_Loai"),
                    TongTienHang = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_HD_TienHang"),
                    TienGiam = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_HD_Giam"),
                    PhiShip = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_HD_Ship"),
                    TongThanhToan = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_HD_Tong"),
                    DiemCong = table.Column<int>(type: "int", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_HD_DiemCong"),
                    DiemTru = table.Column<int>(type: "int", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_HD_DiemTru"),
                    TrangThaiDon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "XacNhan")
                        .Annotation("Relational:DefaultConstraintName", "DF_HD_TTDon"),
                    TrangThaiThanhToan = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "ChuaTT")
                        .Annotation("Relational:DefaultConstraintName", "DF_HD_TTTT"),
                    NgayTao = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_HD_NgayTao"),
                    NgayThanhToan = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HoaDon", x => x.MaHoaDon);
                    table.CheckConstraint("CK_HoaDon_Tien", "([TongTienHang]>=(0) AND [TienGiam]>=(0) AND [PhiShip]>=(0) AND [TongThanhToan]>=(0))");
                    table.ForeignKey(
                        name: "FK_HoaDon_Ca",
                        column: x => x.MaCa,
                        principalTable: "NhatKy_CaLam",
                        principalColumn: "MaCa");
                    table.ForeignKey(
                        name: "FK_HoaDon_ChiNhanh",
                        column: x => x.MaChiNhanh,
                        principalTable: "ChiNhanh",
                        principalColumn: "MaChiNhanh");
                    table.ForeignKey(
                        name: "FK_HoaDon_KhachHang",
                        column: x => x.MaKhachHang,
                        principalTable: "KhachHang",
                        principalColumn: "MaKhachHang");
                    table.ForeignKey(
                        name: "FK_HoaDon_KhuyenMai",
                        column: x => x.MaKhuyenMai,
                        principalTable: "KhuyenMai",
                        principalColumn: "MaKhuyenMai");
                    table.ForeignKey(
                        name: "FK_HoaDon_ThuNgan",
                        column: x => x.MaThuNgan,
                        principalTable: "NhanVien",
                        principalColumn: "MaNhanVien");
                });

            migrationBuilder.CreateTable(
                name: "ChiTiet_DieuChuyen",
                columns: table => new
                {
                    MaChiTiet = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaPhieu = table.Column<int>(type: "int", nullable: false),
                    MaNguyenLieu = table.Column<int>(type: "int", nullable: false),
                    SoLuongGui = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    SoLuongNhanThucTe = table.Column<decimal>(type: "decimal(18,3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTiet_DieuChuyen", x => x.MaChiTiet);
                    table.CheckConstraint("CK_CTDC_SL", "([SoLuongGui]>(0))");
                    table.ForeignKey(
                        name: "FK_CTDC_NL",
                        column: x => x.MaNguyenLieu,
                        principalTable: "NguyenLieu",
                        principalColumn: "MaNguyenLieu");
                    table.ForeignKey(
                        name: "FK_CTDC_Phieu",
                        column: x => x.MaPhieu,
                        principalTable: "Phieu_DieuChuyen",
                        principalColumn: "MaPhieu");
                });

            migrationBuilder.CreateTable(
                name: "ChiTiet_HuyHaoHut",
                columns: table => new
                {
                    MaChiTiet = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaPhieu = table.Column<int>(type: "int", nullable: false),
                    MaNguyenLieu = table.Column<int>(type: "int", nullable: false),
                    SoLuong = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTiet_HuyHaoHut", x => x.MaChiTiet);
                    table.CheckConstraint("CK_CTHuy_SL", "([SoLuong]>(0))");
                    table.ForeignKey(
                        name: "FK_CTHuy_NL",
                        column: x => x.MaNguyenLieu,
                        principalTable: "NguyenLieu",
                        principalColumn: "MaNguyenLieu");
                    table.ForeignKey(
                        name: "FK_CTHuy_Phieu",
                        column: x => x.MaPhieu,
                        principalTable: "Phieu_HuyHaoHut",
                        principalColumn: "MaPhieu");
                });

            migrationBuilder.CreateTable(
                name: "ChiTiet_KiemKho",
                columns: table => new
                {
                    MaChiTiet = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaPhieu = table.Column<int>(type: "int", nullable: false),
                    MaNguyenLieu = table.Column<int>(type: "int", nullable: false),
                    SoLuongHeThong = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    SoLuongThucTe = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    ChenhLech = table.Column<decimal>(type: "decimal(19,3)", nullable: true, computedColumnSql: "([SoLuongThucTe]-[SoLuongHeThong])", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTiet_KiemKho", x => x.MaChiTiet);
                    table.ForeignKey(
                        name: "FK_CTKK_NL",
                        column: x => x.MaNguyenLieu,
                        principalTable: "NguyenLieu",
                        principalColumn: "MaNguyenLieu");
                    table.ForeignKey(
                        name: "FK_CTKK_Phieu",
                        column: x => x.MaPhieu,
                        principalTable: "Phieu_KiemKho",
                        principalColumn: "MaPhieu");
                });

            migrationBuilder.CreateTable(
                name: "ChiTiet_HoaDon",
                columns: table => new
                {
                    MaChiTiet = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaHoaDon = table.Column<int>(type: "int", nullable: false),
                    MaSanPham = table.Column<int>(type: "int", nullable: false),
                    TenSanPhamChup = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SoLuong = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    DonGia = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GiamDong = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValueSql: "((0))")
                        .Annotation("Relational:DefaultConstraintName", "DF_CTHD_Giam"),
                    ThanhTien = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTiet_HoaDon", x => x.MaChiTiet);
                    table.CheckConstraint("CK_CTHD_Gia", "([DonGia]>=(0) AND [ThanhTien]>=(0))");
                    table.CheckConstraint("CK_CTHD_SL", "([SoLuong]>(0))");
                    table.ForeignKey(
                        name: "FK_CTHD_HoaDon",
                        column: x => x.MaHoaDon,
                        principalTable: "HoaDon",
                        principalColumn: "MaHoaDon");
                    table.ForeignKey(
                        name: "FK_CTHD_SanPham",
                        column: x => x.MaSanPham,
                        principalTable: "SanPham",
                        principalColumn: "MaSanPham");
                });

            migrationBuilder.CreateTable(
                name: "GiaoDich_TichDiem",
                columns: table => new
                {
                    MaGD = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaKhachHang = table.Column<int>(type: "int", nullable: false),
                    MaHoaDon = table.Column<int>(type: "int", nullable: true),
                    SoDiemThayDoi = table.Column<int>(type: "int", nullable: false),
                    DiemSauGD = table.Column<int>(type: "int", nullable: false),
                    LyDo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_GDDiem_Ngay")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiaoDich_TichDiem", x => x.MaGD);
                    table.ForeignKey(
                        name: "FK_GDDiem_HD",
                        column: x => x.MaHoaDon,
                        principalTable: "HoaDon",
                        principalColumn: "MaHoaDon");
                    table.ForeignKey(
                        name: "FK_GDDiem_KH",
                        column: x => x.MaKhachHang,
                        principalTable: "KhachHang",
                        principalColumn: "MaKhachHang");
                });

            migrationBuilder.CreateTable(
                name: "NhatKy_GiaoHang",
                columns: table => new
                {
                    MaGiaoHang = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaHoaDon = table.Column<int>(type: "int", nullable: false),
                    LoaiShip = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenShipper = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SoDienThoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DiaChi = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "ChoLay")
                        .Annotation("Relational:DefaultConstraintName", "DF_GH_TT"),
                    GioLay = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    GioGiao = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhatKy_GiaoHang", x => x.MaGiaoHang);
                    table.ForeignKey(
                        name: "FK_GiaoHang_HoaDon",
                        column: x => x.MaHoaDon,
                        principalTable: "HoaDon",
                        principalColumn: "MaHoaDon");
                });

            migrationBuilder.CreateTable(
                name: "ThanhToan_HoaDon",
                columns: table => new
                {
                    MaThanhToan = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaHoaDon = table.Column<int>(type: "int", nullable: false),
                    HinhThuc = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SoTien = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ThoiGian = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_TTHD_TG"),
                    MaThamChieu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NguoiThu = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThanhToan_HoaDon", x => x.MaThanhToan);
                    table.CheckConstraint("CK_TTHD_SoTien", "([SoTien]>(0))");
                    table.ForeignKey(
                        name: "FK_TTHD_HoaDon",
                        column: x => x.MaHoaDon,
                        principalTable: "HoaDon",
                        principalColumn: "MaHoaDon");
                    table.ForeignKey(
                        name: "FK_TTHD_NguoiThu",
                        column: x => x.NguoiThu,
                        principalTable: "NhanVien",
                        principalColumn: "MaNhanVien");
                });

            migrationBuilder.CreateIndex(
                name: "UQ_ChiNhanh_MaCode",
                table: "ChiNhanh",
                column: "MaCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChiTiet_DieuChuyen_MaNguyenLieu",
                table: "ChiTiet_DieuChuyen",
                column: "MaNguyenLieu");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTiet_DieuChuyen_MaPhieu",
                table: "ChiTiet_DieuChuyen",
                column: "MaPhieu");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTiet_HoaDon_MaSanPham",
                table: "ChiTiet_HoaDon",
                column: "MaSanPham");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietHD_HoaDon",
                table: "ChiTiet_HoaDon",
                column: "MaHoaDon");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTiet_HuyHaoHut_MaNguyenLieu",
                table: "ChiTiet_HuyHaoHut",
                column: "MaNguyenLieu");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTiet_HuyHaoHut_MaPhieu",
                table: "ChiTiet_HuyHaoHut",
                column: "MaPhieu");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTiet_KiemKho_MaNguyenLieu",
                table: "ChiTiet_KiemKho",
                column: "MaNguyenLieu");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTiet_KiemKho_MaPhieu",
                table: "ChiTiet_KiemKho",
                column: "MaPhieu");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTiet_NhapHang_MaNguyenLieu",
                table: "ChiTiet_NhapHang",
                column: "MaNguyenLieu");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTiet_NhapHang_MaPhieuNhap",
                table: "ChiTiet_NhapHang",
                column: "MaPhieuNhap");

            migrationBuilder.CreateIndex(
                name: "IX_ComboChiTiet_SanPham",
                table: "Combo_ChiTiet",
                column: "MaSanPham");

            migrationBuilder.CreateIndex(
                name: "IX_CongThuc_MaNguyenLieu",
                table: "CongThuc",
                column: "MaNguyenLieu");

            migrationBuilder.CreateIndex(
                name: "UQ_DonVi_Ten",
                table: "DonVi",
                column: "TenDonVi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GiaoDich_TichDiem_MaHoaDon",
                table: "GiaoDich_TichDiem",
                column: "MaHoaDon");

            migrationBuilder.CreateIndex(
                name: "IX_GiaoDichDiem_KH",
                table: "GiaoDich_TichDiem",
                column: "MaKhachHang");

            migrationBuilder.CreateIndex(
                name: "IX_HoaDon_ChiNhanh_Ngay",
                table: "HoaDon",
                columns: new[] { "MaChiNhanh", "NgayTao" });

            migrationBuilder.CreateIndex(
                name: "IX_HoaDon_MaCa",
                table: "HoaDon",
                column: "MaCa");

            migrationBuilder.CreateIndex(
                name: "IX_HoaDon_MaKhachHang",
                table: "HoaDon",
                column: "MaKhachHang");

            migrationBuilder.CreateIndex(
                name: "IX_HoaDon_MaKhuyenMai",
                table: "HoaDon",
                column: "MaKhuyenMai");

            migrationBuilder.CreateIndex(
                name: "IX_HoaDon_MaThuNgan",
                table: "HoaDon",
                column: "MaThuNgan");

            migrationBuilder.CreateIndex(
                name: "IX_KhachHang_MaHang",
                table: "KhachHang",
                column: "MaHang");

            migrationBuilder.CreateIndex(
                name: "UQ_KhachHang_SDT",
                table: "KhachHang",
                column: "SoDienThoai",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KhuyenMai_MaChiNhanh",
                table: "KhuyenMai",
                column: "MaChiNhanh");

            migrationBuilder.CreateIndex(
                name: "IX_KhuyenMai_Ngay",
                table: "KhuyenMai",
                columns: new[] { "NgayBatDau", "NgayKetThuc" });

            migrationBuilder.CreateIndex(
                name: "UQ_KhuyenMai_MaCode",
                table: "KhuyenMai",
                column: "MaCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuChucNang_MaMenuCha",
                table: "MenuChucNang",
                column: "MaMenuCha");

            migrationBuilder.CreateIndex(
                name: "UQ_Menu_MaCode",
                table: "MenuChucNang",
                column: "MaCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NguyenLieu_MaDonViGoc",
                table: "NguyenLieu",
                column: "MaDonViGoc");

            migrationBuilder.CreateIndex(
                name: "IX_NhanVien_MaChiNhanh",
                table: "NhanVien",
                column: "MaChiNhanh");

            migrationBuilder.CreateIndex(
                name: "UQ_NhanVien_MaCode",
                table: "NhanVien",
                column: "MaCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NhatKy_CaLam_MaChiNhanh",
                table: "NhatKy_CaLam",
                column: "MaChiNhanh");

            migrationBuilder.CreateIndex(
                name: "IX_NhatKy_CaLam_MaNhanVien",
                table: "NhatKy_CaLam",
                column: "MaNhanVien");

            migrationBuilder.CreateIndex(
                name: "UQ_GiaoHang_HoaDon",
                table: "NhatKy_GiaoHang",
                column: "MaHoaDon",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NhatKy_Kho_MaNguyenLieu",
                table: "NhatKy_Kho",
                column: "MaNguyenLieu");

            migrationBuilder.CreateIndex(
                name: "IX_NhatKy_Kho_MaNhanVien",
                table: "NhatKy_Kho",
                column: "MaNhanVien");

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyKho_CN_NL_Ngay",
                table: "NhatKy_Kho",
                columns: new[] { "MaChiNhanh", "MaNguyenLieu", "NgayTao" });

            migrationBuilder.CreateIndex(
                name: "IX_Phieu_DieuChuyen_MaKhoGui",
                table: "Phieu_DieuChuyen",
                column: "MaKhoGui");

            migrationBuilder.CreateIndex(
                name: "IX_Phieu_DieuChuyen_MaKhoNhan",
                table: "Phieu_DieuChuyen",
                column: "MaKhoNhan");

            migrationBuilder.CreateIndex(
                name: "IX_Phieu_DieuChuyen_NguoiGui",
                table: "Phieu_DieuChuyen",
                column: "NguoiGui");

            migrationBuilder.CreateIndex(
                name: "IX_Phieu_DieuChuyen_NguoiNhan",
                table: "Phieu_DieuChuyen",
                column: "NguoiNhan");

            migrationBuilder.CreateIndex(
                name: "IX_Phieu_HuyHaoHut_MaChiNhanh",
                table: "Phieu_HuyHaoHut",
                column: "MaChiNhanh");

            migrationBuilder.CreateIndex(
                name: "IX_Phieu_HuyHaoHut_NguoiLap",
                table: "Phieu_HuyHaoHut",
                column: "NguoiLap");

            migrationBuilder.CreateIndex(
                name: "IX_Phieu_KiemKho_MaChiNhanh",
                table: "Phieu_KiemKho",
                column: "MaChiNhanh");

            migrationBuilder.CreateIndex(
                name: "IX_Phieu_KiemKho_NguoiKiem",
                table: "Phieu_KiemKho",
                column: "NguoiKiem");

            migrationBuilder.CreateIndex(
                name: "IX_Phieu_NhapHang_MaChiNhanh",
                table: "Phieu_NhapHang",
                column: "MaChiNhanh");

            migrationBuilder.CreateIndex(
                name: "IX_Phieu_NhapHang_MaNCC",
                table: "Phieu_NhapHang",
                column: "MaNCC");

            migrationBuilder.CreateIndex(
                name: "IX_QuyDoi_DonVi_MaDonViDich",
                table: "QuyDoi_DonVi",
                column: "MaDonViDich");

            migrationBuilder.CreateIndex(
                name: "UQ_QuyDoi",
                table: "QuyDoi_DonVi",
                columns: new[] { "MaDonViNguon", "MaDonViDich" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SanPham_MaDanhMuc",
                table: "SanPham",
                column: "MaDanhMuc");

            migrationBuilder.CreateIndex(
                name: "IX_SanPham_MaDonViBan",
                table: "SanPham",
                column: "MaDonViBan");

            migrationBuilder.CreateIndex(
                name: "IX_SanPham_ChiNhanh_MaSanPham",
                table: "SanPham_ChiNhanh",
                column: "MaSanPham");

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoan_MaVaiTro",
                table: "TaiKhoan",
                column: "MaVaiTro");

            migrationBuilder.CreateIndex(
                name: "UQ_TaiKhoan_NhanVien",
                table: "TaiKhoan",
                column: "MaNhanVien",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_TaiKhoan_TenDangNhap",
                table: "TaiKhoan",
                column: "TenDangNhap",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThanhToan_HoaDon_MaHoaDon",
                table: "ThanhToan_HoaDon",
                column: "MaHoaDon");

            migrationBuilder.CreateIndex(
                name: "IX_ThanhToan_HoaDon_NguoiThu",
                table: "ThanhToan_HoaDon",
                column: "NguoiThu");

            migrationBuilder.CreateIndex(
                name: "IX_ThietBi_ChiNhanh",
                table: "ThietBi",
                columns: new[] { "MaChiNhanh", "LoaiThietBi" });

            migrationBuilder.CreateIndex(
                name: "UQ_ThietBi_MaCode",
                table: "ThietBi",
                column: "MaCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TonKho_ChiNhanh_MaNguyenLieu",
                table: "TonKho_ChiNhanh",
                column: "MaNguyenLieu");

            migrationBuilder.CreateIndex(
                name: "UQ_VaiTro_MaCode",
                table: "VaiTro",
                column: "MaCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VaiTro_Menu_MaMenu",
                table: "VaiTro_Menu",
                column: "MaMenu");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChiTiet_DieuChuyen");

            migrationBuilder.DropTable(
                name: "ChiTiet_HoaDon");

            migrationBuilder.DropTable(
                name: "ChiTiet_HuyHaoHut");

            migrationBuilder.DropTable(
                name: "ChiTiet_KiemKho");

            migrationBuilder.DropTable(
                name: "ChiTiet_NhapHang");

            migrationBuilder.DropTable(
                name: "Combo_ChiTiet");

            migrationBuilder.DropTable(
                name: "CongThuc");

            migrationBuilder.DropTable(
                name: "GiaoDich_TichDiem");

            migrationBuilder.DropTable(
                name: "NhatKy_GiaoHang");

            migrationBuilder.DropTable(
                name: "NhatKy_Kho");

            migrationBuilder.DropTable(
                name: "QuyDoi_DonVi");

            migrationBuilder.DropTable(
                name: "SanPham_ChiNhanh");

            migrationBuilder.DropTable(
                name: "TaiKhoan");

            migrationBuilder.DropTable(
                name: "ThanhToan_HoaDon");

            migrationBuilder.DropTable(
                name: "ThietBi");

            migrationBuilder.DropTable(
                name: "TonKho_ChiNhanh");

            migrationBuilder.DropTable(
                name: "VaiTro_Menu");

            migrationBuilder.DropTable(
                name: "Phieu_DieuChuyen");

            migrationBuilder.DropTable(
                name: "Phieu_HuyHaoHut");

            migrationBuilder.DropTable(
                name: "Phieu_KiemKho");

            migrationBuilder.DropTable(
                name: "Phieu_NhapHang");

            migrationBuilder.DropTable(
                name: "SanPham");

            migrationBuilder.DropTable(
                name: "HoaDon");

            migrationBuilder.DropTable(
                name: "NguyenLieu");

            migrationBuilder.DropTable(
                name: "MenuChucNang");

            migrationBuilder.DropTable(
                name: "VaiTro");

            migrationBuilder.DropTable(
                name: "NhaCungCap");

            migrationBuilder.DropTable(
                name: "DanhMuc");

            migrationBuilder.DropTable(
                name: "NhatKy_CaLam");

            migrationBuilder.DropTable(
                name: "KhachHang");

            migrationBuilder.DropTable(
                name: "KhuyenMai");

            migrationBuilder.DropTable(
                name: "DonVi");

            migrationBuilder.DropTable(
                name: "NhanVien");

            migrationBuilder.DropTable(
                name: "CauHinh_HangThanhVien");

            migrationBuilder.DropTable(
                name: "ChiNhanh");
        }
    }
}
