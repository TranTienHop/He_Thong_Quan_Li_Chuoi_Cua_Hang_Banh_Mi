using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class ChiTietDieuChuyen
{
    public int MaChiTiet { get; set; }

    public int MaPhieu { get; set; }

    public int MaNguyenLieu { get; set; }

    public decimal SoLuongGui { get; set; }

    public decimal? SoLuongNhanThucTe { get; set; }

    public virtual NguyenLieu MaNguyenLieuNavigation { get; set; } = null!;

    public virtual PhieuDieuChuyen MaPhieuNavigation { get; set; } = null!;
}
