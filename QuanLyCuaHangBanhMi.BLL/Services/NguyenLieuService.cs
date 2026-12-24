using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Domain;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Services
{
    /// <summary>Nghiệp vụ Nguyên liệu và Công thức món (BLL) trên repository EF Core.</summary>
    public static class NguyenLieuService
    {
        private static readonly EfNguyenLieuRepository Repo = new();

        // =====================================================================
        //  DANH MỤC NGUYÊN LIỆU
        // =====================================================================

        /// <summary>
        /// Danh sách nguyên liệu kèm tồn tại chi nhánh đang đăng nhập, tổng tồn mọi chi nhánh
        /// và số món đang dùng nguyên liệu này trong công thức.
        /// </summary>
        public static Task<List<NguyenLieuDong>> TimKiemAsync(string keyword, bool? hoatDong, int maChiNhanh) =>
            Repo.TimKiemAsync((keyword ?? "").Trim(), hoatDong, maChiNhanh);

        public static Task<List<LuaChon>> DonViAsync() => Repo.DonViAsync();

        /// <summary>Nguyên liệu đang dùng (kèm đơn vị) cho ComboBox thêm dòng công thức.</summary>
        public static Task<List<NguyenLieuLuaChon>> NguyenLieuDangDungAsync() => Repo.DangDungAsync();

        /// <summary>Số món ĐANG BÁN có nguyên liệu này trong công thức.</summary>
        public static Task<int> DemMonDangBanAsync(int ma) => Repo.DemMonDangBanAsync(ma);

        /// <summary>Các món dùng nguyên liệu này, kèm định lượng.</summary>
        public static Task<List<MonDungDong>> MonDungAsync(int ma) => Repo.MonDungAsync(ma);

        /// <summary>Thêm mới (ma = null) hoặc cập nhật. Trả về mã nguyên liệu.</summary>
        public static async Task<int> LuuAsync(int? ma, string ten, int maDonVi, decimal tonToiThieu, bool hoatDong)
        {
            ten = (ten ?? "").Trim();
            if (ten.Length == 0)
                throw new InvalidOperationException(L.T("Tên nguyên liệu không được để trống."));
            if (ten.Length > 200)
                throw new InvalidOperationException(L.T("Tên nguyên liệu tối đa 200 ký tự."));
            if (tonToiThieu < 0)
                throw new InvalidOperationException(L.T("Tồn tối thiểu phải lớn hơn hoặc bằng 0."));
            if (await Repo.TrungTenAsync(ten, ma ?? 0))
                throw new InvalidOperationException(L.F("Đã có nguyên liệu tên \"{0}\".", ten));

            return await Repo.LuuAsync(ma, ten, maDonVi, tonToiThieu, hoatDong);
        }

        // =====================================================================
        //  CÔNG THỨC MÓN
        // =====================================================================

        /// <summary>Các món thành phẩm đang bán, kèm số nguyên liệu trong công thức.</summary>
        public static Task<List<MonCongThucDong>> MonThanhPhamAsync(string keyword) =>
            Repo.MonThanhPhamAsync((keyword ?? "").Trim());

        public static Task<List<CongThucDong>> CongThucAsync(int maSanPham) => Repo.CongThucAsync(maSanPham);

        /// <summary>Nhóm của món (bánh mì / bánh ngọt / đồ uống), quyết định nguyên liệu nào được dùng.</summary>
        public static async Task<LoaiMonCongThuc> LoaiMonAsync(int maSanPham)
        {
            var (ten, danhMuc) = await Repo.TenMonAsync(maSanPham);
            return RangBuocCongThuc.LoaiMonCua(ten, danhMuc);
        }

        /// <summary>Tồn hiện tại theo mã nguyên liệu tại một chi nhánh.</summary>
        public static Task<Dictionary<int, decimal>> TonTheoChiNhanhAsync(int maChiNhanh) =>
            Repo.TonTheoChiNhanhAsync(maChiNhanh);

        /// <summary>Ghi lại toàn bộ công thức của một món trong một lần SaveChanges.</summary>
        public static async Task LuuCongThucAsync(int maSanPham, IEnumerable<(int MaNguyenLieu, decimal SoLuong)> dong)
        {
            var list = dong.ToList();
            if (list.GroupBy(x => x.MaNguyenLieu).Any(g => g.Count() > 1))
                throw new InvalidOperationException(L.T("Một nguyên liệu chỉ được xuất hiện một lần trong công thức."));
            if (list.Any(x => x.SoLuong <= 0))
<<<<<<< HEAD
                throw new InvalidOperationException(L.T("Định lượng phải lớn hơn 0."));
            return Repo.LuuCongThucAsync(maSanPham, list);
=======
                throw new InvalidOperationException("Định lượng phải lớn hơn 0.");

            // Kiểm tra ở service để cả màn hình Thực đơn lẫn màn hình Kho đều bị ràng buộc như nhau.
            List<string> ten = await Repo.TenNguyenLieuAsync(list.Select(x => x.MaNguyenLieu).ToList());
            string? loi = RangBuocCongThuc.KiemTra(await LoaiMonAsync(maSanPham), ten);
            if (loi != null) throw new InvalidOperationException(loi + " Hãy bỏ các nguyên liệu này rồi lưu lại.");

            await Repo.LuuCongThucAsync(maSanPham, list);
>>>>>>> UpdateMenuCongThuc
        }
    }
}
