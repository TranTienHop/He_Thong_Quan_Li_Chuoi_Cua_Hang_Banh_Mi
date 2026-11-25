using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class ChiTietHoaDon
{
    public int MaChiTiet { get; set; }

    public int MaHoaDon { get; set; }

    public int MaSanPham { get; set; }

    public string TenSanPhamChup { get; set; } = null!;

    public decimal SoLuong { get; set; }

    public decimal DonGia { get; set; }

    public decimal GiamDong { get; set; }

    public decimal ThanhTien { get; set; }

    public string? GhiChu { get; set; }

    public virtual HoaDon MaHoaDonNavigation { get; set; } = null!;

    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;
}
