using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class ChiNhanh
{
    public int MaChiNhanh { get; set; }

    public string MaCode { get; set; } = null!;

    public string TenChiNhanh { get; set; } = null!;

    public byte LoaiChiNhanh { get; set; }

    public string? DiaChi { get; set; }

    public string? SoDienThoai { get; set; }

    public bool DangHoatDong { get; set; }

    public virtual ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();

    public virtual ICollection<KhuyenMai> KhuyenMais { get; set; } = new List<KhuyenMai>();

    public virtual ICollection<NhanVien> NhanViens { get; set; } = new List<NhanVien>();

    public virtual ICollection<NhatKyCaLam> NhatKyCaLams { get; set; } = new List<NhatKyCaLam>();

    public virtual ICollection<NhatKyKho> NhatKyKhos { get; set; } = new List<NhatKyKho>();

    public virtual ICollection<PhieuDieuChuyen> PhieuDieuChuyenMaKhoGuiNavigations { get; set; } = new List<PhieuDieuChuyen>();

    public virtual ICollection<PhieuDieuChuyen> PhieuDieuChuyenMaKhoNhanNavigations { get; set; } = new List<PhieuDieuChuyen>();

    public virtual ICollection<PhieuHuyHaoHut> PhieuHuyHaoHuts { get; set; } = new List<PhieuHuyHaoHut>();

    public virtual ICollection<PhieuKiemKho> PhieuKiemKhos { get; set; } = new List<PhieuKiemKho>();

    public virtual ICollection<PhieuNhapHang> PhieuNhapHangs { get; set; } = new List<PhieuNhapHang>();

    public virtual ICollection<SanPhamChiNhanh> SanPhamChiNhanhs { get; set; } = new List<SanPhamChiNhanh>();

    public virtual ICollection<ThietBi> ThietBis { get; set; } = new List<ThietBi>();

    public virtual ICollection<LichPhanCa> LichPhanCas { get; set; } = new List<LichPhanCa>();

    public virtual ICollection<TonKhoChiNhanh> TonKhoChiNhanhs { get; set; } = new List<TonKhoChiNhanh>();
}
