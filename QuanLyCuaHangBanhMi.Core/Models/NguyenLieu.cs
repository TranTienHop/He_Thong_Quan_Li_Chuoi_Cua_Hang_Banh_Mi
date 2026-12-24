using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class NguyenLieu
{
    public int MaNguyenLieu { get; set; }

    public string TenNguyenLieu { get; set; } = null!;

    public int MaDonViGoc { get; set; }

    public decimal TonToiThieuCanhBao { get; set; }

    public bool DangHoatDong { get; set; }

    /// <summary>Thit / RauCu / NuocSot / Cay / VoBanh / BaoBi / BanhNgot / PhaChe; null = dùng chung (đường, khăn giấy…).</summary>
    public string? LoaiThanhPhan { get; set; }

    /// <summary>Giá khi khách gọi thêm phần này (topping); null = không bán thêm.</summary>
    public decimal? GiaThem { get; set; }

    public virtual ICollection<ChiTietDieuChuyen> ChiTietDieuChuyens { get; set; } = new List<ChiTietDieuChuyen>();

    public virtual ICollection<ChiTietHuyHaoHut> ChiTietHuyHaoHuts { get; set; } = new List<ChiTietHuyHaoHut>();

    public virtual ICollection<ChiTietKiemKho> ChiTietKiemKhos { get; set; } = new List<ChiTietKiemKho>();

    public virtual ICollection<ChiTietNhapHang> ChiTietNhapHangs { get; set; } = new List<ChiTietNhapHang>();

    public virtual ICollection<CongThuc> CongThucs { get; set; } = new List<CongThuc>();

    public virtual DonVi MaDonViGocNavigation { get; set; } = null!;

    public virtual ICollection<NhatKyKho> NhatKyKhos { get; set; } = new List<NhatKyKho>();

    public virtual ICollection<TonKhoChiNhanh> TonKhoChiNhanhs { get; set; } = new List<TonKhoChiNhanh>();
}
