using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class SanPhamChiNhanh
{
    public int MaChiNhanh { get; set; }

    public int MaSanPham { get; set; }

    public decimal GiaBan { get; set; }

    public bool ConBan { get; set; }

    public virtual ChiNhanh MaChiNhanhNavigation { get; set; } = null!;

    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;
}
