using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class PhieuNhapHang
{
    public int MaPhieuNhap { get; set; }

    public int MaChiNhanh { get; set; }

    public int MaNcc { get; set; }

    public DateOnly NgayDat { get; set; }

    public DateOnly? NgayNhan { get; set; }

    public decimal TongTien { get; set; }

    public decimal DaThanhToan { get; set; }

    public string TrangThai { get; set; } = null!;

    public string TrangThaiCongNo { get; set; } = null!;

    public int? NguoiLap { get; set; }

    public string? GhiChu { get; set; }

    public virtual ICollection<ChiTietNhapHang> ChiTietNhapHangs { get; set; } = new List<ChiTietNhapHang>();

    public virtual ChiNhanh MaChiNhanhNavigation { get; set; } = null!;

    public virtual NhaCungCap MaNccNavigation { get; set; } = null!;

    public virtual NhanVien? NguoiLapNavigation { get; set; }
}
