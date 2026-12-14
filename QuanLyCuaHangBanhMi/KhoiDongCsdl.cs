using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services.Abstractions;

namespace QuanLyCuaHangBanhMi
{
    /// <summary>
    /// Chuẩn bị cơ sở dữ liệu (khởi động LocalDB, áp migration còn thiếu) chạy NỀN ngay khi mở ứng dụng,
    /// song song với lúc người dùng gõ tên đăng nhập / mật khẩu — thay vì bắt chờ trước khi thấy màn hình đăng nhập.
    /// Chỉ khi bấm "Đăng nhập" mà việc chuẩn bị chưa xong mới hiện thông báo chờ.
    /// </summary>
    internal static class KhoiDongCsdl
    {
        private static Task? _chuanBi;

        public static void BatDau() => _chuanBi ??= Task.Run(DatabaseMigrator.CapNhatAsync);

        /// <summary>Đợi việc chuẩn bị xong (hiện thông báo nếu phải chờ quá 0,3 s); ném lỗi dễ hiểu nếu thất bại.</summary>
        public static void ChoXong()
        {
            BatDau();
            Task chuanBi = _chuanBi!;
            if (!chuanBi.Wait(300))
            {
                using var thongBao = TaoThongBao();
                thongBao.Show();
                while (!chuanBi.IsCompleted)
                {
                    Application.DoEvents();
                    chuanBi.Wait(30);
                }
            }

            if (chuanBi.IsFaulted)
            {
                // Bỏ kết quả lỗi để lần bấm "Đăng nhập" kế tiếp chạy lại từ đầu, không cần mở lại ứng dụng.
                Interlocked.CompareExchange(ref _chuanBi, null, chuanBi);
                Exception goc = chuanBi.Exception!.GetBaseException();
                Diagnostics.ApplicationLogger.Error("Chuẩn bị cơ sở dữ liệu thất bại", goc);
                throw new InvalidOperationException(
                    L.T("Chưa kết nối được cơ sở dữ liệu (SQL Server LocalDB chưa khởi động xong hoặc chuỗi kết nối ") +
                    L.T("trong appsettings.json chưa đúng). Hãy bấm Đăng nhập lại sau vài giây."),
                    goc);
            }
        }

        /// <summary>Lúc thoát ứng dụng: nếu việc chuẩn bị còn chạy thì đợi xong (không báo lỗi — lỗi đã được ghi log).</summary>
        public static void DoiTruocKhiThoat()
        {
            if (_chuanBi == null || _chuanBi.IsCompleted) return;
            try { ChoXong(); }
            catch (InvalidOperationException) { /* ChoXong đã ghi log */ }
        }

        private static Form TaoThongBao()
        {
            var form = new Form
            {
                Text = L.T("Bánh Mì Ngon"),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterScreen,
                ControlBox = false,
                ShowInTaskbar = false,
                TopMost = true,
                ClientSize = new System.Drawing.Size(400, 90),
                BackColor = UI.AppTheme.Surface
            };
            form.Controls.Add(new Label
            {
                // SQL Server LocalDB tự tắt sau vài phút không dùng; lần mở kế tiếp phải khởi động lại vài giây.
                // Máy mới chưa có database thì lần đầu còn phải tạo bảng và nạp dữ liệu mẫu.
                Text = L.T("Đang chuẩn bị cơ sở dữ liệu…\nLần đầu trên máy mới có thể mất khoảng một phút."),
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
                Font = UI.AppTheme.Body
            });
            return form;
        }
    }

    /// <summary>Bọc dịch vụ đăng nhập: đợi cơ sở dữ liệu sẵn sàng rồi mới kiểm tra tài khoản.</summary>
    internal sealed class ChoCsdlAuthService : IAuthService
    {
        private readonly IAuthService _inner;

        public ChoCsdlAuthService(IAuthService inner) => _inner = inner ?? throw new ArgumentNullException(nameof(inner));

        public LoginStatus TryLogin(string username, string password, out LoginResult? result)
        {
            KhoiDongCsdl.ChoXong();
            return _inner.TryLogin(username, password, out result);
        }

        public void ApplySession(LoginResult user) => _inner.ApplySession(user);

        public bool TestConnection(out string error)
        {
            KhoiDongCsdl.ChoXong();
            return _inner.TestConnection(out error);
        }
    }
}
