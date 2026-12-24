namespace QuanLyCuaHangBanhMi.Models;

// Dữ liệu hiển thị cho màn hình Thực đơn (record bất biến, lưới DataGridView bind theo tên thuộc tính).

/// <summary>Một lựa chọn trong ComboBox: mã + tên hiển thị.</summary>
public sealed record LuaChon(int Ma, string TenHienThi);

public sealed record DanhMucDong(int MaDanhMuc, string TenDanhMuc, bool DangHoatDong)
{
    public string TrangThai => DangHoatDong ? "Đang dùng" : "Ngừng dùng";
}

public sealed record DonViDong(int MaDonVi, string TenDonVi, string LoaiDonVi, int SoSanPham, int SoNguyenLieu)
{
    public string LoaiDonViHienThi => LoaiDonVi switch
    {
        "KhoiLuong" => "Khối lượng",
        "TheTich" => "Thể tích",
        "Dem" => "Đếm",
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
        "ThanhPham" => "Thành phẩm",
        "KhongTruKho" => "Không trừ kho",
        "Combo" => "Combo",
        _ => LoaiSanPham
    };

    public string TrangThai => DangHoatDong ? "Đang kinh doanh" : "Ngừng kinh doanh";
}

public sealed record GiaChiNhanhDong(
    int MaChiNhanh, int MaSanPham, string MaCodeChiNhanh, string TenChiNhanh, string MaSKU,
    string TenSanPham, string TenDonVi, decimal GiaBan, bool ConBan)
{
    public string TrangThai => ConBan ? "Đang bán" : "Ngừng bán";
}

/// <summary>Dữ liệu nhập khi thêm / sửa sản phẩm.</summary>
public sealed record SanPhamLuu(
    int MaSanPham, int MaDanhMuc, int MaDonViBan, string TenSanPham, string? MaSKU,
    string LoaiSanPham, bool BatBuocCongThuc, bool DangHoatDong);
