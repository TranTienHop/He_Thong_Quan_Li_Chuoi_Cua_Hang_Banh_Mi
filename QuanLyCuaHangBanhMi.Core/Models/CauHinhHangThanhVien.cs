using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class CauHinhHangThanhVien
{
    public int MaHang { get; set; }

    public string TenHang { get; set; } = null!;

    public decimal PhanTramGiam { get; set; }

    public int DiemToiThieu { get; set; }

    public virtual ICollection<KhachHang> KhachHangs { get; set; } = new List<KhachHang>();
}
