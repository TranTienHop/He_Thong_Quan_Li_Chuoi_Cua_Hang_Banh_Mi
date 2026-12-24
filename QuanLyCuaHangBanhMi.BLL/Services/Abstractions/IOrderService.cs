using System;
using System.Collections.Generic;
using System.Data;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Services.Abstractions
{
    public interface IOrderService
    {
        BranchInfo? GetBranchByEmployee(int maNhanVien);
        string GetOpenShiftText(int maChiNhanh);
        DataTable GetActivePromotions(int maChiNhanh);
        /// <summary>Quy định tích/đổi điểm và phí ship hiện hành (bảng CauHinh_BanHang).</summary>
        QuanLyCuaHangBanhMi.Domain.QuyDinhBanHang LayQuyDinhBanHang();
        DataTable GetPosMenu(int maChiNhanh);
        /// <summary>Công thức món dưới dạng các ThanhPhanMon (đúng lớp con theo loại nguyên liệu).</summary>
        IReadOnlyList<QuanLyCuaHangBanhMi.Domain.ThanhPhanMon> GetRecipe(int maSanPham);
        DataTable FindCustomerByPhone(string phone);
        CheckoutResult Checkout(CheckoutRequest request, IFormatProvider? numberFormat = null);
        DataTable GetOrdersByDate(int maChiNhanh, DateTime ngay);
        DataTable GetOrderDetails(int maHoaDon);
    }
}
