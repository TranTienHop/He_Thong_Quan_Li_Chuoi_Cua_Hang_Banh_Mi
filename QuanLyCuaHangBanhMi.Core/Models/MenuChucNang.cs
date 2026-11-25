using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class MenuChucNang
{
    public int MaMenu { get; set; }

    public string MaCode { get; set; } = null!;

    public int? MaMenuCha { get; set; }

    public string TenHienThi { get; set; } = null!;

    public string? MaForm { get; set; }

    public string Loai { get; set; } = null!;

    public int ThuTu { get; set; }

    public virtual ICollection<MenuChucNang> InverseMaMenuChaNavigation { get; set; } = new List<MenuChucNang>();

    public virtual MenuChucNang? MaMenuChaNavigation { get; set; }

    public virtual ICollection<VaiTro> MaVaiTros { get; set; } = new List<VaiTro>();
}
