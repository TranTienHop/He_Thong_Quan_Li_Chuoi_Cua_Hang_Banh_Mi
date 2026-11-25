using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class QuyDoiDonVi
{
    public int MaQuyDoi { get; set; }

    public int MaDonViNguon { get; set; }

    public int MaDonViDich { get; set; }

    public decimal HeSo { get; set; }

    public virtual DonVi MaDonViDichNavigation { get; set; } = null!;

    public virtual DonVi MaDonViNguonNavigation { get; set; } = null!;
}
