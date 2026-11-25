using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class ComboChiTiet
{
    public int MaCombo { get; set; }

    public int MaSanPham { get; set; }

    public int SoLuong { get; set; }

    public virtual SanPham MaComboNavigation { get; set; } = null!;

    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;
}
