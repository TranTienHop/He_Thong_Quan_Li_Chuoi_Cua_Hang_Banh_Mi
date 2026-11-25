using System;
using System.Collections.Generic;
using QuanLyCuaHangBanhMi.Domain;

namespace QuanLyCuaHangBanhMi.Models
{
    /// <summary>Dữ liệu đơn hàng cần lưu khi thanh toán POS.</summary>
    public sealed class CheckoutRequest
    {
        public int MaChiNhanh { get; init; }
        public string MaCodeChiNhanh { get; init; } = "";
        public int MaThuNgan { get; init; }
        public int? MaKhachHang { get; init; }
        public int? MaKhuyenMai { get; init; }
        public string NguonDon { get; init; } = "";
        public string LoaiDon { get; init; } = "";
        public string DiaChiGiao { get; init; } = "";
        public string HinhThucThanhToan { get; init; } = "";
        public string MaThamChieu { get; init; } = "";
        public decimal TienHang { get; init; }
        public decimal TienGiam { get; init; }
        public decimal PhiShip { get; init; }
        public decimal TongThanhToan { get; init; }
        public int DiemCong { get; init; }
        public int DiemTru { get; init; }
        /// <summary>Các dòng của đơn hàng (đối tượng ChiTietDonHang, không còn là DataTable).</summary>
        public IReadOnlyList<ChiTietDonHang> ChiTiet { get; init; } = Array.Empty<ChiTietDonHang>();
    }

    public sealed class CheckoutResult
    {
        public int MaHoaDon { get; init; }
        public string MaDon { get; init; } = "";
    }
}
