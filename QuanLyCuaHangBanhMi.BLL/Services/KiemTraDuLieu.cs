using System;
using System.Linq;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace QuanLyCuaHangBanhMi.Services
{
    /// <summary>
    /// Luật kiểm tra dữ liệu nhập dùng chung cho giao diện (ErrorProvider) và service (trước khi lưu).
    /// Mỗi hàm trả về thông báo lỗi tiếng Việt, hoặc null nếu hợp lệ.
    /// </summary>
    public static partial class KiemTraDuLieu
    {
        public static string? BatBuoc(string? giaTri, string tenTruong, int toiDa)
        {
            string s = (giaTri ?? "").Trim();
            if (s.Length == 0) return L.F("Nhập {0}.", tenTruong);
            if (s.Length > toiDa) return L.F("{0} tối đa {1} ký tự.", Viet(tenTruong), toiDa);
            return null;
        }

        public static string? KhongBatBuoc(string? giaTri, string tenTruong, int toiDa)
            => (giaTri ?? "").Trim().Length > toiDa ? L.F("{0} tối đa {1} ký tự.", Viet(tenTruong), toiDa) : null;

        /// <summary>Họ tên người: 2–150 ký tự, chỉ chữ cái (có dấu), khoảng trắng, dấu nháy, gạch nối, dấu chấm.</summary>
        public static string? HoTen(string? giaTri)
        {
            string s = (giaTri ?? "").Trim();
            if (s.Length == 0) return L.T("Nhập họ tên.");
            if (s.Length < 2 || s.Length > 150) return L.T("Họ tên phải từ 2 đến 150 ký tự.");
            if (!HoTenRegex().IsMatch(s)) return L.T("Họ tên chỉ gồm chữ cái và khoảng trắng.");
            return null;
        }

        /// <summary>Chỉ giữ chữ số (bỏ khoảng trắng, dấu chấm, gạch).</summary>
        public static string ChuanHoaSoDienThoai(string? giaTri) => new((giaTri ?? "").Where(char.IsDigit).ToArray());

        /// <summary>Số điện thoại Việt Nam: 9–11 chữ số, bắt đầu bằng 0.</summary>
        public static string? SoDienThoai(string? giaTri, bool batBuoc)
        {
            if (string.IsNullOrWhiteSpace(giaTri)) return batBuoc ? L.T("Nhập số điện thoại.") : null;
            if ((giaTri ?? "").Any(c => !char.IsDigit(c) && c is not (' ' or '.' or '-')))
                return L.T("Số điện thoại chỉ gồm chữ số (có thể có khoảng trắng, dấu chấm, gạch).");
            string so = ChuanHoaSoDienThoai(giaTri);
            if (so.Length is < 9 or > 11) return L.T("Số điện thoại phải có 9–11 chữ số.");
            if (so[0] != '0') return L.T("Số điện thoại phải bắt đầu bằng số 0.");
            return null;
        }

        public static string? Email(string? giaTri, int toiDa = 150)
        {
            string s = (giaTri ?? "").Trim();
            if (s.Length == 0) return null;
            if (s.Length > toiDa) return L.F("Email tối đa {0} ký tự.", toiDa);
            return MailAddress.TryCreate(s, out MailAddress? mail) && mail.Address == s && s.Contains('.', StringComparison.Ordinal)
                ? null
                : L.T("Email không đúng định dạng (ví dụ ten@gmail.com).");
        }

        /// <summary>Mã viết tắt: chữ không dấu, số, gạch ngang, gạch dưới.</summary>
        public static string? Ma(string? giaTri, string tenTruong, int toiThieu, int toiDa)
        {
            string s = (giaTri ?? "").Trim();
            if (s.Length == 0) return L.F("Nhập {0}.", tenTruong);
            if (s.Length < toiThieu || s.Length > toiDa) return L.F("{0} phải từ {1} đến {2} ký tự.", Viet(tenTruong), toiThieu, toiDa);
            if (!MaRegex().IsMatch(s)) return L.F("{0} chỉ gồm chữ không dấu, số, '-' và '_'.", Viet(tenTruong));
            return null;
        }

        /// <summary>Tên đăng nhập: 3–50 ký tự, không khoảng trắng.</summary>
        public static string? TenDangNhap(string? giaTri)
        {
            string s = (giaTri ?? "").Trim();
            if (s.Length is < 3 or > 50) return L.T("Tên đăng nhập phải từ 3 đến 50 ký tự.");
            if (s.Any(char.IsWhiteSpace)) return L.T("Tên đăng nhập không được chứa khoảng trắng.");
            return null;
        }

        /// <summary>Mật khẩu 6–128 ký tự (BR-17).</summary>
        public static string? MatKhau(string? giaTri)
        {
            if (string.IsNullOrWhiteSpace(giaTri) || giaTri.Length < 6) return L.T("Mật khẩu phải có ít nhất 6 ký tự.");
            if (giaTri.Length > 128) return L.T("Mật khẩu không được vượt quá 128 ký tự.");
            return null;
        }

        private static string Viet(string s) => s.Length == 0 ? s : char.ToUpper(s[0]) + s[1..];

        [GeneratedRegex(@"^[\p{L}][\p{L}\s.'-]*$")]
        private static partial Regex HoTenRegex();

        [GeneratedRegex(@"^[A-Za-z0-9_-]+$")]
        private static partial Regex MaRegex();
    }
}
