using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class TonKhoChiNhanh
{
    public int MaChiNhanh { get; set; }

    public int MaNguyenLieu { get; set; }

    public decimal SoLuongTon { get; set; }

    public DateTime NgayCapNhat { get; set; }

    public virtual ChiNhanh MaChiNhanhNavigation { get; set; } = null!;

    public virtual NguyenLieu MaNguyenLieuNavigation { get; set; } = null!;
}
