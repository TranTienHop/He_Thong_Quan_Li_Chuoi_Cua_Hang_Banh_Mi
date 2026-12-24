using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QuanLyCuaHangBanhMi.Domain;

namespace QuanLyCuaHangBanhMi.Data.Repositories
{
    /// <summary>Giá bán hiện hành của một món tại chi nhánh, đọc lại từ CSDL lúc thanh toán.</summary>
    public sealed record GiaMonHienHanh(int MaSanPham, string TenSanPham, string LoaiSanPham, string TenDanhMuc, string NhomMon,
        decimal GiaBan);

    /// <summary>
    /// Đọc dữ liệu tham chiếu (EF Core) để OrderServiceImpl tính lại đơn trước khi lưu: quy định bán hàng,
    /// giá món tại chi nhánh, khách thành viên, khuyến mãi còn hiệu lực. Ghi hóa đơn vẫn ở OrderRepository (ADO.NET).
    /// </summary>
    internal sealed class EfBanHangRepository
    {
        public QuyDinhBanHang QuyDinh()
        {
            using var db = AppDb.Create();
            var ch = db.CauHinhBanHangs.AsNoTracking().FirstOrDefault(c => c.MaCauHinh == 1)
                ?? throw new InvalidOperationException(
                    L.T("Chưa có quy định bán hàng (bảng CauHinh_BanHang). Hãy khởi động lại ứng dụng để cập nhật cơ sở dữ liệu."));
            return new QuyDinhBanHang(ch.TienTichMotDiem, ch.TienMotDiemDoi, ch.PhiShipNoiBoMacDinh);
        }

        public Dictionary<int, GiaMonHienHanh> GiaMon(int maChiNhanh, IEnumerable<int> maSanPham)
        {
            var ma = maSanPham.Distinct().ToList();
            using var db = AppDb.Create();
            return db.SanPhamChiNhanhs.AsNoTracking()
                .Where(g => g.MaChiNhanh == maChiNhanh && g.ConBan && ma.Contains(g.MaSanPham)
                         && g.MaSanPhamNavigation.DangHoatDong)
                .Select(g => new GiaMonHienHanh(g.MaSanPham, g.MaSanPhamNavigation.TenSanPham,
                    g.MaSanPhamNavigation.LoaiSanPham, g.MaSanPhamNavigation.MaDanhMucNavigation.TenDanhMuc,
                    g.MaSanPhamNavigation.MaDanhMucNavigation.NhomMon, g.GiaBan))
                .ToList()
                .ToDictionary(g => g.MaSanPham);
        }

        public KhachHangThanhVien? KhachHangDangHoatDong(int maKhachHang)
        {
            using var db = AppDb.Create();
            return db.KhachHangs.AsNoTracking()
                .Where(k => k.MaKhachHang == maKhachHang && k.DangHoatDong)
                .Select(k => new KhachHangThanhVien(k.MaKhachHang, k.HoTen, k.SoDienThoai,
                    k.MaHangNavigation.TenHang, k.MaHangNavigation.PhanTramGiam, k.DiemHienTai))
                .FirstOrDefault();
        }

        public KhuyenMaiDonHang? KhuyenMaiConHieuLuc(int maKhuyenMai, int maChiNhanh)
        {
            using var db = AppDb.Create();
            DateTime now = DateTime.Now;
            return db.KhuyenMais.AsNoTracking()
                .Where(k => k.MaKhuyenMai == maKhuyenMai && k.DangHoatDong
                         && (k.MaChiNhanh == null || k.MaChiNhanh == maChiNhanh)
                         && k.NgayBatDau <= now && now <= k.NgayKetThuc)
                .Select(k => new KhuyenMaiDonHang(k.MaKhuyenMai, k.TenKhuyenMai, k.LoaiGiam, k.GiaTriGiam, k.GiamToiDa, k.DonToiThieu))
                .FirstOrDefault();
        }
    }
}
