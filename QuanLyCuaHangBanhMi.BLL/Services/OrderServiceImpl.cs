using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Domain;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services.Abstractions;
using QuanLyCuaHangBanhMi.Security;

namespace QuanLyCuaHangBanhMi.Services
{
    /// <summary>Triển khai IOrderService — nghiệp vụ POS. Kho dữ liệu đơn được tiêm qua constructor (DI).</summary>
    public sealed class OrderServiceImpl : IOrderService
    {
        private readonly IOrderRepository _orders;
        private readonly EfBanHangRepository _banHang = new();

        public OrderServiceImpl(IOrderRepository orders)
            => _orders = orders ?? throw new ArgumentNullException(nameof(orders));

        public QuyDinhBanHang LayQuyDinhBanHang() => _banHang.QuyDinh();

        public BranchInfo? GetBranchByEmployee(int maNhanVien)
        {
            var dt = _orders.GetBranchByEmployee(maNhanVien);
            if (dt.Rows.Count == 0) return null;
            var row = dt.Rows[0];
            return new BranchInfo
            {
                MaChiNhanh = row.Field<int>("MaChiNhanh"),
                MaCode = row.Field<string>("MaCode") ?? "",
                TenChiNhanh = row.Field<string>("TenChiNhanh") ?? ""
            };
        }

        public string GetOpenShiftText(int maChiNhanh)
        {
            var dt = _orders.GetOpenShift(maChiNhanh);
            return dt.Rows.Count > 0
                ? L.F("Ca #{0} mở lúc {1:HH:mm}", dt.Rows[0]["MaCa"], dt.Rows[0].Field<DateTime>("GioMo"))
                : L.T("Chưa mở ca");
        }

        public DataTable GetActivePromotions(int maChiNhanh)
            => PromotionRepository.GetActiveForBranch(maChiNhanh);

        public DataTable GetPosMenu(int maChiNhanh)
        {
            AuthorizationGuard.Demand(PermissionCodes.PosOrder);
            return _orders.GetPosMenu(maChiNhanh);
        }

        public IReadOnlyList<ThanhPhanMon> GetRecipe(int maSanPham)
            => _orders.GetRecipe(maSanPham).AsEnumerable()
                .Select(r => ThanhPhanMon.Tao(r.Field<string>("TenNguyenLieu") ?? "", r.Field<decimal>("SoLuongTrenMotPhan"),
                    ThanhPhanMon.DocLoai(r.Field<string?>("LoaiThanhPhan")), r.Field<decimal?>("GiaThem")))
                .ToList();

        public DataTable FindCustomerByPhone(string phone)
        {
            AuthorizationGuard.Demand(PermissionCodes.PosCustomer);
            return CustomerRepository.FindByPhone(phone);
        }

        /// <summary>
        /// Thanh toán: KHÔNG tin số tiền màn hình gửi lên. Service dựng lại đơn từ giá đang bán tại chi nhánh,
        /// khách và khuyến mãi đọc lại từ CSDL, tính lại bằng Domain.TinhTienDonHang (cùng hàm màn hình dùng),
        /// từ chối nếu lệch rồi lưu đúng con số phía nghiệp vụ.
        /// </summary>
        public CheckoutResult Checkout(CheckoutRequest request, IFormatProvider? numberFormat = null)
        {
            AuthorizationGuard.Demand(PermissionCodes.PosOrder);
            AuthorizationGuard.Demand(PermissionCodes.PosPayment);
            ArgumentNullException.ThrowIfNull(request);
            if (request.ChiTiet.Count == 0)
                throw new InvalidOperationException(L.T("Đơn chưa có món nào."));

            (DonHang don, KetQuaTinhTien kq) = TinhLaiDon(request);
            if (request.DiemTru > kq.DiemDoiToiDa)
                throw new InvalidOperationException(L.F("Khách chỉ đổi được tối đa {0:N0} điểm cho đơn này.", kq.DiemDoiToiDa));

            bool khop = kq.TienHang == request.TienHang
                     && kq.TongGiam == request.TienGiam
                     && kq.PhiShip == request.PhiShip
                     && kq.TongThanhToan == request.TongThanhToan
                     && kq.DiemTru == request.DiemTru
                     && kq.DiemCong == request.DiemCong
                     && (request.MaKhuyenMai == null) == (kq.TienGiamKhuyenMai == 0);
            if (!khop)
                throw new InvalidOperationException(
                    L.T("Số tiền trên đơn không khớp với giá, khuyến mãi hoặc điểm hiện hành (có thể vừa được thay đổi). ") +
                    L.F("Tổng đúng là {0:N0} đ. Hãy kiểm tra lại đơn rồi thanh toán.", kq.TongThanhToan));

            don.PhanBoGiam(kq.TongGiam);
            var daKiemTra = new CheckoutRequest
            {
                MaChiNhanh = request.MaChiNhanh,
                MaCodeChiNhanh = request.MaCodeChiNhanh,
                MaThuNgan = request.MaThuNgan,
                MaKhachHang = request.MaKhachHang,
                MaKhuyenMai = kq.TienGiamKhuyenMai > 0 ? request.MaKhuyenMai : null,
                NguonDon = request.NguonDon,
                LoaiDon = request.LoaiDon,
                DiaChiGiao = request.DiaChiGiao,
                HinhThucThanhToan = request.HinhThucThanhToan,
                MaThamChieu = request.MaThamChieu,
                TienHang = kq.TienHang,
                TienGiam = kq.TongGiam,
                PhiShip = kq.PhiShip,
                TongThanhToan = kq.TongThanhToan,
                DiemCong = kq.DiemCong,
                DiemTru = kq.DiemTru,
                ChiTiet = don.ChiTiet.ToList()
            };
            return _orders.SaveCheckout(daKiemTra, numberFormat ?? CultureInfo.GetCultureInfo("vi-VN"));
        }

        /// <summary>Dựng lại đơn và tính tiền chỉ từ dữ liệu trong CSDL (giá, khách, khuyến mãi, quy định).</summary>
        private (DonHang Don, KetQuaTinhTien KetQua) TinhLaiDon(CheckoutRequest request)
        {
            QuyDinhBanHang quyDinh = _banHang.QuyDinh();
            var gia = _banHang.GiaMon(request.MaChiNhanh, request.ChiTiet.Select(d => d.MaSanPham));

            var don = new DonHang();
            foreach (ChiTietDonHang dong in request.ChiTiet)
            {
                if (!gia.TryGetValue(dong.MaSanPham, out GiaMonHienHanh? g))
                    throw new InvalidOperationException(L.F("Món \"{0}\" hiện không còn bán tại chi nhánh này.", dong.TenSanPham));
                // Đơn giá = giá bán tại chi nhánh + tiền các tùy chọn (topping) đã chọn.
                decimal donGiaDung = g.GiaBan + dong.TuyChon.Sum(t => t.GiaThem);
                if (dong.DonGia != donGiaDung)
                    throw new InvalidOperationException(
                        L.F("Giá món \"{0}\" đã thay đổi ({1:N0} đ). Hãy tải lại thực đơn rồi thanh toán.", g.TenSanPham, donGiaDung));

                SanPhamBanHang mon = SanPhamBanHangFactory.Create(g.MaSanPham, g.TenSanPham, g.LoaiSanPham,
                    SanPhamBanHangFactory.DocNhomMon(g.NhomMon), g.TenDanhMuc, g.GiaBan, null);
                don.ThemMon(mon, dong.SoLuong, donGiaDung, donGiaDung, dong.GhiChu, dong.TuyChon);
            }

            if (request.MaKhachHang is int maKhach)
                don.GanKhachHang(_banHang.KhachHangDangHoatDong(maKhach)
                    ?? throw new InvalidOperationException(L.T("Khách hàng không tồn tại hoặc đã ngưng hoạt động.")));

            KhuyenMaiDonHang? km = null;
            if (request.MaKhuyenMai is int maKm)
                km = _banHang.KhuyenMaiConHieuLuc(maKm, request.MaChiNhanh)
                    ?? throw new InvalidOperationException(L.T("Chương trình khuyến mãi đã hết hạn hoặc bị tắt. Vui lòng chọn lại."));

            KetQuaTinhTien kq = TinhTienDonHang.Tinh(don, km, request.NguonDon, request.LoaiDon,
                request.PhiShip, request.DiemTru, quyDinh);
            return (don, kq);
        }

        public DataTable GetOrdersByDate(int maChiNhanh, DateTime ngay)
        {
            AuthorizationGuard.Demand(PermissionCodes.PosSearch);
            return OrderHistoryRepository.GetOrdersByDate(maChiNhanh, ngay);
        }

        public DataTable GetOrderDetails(int maHoaDon)
        {
            AuthorizationGuard.Demand(PermissionCodes.PosSearch);
            return OrderHistoryRepository.GetOrderDetails(maHoaDon);
        }
    }
}
