using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using QuanLyCuaHangBanhMi.Diagnostics;

namespace QuanLyCuaHangBanhMi.UI
{
    /// <summary>
    /// Đổi exception kỹ thuật thành câu tiếng Việt nói rõ chuyện gì xảy ra và nên làm gì
    /// (Norman: thông báo lỗi phải giúp người dùng sửa được). Chi tiết kỹ thuật ghi vào log.
    /// </summary>
    public static class ErrorMessages
    {
        public static string Friendly(Exception ex)
        {
            // Ứng dụng đã tự bọc lỗi bằng câu tiếng Việt cụ thể (kể cả khi bên trong là SqlException) thì dùng câu đó.
            if (ex is InvalidOperationException && ex.InnerException != null && IsVietnamese(ex.Message))
                return ex.Message;

            SqlException? sql = FindSqlException(ex);
            if (sql != null)
                return ForSql(sql, ex);

            // Lỗi nghiệp vụ do chính ứng dụng ném ra (đã viết bằng tiếng Việt) thì giữ nguyên.
            if (ex is InvalidOperationException or ArgumentException or UnauthorizedAccessException
                && IsVietnamese(ex.Message))
                return ex.Message;

            if (ex is System.Drawing.Printing.InvalidPrinterException)
                return L.T("Máy tính chưa cài máy in hoặc máy in đang tắt. Hãy kiểm tra máy in rồi thử lại.");

            if (ex is IOException or UnauthorizedAccessException)
            {
                Log(ex);
                return L.T("Không ghi được file. Có thể file đang mở trong chương trình khác (Excel, trình đọc PDF) ") +
                       L.T("hoặc thư mục không cho phép ghi. Hãy đóng file hoặc chọn thư mục khác.");
            }

            if (IsVietnamese(ex.Message))
                return ex.Message;

            Log(ex);
            return L.T("Đã xảy ra lỗi ngoài dự kiến. Hãy thử lại; nếu vẫn lỗi, báo quản trị viên ") +
                   L.T("(chi tiết kỹ thuật đã được ghi vào nhật ký).");
        }

        public static void Show(IWin32Window? owner, string title, Exception ex)
        {
            MessageBox.Show(owner, Friendly(ex), title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private static string ForSql(SqlException sql, Exception original)
        {
            switch (sql.Number)
            {
                case 547:
                    return L.T("Không thực hiện được vì dữ liệu này đang được dùng ở nơi khác ") +
                           L.T("(ví dụ: đã có hoá đơn, công thức hoặc phiếu kho tham chiếu). ") +
                           L.T("Hãy chuyển sang trạng thái ngừng hoạt động thay vì xoá.");
                case 2627:
                case 2601:
                    return L.T("Đã có bản ghi trùng mã hoặc tên. Hãy dùng giá trị khác.");
                case 8152:
                case 2628:
                    return L.T("Có ô nhập quá dài so với giới hạn cho phép. Hãy rút ngắn nội dung.");
                case 515:
                    return L.T("Còn thiếu thông tin bắt buộc. Hãy điền đủ các ô cần thiết.");
                case 1205:
                    return L.T("Dữ liệu đang được người khác cập nhật cùng lúc. Hãy thử lại sau vài giây.");
                case -2:
                    return L.T("Cơ sở dữ liệu phản hồi quá lâu. Hãy thử lại; nếu lặp lại, báo quản trị viên.");
                case 229:
                case 230:
                    return L.T("Tài khoản kết nối cơ sở dữ liệu không đủ quyền. Hãy báo quản trị viên.");
                case 50:
                    Log(original);
                    return L.T("SQL Server LocalDB chưa khởi động được (thường do nó vừa tự tắt sau một lúc không dùng). ") +
                           L.T("Hãy thử lại sau vài giây.");
                case 4060:
                case 18456:
                case 53:
                case 2:
                case 40:
                case -1:
                case 233:
                case 10060:
                case 10061:
                case 11001:
                    Log(original);
                    return L.T("Không kết nối được cơ sở dữ liệu. Hãy kiểm tra SQL Server đang chạy ") +
                           L.T("và chuỗi kết nối trong appsettings.json.");
            }

            // THROW 50000+ trong stored procedure là thông báo nghiệp vụ đã viết sẵn.
            if (sql.Number >= 50000)
                return sql.Message;

            Log(original);
            return L.T("Cơ sở dữ liệu từ chối thao tác này. Hãy kiểm tra lại dữ liệu nhập; ") +
                   L.T("nếu vẫn lỗi, báo quản trị viên (chi tiết đã ghi vào nhật ký).");
        }

        private static SqlException? FindSqlException(Exception? ex)
        {
            for (; ex != null; ex = ex.InnerException)
                if (ex is SqlException sql) return sql;
            return null;
        }

        private static bool IsVietnamese(string? message) =>
            !string.IsNullOrWhiteSpace(message) && message.Any(c => c > 127);

        private static void Log(Exception ex)
        {
            try { ApplicationLogger.Error("UI", ex); }
            catch { /* ghi log lỗi không được làm hỏng thông báo */ }
        }
    }
}
