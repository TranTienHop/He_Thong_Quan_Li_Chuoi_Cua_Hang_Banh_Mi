using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class NhatKyGiaoHang
{
    public int MaGiaoHang { get; set; }

    public int MaHoaDon { get; set; }

    public string LoaiShip { get; set; } = null!;

    public string? TenShipper { get; set; }

    public string? SoDienThoai { get; set; }

    public string DiaChi { get; set; } = null!;

    public string TrangThai { get; set; } = null!;

    public DateTime? GioLay { get; set; }

    public DateTime? GioGiao { get; set; }

    public virtual HoaDon MaHoaDonNavigation { get; set; } = null!;
}
