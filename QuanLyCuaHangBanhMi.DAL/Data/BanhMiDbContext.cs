using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Data;

public partial class BanhMiDbContext : DbContext
{
    public BanhMiDbContext(DbContextOptions<BanhMiDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<CauHinhHangThanhVien> CauHinhHangThanhViens { get; set; }

    public virtual DbSet<ChiNhanh> ChiNhanhs { get; set; }

    public virtual DbSet<ChiTietDieuChuyen> ChiTietDieuChuyens { get; set; }

    public virtual DbSet<ChiTietHoaDon> ChiTietHoaDons { get; set; }

    public virtual DbSet<ChiTietHuyHaoHut> ChiTietHuyHaoHuts { get; set; }

    public virtual DbSet<ChiTietKiemKho> ChiTietKiemKhos { get; set; }

    public virtual DbSet<ChiTietNhapHang> ChiTietNhapHangs { get; set; }

    public virtual DbSet<ComboChiTiet> ComboChiTiets { get; set; }

    public virtual DbSet<CongThuc> CongThucs { get; set; }

    public virtual DbSet<DanhMuc> DanhMucs { get; set; }

    public virtual DbSet<DonVi> DonVis { get; set; }

    public virtual DbSet<GiaoDichTichDiem> GiaoDichTichDiems { get; set; }

    public virtual DbSet<HoaDon> HoaDons { get; set; }

    public virtual DbSet<KhachHang> KhachHangs { get; set; }

    public virtual DbSet<KhuyenMai> KhuyenMais { get; set; }

    public virtual DbSet<MenuChucNang> MenuChucNangs { get; set; }

    public virtual DbSet<NguyenLieu> NguyenLieus { get; set; }

    public virtual DbSet<NhaCungCap> NhaCungCaps { get; set; }

    public virtual DbSet<NhanVien> NhanViens { get; set; }

    public virtual DbSet<NhatKyCaLam> NhatKyCaLams { get; set; }

    public virtual DbSet<NhatKyGiaoHang> NhatKyGiaoHangs { get; set; }

    public virtual DbSet<NhatKyKho> NhatKyKhos { get; set; }

    public virtual DbSet<PhieuDieuChuyen> PhieuDieuChuyens { get; set; }

    public virtual DbSet<PhieuHuyHaoHut> PhieuHuyHaoHuts { get; set; }

    public virtual DbSet<PhieuKiemKho> PhieuKiemKhos { get; set; }

    public virtual DbSet<PhieuNhapHang> PhieuNhapHangs { get; set; }

    public virtual DbSet<QuyDoiDonVi> QuyDoiDonVis { get; set; }

    public virtual DbSet<SanPham> SanPhams { get; set; }

    public virtual DbSet<SanPhamChiNhanh> SanPhamChiNhanhs { get; set; }

    public virtual DbSet<TaiKhoan> TaiKhoans { get; set; }

    public virtual DbSet<ThanhToanHoaDon> ThanhToanHoaDons { get; set; }

    public virtual DbSet<ThietBi> ThietBis { get; set; }

    public virtual DbSet<TonKhoChiNhanh> TonKhoChiNhanhs { get; set; }

    public virtual DbSet<VaiTro> VaiTros { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CauHinhHangThanhVien>(entity =>
        {
            entity.HasKey(e => e.MaHang).HasName("PK_HangThanhVien");

            entity.ToTable("CauHinh_HangThanhVien");

            entity.Property(e => e.PhanTramGiam).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.TenHang).HasMaxLength(50);
        });

        modelBuilder.Entity<ChiNhanh>(entity =>
        {
            entity.HasKey(e => e.MaChiNhanh);

            entity.ToTable("ChiNhanh");

            entity.HasIndex(e => e.MaCode, "UQ_ChiNhanh_MaCode").IsUnique();

            entity.Property(e => e.DangHoatDong).HasDefaultValue(true, "DF_ChiNhanh_Active");
            entity.Property(e => e.DiaChi).HasMaxLength(255);
            entity.Property(e => e.MaCode).HasMaxLength(20);
            entity.Property(e => e.SoDienThoai).HasMaxLength(20);
            entity.Property(e => e.TenChiNhanh).HasMaxLength(200);
        });

        modelBuilder.Entity<ChiTietDieuChuyen>(entity =>
        {
            entity.HasKey(e => e.MaChiTiet);

            entity.ToTable("ChiTiet_DieuChuyen");

            entity.Property(e => e.SoLuongGui).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.SoLuongNhanThucTe).HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.MaNguyenLieuNavigation).WithMany(p => p.ChiTietDieuChuyens)
                .HasForeignKey(d => d.MaNguyenLieu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTDC_NL");

            entity.HasOne(d => d.MaPhieuNavigation).WithMany(p => p.ChiTietDieuChuyens)
                .HasForeignKey(d => d.MaPhieu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTDC_Phieu");
        });

        modelBuilder.Entity<ChiTietHoaDon>(entity =>
        {
            entity.HasKey(e => e.MaChiTiet);

            entity.ToTable("ChiTiet_HoaDon");

            entity.HasIndex(e => e.MaHoaDon, "IX_ChiTietHD_HoaDon");

            entity.Property(e => e.DonGia).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.GhiChu).HasMaxLength(255);
            entity.Property(e => e.GiamDong).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.SoLuong).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.TenSanPhamChup).HasMaxLength(200);
            entity.Property(e => e.ThanhTien).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.MaHoaDonNavigation).WithMany(p => p.ChiTietHoaDons)
                .HasForeignKey(d => d.MaHoaDon)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTHD_HoaDon");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.ChiTietHoaDons)
                .HasForeignKey(d => d.MaSanPham)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTHD_SanPham");
        });

        modelBuilder.Entity<ChiTietHuyHaoHut>(entity =>
        {
            entity.HasKey(e => e.MaChiTiet);

            entity.ToTable("ChiTiet_HuyHaoHut");

            entity.Property(e => e.GhiChu).HasMaxLength(255);
            entity.Property(e => e.SoLuong).HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.MaNguyenLieuNavigation).WithMany(p => p.ChiTietHuyHaoHuts)
                .HasForeignKey(d => d.MaNguyenLieu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTHuy_NL");

            entity.HasOne(d => d.MaPhieuNavigation).WithMany(p => p.ChiTietHuyHaoHuts)
                .HasForeignKey(d => d.MaPhieu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTHuy_Phieu");
        });

        modelBuilder.Entity<ChiTietKiemKho>(entity =>
        {
            entity.HasKey(e => e.MaChiTiet);

            entity.ToTable("ChiTiet_KiemKho");

            entity.Property(e => e.ChenhLech)
                .HasComputedColumnSql("([SoLuongThucTe]-[SoLuongHeThong])", true)
                .HasColumnType("decimal(19, 3)");
            entity.Property(e => e.SoLuongHeThong).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.SoLuongThucTe).HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.MaNguyenLieuNavigation).WithMany(p => p.ChiTietKiemKhos)
                .HasForeignKey(d => d.MaNguyenLieu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTKK_NL");

            entity.HasOne(d => d.MaPhieuNavigation).WithMany(p => p.ChiTietKiemKhos)
                .HasForeignKey(d => d.MaPhieu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTKK_Phieu");
        });

        modelBuilder.Entity<ChiTietNhapHang>(entity =>
        {
            entity.HasKey(e => e.MaChiTiet);

            entity.ToTable("ChiTiet_NhapHang");

            entity.Property(e => e.DonGiaNhap).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.SoLuong).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.ThanhTien).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.MaNguyenLieuNavigation).WithMany(p => p.ChiTietNhapHangs)
                .HasForeignKey(d => d.MaNguyenLieu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTNH_NL");

            entity.HasOne(d => d.MaPhieuNhapNavigation).WithMany(p => p.ChiTietNhapHangs)
                .HasForeignKey(d => d.MaPhieuNhap)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CTNH_Phieu");
        });

        modelBuilder.Entity<ComboChiTiet>(entity =>
        {
            entity.HasKey(e => new { e.MaCombo, e.MaSanPham });

            entity.ToTable("Combo_ChiTiet");

            entity.HasIndex(e => e.MaSanPham, "IX_ComboChiTiet_SanPham");

            entity.Property(e => e.SoLuong).HasDefaultValue(1, "DF_Combo_SoLuong");

            entity.HasOne(d => d.MaComboNavigation).WithMany(p => p.ComboChiTietMaComboNavigations)
                .HasForeignKey(d => d.MaCombo)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Combo_Combo");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.ComboChiTietMaSanPhamNavigations)
                .HasForeignKey(d => d.MaSanPham)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Combo_SanPham");
        });

        modelBuilder.Entity<CongThuc>(entity =>
        {
            entity.HasKey(e => new { e.MaSanPham, e.MaNguyenLieu });

            entity.ToTable("CongThuc");

            entity.Property(e => e.SoLuongTrenMotPhan).HasColumnType("decimal(18, 6)");

            entity.HasOne(d => d.MaNguyenLieuNavigation).WithMany(p => p.CongThucs)
                .HasForeignKey(d => d.MaNguyenLieu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CongThuc_NguyenLieu");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.CongThucs)
                .HasForeignKey(d => d.MaSanPham)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CongThuc_SanPham");
        });

        modelBuilder.Entity<DanhMuc>(entity =>
        {
            entity.HasKey(e => e.MaDanhMuc);

            entity.ToTable("DanhMuc");

            entity.Property(e => e.DangHoatDong).HasDefaultValue(true, "DF_DanhMuc_Active");
            entity.Property(e => e.TenDanhMuc).HasMaxLength(100);
            entity.Property(e => e.NhomMon).HasMaxLength(20).HasDefaultValue("BanhMiMan", "DF_DanhMuc_NhomMon");
        });

        modelBuilder.Entity<DonVi>(entity =>
        {
            entity.HasKey(e => e.MaDonVi);

            entity.ToTable("DonVi");

            entity.HasIndex(e => e.TenDonVi, "UQ_DonVi_Ten").IsUnique();

            entity.Property(e => e.LoaiDonVi).HasMaxLength(20);
            entity.Property(e => e.TenDonVi).HasMaxLength(50);
        });

        modelBuilder.Entity<GiaoDichTichDiem>(entity =>
        {
            entity.HasKey(e => e.MaGd);

            entity.ToTable("GiaoDich_TichDiem");

            entity.HasIndex(e => e.MaKhachHang, "IX_GiaoDichDiem_KH");

            entity.Property(e => e.MaGd).HasColumnName("MaGD");
            entity.Property(e => e.DiemSauGd).HasColumnName("DiemSauGD");
            entity.Property(e => e.LyDo).HasMaxLength(30);
            entity.Property(e => e.NgayTao)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_GDDiem_Ngay");

            entity.HasOne(d => d.MaHoaDonNavigation).WithMany(p => p.GiaoDichTichDiems)
                .HasForeignKey(d => d.MaHoaDon)
                .HasConstraintName("FK_GDDiem_HD");

            entity.HasOne(d => d.MaKhachHangNavigation).WithMany(p => p.GiaoDichTichDiems)
                .HasForeignKey(d => d.MaKhachHang)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GDDiem_KH");
        });

        modelBuilder.Entity<HoaDon>(entity =>
        {
            entity.HasKey(e => e.MaHoaDon);

            entity.ToTable("HoaDon");

            entity.HasIndex(e => new { e.MaChiNhanh, e.NgayTao }, "IX_HoaDon_ChiNhanh_Ngay");

            entity.Property(e => e.LoaiDon)
                .HasMaxLength(20)
                .HasDefaultValue("TaiQuay", "DF_HD_Loai");
            entity.Property(e => e.MaDonLocal).HasMaxLength(50);
            entity.Property(e => e.NgayTao)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_HD_NgayTao");
            entity.Property(e => e.NgayThanhToan).HasPrecision(0);
            entity.Property(e => e.NguonDon)
                .HasMaxLength(30)
                .HasDefaultValue("POS", "DF_HD_Nguon");
            entity.Property(e => e.PhiShip).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TienGiam).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TongThanhToan).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TongTienHang).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TrangThaiDon)
                .HasMaxLength(20)
                .HasDefaultValue("XacNhan", "DF_HD_TTDon");
            entity.Property(e => e.TrangThaiThanhToan)
                .HasMaxLength(20)
                .HasDefaultValue("ChuaTT", "DF_HD_TTTT");

            entity.HasOne(d => d.MaCaNavigation).WithMany(p => p.HoaDons)
                .HasForeignKey(d => d.MaCa)
                .HasConstraintName("FK_HoaDon_Ca");

            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.HoaDons)
                .HasForeignKey(d => d.MaChiNhanh)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_HoaDon_ChiNhanh");

            entity.HasOne(d => d.MaKhachHangNavigation).WithMany(p => p.HoaDons)
                .HasForeignKey(d => d.MaKhachHang)
                .HasConstraintName("FK_HoaDon_KhachHang");

            entity.HasOne(d => d.MaKhuyenMaiNavigation).WithMany(p => p.HoaDons)
                .HasForeignKey(d => d.MaKhuyenMai)
                .HasConstraintName("FK_HoaDon_KhuyenMai");

            entity.HasOne(d => d.MaThuNganNavigation).WithMany(p => p.HoaDons)
                .HasForeignKey(d => d.MaThuNgan)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_HoaDon_ThuNgan");
        });

        modelBuilder.Entity<KhachHang>(entity =>
        {
            entity.HasKey(e => e.MaKhachHang);

            entity.ToTable("KhachHang");

            entity.HasIndex(e => e.SoDienThoai, "UQ_KhachHang_SDT").IsUnique();

            entity.Property(e => e.DangHoatDong).HasDefaultValue(true, "DF_KH_Active");
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.HoTen).HasMaxLength(150);
            entity.Property(e => e.SoDienThoai).HasMaxLength(20);
            entity.Property(e => e.TheNhan).HasMaxLength(255);

            entity.HasOne(d => d.MaHangNavigation).WithMany(p => p.KhachHangs)
                .HasForeignKey(d => d.MaHang)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_KhachHang_Hang");
        });

        modelBuilder.Entity<KhuyenMai>(entity =>
        {
            entity.HasKey(e => e.MaKhuyenMai);

            entity.ToTable("KhuyenMai");

            entity.HasIndex(e => new { e.NgayBatDau, e.NgayKetThuc }, "IX_KhuyenMai_Ngay");

            entity.HasIndex(e => e.MaCode, "UQ_KhuyenMai_MaCode").IsUnique();

            entity.Property(e => e.DangHoatDong).HasDefaultValue(true, "DF_KM_Active");
            entity.Property(e => e.DonToiThieu).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.GiaTriGiam).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.GiamToiDa).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.LoaiGiam).HasMaxLength(20);
            entity.Property(e => e.MaCode).HasMaxLength(30);
            entity.Property(e => e.NgayBatDau).HasPrecision(0);
            entity.Property(e => e.NgayKetThuc).HasPrecision(0);
            entity.Property(e => e.TenKhuyenMai).HasMaxLength(200);

            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.KhuyenMais)
                .HasForeignKey(d => d.MaChiNhanh)
                .HasConstraintName("FK_KhuyenMai_ChiNhanh");
        });

        modelBuilder.Entity<MenuChucNang>(entity =>
        {
            entity.HasKey(e => e.MaMenu);

            entity.ToTable("MenuChucNang");

            entity.HasIndex(e => e.MaCode, "UQ_Menu_MaCode").IsUnique();

            entity.Property(e => e.Loai)
                .HasMaxLength(20)
                .HasDefaultValue("Trang", "DF_Menu_Loai");
            entity.Property(e => e.MaCode).HasMaxLength(30);
            entity.Property(e => e.MaForm).HasMaxLength(100);
            entity.Property(e => e.TenHienThi).HasMaxLength(150);

            entity.HasOne(d => d.MaMenuChaNavigation).WithMany(p => p.InverseMaMenuChaNavigation)
                .HasForeignKey(d => d.MaMenuCha)
                .HasConstraintName("FK_Menu_Cha");
        });

        modelBuilder.Entity<NguyenLieu>(entity =>
        {
            entity.HasKey(e => e.MaNguyenLieu);

            entity.ToTable("NguyenLieu");

            entity.Property(e => e.DangHoatDong).HasDefaultValue(true, "DF_NL_Active");
            entity.Property(e => e.TenNguyenLieu).HasMaxLength(200);
            entity.Property(e => e.TonToiThieuCanhBao).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.LoaiThanhPhan).HasMaxLength(20);
            entity.Property(e => e.GiaThem).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.MaDonViGocNavigation).WithMany(p => p.NguyenLieus)
                .HasForeignKey(d => d.MaDonViGoc)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NguyenLieu_DonVi");
        });

        modelBuilder.Entity<NhaCungCap>(entity =>
        {
            entity.HasKey(e => e.MaNcc);

            entity.ToTable("NhaCungCap");

            entity.Property(e => e.MaNcc).HasColumnName("MaNCC");
            entity.Property(e => e.DangHoatDong).HasDefaultValue(true, "DF_NCC_Active");
            entity.Property(e => e.DiaChi).HasMaxLength(255);
            entity.Property(e => e.SoDienThoai).HasMaxLength(20);
            entity.Property(e => e.TenNcc)
                .HasMaxLength(200)
                .HasColumnName("TenNCC");
        });

        modelBuilder.Entity<NhanVien>(entity =>
        {
            entity.HasKey(e => e.MaNhanVien);

            entity.ToTable("NhanVien");

            entity.HasIndex(e => e.MaCode, "UQ_NhanVien_MaCode").IsUnique();

            entity.Property(e => e.ChucVu).HasMaxLength(100);
            entity.Property(e => e.DangHoatDong).HasDefaultValue(true, "DF_NhanVien_Active");
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.HoTen).HasMaxLength(150);
            entity.Property(e => e.MaCode).HasMaxLength(20);
            entity.Property(e => e.SoDienThoai).HasMaxLength(20);

            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.NhanViens)
                .HasForeignKey(d => d.MaChiNhanh)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NhanVien_ChiNhanh");
        });

        modelBuilder.Entity<NhatKyCaLam>(entity =>
        {
            entity.HasKey(e => e.MaCa);

            entity.ToTable("NhatKy_CaLam");

            entity.Property(e => e.GhiChu).HasMaxLength(255);
            entity.Property(e => e.GioDong).HasPrecision(0);
            entity.Property(e => e.GioMo).HasPrecision(0);
            entity.Property(e => e.TienCuoiCa).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TienDauCa).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TienHeThong).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TienThucDem).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(20)
                .HasDefaultValue("DangMo", "DF_Ca_TrangThai");

            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.NhatKyCaLams)
                .HasForeignKey(d => d.MaChiNhanh)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ca_ChiNhanh");

            entity.HasOne(d => d.MaNhanVienNavigation).WithMany(p => p.NhatKyCaLams)
                .HasForeignKey(d => d.MaNhanVien)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ca_NhanVien");
        });

        modelBuilder.Entity<NhatKyGiaoHang>(entity =>
        {
            entity.HasKey(e => e.MaGiaoHang);

            entity.ToTable("NhatKy_GiaoHang");

            entity.HasIndex(e => e.MaHoaDon, "UQ_GiaoHang_HoaDon").IsUnique();

            entity.Property(e => e.DiaChi).HasMaxLength(255);
            entity.Property(e => e.GioGiao).HasPrecision(0);
            entity.Property(e => e.GioLay).HasPrecision(0);
            entity.Property(e => e.LoaiShip).HasMaxLength(30);
            entity.Property(e => e.SoDienThoai).HasMaxLength(20);
            entity.Property(e => e.TenShipper).HasMaxLength(100);
            entity.Property(e => e.TrangThai)
                .HasMaxLength(20)
                .HasDefaultValue("ChoLay", "DF_GH_TT");

            entity.HasOne(d => d.MaHoaDonNavigation).WithOne(p => p.NhatKyGiaoHang)
                .HasForeignKey<NhatKyGiaoHang>(d => d.MaHoaDon)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GiaoHang_HoaDon");
        });

        modelBuilder.Entity<NhatKyKho>(entity =>
        {
            entity.HasKey(e => e.MaNhatKy);

            entity.ToTable("NhatKy_Kho");

            entity.HasIndex(e => new { e.MaChiNhanh, e.MaNguyenLieu, e.NgayTao }, "IX_NhatKyKho_CN_NL_Ngay");

            entity.Property(e => e.GhiChu).HasMaxLength(255);
            entity.Property(e => e.LoaiGiaoDich).HasMaxLength(30);
            entity.Property(e => e.LoaiThamChieu).HasMaxLength(30);
            entity.Property(e => e.NgayTao)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_NK_Ngay");
            entity.Property(e => e.SoLuongThayDoi).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.TonSau).HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.NhatKyKhos)
                .HasForeignKey(d => d.MaChiNhanh)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NK_ChiNhanh");

            entity.HasOne(d => d.MaNguyenLieuNavigation).WithMany(p => p.NhatKyKhos)
                .HasForeignKey(d => d.MaNguyenLieu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NK_NguyenLieu");

            entity.HasOne(d => d.MaNhanVienNavigation).WithMany(p => p.NhatKyKhos)
                .HasForeignKey(d => d.MaNhanVien)
                .HasConstraintName("FK_NK_NhanVien");
        });

        modelBuilder.Entity<PhieuDieuChuyen>(entity =>
        {
            entity.HasKey(e => e.MaPhieu);

            entity.ToTable("Phieu_DieuChuyen");

            entity.Property(e => e.NgayGui).HasPrecision(0);
            entity.Property(e => e.NgayNhan).HasPrecision(0);
            entity.Property(e => e.GhiChu).HasMaxLength(255);
            entity.Property(e => e.TrangThai)
                .HasMaxLength(20)
                .HasDefaultValue("ChoGui", "DF_DC_TT");

            entity.HasOne(d => d.MaKhoGuiNavigation).WithMany(p => p.PhieuDieuChuyenMaKhoGuiNavigations)
                .HasForeignKey(d => d.MaKhoGui)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DC_KhoGui");

            entity.HasOne(d => d.MaKhoNhanNavigation).WithMany(p => p.PhieuDieuChuyenMaKhoNhanNavigations)
                .HasForeignKey(d => d.MaKhoNhan)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DC_KhoNhan");

            entity.HasOne(d => d.NguoiGuiNavigation).WithMany(p => p.PhieuDieuChuyenNguoiGuiNavigations)
                .HasForeignKey(d => d.NguoiGui)
                .HasConstraintName("FK_DC_NguoiGui");

            entity.HasOne(d => d.NguoiNhanNavigation).WithMany(p => p.PhieuDieuChuyenNguoiNhanNavigations)
                .HasForeignKey(d => d.NguoiNhan)
                .HasConstraintName("FK_DC_NguoiNhan");
        });

        modelBuilder.Entity<PhieuHuyHaoHut>(entity =>
        {
            entity.HasKey(e => e.MaPhieu);

            entity.ToTable("Phieu_HuyHaoHut");

            entity.Property(e => e.LyDo).HasMaxLength(255);
            entity.Property(e => e.NgayLap)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Huy_Ngay");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(20)
                .HasDefaultValue("Draft", "DF_Huy_TT");

            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.PhieuHuyHaoHuts)
                .HasForeignKey(d => d.MaChiNhanh)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Huy_ChiNhanh");

            entity.HasOne(d => d.NguoiLapNavigation).WithMany(p => p.PhieuHuyHaoHuts)
                .HasForeignKey(d => d.NguoiLap)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Huy_NguoiLap");
        });

        modelBuilder.Entity<PhieuKiemKho>(entity =>
        {
            entity.HasKey(e => e.MaPhieu);

            entity.ToTable("Phieu_KiemKho");

            entity.Property(e => e.GhiChu).HasMaxLength(255);
            entity.Property(e => e.NgayKiem)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_KK_Ngay");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(20)
                .HasDefaultValue("DangKiem", "DF_KK_TT");

            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.PhieuKiemKhos)
                .HasForeignKey(d => d.MaChiNhanh)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_KK_ChiNhanh");

            entity.HasOne(d => d.NguoiKiemNavigation).WithMany(p => p.PhieuKiemKhos)
                .HasForeignKey(d => d.NguoiKiem)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_KK_NguoiKiem");
        });

        modelBuilder.Entity<PhieuNhapHang>(entity =>
        {
            entity.HasKey(e => e.MaPhieuNhap);

            entity.ToTable("Phieu_NhapHang");

            entity.Property(e => e.DaThanhToan).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.MaNcc).HasColumnName("MaNCC");
            entity.Property(e => e.TongTien).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(20)
                .HasDefaultValue("ChoNhap", "DF_PN_TT");
            entity.Property(e => e.TrangThaiCongNo)
                .HasMaxLength(20)
                .HasDefaultValue("ChuaTT", "DF_PN_No");
            entity.Property(e => e.GhiChu).HasMaxLength(255);

            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.PhieuNhapHangs)
                .HasForeignKey(d => d.MaChiNhanh)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PN_ChiNhanh");

            entity.HasOne(d => d.MaNccNavigation).WithMany(p => p.PhieuNhapHangs)
                .HasForeignKey(d => d.MaNcc)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PN_NCC");

            entity.HasOne(d => d.NguoiLapNavigation).WithMany(p => p.PhieuNhapHangs)
                .HasForeignKey(d => d.NguoiLap)
                .HasConstraintName("FK_PN_NguoiLap");
        });

        modelBuilder.Entity<QuyDoiDonVi>(entity =>
        {
            entity.HasKey(e => e.MaQuyDoi);

            entity.ToTable("QuyDoi_DonVi");

            entity.HasIndex(e => new { e.MaDonViNguon, e.MaDonViDich }, "UQ_QuyDoi").IsUnique();

            entity.Property(e => e.HeSo).HasColumnType("decimal(18, 6)");

            entity.HasOne(d => d.MaDonViDichNavigation).WithMany(p => p.QuyDoiDonViMaDonViDichNavigations)
                .HasForeignKey(d => d.MaDonViDich)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_QuyDoi_Dich");

            entity.HasOne(d => d.MaDonViNguonNavigation).WithMany(p => p.QuyDoiDonViMaDonViNguonNavigations)
                .HasForeignKey(d => d.MaDonViNguon)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_QuyDoi_Nguon");
        });

        modelBuilder.Entity<SanPham>(entity =>
        {
            entity.HasKey(e => e.MaSanPham);

            entity.ToTable("SanPham");

            entity.Property(e => e.BatBuocCongThuc).HasDefaultValue(true, "DF_SP_CT");
            entity.Property(e => e.DangHoatDong).HasDefaultValue(true, "DF_SP_Active");
            entity.Property(e => e.LoaiSanPham)
                .HasMaxLength(30)
                .HasDefaultValue("ThanhPham", "DF_SP_Loai");
            entity.Property(e => e.MaSku)
                .HasMaxLength(50)
                .HasColumnName("MaSKU");
            entity.Property(e => e.TenSanPham).HasMaxLength(200);

            entity.HasOne(d => d.MaDanhMucNavigation).WithMany(p => p.SanPhams)
                .HasForeignKey(d => d.MaDanhMuc)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SanPham_DanhMuc");

            entity.HasOne(d => d.MaDonViBanNavigation).WithMany(p => p.SanPhams)
                .HasForeignKey(d => d.MaDonViBan)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SanPham_DonVi");
        });

        modelBuilder.Entity<SanPhamChiNhanh>(entity =>
        {
            entity.HasKey(e => new { e.MaChiNhanh, e.MaSanPham });

            entity.ToTable("SanPham_ChiNhanh");

            entity.Property(e => e.ConBan).HasDefaultValue(true, "DF_SPCN_ConBan");
            entity.Property(e => e.GiaBan).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.SanPhamChiNhanhs)
                .HasForeignKey(d => d.MaChiNhanh)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SPCN_ChiNhanh");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.SanPhamChiNhanhs)
                .HasForeignKey(d => d.MaSanPham)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SPCN_SanPham");
        });

        modelBuilder.Entity<TaiKhoan>(entity =>
        {
            entity.HasKey(e => e.MaTaiKhoan);

            entity.ToTable("TaiKhoan");

            entity.HasIndex(e => e.MaNhanVien, "UQ_TaiKhoan_NhanVien").IsUnique();

            entity.HasIndex(e => e.TenDangNhap, "UQ_TaiKhoan_TenDangNhap").IsUnique();

            entity.Property(e => e.DangHoatDong).HasDefaultValue(true, "DF_TaiKhoan_Active");
            entity.Property(e => e.LanDangNhapCuoi).HasPrecision(0);
            entity.Property(e => e.MatKhauBam).HasMaxLength(255);
            entity.Property(e => e.TenDangNhap).HasMaxLength(50);

            entity.HasOne(d => d.MaNhanVienNavigation).WithOne(p => p.TaiKhoan)
                .HasForeignKey<TaiKhoan>(d => d.MaNhanVien)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TaiKhoan_NhanVien");

            entity.HasOne(d => d.MaVaiTroNavigation).WithMany(p => p.TaiKhoans)
                .HasForeignKey(d => d.MaVaiTro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TaiKhoan_VaiTro");
        });

        modelBuilder.Entity<ThanhToanHoaDon>(entity =>
        {
            entity.HasKey(e => e.MaThanhToan);

            entity.ToTable("ThanhToan_HoaDon");

            entity.Property(e => e.HinhThuc).HasMaxLength(30);
            entity.Property(e => e.MaThamChieu).HasMaxLength(100);
            entity.Property(e => e.SoTien).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.ThoiGian)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_TTHD_TG");

            entity.HasOne(d => d.MaHoaDonNavigation).WithMany(p => p.ThanhToanHoaDons)
                .HasForeignKey(d => d.MaHoaDon)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TTHD_HoaDon");

            entity.HasOne(d => d.NguoiThuNavigation).WithMany(p => p.ThanhToanHoaDons)
                .HasForeignKey(d => d.NguoiThu)
                .HasConstraintName("FK_TTHD_NguoiThu");
        });

        modelBuilder.Entity<ThietBi>(entity =>
        {
            entity.HasKey(e => e.MaThietBi);

            entity.ToTable("ThietBi");

            entity.HasIndex(e => new { e.MaChiNhanh, e.LoaiThietBi }, "IX_ThietBi_ChiNhanh");

            entity.HasIndex(e => e.MaCode, "UQ_ThietBi_MaCode").IsUnique();

            entity.Property(e => e.DonGiaMua).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.GhiChu).HasMaxLength(255);
            entity.Property(e => e.LoaiThietBi).HasMaxLength(30);
            entity.Property(e => e.MaCode).HasMaxLength(20);
            entity.Property(e => e.SoLuong).HasDefaultValue(1, "DF_TB_SoLuong");
            entity.Property(e => e.TenThietBi).HasMaxLength(200);
            entity.Property(e => e.TinhTrang)
                .HasMaxLength(20)
                .HasDefaultValue("DangDung", "DF_TB_TinhTrang");

            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.ThietBis)
                .HasForeignKey(d => d.MaChiNhanh)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ThietBi_ChiNhanh");
        });

        modelBuilder.Entity<TonKhoChiNhanh>(entity =>
        {
            entity.HasKey(e => new { e.MaChiNhanh, e.MaNguyenLieu });

            entity.ToTable("TonKho_ChiNhanh");

            entity.Property(e => e.NgayCapNhat)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Ton_Ngay");
            entity.Property(e => e.SoLuongTon).HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.TonKhoChiNhanhs)
                .HasForeignKey(d => d.MaChiNhanh)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ton_ChiNhanh");

            entity.HasOne(d => d.MaNguyenLieuNavigation).WithMany(p => p.TonKhoChiNhanhs)
                .HasForeignKey(d => d.MaNguyenLieu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ton_NguyenLieu");
        });

        modelBuilder.Entity<VaiTro>(entity =>
        {
            entity.HasKey(e => e.MaVaiTro);

            entity.ToTable("VaiTro");

            entity.HasIndex(e => e.MaCode, "UQ_VaiTro_MaCode").IsUnique();

            entity.Property(e => e.MaCode).HasMaxLength(30);
            entity.Property(e => e.MoTa).HasMaxLength(255);
            entity.Property(e => e.TenVaiTro).HasMaxLength(100);

            entity.HasMany(d => d.MaMenus).WithMany(p => p.MaVaiTros)
                .UsingEntity<Dictionary<string, object>>(
                    "VaiTroMenu",
                    r => r.HasOne<MenuChucNang>().WithMany()
                        .HasForeignKey("MaMenu")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_VaiTroMenu_Menu"),
                    l => l.HasOne<VaiTro>().WithMany()
                        .HasForeignKey("MaVaiTro")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_VaiTroMenu_VaiTro"),
                    j =>
                    {
                        j.HasKey("MaVaiTro", "MaMenu");
                        j.ToTable("VaiTro_Menu");
                    });
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
