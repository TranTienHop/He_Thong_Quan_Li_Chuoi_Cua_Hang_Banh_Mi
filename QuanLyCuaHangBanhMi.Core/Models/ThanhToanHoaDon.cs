using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class ThanhToanHoaDon
{
    public int MaThanhToan { get; set; }

    public int MaHoaDon { get; set; }

    public string HinhThuc { get; set; } = null!;

    public decimal SoTien { get; set; }

    public DateTime ThoiGian { get; set; }

    public string? MaThamChieu { get; set; }

    public int? NguoiThu { get; set; }

    public virtual HoaDon MaHoaDonNavigation { get; set; } = null!;

    public virtual NhanVien? NguoiThuNavigation { get; set; }
}
