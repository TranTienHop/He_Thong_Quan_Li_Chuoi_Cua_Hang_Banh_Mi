using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

/// <summary>Danh mục ca làm (Ca sáng 06:00–11:00…). Thêm bằng Code First, migration TichHopPhanCaVaKhoaDangNhap.</summary>
public partial class DanhMucCaLam
{
    public int MaCaLam { get; set; }

    public string MaCode { get; set; } = null!;

    public string TenCa { get; set; } = null!;

    public TimeOnly GioBatDau { get; set; }

    public TimeOnly GioKetThuc { get; set; }

    public bool DangHoatDong { get; set; } = true;

    public virtual ICollection<LichPhanCa> LichPhanCas { get; set; } = new List<LichPhanCa>();
}
