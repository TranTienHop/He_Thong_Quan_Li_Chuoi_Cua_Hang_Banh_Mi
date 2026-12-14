using System;
using System.Drawing;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.UI;

namespace QuanLyCuaHangBanhMi.Forms
{
    /// <summary>
    /// UC-24 Hồ sơ cá nhân: người đang đăng nhập xem thông tin tài khoản và tự sửa họ tên, số điện thoại, email.
    /// Kiểm tra từng ô bằng ErrorProvider khi rời ô và trước khi lưu; service kiểm tra lại lần nữa.
    /// </summary>
    public sealed class FormHoSoCaNhan : Form
    {
        private readonly HoSoCaNhanService _service = HoSoCaNhanService.TaoMacDinh();
        private readonly BoKiemTraNhap _kiemTra;

        private readonly TextBox txtTenDangNhap = ChiDoc();
        private readonly TextBox txtMaNhanVien = ChiDoc();
        private readonly TextBox txtVaiTro = ChiDoc();
        private readonly TextBox txtChiNhanh = ChiDoc();
        private readonly TextBox txtHoTen = new() { Dock = DockStyle.Fill, MaxLength = 150 };
        private readonly TextBox txtSoDienThoai = new() { Dock = DockStyle.Fill, MaxLength = 20, PlaceholderText = L.T("Ví dụ: 0901 234 567") };
        private readonly TextBox txtEmail = new() { Dock = DockStyle.Fill, MaxLength = 150, PlaceholderText = "ten@gmail.com" };
        private readonly Button btnLuu = new();
        private readonly Button btnDong = new();
        private readonly Label lblTrangThai = new() { Dock = DockStyle.Fill, ForeColor = AppTheme.TextMuted, TextAlign = ContentAlignment.MiddleLeft };

        /// <summary>true nếu người dùng đã lưu thay đổi (màn hình chính cập nhật lại tên hiển thị).</summary>
        public bool DaLuu { get; private set; }

        public FormHoSoCaNhan()
        {
            Load += (_, _) => Localization.UiTranslator.Apply(this); // dịch giao diện theo ngôn ngữ đang chọn
            Text = L.T("Hồ sơ cá nhân");
            ClientSize = new Size(560, 470);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = AppTheme.Body;
            BackColor = AppTheme.Surface;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoValidate = AutoValidate.EnableAllowFocusChange; // báo lỗi khi rời ô nhưng không giữ chặt con trỏ
            AppTheme.ApplyAppIcon(this);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(22, 18, 34, 14) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(layout);

            var tieuDe = new Label { Text = L.T("Thông tin tài khoản"), Font = AppTheme.Subtitle, ForeColor = AppTheme.PrimaryDarker, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            layout.Controls.Add(tieuDe, 0, 0);
            layout.SetColumnSpan(tieuDe, 2);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            int r = 1;
            Dong(layout, r++, L.T("Tên đăng nhập"), txtTenDangNhap);
            Dong(layout, r++, L.T("Mã nhân viên"), txtMaNhanVien);
            Dong(layout, r++, L.T("Vai trò"), txtVaiTro);
            Dong(layout, r++, L.T("Chi nhánh"), txtChiNhanh);
            Dong(layout, r++, L.T("Họ tên *"), txtHoTen);
            Dong(layout, r++, L.T("Số điện thoại"), txtSoDienThoai);
            Dong(layout, r++, "Email", txtEmail);

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            layout.Controls.Add(lblTrangThai, 0, r);
            layout.SetColumnSpan(lblTrangThai, 2);
            r++;

            AppTheme.ToolbarButton(btnLuu, L.T("Lưu (Ctrl+S)"), AppTheme.ButtonKind.Primary, 130);
            AppTheme.ToolbarButton(btnDong, L.T("Đóng"), AppTheme.ButtonKind.Secondary, 100);
            btnDong.CausesValidation = false; // đóng form không bị chặn bởi ô đang sai
            btnDong.DialogResult = DialogResult.Cancel;
            var nut = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            nut.Controls.Add(btnLuu);
            nut.Controls.Add(btnDong);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            layout.Controls.Add(nut, 0, r);
            layout.SetColumnSpan(nut, 2);
            CancelButton = btnDong;

            _kiemTra = new BoKiemTraNhap(this)
                .Them(txtHoTen, () => KiemTraDuLieu.HoTen(txtHoTen.Text))
                .Them(txtSoDienThoai, () => KiemTraDuLieu.SoDienThoai(txtSoDienThoai.Text, batBuoc: false))
                .Them(txtEmail, () => KiemTraDuLieu.Email(txtEmail.Text));

            btnLuu.Click += async (_, _) => await LuuAsync();
            KeyPreview = true;
            KeyDown += async (_, e) =>
            {
                if (e.Control && e.KeyCode == Keys.S) { e.SuppressKeyPress = true; await LuuAsync(); }
            };
            Load += async (_, _) => await NapAsync();
            FormClosed += (_, _) => _kiemTra.Dispose();
        }

        private async System.Threading.Tasks.Task NapAsync()
        {
            try
            {
                HoSoCaNhan hs = await _service.LayAsync();
                txtTenDangNhap.Text = hs.TenDangNhap;
                txtMaNhanVien.Text = hs.MaCodeNhanVien + (string.IsNullOrWhiteSpace(hs.ChucVu) ? "" : " · " + hs.ChucVu);
                txtVaiTro.Text = hs.TenVaiTro;
                txtChiNhanh.Text = hs.TenChiNhanh;
                txtHoTen.Text = hs.HoTen;
                txtSoDienThoai.Text = hs.SoDienThoai ?? "";
                txtEmail.Text = hs.Email ?? "";
                lblTrangThai.Text = L.T("Mã nhân viên, vai trò và chi nhánh do quản trị viên thay đổi.");
                txtHoTen.Focus();
                txtHoTen.SelectAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ErrorMessages.Friendly(ex), L.T("Không tải được hồ sơ"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
            }
        }

        private async System.Threading.Tasks.Task LuuAsync()
        {
            if (!_kiemTra.HopLe())
            {
                lblTrangThai.ForeColor = AppTheme.Danger;
                lblTrangThai.Text = L.T("Còn ô nhập chưa hợp lệ — rê chuột vào biểu tượng cảnh báo để xem chi tiết.");
                return;
            }

            btnLuu.Enabled = false;
            try
            {
                await _service.LuuAsync(txtHoTen.Text, txtSoDienThoai.Text, txtEmail.Text);
                DaLuu = true;
                lblTrangThai.ForeColor = AppTheme.Success;
                lblTrangThai.Text = L.F("Đã lưu lúc {0:HH:mm:ss}.", DateTime.Now);
            }
            catch (Exception ex)
            {
                lblTrangThai.ForeColor = AppTheme.Danger;
                lblTrangThai.Text = ErrorMessages.Friendly(ex);
            }
            finally
            {
                btnLuu.Enabled = true;
            }
        }

        private static TextBox ChiDoc() => new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            TabStop = false,
            BackColor = AppTheme.Background,
            BorderStyle = BorderStyle.FixedSingle
        };

        private static void Dong(TableLayoutPanel layout, int hang, string nhan, Control o)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.Controls.Add(new Label { Text = nhan, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, hang);
            o.Margin = new Padding(3, 7, 3, 7);
            layout.Controls.Add(o, 1, hang);
        }
    }
}
