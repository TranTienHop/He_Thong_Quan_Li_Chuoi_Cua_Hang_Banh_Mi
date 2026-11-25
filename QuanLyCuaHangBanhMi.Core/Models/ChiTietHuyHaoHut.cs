using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class ChiTietHuyHaoHut
{
    public int MaChiTiet { get; set; }

    public int MaPhieu { get; set; }

    public int MaNguyenLieu { get; set; }

    public decimal SoLuong { get; set; }

    public string? GhiChu { get; set; }

    public virtual NguyenLieu MaNguyenLieuNavigation { get; set; } = null!;

    public virtual PhieuHuyHaoHut MaPhieuNavigation { get; set; } = null!;
}
