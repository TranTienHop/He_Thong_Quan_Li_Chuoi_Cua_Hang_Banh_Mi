using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class DonVi
{
    public int MaDonVi { get; set; }

    public string TenDonVi { get; set; } = null!;

    public string LoaiDonVi { get; set; } = null!;

    public virtual ICollection<NguyenLieu> NguyenLieus { get; set; } = new List<NguyenLieu>();

    public virtual ICollection<QuyDoiDonVi> QuyDoiDonViMaDonViDichNavigations { get; set; } = new List<QuyDoiDonVi>();

    public virtual ICollection<QuyDoiDonVi> QuyDoiDonViMaDonViNguonNavigations { get; set; } = new List<QuyDoiDonVi>();

    public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
}
