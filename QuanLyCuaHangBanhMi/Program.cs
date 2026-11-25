using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data;
using QuanLyCuaHangBanhMi.Diagnostics;
using QuanLyCuaHangBanhMi.Forms;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            CaiDatXuLyLoiToanCuc();

            try
            {
                DatabaseHelper.ConfigureConnectionString(DatabaseConfiguration.LoadConnectionString());
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể đọc cấu hình kết nối cơ sở dữ liệu.\n\nChi tiết: " + ex.Message,
                    "Lỗi cấu hình",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }
            // EF Core Migrations chạy NỀN (khởi động LocalDB, tạo/cập nhật database) song song với màn hình đăng nhập;
            // nút Đăng nhập sẽ đợi việc này xong (xem KhoiDongCsdl / ChoCsdlAuthService).
            KhoiDongCsdl.BatDau();

            var services = ApplicationServices.CreateDefault();

            // Đăng nhập → FormMain. BÁN HÀNG mở FormOrder. Đăng xuất → login.
            while (true)
            {
                using var loginForm = new FormLogin(services.AuthService);
                if (loginForm.ShowDialog() != DialogResult.OK)
                {
                    UserSession.Clear();
                    break;
                }

                using var mainForm = new FormMain();
                Application.Run(mainForm);
                if (!mainForm.IsLoggedOut) break;

                UserSession.Clear();
            }

            // Thoát ngay ở màn hình đăng nhập trên máy mới: đợi việc tạo database / nạp dữ liệu mẫu chạy xong
            // để không để lại database dở dang (bước nạp dữ liệu mẫu không nằm trong transaction).
            KhoiDongCsdl.DoiTruocKhiThoat();
        }

        /// <summary>
        /// Xử lý lỗi toàn cục (QA-6): lỗi chưa bắt ở bất kỳ đâu — kể cả trong các handler <c>async void</c>
        /// của Form — được ghi log và báo bằng hộp thoại dễ hiểu, ứng dụng tiếp tục chạy thay vì tắt đột ngột.
        /// </summary>
        private static void CaiDatXuLyLoiToanCuc()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            // Lỗi trên luồng giao diện (sự kiện, async void tiếp tục trên UI thread).
            Application.ThreadException += (_, e) => BaoLoi("Lỗi chưa xử lý trên giao diện", e.Exception, coTheTiepTuc: true);

            // Lỗi trên luồng nền: CLR sẽ dừng tiến trình sau sự kiện này, chỉ kịp ghi log và báo.
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                    BaoLoi("Lỗi nghiêm trọng trên luồng nền", ex, coTheTiepTuc: false);
            };

            // Task bị lỗi nhưng không ai await: ghi log, đánh dấu đã xử lý để không làm sập ứng dụng.
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                ApplicationLogger.Error("Task lỗi không được theo dõi", e.Exception);
                e.SetObserved();
            };
        }

        private static int _dangBaoLoi;

        private static void BaoLoi(string ngucanh, Exception ex, bool coTheTiepTuc)
        {
            ApplicationLogger.Error(ngucanh, ex);
            // Tránh mở chồng nhiều hộp thoại khi một lỗi lặp lại liên tục (ví dụ trong sự kiện vẽ).
            if (Interlocked.Exchange(ref _dangBaoLoi, 1) == 1) return;
            try
            {
                MessageBox.Show(
                    QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex) +
                    (coTheTiepTuc
                        ? "\n\nThao tác vừa rồi chưa hoàn tất. Bạn có thể tiếp tục làm việc; chi tiết đã được ghi vào nhật ký lỗi."
                        : "\n\nỨng dụng sẽ đóng. Chi tiết đã được ghi vào nhật ký lỗi."),
                    coTheTiepTuc ? "Có lỗi xảy ra" : "Lỗi nghiêm trọng",
                    MessageBoxButtons.OK,
                    coTheTiepTuc ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
            }
            finally
            {
                Interlocked.Exchange(ref _dangBaoLoi, 0);
            }
        }
    }
}
