using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class NhatKyKho
{
    public int MaNhatKy { get; set; }

    public int MaChiNhanh { get; set; }

    public int MaNguyenLieu { get; set; }

    public string LoaiGiaoDich { get; set; } = null!;

    public decimal SoLuongThayDoi { get; set; }

    public decimal? TonSau { get; set; }

    public int? MaNhanVien { get; set; }

    public DateTime NgayTao { get; set; }

    public string? LoaiThamChieu { get; set; }

    public int? MaThamChieu { get; set; }

    public string? GhiChu { get; set; }

    public virtual ChiNhanh MaChiNhanhNavigation { get; set; } = null!;

    public virtual NguyenLieu MaNguyenLieuNavigation { get; set; } = null!;

    public virtual NhanVien? MaNhanVienNavigation { get; set; }
}
