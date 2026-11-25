using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Models;

public partial class TaiKhoan
{
    public int MaTaiKhoan { get; set; }

    public int MaNhanVien { get; set; }

    public int MaVaiTro { get; set; }

    public string TenDangNhap { get; set; } = null!;

    public string MatKhauBam { get; set; } = null!;

    public bool DangHoatDong { get; set; }

    public DateTime? LanDangNhapCuoi { get; set; }

    /// <summary>Số lần đăng nhập sai liên tiếp (thêm bằng migration TichHopPhanCaVaKhoaDangNhap).</summary>
    public byte SoLanDangNhapThatBai { get; set; }

    /// <summary>Tài khoản bị tạm khóa tới thời điểm này do đăng nhập sai nhiều lần.</summary>
    public DateTime? KhoaDen { get; set; }

    public virtual NhanVien MaNhanVienNavigation { get; set; } = null!;

    public virtual VaiTro MaVaiTroNavigation { get; set; } = null!;
}
