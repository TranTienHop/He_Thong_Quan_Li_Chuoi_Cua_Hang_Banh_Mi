using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class ChiTietKiemKho
{
    public int MaChiTiet { get; set; }

    public int MaPhieu { get; set; }

    public int MaNguyenLieu { get; set; }

    public decimal SoLuongHeThong { get; set; }

    /// <summary>Null = nhân viên chưa nhập số đếm.</summary>
    public decimal? SoLuongThucTe { get; set; }

    public decimal? ChenhLech { get; set; }

    public virtual NguyenLieu MaNguyenLieuNavigation { get; set; } = null!;

    public virtual PhieuKiemKho MaPhieuNavigation { get; set; } = null!;
}
