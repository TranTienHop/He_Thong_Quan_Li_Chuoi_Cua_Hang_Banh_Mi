using System.Data;
using System.Text.RegularExpressions;
using QuanLyCuaHangBanhMi.Data;
using QuanLyCuaHangBanhMi.Data.Repositories;

namespace QuanLyCuaHangBanhMi.Services
{
    /// <summary>Nghiệp vụ Nhà cung cấp (BLL). CRUD qua EF Core; riêng ô chọn NCC của phiếu nhập vẫn dùng ADO.NET.</summary>
    public static class NccService
    {
        private static readonly EfNccRepository Repo = new();

        /// <summary>Danh sách NCC kèm số phiếu nhập và công nợ còn lại (chỉ tính phiếu đã nhập hàng).</summary>
        public static Task<List<NccDong>> TimKiemAsync(string keyword, bool? hoatDong) =>
            Repo.TimKiemAsync((keyword ?? "").Trim(), hoatDong);

        /// <summary>Dùng cho ComboBox khi lập phiếu nhập (module chứng từ kho, ADO.NET): chỉ NCC còn hợp tác.</summary>
        public static DataTable GetCombo() => Db_QLKho.Query(
            "SELECT MaNCC, TenNCC FROM dbo.NhaCungCap WHERE DangHoatDong = 1 ORDER BY TenNCC");

        /// <summary>
        /// Chuẩn hóa số điện thoại (bỏ khoảng trắng, dấu chấm, gạch ngang).
        /// Trả về null nếu để trống; nếu sai định dạng thì gán thông báo vào <paramref name="loi"/>.
        /// </summary>
        public static string? ChuanHoaSdt(string? s, out string? loi)
        {
            loi = null;
            if (string.IsNullOrWhiteSpace(s)) return null;

            var x = new string(s.Where(c => !char.IsWhiteSpace(c) && c != '.' && c != '-').ToArray());
            if (!Regex.IsMatch(x, @"^\+?\d{8,15}$"))
            {
                loi = L.T("Số điện thoại gồm 8–15 chữ số (có thể bắt đầu bằng +).");
                return null;
            }
            return x;
        }

        /// <summary>Thêm mới (ma = null) hoặc cập nhật. Trả về mã NCC.</summary>
        public static async Task<int> LuuAsync(int? ma, string ten, string? sdt, string? diaChi, bool hoatDong)
        {
            ten = (ten ?? "").Trim();
            if (ten.Length == 0)
                throw new InvalidOperationException(L.T("Tên nhà cung cấp không được để trống."));

            string? sdtChuan = ChuanHoaSdt(sdt, out string? loiSdt);
            if (loiSdt != null) throw new InvalidOperationException(loiSdt);

            string? dc = string.IsNullOrWhiteSpace(diaChi) ? null : diaChi.Trim();

            // Không có ràng buộc UNIQUE ở DB nên kiểm tra trùng tên tại đây
            if (await Repo.TrungTenAsync(ten, ma ?? 0))
                throw new InvalidOperationException(L.F("Đã có nhà cung cấp tên \"{0}\".", ten));

            return await Repo.LuuAsync(ma, ten, sdtChuan, dc, hoatDong);
        }
    }
}
