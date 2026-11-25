using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class CongThuc
{
    public int MaSanPham { get; set; }

    public int MaNguyenLieu { get; set; }

    public decimal SoLuongTrenMotPhan { get; set; }

    public virtual NguyenLieu MaNguyenLieuNavigation { get; set; } = null!;

    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;
}
