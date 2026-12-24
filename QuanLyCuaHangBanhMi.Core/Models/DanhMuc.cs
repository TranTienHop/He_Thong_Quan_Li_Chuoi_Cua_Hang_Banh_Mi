using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class DanhMuc
{
    public int MaDanhMuc { get; set; }

    public string TenDanhMuc { get; set; } = null!;

    public bool DangHoatDong { get; set; }

    /// <summary>BanhMiMan / BanhMiNgot / DoUong: quyết định món trong danh mục là lớp nào (xem SanPhamBanHangFactory).</summary>
    public string NhomMon { get; set; } = null!;

    public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
}
