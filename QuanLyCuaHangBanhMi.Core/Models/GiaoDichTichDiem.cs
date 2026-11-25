using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class GiaoDichTichDiem
{
    public int MaGd { get; set; }

    public int MaKhachHang { get; set; }

    public int? MaHoaDon { get; set; }

    public int SoDiemThayDoi { get; set; }

    public int DiemSauGd { get; set; }

    public string LyDo { get; set; } = null!;

    public DateTime NgayTao { get; set; }

    public virtual HoaDon? MaHoaDonNavigation { get; set; }

    public virtual KhachHang MaKhachHangNavigation { get; set; } = null!;
}
