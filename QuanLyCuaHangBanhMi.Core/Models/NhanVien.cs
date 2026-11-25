using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class NhanVien
{
    public int MaNhanVien { get; set; }

    public string MaCode { get; set; } = null!;

    public int MaChiNhanh { get; set; }

    public string HoTen { get; set; } = null!;

    public string? ChucVu { get; set; }

    public string? SoDienThoai { get; set; }

    public string? Email { get; set; }

    public bool DangHoatDong { get; set; }

    public virtual ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();

    public virtual ChiNhanh MaChiNhanhNavigation { get; set; } = null!;

    public virtual ICollection<NhatKyCaLam> NhatKyCaLams { get; set; } = new List<NhatKyCaLam>();

    public virtual ICollection<NhatKyKho> NhatKyKhos { get; set; } = new List<NhatKyKho>();

    public virtual ICollection<PhieuDieuChuyen> PhieuDieuChuyenNguoiGuiNavigations { get; set; } = new List<PhieuDieuChuyen>();

    public virtual ICollection<PhieuDieuChuyen> PhieuDieuChuyenNguoiNhanNavigations { get; set; } = new List<PhieuDieuChuyen>();

    public virtual ICollection<PhieuHuyHaoHut> PhieuHuyHaoHuts { get; set; } = new List<PhieuHuyHaoHut>();

    public virtual ICollection<PhieuNhapHang> PhieuNhapHangs { get; set; } = new List<PhieuNhapHang>();

    public virtual ICollection<PhieuKiemKho> PhieuKiemKhos { get; set; } = new List<PhieuKiemKho>();

    public virtual TaiKhoan? TaiKhoan { get; set; }

    public virtual ICollection<LichPhanCa> LichPhanCas { get; set; } = new List<LichPhanCa>();

    public virtual ICollection<ThanhToanHoaDon> ThanhToanHoaDons { get; set; } = new List<ThanhToanHoaDon>();
}
