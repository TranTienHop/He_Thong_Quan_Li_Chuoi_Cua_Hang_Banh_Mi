using System.Linq;
using Microsoft.EntityFrameworkCore;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Data;

/// <summary>
/// Phần cấu hình model viết tay (không bị ghi đè khi sinh lại code).
/// Ràng buộc CHECK của từng bảng khai báo ở đây để migration tạo ra database giống hệt bản gốc.
/// </summary>
public partial class BanhMiDbContext
{
    private static readonly (string Table, string Name, string Sql)[] RangBuocCheck =
    {
        ("CauHinh_HangThanhVien", "CK_Hang_Giam", "([PhanTramGiam]>=(0) AND [PhanTramGiam]<=(100))"),
        ("ChiNhanh", "CK_ChiNhanh_Loai", "([LoaiChiNhanh]=(2) OR [LoaiChiNhanh]=(1))"),
        ("ChiTiet_DieuChuyen", "CK_CTDC_SL", "([SoLuongGui]>(0))"),
        ("ChiTiet_HoaDon", "CK_CTHD_Gia", "([DonGia]>=(0) AND [ThanhTien]>=(0))"),
        ("ChiTiet_HoaDon", "CK_CTHD_SL", "([SoLuong]>(0))"),
        ("ChiTiet_HuyHaoHut", "CK_CTHuy_SL", "([SoLuong]>(0))"),
        ("ChiTiet_NhapHang", "CK_CTNH_SL", "([SoLuong]>(0) AND [DonGiaNhap]>=(0))"),
        ("Combo_ChiTiet", "CK_Combo_KhacNhau", "([MaCombo]<>[MaSanPham])"),
        ("Combo_ChiTiet", "CK_Combo_SoLuong", "([SoLuong]>(0))"),
        ("CongThuc", "CK_CongThuc_SL", "([SoLuongTrenMotPhan]>(0))"),
        ("HoaDon", "CK_HoaDon_Tien", "([TongTienHang]>=(0) AND [TienGiam]>=(0) AND [PhiShip]>=(0) AND [TongThanhToan]>=(0))"),
        ("KhuyenMai", "CK_KM_DonToiThieu", "([DonToiThieu]>=(0))"),
        ("KhuyenMai", "CK_KM_GiamToiDa", "([GiamToiDa] IS NULL OR [GiamToiDa]>(0))"),
        ("KhuyenMai", "CK_KM_GiaTri", "([GiaTriGiam]>(0) AND ([LoaiGiam]=N'SoTien' OR [GiaTriGiam]<=(100)))"),
        ("KhuyenMai", "CK_KM_Loai", "([LoaiGiam]=N'SoTien' OR [LoaiGiam]=N'PhanTram')"),
        ("KhuyenMai", "CK_KM_Ngay", "([NgayKetThuc]>[NgayBatDau])"),
        ("Phieu_DieuChuyen", "CK_DC_KhacKho", "([MaKhoGui]<>[MaKhoNhan])"),
        ("QuyDoi_DonVi", "CK_QuyDoi_HeSo", "([HeSo]>(0))"),
        ("QuyDoi_DonVi", "CK_QuyDoi_KhacNhau", "([MaDonViNguon]<>[MaDonViDich])"),
        ("SanPham", "CK_SanPham_ComboCT", "([LoaiSanPham]<>N'Combo' OR [BatBuocCongThuc]=(0))"),
        ("SanPham", "CK_SanPham_Loai", "([LoaiSanPham]=N'Combo' OR [LoaiSanPham]=N'KhongTruKho' OR [LoaiSanPham]=N'ThanhPham')"),
        ("SanPham_ChiNhanh", "CK_SPCN_Gia", "([GiaBan]>=(0))"),
        ("ThanhToan_HoaDon", "CK_TTHD_SoTien", "([SoTien]>(0))"),
        ("ThietBi", "CK_ThietBi_Gia", "([DonGiaMua] IS NULL OR [DonGiaMua]>=(0))"),
        ("ThietBi", "CK_ThietBi_Loai", "([LoaiThietBi]=N'NoiThat' OR [LoaiThietBi]=N'QuayThuNgan' OR [LoaiThietBi]=N'PhaChe' OR [LoaiThietBi]=N'BaoQuan' OR [LoaiThietBi]=N'BepNuong')"),
        ("ThietBi", "CK_ThietBi_SoLuong", "([SoLuong]>(0))"),
        ("ThietBi", "CK_ThietBi_TinhTrang", "([TinhTrang]=N'ThanhLy' OR [TinhTrang]=N'HuHong' OR [TinhTrang]=N'BaoTri' OR [TinhTrang]=N'DangDung')"),
    };

    /// <summary>
    /// DEFAULT (0) của database gốc. Công cụ sinh code bỏ qua các mặc định trùng giá trị mặc định của C# (0),
    /// nhưng các câu INSERT viết bằng ADO.NET vẫn dựa vào chúng nên phải khai báo lại.
    /// </summary>
    private static readonly (string Table, string Column, string Name)[] MacDinhBangKhong =
    {
        ("CauHinh_HangThanhVien", "DiemToiThieu", "DF_Hang_Diem"),
        ("CauHinh_HangThanhVien", "PhanTramGiam", "DF_Hang_Giam"),
        ("ChiTiet_HoaDon", "GiamDong", "DF_CTHD_Giam"),
        ("HoaDon", "DiemCong", "DF_HD_DiemCong"),
        ("HoaDon", "DiemTru", "DF_HD_DiemTru"),
        ("HoaDon", "PhiShip", "DF_HD_Ship"),
        ("HoaDon", "TienGiam", "DF_HD_Giam"),
        ("HoaDon", "TongThanhToan", "DF_HD_Tong"),
        ("HoaDon", "TongTienHang", "DF_HD_TienHang"),
        ("KhachHang", "DiemHienTai", "DF_KH_Diem"),
        ("KhuyenMai", "DonToiThieu", "DF_KM_DonToiThieu"),
        ("MenuChucNang", "ThuTu", "DF_Menu_ThuTu"),
        ("NguyenLieu", "TonToiThieuCanhBao", "DF_NL_TonMin"),
        ("NhatKy_CaLam", "TienDauCa", "DF_Ca_TienDau"),
        ("Phieu_NhapHang", "DaThanhToan", "DF_PN_DaTT"),
        ("Phieu_NhapHang", "TongTien", "DF_PN_Tong"),
        ("TonKho_ChiNhanh", "SoLuongTon", "DF_Ton_SL"),
    };

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        foreach (var (table, column, name) in MacDinhBangKhong)
        {
            var entity = modelBuilder.Model.GetEntityTypes().First(e => e.GetTableName() == table && !e.HasSharedClrType);
            modelBuilder.Entity(entity.ClrType).Property(column).HasDefaultValueSql("((0))", name);
        }

        foreach (var (table, name, sql) in RangBuocCheck)
        {
            var entity = modelBuilder.Model.GetEntityTypes().First(e => e.GetTableName() == table && !e.HasSharedClrType);
            modelBuilder.Entity(entity.ClrType).ToTable(table, t => t.HasCheckConstraint(name, sql));
        }

        CauHinhPhanCaVaKhoaDangNhap(modelBuilder);
        CauHinhQuyDinhBanHang(modelBuilder);
    }

    // ---------------------------------------------------------------------------------------
    // Thay đổi thêm bằng Code First (migration TichHopPhanCaVaKhoaDangNhap):
    // khóa tài khoản khi đăng nhập sai nhiều lần + danh mục ca làm + lịch phân ca.
    // ---------------------------------------------------------------------------------------

    public virtual DbSet<DanhMucCaLam> DanhMucCaLams { get; set; }

    public virtual DbSet<CauHinhBanHang> CauHinhBanHangs { get; set; }

    public virtual DbSet<LichPhanCa> LichPhanCas { get; set; }

    /// <summary>
    /// Bảng CauHinh_BanHang (migration ThemCauHinhBanHang): thay cho các hằng số tích/đổi điểm và phí ship
    /// từng viết cứng trong FormOrder. Chỉ có một dòng, khóa cố định bằng 1; dữ liệu gốc gieo bằng HasData.
    /// </summary>
    private static void CauHinhQuyDinhBanHang(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CauHinhBanHang>(entity =>
        {
            entity.ToTable("CauHinh_BanHang", t =>
            {
                t.HasCheckConstraint("CK_CauHinhBanHang_MotDong", "[MaCauHinh] = 1");
                t.HasCheckConstraint("CK_CauHinhBanHang_TienTich", "[TienTichMotDiem] > 0");
                t.HasCheckConstraint("CK_CauHinhBanHang_TienDoi", "[TienMotDiemDoi] > 0");
                t.HasCheckConstraint("CK_CauHinhBanHang_PhiShip", "[PhiShipNoiBoMacDinh] >= 0");
            });
            entity.HasKey(e => e.MaCauHinh).HasName("PK_CauHinhBanHang");
            entity.Property(e => e.MaCauHinh).ValueGeneratedNever();
            entity.Property(e => e.TienTichMotDiem).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TienMotDiemDoi).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.PhiShipNoiBoMacDinh).HasColumnType("decimal(18, 2)");
            entity.HasData(new CauHinhBanHang
            {
                MaCauHinh = 1,
                TienTichMotDiem = 10_000m,
                TienMotDiemDoi = 1_000m,
                PhiShipNoiBoMacDinh = 15_000m
            });
        });
    }

    private static void CauHinhPhanCaVaKhoaDangNhap(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaiKhoan>(entity =>
        {
            entity.Property(e => e.SoLanDangNhapThatBai).HasDefaultValue((byte)0, "DF_TaiKhoan_SoLanDangNhapThatBai");
            entity.Property(e => e.KhoaDen).HasPrecision(0);
        });

        modelBuilder.Entity<DanhMucCaLam>(entity =>
        {
            entity.HasKey(e => e.MaCaLam).HasName("PK_DanhMuc_CaLam");
            entity.ToTable("DanhMuc_CaLam", t => t.HasCheckConstraint("CK_DanhMuc_CaLam_GioKhacNhau", "[GioBatDau] <> [GioKetThuc]"));
            entity.HasIndex(e => e.MaCode, "UQ_DanhMuc_CaLam_MaCode").IsUnique();
            entity.Property(e => e.MaCode).HasMaxLength(30);
            entity.Property(e => e.TenCa).HasMaxLength(100);
            entity.Property(e => e.GioBatDau).HasPrecision(0);
            entity.Property(e => e.GioKetThuc).HasPrecision(0);
            entity.Property(e => e.DangHoatDong).HasDefaultValue(true, "DF_DanhMuc_CaLam_DangHoatDong");
        });

        modelBuilder.Entity<LichPhanCa>(entity =>
        {
            entity.HasKey(e => e.MaLich).HasName("PK_LichPhanCa");
            entity.ToTable("LichPhanCa", t => t.HasCheckConstraint("CK_LichPhanCa_TrangThai", "[TrangThai] IN (N'DaXep', N'HoanThanh', N'Huy')"));
            entity.HasIndex(e => new { e.MaNhanVien, e.MaCaLam, e.NgayLam }, "UQ_LichPhanCa_NhanVien_Ca_Ngay").IsUnique();
            entity.HasIndex(e => new { e.NgayLam, e.MaChiNhanh }, "IX_LichPhanCa_Ngay_ChiNhanh")
                .IncludeProperties(e => new { e.MaNhanVien, e.MaCaLam, e.TrangThai });
            entity.Property(e => e.TrangThai).HasMaxLength(20).HasDefaultValue("DaXep", "DF_LichPhanCa_TrangThai");
            entity.Property(e => e.GhiChu).HasMaxLength(255);

            entity.HasOne(d => d.MaCaLamNavigation).WithMany(p => p.LichPhanCas)
                .HasForeignKey(d => d.MaCaLam).OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichPhanCa_CaLam");
            entity.HasOne(d => d.MaNhanVienNavigation).WithMany(p => p.LichPhanCas)
                .HasForeignKey(d => d.MaNhanVien).OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichPhanCa_NhanVien");
            entity.HasOne(d => d.MaChiNhanhNavigation).WithMany(p => p.LichPhanCas)
                .HasForeignKey(d => d.MaChiNhanh).OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichPhanCa_ChiNhanh");
        });
    }
}
