using QuanLyCuaHangBanhMi.Domain;

namespace QuanLyCuaHangBanhMi.Models;

// Dữ liệu hiển thị cho màn hình Thực đơn (record bất biến, lưới DataGridView bind theo tên thuộc tính).

/// <summary>Một lựa chọn trong ComboBox: mã + tên hiển thị.</summary>
public sealed record LuaChon(int Ma, string TenHienThi);

public sealed record DanhMucDong(int MaDanhMuc, string TenDanhMuc, NhomMon NhomMon, bool DangHoatDong)
{
    public string TrangThai => DangHoatDong ? "Đang dùng" : "Ngừng dùng";
    public string TenNhomMon => SanPhamBanHangFactory.TenNhomMon(NhomMon);
}

public sealed record DonViDong(int MaDonVi, string TenDonVi, string LoaiDonVi, int SoSanPham, int SoNguyenLieu)
{
    public string LoaiDonViHienThi => LoaiDonVi switch
    {
        "KhoiLuong" => L.T("Khối lượng"),
        "TheTich" => L.T("Thể tích"),
        "Dem" => L.T("Đếm"),
        _ => LoaiDonVi
    };

    /// <summary>Đơn vị đang được dùng thì không được xóa.</summary>
    public bool DangDuocDung => SoSanPham > 0 || SoNguyenLieu > 0;
}

public sealed record SanPhamDong(
    int MaSanPham, int MaDanhMuc, int MaDonViBan, string TenSanPham, string MaSKU, string LoaiSanPham,
    bool BatBuocCongThuc, bool DangHoatDong, string TenDanhMuc, string TenDonVi, int SoNguyenLieu)
{
    /// <summary>Tình trạng công thức hiện trên lưới, để thấy ngay món nào chưa khai báo.</summary>
    public string CongThucHienThi => LoaiSanPham switch
    {
        "Combo" => "Theo món con",
        "KhongTruKho" => "Không trừ kho",
        _ => SoNguyenLieu > 0 ? $"{SoNguyenLieu} nguyên liệu" : "Chưa có"
    };

    public string LoaiHienThi => LoaiSanPham switch
    {
        "ThanhPham" => L.T("Thành phẩm"),
        "KhongTruKho" => L.T("Không trừ kho"),
        "Combo" => "Combo",
        _ => LoaiSanPham
    };

    public string TrangThai => DangHoatDong ? L.T("Đang kinh doanh") : L.T("Ngừng kinh doanh");
}

public sealed record GiaChiNhanhDong(
    int MaChiNhanh, int MaSanPham, string MaCodeChiNhanh, string TenChiNhanh, string MaSKU,
    string TenSanPham, string TenDonVi, decimal GiaBan, bool ConBan)
{
    public string TrangThai => ConBan ? L.T("Đang bán") : L.T("Ngừng bán");
}

/// <summary>Dữ liệu nhập khi thêm / sửa sản phẩm.</summary>
public sealed record SanPhamLuu(
    int MaSanPham, int MaDanhMuc, int MaDonViBan, string TenSanPham, string? MaSKU,
    string LoaiSanPham, bool BatBuocCongThuc, bool DangHoatDong);
