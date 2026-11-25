using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class PhieuHuyHaoHut
{
    public int MaPhieu { get; set; }

    public int MaChiNhanh { get; set; }

    public int NguoiLap { get; set; }

    public DateTime NgayLap { get; set; }

    public string? LyDo { get; set; }

    public string TrangThai { get; set; } = null!;

    public virtual ICollection<ChiTietHuyHaoHut> ChiTietHuyHaoHuts { get; set; } = new List<ChiTietHuyHaoHut>();

    public virtual ChiNhanh MaChiNhanhNavigation { get; set; } = null!;

    public virtual NhanVien NguoiLapNavigation { get; set; } = null!;
}
