using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class ThietBi
{
    public int MaThietBi { get; set; }

    public string MaCode { get; set; } = null!;

    public int MaChiNhanh { get; set; }

    public string TenThietBi { get; set; } = null!;

    public string LoaiThietBi { get; set; } = null!;

    public int SoLuong { get; set; }

    public DateOnly? NgayMua { get; set; }

    public decimal? DonGiaMua { get; set; }

    public string TinhTrang { get; set; } = null!;

    public string? GhiChu { get; set; }

    public virtual ChiNhanh MaChiNhanhNavigation { get; set; } = null!;
}
