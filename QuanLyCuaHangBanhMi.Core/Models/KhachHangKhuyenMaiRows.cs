using System;
using System.ComponentModel;

namespace QuanLyCuaHangBanhMi.Models;

// Dữ liệu hiển thị cho lưới Khách hàng / Khuyến mãi.
// [DisplayName] = tiêu đề cột, [Browsable(false)] = không tạo cột (vẫn đọc được qua DataBoundItem).

public sealed record KhachHangDong(
    [property: Browsable(false)] int MaKhachHang,
    [property: DisplayName("Họ tên")] string HoTen,
    [property: DisplayName("SĐT")] string SoDienThoai,
    [property: DisplayName("Hạng")] string TenHang,
    [property: DisplayName("Điểm")] int DiemHienTai,
    [property: DisplayName("Email")] string Email,
    [property: DisplayName("Ghi chú")] string GhiChu,
    [property: DisplayName("Hoạt động")] bool DangHoatDong,
    [property: Browsable(false)] int MaHang);

public sealed record KhuyenMaiDong(
    [property: Browsable(false)] int MaKhuyenMai,
    [property: DisplayName("Mã")] string MaCode,
    [property: DisplayName("Tên KM")] string TenKhuyenMai,
    [property: DisplayName("Loại")] string LoaiHienThi,
    [property: DisplayName("Giá trị")] decimal GiaTriGiam,
    [property: DisplayName("Trần")] decimal? GiamToiDa,
    [property: DisplayName("Đơn TT")] decimal DonToiThieu,
    [property: DisplayName("Chi nhánh")] string TenChiNhanh,
    [property: DisplayName("Bắt đầu")] DateTime NgayBatDau,
    [property: DisplayName("Kết thúc")] DateTime NgayKetThuc,
    [property: DisplayName("HĐ")] bool DangHoatDong,
    [property: Browsable(false)] string LoaiGiam,
    [property: Browsable(false)] int? MaChiNhanh);
