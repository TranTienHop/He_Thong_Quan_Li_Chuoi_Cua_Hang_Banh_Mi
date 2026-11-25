using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class PhieuKiemKho
{
    public int MaPhieu { get; set; }

    public int MaChiNhanh { get; set; }

    public DateTime NgayKiem { get; set; }

    public int NguoiKiem { get; set; }

    public string TrangThai { get; set; } = null!;

    public string? GhiChu { get; set; }

    public virtual ICollection<ChiTietKiemKho> ChiTietKiemKhos { get; set; } = new List<ChiTietKiemKho>();

    public virtual ChiNhanh MaChiNhanhNavigation { get; set; } = null!;

    public virtual NhanVien NguoiKiemNavigation { get; set; } = null!;
}
