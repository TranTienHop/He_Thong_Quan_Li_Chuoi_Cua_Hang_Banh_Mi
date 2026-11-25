using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class PhieuDieuChuyen
{
    public int MaPhieu { get; set; }

    public int MaKhoGui { get; set; }

    public int MaKhoNhan { get; set; }

    public DateTime NgayGui { get; set; }

    public DateTime? NgayNhan { get; set; }

    public string TrangThai { get; set; } = null!;

    public int? NguoiGui { get; set; }

    public int? NguoiNhan { get; set; }

    public string? GhiChu { get; set; }

    public virtual ICollection<ChiTietDieuChuyen> ChiTietDieuChuyens { get; set; } = new List<ChiTietDieuChuyen>();

    public virtual ChiNhanh MaKhoGuiNavigation { get; set; } = null!;

    public virtual ChiNhanh MaKhoNhanNavigation { get; set; } = null!;

    public virtual NhanVien? NguoiGuiNavigation { get; set; }

    public virtual NhanVien? NguoiNhanNavigation { get; set; }
}
