using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class KhuyenMai
{
    public int MaKhuyenMai { get; set; }

    public string MaCode { get; set; } = null!;

    public string TenKhuyenMai { get; set; } = null!;

    public string LoaiGiam { get; set; } = null!;

    public decimal GiaTriGiam { get; set; }

    public decimal? GiamToiDa { get; set; }

    public decimal DonToiThieu { get; set; }

    public int? MaChiNhanh { get; set; }

    public DateTime NgayBatDau { get; set; }

    public DateTime NgayKetThuc { get; set; }

    public bool DangHoatDong { get; set; }

    public virtual ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();

    public virtual ChiNhanh? MaChiNhanhNavigation { get; set; }
}
