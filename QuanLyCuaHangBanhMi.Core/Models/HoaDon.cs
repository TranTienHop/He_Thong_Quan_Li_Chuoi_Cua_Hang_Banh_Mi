using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class HoaDon
{
    public int MaHoaDon { get; set; }

    public string? MaDonLocal { get; set; }

    public int MaChiNhanh { get; set; }

    public int MaThuNgan { get; set; }

    public int? MaKhachHang { get; set; }

    public int? MaCa { get; set; }

    public int? MaKhuyenMai { get; set; }

    public string NguonDon { get; set; } = null!;

    public string LoaiDon { get; set; } = null!;

    public decimal TongTienHang { get; set; }

    public decimal TienGiam { get; set; }

    public decimal PhiShip { get; set; }

    public decimal TongThanhToan { get; set; }

    public int DiemCong { get; set; }

    public int DiemTru { get; set; }

    public string TrangThaiDon { get; set; } = null!;

    public string TrangThaiThanhToan { get; set; } = null!;

    public DateTime NgayTao { get; set; }

    public DateTime? NgayThanhToan { get; set; }

    public virtual ICollection<ChiTietHoaDon> ChiTietHoaDons { get; set; } = new List<ChiTietHoaDon>();

    public virtual ICollection<GiaoDichTichDiem> GiaoDichTichDiems { get; set; } = new List<GiaoDichTichDiem>();

    public virtual NhatKyCaLam? MaCaNavigation { get; set; }

    public virtual ChiNhanh MaChiNhanhNavigation { get; set; } = null!;

    public virtual KhachHang? MaKhachHangNavigation { get; set; }

    public virtual KhuyenMai? MaKhuyenMaiNavigation { get; set; }

    public virtual NhanVien MaThuNganNavigation { get; set; } = null!;

    public virtual NhatKyGiaoHang? NhatKyGiaoHang { get; set; }

    public virtual ICollection<ThanhToanHoaDon> ThanhToanHoaDons { get; set; } = new List<ThanhToanHoaDon>();
}
