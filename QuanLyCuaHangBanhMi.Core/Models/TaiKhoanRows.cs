using System;

namespace QuanLyCuaHangBanhMi.Models
{
    /// <summary>Một dòng danh sách tài khoản (chiếu từ TaiKhoan + NhanVien + VaiTro + ChiNhanh).</summary>
    public sealed record TaiKhoanDong(
        int MaTaiKhoan,
        string TenDangNhap,
        string HoTen,
        string MaCodeNhanVien,
        string TenVaiTro,
        string TenChiNhanh,
        bool DangHoatDong,
        DateTime? LanDangNhapCuoi);

    /// <summary>Thông tin nhân viên cần để kiểm tra trước khi cấp tài khoản.</summary>
    public sealed record NhanVienCapTaiKhoan(
        int MaNhanVien,
        int MaChiNhanh,
        bool NhanVienDangHoatDong,
        bool ChiNhanhDangHoatDong,
        bool DaCoTaiKhoan);
}
