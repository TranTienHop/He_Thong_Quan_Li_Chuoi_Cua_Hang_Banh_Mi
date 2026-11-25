using System;

namespace QuanLyCuaHangBanhMi.Models;

/// <summary>Lịch phân ca: nhân viên nào làm ca nào, ngày nào, ở chi nhánh nào.</summary>
public partial class LichPhanCa
{
    public int MaLich { get; set; }

    public int MaCaLam { get; set; }

    public int MaNhanVien { get; set; }

    public int MaChiNhanh { get; set; }

    public DateOnly NgayLam { get; set; }

    /// <summary>DaXep / HoanThanh / Huy.</summary>
    public string TrangThai { get; set; } = "DaXep";

    public string? GhiChu { get; set; }

    public virtual DanhMucCaLam MaCaLamNavigation { get; set; } = null!;

    public virtual NhanVien MaNhanVienNavigation { get; set; } = null!;

    public virtual ChiNhanh MaChiNhanhNavigation { get; set; } = null!;
}
