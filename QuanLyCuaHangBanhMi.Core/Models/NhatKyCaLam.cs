using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class NhatKyCaLam
{
    public int MaCa { get; set; }

    public int MaChiNhanh { get; set; }

    public int MaNhanVien { get; set; }

    public DateTime GioMo { get; set; }

    public DateTime? GioDong { get; set; }

    public decimal TienDauCa { get; set; }

    public decimal? TienCuoiCa { get; set; }

    public decimal? TienHeThong { get; set; }

    public decimal? TienThucDem { get; set; }

    public string TrangThai { get; set; } = null!;

    public string? GhiChu { get; set; }

    public virtual ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();

    public virtual ChiNhanh MaChiNhanhNavigation { get; set; } = null!;

    public virtual NhanVien MaNhanVienNavigation { get; set; } = null!;
}
