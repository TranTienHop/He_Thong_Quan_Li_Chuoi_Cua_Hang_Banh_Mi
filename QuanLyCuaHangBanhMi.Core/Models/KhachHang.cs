using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class KhachHang
{
    public int MaKhachHang { get; set; }

    public int MaHang { get; set; }

    public string HoTen { get; set; } = null!;

    public string SoDienThoai { get; set; } = null!;

    public int DiemHienTai { get; set; }

    public string? Email { get; set; }

    public string? TheNhan { get; set; }

    public bool DangHoatDong { get; set; }

    public virtual ICollection<GiaoDichTichDiem> GiaoDichTichDiems { get; set; } = new List<GiaoDichTichDiem>();

    public virtual ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();

    public virtual CauHinhHangThanhVien MaHangNavigation { get; set; } = null!;
}
