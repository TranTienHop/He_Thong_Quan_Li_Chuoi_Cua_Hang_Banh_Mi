using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class SanPham
{
    public int MaSanPham { get; set; }

    public int MaDanhMuc { get; set; }

    public int MaDonViBan { get; set; }

    public string TenSanPham { get; set; } = null!;

    public string? MaSku { get; set; }

    public string LoaiSanPham { get; set; } = null!;

    public bool BatBuocCongThuc { get; set; }

    public bool DangHoatDong { get; set; }

    public virtual ICollection<ChiTietHoaDon> ChiTietHoaDons { get; set; } = new List<ChiTietHoaDon>();

    public virtual ICollection<ComboChiTiet> ComboChiTietMaComboNavigations { get; set; } = new List<ComboChiTiet>();

    public virtual ICollection<ComboChiTiet> ComboChiTietMaSanPhamNavigations { get; set; } = new List<ComboChiTiet>();

    public virtual ICollection<CongThuc> CongThucs { get; set; } = new List<CongThuc>();

    public virtual DanhMuc MaDanhMucNavigation { get; set; } = null!;

    public virtual DonVi MaDonViBanNavigation { get; set; } = null!;

    public virtual ICollection<SanPhamChiNhanh> SanPhamChiNhanhs { get; set; } = new List<SanPhamChiNhanh>();
}
