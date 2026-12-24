using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Domain;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Security;

namespace QuanLyCuaHangBanhMi.Services;

/// <summary>
/// Nghiệp vụ Thực đơn (tầng BLL): kiểm tra quyền, kiểm tra dữ liệu, quy tắc chi nhánh,
/// rồi gọi IMenuRepository (tầng DAL, EF Core). Giao diện không còn viết SQL.
/// </summary>
public sealed class MenuService
{
    private static readonly string[] LoaiSanPhamHopLe = { "ThanhPham", "KhongTruKho", "Combo" };
    private static readonly string[] LoaiDonViHopLe = { "KhoiLuong", "TheTich", "Dem" };

    private readonly IMenuRepository _repo;

    public MenuService(IMenuRepository repo) => _repo = repo ?? throw new ArgumentNullException(nameof(repo));

    /// <summary>Bản dùng mặc định cho giao diện (EF Core).</summary>
    public static MenuService TaoMacDinh() => new(new EfMenuRepository());

    /// <summary>Admin xem mọi chi nhánh; tài khoản khác chỉ xem chi nhánh của mình.</summary>
    private static int? PhamViChiNhanh => UserSession.IsAdmin ? null : UserSession.MaChiNhanh;

    // ------------------------------------------------------------------ chi nhánh

    /// <summary>Danh sách chi nhánh cho ô chọn; admin có thêm dòng "Tất cả chi nhánh" (mã -1).</summary>
    public async Task<List<LuaChon>> ChiNhanhLuaChonAsync()
    {
        if (!UserSession.IsAdmin && UserSession.MaChiNhanh <= 0)
            throw new InvalidOperationException(L.T("Không xác định được chi nhánh của tài khoản. Hãy đăng nhập lại hoặc liên hệ quản trị viên."));

        var chiNhanh = await _repo.ChiNhanhDangHoatDongAsync(PhamViChiNhanh);
        var luaChon = chiNhanh.Select(cn => new LuaChon(cn.MaChiNhanh, $"{cn.MaCode} · {cn.TenChiNhanh}")).ToList();
        if (UserSession.IsAdmin) luaChon.Insert(0, new LuaChon(-1, L.T("Tất cả chi nhánh — chỉ xem")));
        return luaChon;
    }

    // ------------------------------------------------------------------ danh mục

    public Task<List<DanhMucDong>> DanhMucAsync(string tuKhoa) => _repo.DanhMucAsync((tuKhoa ?? "").Trim());
    public Task<List<LuaChon>> DanhMucLuaChonAsync() => _repo.DanhMucLuaChonAsync();

    public Task LuuDanhMucAsync(int maDanhMuc, string tenDanhMuc, NhomMon nhomMon, bool dangHoatDong)
    {
        AuthorizationGuard.Demand(PermissionCodes.MenuCategory);
        string ten = BatBuoc(tenDanhMuc, L.T("Nhập tên danh mục."), 100);
        return _repo.LuuDanhMucAsync(maDanhMuc, ten, nhomMon, dangHoatDong);
    }

    public Task DoiTrangThaiDanhMucAsync(int maDanhMuc, bool dangHoatDongHienTai)
    {
        AuthorizationGuard.Demand(PermissionCodes.MenuCategory);
        return _repo.DoiTrangThaiDanhMucAsync(maDanhMuc, !dangHoatDongHienTai);
    }

    // ------------------------------------------------------------------ đơn vị

    public Task<List<DonViDong>> DonViAsync(string tuKhoa) => _repo.DonViAsync((tuKhoa ?? "").Trim());
    public Task<List<LuaChon>> DonViLuaChonAsync() => _repo.DonViLuaChonAsync();

    public Task LuuDonViAsync(int maDonVi, string tenDonVi, string? loaiDonVi)
    {
        AuthorizationGuard.Demand(PermissionCodes.MenuUnit);
        string ten = BatBuoc(tenDonVi, L.T("Nhập tên đơn vị."), 50);
        if (loaiDonVi == null || !LoaiDonViHopLe.Contains(loaiDonVi))
            throw new InvalidOperationException(L.T("Chọn loại đơn vị: khối lượng, thể tích hoặc đếm."));
        return _repo.LuuDonViAsync(maDonVi, ten, loaiDonVi);
    }

    /// <summary>Không cho xóa đơn vị đang được sản phẩm / nguyên liệu dùng (kiểm tra trước thay vì để CSDL báo lỗi).</summary>
    public async Task XoaDonViAsync(int maDonVi)
    {
        AuthorizationGuard.Demand(PermissionCodes.MenuUnit);
        DonViDong donVi = await _repo.TimDonViAsync(maDonVi)
            ?? throw new InvalidOperationException(L.T("Đơn vị không còn tồn tại."));
        if (donVi.DangDuocDung)
            throw new InvalidOperationException(
                L.F("Không xóa được \"{0}\": đang dùng cho {1} sản phẩm và {2} nguyên liệu.", donVi.TenDonVi, donVi.SoSanPham, donVi.SoNguyenLieu));
        await _repo.XoaDonViAsync(maDonVi);
    }

    // ------------------------------------------------------------------ sản phẩm

    public Task<List<SanPhamDong>> SanPhamAsync(string tuKhoa) => _repo.SanPhamAsync((tuKhoa ?? "").Trim(), PhamViChiNhanh);
    public Task<List<LuaChon>> SanPhamLuaChonAsync() => _repo.SanPhamLuaChonAsync(PhamViChiNhanh);

    /// <returns>Mã sản phẩm vừa lưu (mã mới nếu thêm).</returns>
    public async Task<int> LuuSanPhamAsync(SanPhamLuu sanPham)
    {
        AuthorizationGuard.Demand(PermissionCodes.MenuProduct);
        string ten = BatBuoc(sanPham.TenSanPham, L.T("Nhập tên sản phẩm."), 200);
        string? sku = string.IsNullOrWhiteSpace(sanPham.MaSKU) ? null : sanPham.MaSKU.Trim();
        if (sku is { Length: > 50 }) throw new InvalidOperationException(L.T("Mã SKU tối đa 50 ký tự."));
        if (sanPham.MaDanhMuc <= 0 || sanPham.MaDonViBan <= 0)
            throw new InvalidOperationException(L.T("Chọn danh mục và đơn vị bán."));
        if (!LoaiSanPhamHopLe.Contains(sanPham.LoaiSanPham))
            throw new InvalidOperationException(L.T("Loại sản phẩm không hợp lệ."));
        if (sku != null && await _repo.TrungSkuAsync(sku, sanPham.MaSanPham))
            throw new InvalidOperationException(L.F("Mã SKU \"{0}\" đã được dùng cho sản phẩm khác.", sku));

        // Combo lấy nguyên liệu từ các món con, không có công thức riêng.
        bool batBuocCongThuc = sanPham.LoaiSanPham != "Combo" && sanPham.BatBuocCongThuc;
        return await _repo.LuuSanPhamAsync(sanPham with { TenSanPham = ten, MaSKU = sku, BatBuocCongThuc = batBuocCongThuc });
    }

    public Task NgungKinhDoanhAsync(int maSanPham)
    {
        AuthorizationGuard.Demand(PermissionCodes.MenuProduct);
        return _repo.NgungKinhDoanhAsync(maSanPham);
    }

    // ------------------------------------------------------------------ công thức món (nguyên liệu trừ kho khi bán)

    /// <summary>Các món thành phẩm đang bán (loại có công thức), kèm số nguyên liệu đã khai báo.</summary>
    public Task<List<MonCongThucDong>> MonCoCongThucAsync(string tuKhoa) => NguyenLieuService.MonThanhPhamAsync(tuKhoa);

    public Task<List<CongThucDong>> CongThucAsync(int maSanPham) => NguyenLieuService.CongThucAsync(maSanPham);
    public Task<List<NguyenLieuLuaChon>> NguyenLieuLuaChonAsync() => NguyenLieuService.NguyenLieuDangDungAsync();

    public Task<SanPhamBanHang> MonAsync(int maSanPham) => NguyenLieuService.MonAsync(maSanPham);

    /// <summary>Tồn hiện tại theo mã nguyên liệu; tài khoản thường chỉ xem được chi nhánh của mình.</summary>
    public Task<Dictionary<int, decimal>> TonNguyenLieuAsync(int maChiNhanh) =>
        NguyenLieuService.TonTheoChiNhanhAsync(UserSession.IsAdmin ? maChiNhanh : UserSession.MaChiNhanh);

    /// <summary>Lưu công thức của một món. Lần bán kế tiếp sẽ trừ kho theo công thức mới.</summary>
    public Task LuuCongThucAsync(int maSanPham, IEnumerable<(int MaNguyenLieu, decimal SoLuong)> dong)
    {
        AuthorizationGuard.Demand(PermissionCodes.MenuProduct);
        return NguyenLieuService.LuuCongThucAsync(maSanPham, dong);
    }

    // ------------------------------------------------------------------ giá theo chi nhánh

    /// <param name="chiNhanhChon">-1 = tất cả (chỉ admin).</param>
    public Task<List<GiaChiNhanhDong>> GiaChiNhanhAsync(int chiNhanhChon, string tuKhoa)
    {
        int? chiNhanh = UserSession.IsAdmin ? (chiNhanhChon < 0 ? null : chiNhanhChon) : UserSession.MaChiNhanh;
        return _repo.GiaChiNhanhAsync(chiNhanh, (tuKhoa ?? "").Trim());
    }

    /// <returns>false nếu dòng giá cần cập nhật đã bị xóa.</returns>
    public Task<bool> LuuGiaAsync(int maChiNhanh, int maSanPham, decimal giaBan, bool conBan, bool chiCapNhat)
    {
        AuthorizationGuard.Demand(PermissionCodes.MenuPrice);
        KiemTraChiNhanhDuocSua(maChiNhanh);
        if (maSanPham <= 0) throw new InvalidOperationException(L.T("Chọn sản phẩm cần thiết lập giá."));
        if (giaBan < 0) throw new InvalidOperationException(L.T("Giá bán không được âm."));
        return _repo.LuuGiaAsync(maChiNhanh, maSanPham, giaBan, conBan, chiCapNhat);
    }

    public Task DoiTrangThaiBanAsync(int maChiNhanh, int maSanPham, bool conBanHienTai)
    {
        AuthorizationGuard.Demand(PermissionCodes.MenuPrice);
        KiemTraChiNhanhDuocSua(maChiNhanh);
        return _repo.DoiTrangThaiBanAsync(maChiNhanh, maSanPham, !conBanHienTai);
    }

    private static void KiemTraChiNhanhDuocSua(int maChiNhanh)
    {
        if (maChiNhanh <= 0) throw new InvalidOperationException(L.T("Chọn một chi nhánh cụ thể trước khi lưu giá."));
        if (!UserSession.IsAdmin && maChiNhanh != UserSession.MaChiNhanh)
            throw new InvalidOperationException(L.T("Bạn chỉ được thay đổi giá tại chi nhánh được phân công."));
    }

    private static string BatBuoc(string? giaTri, string thongBao, int doDaiToiDa)
    {
        string v = (giaTri ?? "").Trim();
        if (v.Length == 0) throw new InvalidOperationException(thongBao);
        if (v.Length > doDaiToiDa) throw new InvalidOperationException(L.F("Tối đa {0} ký tự.", doDaiToiDa));
        return v;
    }
}
