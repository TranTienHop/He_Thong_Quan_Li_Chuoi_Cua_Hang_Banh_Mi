using System.Data;
using System.Text.RegularExpressions;
using QuanLyCuaHangBanhMi.Data.Repositories;

namespace QuanLyCuaHangBanhMi.Services
{
    public record ThietBiDto(int? Ma, string MaCode, int MaChiNhanh, string Ten, string Loai,
                             int SoLuong, DateTime? NgayMua, decimal? DonGia, string TinhTrang, string? GhiChu);

    /// <summary>Nghiệp vụ Thiết bị (BLL) trên repository EF Core.</summary>
    public static class ThietBiService
    {
        private static readonly EfThietBiRepository Repo = new();

        // Mã và nhãn hiển thị, khớp với các ràng buộc CHECK của bảng ThietBi
        public static (string Code, string Text)[] Loai => new (string Code, string Text)[]
        {
            ("BepNuong", L.T("Bếp nướng")), ("BaoQuan", L.T("Bảo quản lạnh")), ("PhaChe", L.T("Pha chế")),
            ("QuayThuNgan", L.T("Quầy thu ngân")), ("NoiThat", L.T("Nội thất"))
        };

        public static (string Code, string Text)[] TinhTrang => new (string Code, string Text)[]
        {
            ("DangDung", "Đang dùng"), ("BaoTri", L.T("Bảo trì")), ("HuHong", L.T("Hư hỏng")), ("ThanhLy", L.T("Đã thanh lý"))
        };

        /// <summary>Dựng DataTable (Code, Text) cho ComboBox. tatCa != null thì thêm dòng đầu có Code rỗng.</summary>
        public static DataTable Pairs((string Code, string Text)[] items, string? tatCa = null)
        {
            var dt = new DataTable();
            dt.Columns.Add("Code", typeof(string));
            dt.Columns.Add("Text", typeof(string));
            if (tatCa != null) dt.Rows.Add("", tatCa);
            foreach (var (c, t) in items) dt.Rows.Add(c, t);
            return dt;
        }

        public static string NhanLoai(string code) => Loai.FirstOrDefault(x => x.Code == code).Text ?? code;

        /// <summary>gioiHanCN = null nghĩa là không giới hạn (ADMIN); ngược lại chỉ được thao tác cho chi nhánh đó.</summary>
        private static void KiemTraQuyen(int? gioiHanCN, int chiNhanhPhaiLa)
        {
            if (gioiHanCN != null && gioiHanCN != chiNhanhPhaiLa)
                throw new InvalidOperationException(L.T("Bạn chỉ được quản lý thiết bị của chi nhánh mình."));
        }

        // =====================================================================
        //  TRA CỨU
        // =====================================================================

        /// <summary>maCN = null thì lấy mọi chi nhánh; loai và tinhTrang rỗng nghĩa là không lọc.</summary>
        public static Task<List<ThietBiDong>> TimKiemAsync(int? maCN, string loai, string tinhTrang, string keyword) =>
            Repo.TimKiemAsync(maCN, loai ?? "", tinhTrang ?? "", (keyword ?? "").Trim());

        /// <summary>Mã gợi ý dạng TB-{mã chi nhánh}-{số}: lấy số lớn nhất đang có của chi nhánh rồi cộng 1.</summary>
        public static async Task<string> GoiYMaAsync(int maCN)
        {
            var (maChiNhanh, codes) = await Repo.MaDangCoAsync(maCN);
            if (maChiNhanh == null) return "";
            int max = 0;
            foreach (string c in codes)
            {
                int i = c.LastIndexOf('-');
                if (i >= 0 && int.TryParse(c[(i + 1)..], out int n)) max = Math.Max(max, n);
            }
            return $"TB-{maChiNhanh}-{max + 1:D2}";
        }

        // =====================================================================
        //  THÊM / SỬA
        // =====================================================================

        /// <summary>
        /// Thêm mới (Ma = null) hoặc cập nhật. Khi cập nhật, mã thiết bị và chi nhánh KHÔNG bị đổi.
        /// Trả về mã thiết bị (khóa chính).
        /// </summary>
        public static async Task<int> LuuAsync(ThietBiDto t, int? gioiHanCN)
        {
            string ten = (t.Ten ?? "").Trim();
            if (ten.Length == 0)
                throw new InvalidOperationException(L.T("Tên thiết bị không được để trống."));
            if (ten.Length > 200)
                throw new InvalidOperationException(L.T("Tên thiết bị tối đa 200 ký tự."));
            if (!Loai.Any(x => x.Code == t.Loai))
                throw new InvalidOperationException(L.T("Loại thiết bị không hợp lệ."));
            if (!TinhTrang.Any(x => x.Code == t.TinhTrang))
                throw new InvalidOperationException(L.T("Tình trạng không hợp lệ."));
            if (t.SoLuong <= 0)
                throw new InvalidOperationException(L.T("Số lượng phải lớn hơn 0."));
            if (t.DonGia != null && t.DonGia < 0)
                throw new InvalidOperationException(L.T("Đơn giá mua không được âm."));
            if (t.NgayMua != null && t.NgayMua.Value.Date > DateTime.Today)
                throw new InvalidOperationException(L.T("Ngày mua không được ở tương lai."));
            if (!string.IsNullOrWhiteSpace(t.GhiChu) && t.GhiChu.Trim().Length > 255)
                throw new InvalidOperationException(L.T("Ghi chú tối đa 255 ký tự."));

            string? gc = string.IsNullOrWhiteSpace(t.GhiChu) ? null : t.GhiChu.Trim();
            var nm = t.NgayMua?.Date;

            string ma = (t.MaCode ?? "").Trim().ToUpperInvariant();
            if (t.Ma == null)
            {
                if (!Regex.IsMatch(ma, @"^[A-Z0-9][A-Z0-9\-]{2,19}$"))
                    throw new InvalidOperationException(
                        L.T("Mã thiết bị gồm chữ, số và dấu gạch ngang, dài 3 đến 20 ký tự, không có khoảng trắng (ví dụ TB-CN01-16)."));
                KiemTraQuyen(gioiHanCN, t.MaChiNhanh);
            }
            else
            {
                int cnCu = await Repo.ChiNhanhCuaAsync(t.Ma.Value)
                    ?? throw new InvalidOperationException(L.T("Không tìm thấy thiết bị (có thể đã bị xóa)."));
                KiemTraQuyen(gioiHanCN, cnCu);
            }

            return await Repo.LuuAsync(t.Ma, ma, t.MaChiNhanh, ten, t.Loai, t.SoLuong,
                nm == null ? null : DateOnly.FromDateTime(nm.Value), t.DonGia, t.TinhTrang, gc);
        }
    }
}