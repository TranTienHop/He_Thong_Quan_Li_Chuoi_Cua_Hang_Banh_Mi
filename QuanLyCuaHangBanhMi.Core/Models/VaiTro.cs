using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class VaiTro
{
    public int MaVaiTro { get; set; }

    public string MaCode { get; set; } = null!;

    public string TenVaiTro { get; set; } = null!;

    public string? MoTa { get; set; }

    public virtual ICollection<TaiKhoan> TaiKhoans { get; set; } = new List<TaiKhoan>();

    public virtual ICollection<MenuChucNang> MaMenus { get; set; } = new List<MenuChucNang>();
}
