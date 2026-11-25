using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class ChiTietNhapHang
{
    public int MaChiTiet { get; set; }

    public int MaPhieuNhap { get; set; }

    public int MaNguyenLieu { get; set; }

    public decimal SoLuong { get; set; }

    public decimal DonGiaNhap { get; set; }

    public decimal ThanhTien { get; set; }

    public virtual NguyenLieu MaNguyenLieuNavigation { get; set; } = null!;

    public virtual PhieuNhapHang MaPhieuNhapNavigation { get; set; } = null!;
}
