using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.UI_QLKho
{
    /// <summary>
    /// Lớp chuyển đổi (anti-corruption) giữa module Kho và phiên đăng nhập chung <see cref="UserSession"/>.
    /// Không còn tự rơi về "nhân viên 1 / chi nhánh 1" khi chưa đăng nhập: phiếu kho phải ghi đúng người lập.
    /// </summary>
    public static class Session
    {
        public static int MaNhanVien => UserSession.EmployeeID > 0
            ? UserSession.EmployeeID
            : throw ChuaDangNhap();

        public static int MaChiNhanh => UserSession.MaChiNhanh > 0
            ? UserSession.MaChiNhanh
            : throw ChuaDangNhap();

        public static string TenNhanVien => !string.IsNullOrWhiteSpace(UserSession.FullName)
            ? UserSession.FullName
            : UserSession.Username;

        public static bool LaQuanLy => UserSession.IsManagerOrAdmin;   // duyệt hủy, hoàn thành kiểm kho
        public static bool LaAdmin => UserSession.IsAdmin;             // đổi chi nhánh

        private static InvalidOperationException ChuaDangNhap() =>
            new(L.T("Phiên đăng nhập chưa có nhân viên / chi nhánh hợp lệ. Hãy đăng nhập lại trước khi thao tác kho."));
    }
}
