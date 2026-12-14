using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Controls;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.Services.Abstractions;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class FormLogin : Form
    {
        private readonly IAuthService _authService;
        private static string _rememberedUsername = string.Empty;
        private TableLayoutPanel quickLogin = null!;
        private LinkLabel lnkNgonNgu = null!;

        private const string MatKhauMau = "123456";

        /// <summary>Cột 1: admin. Cột 2: quản lý 3 chi nhánh. Cột 3: một nhân viên mỗi chi nhánh.</summary>
        private static (string User, string Label, int Col, int Row, int RowSpan)[] TaiKhoanNhanh => new (string User, string Label, int Col, int Row, int RowSpan)[]
        {
            ("admin", "Admin", 0, 0, 3),
            ("ql_q1", L.T("QL Quận 1"), 1, 0, 1),
            ("ql_thuduc", L.T("QL Thủ Đức"), 1, 1, 1),
            ("ql_govap", L.T("QL Gò Vấp"), 1, 2, 1),
            ("nv1_q1", L.T("NV Quận 1"), 2, 0, 1),
            ("nv1_td", L.T("NV Thủ Đức"), 2, 1, 1),
            ("nv1_gv", L.T("NV Gò Vấp"), 2, 2, 1),
        };

        // Giữ constructor không tham số để Visual Studio Designer vẫn mở được form.
        public FormLogin() : this(new AuthServiceImpl())
        {
        }

        public FormLogin(IAuthService authService)
        {
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            InitializeComponent();
            Localization.UiTranslator.Apply(this); // dịch giao diện theo ngôn ngữ đang chọn
            AcceptButton = btnLogin;
            DoubleBuffered = true;

            if (!DesignTimeHelper.IsDesignTime(this))
            {
                LoadAssets();
                loginContentPanel.Resize += (_, _) => ApplyResponsiveLoginLayout();
                ApplyResponsiveLoginLayout();
            }
            SetupEventHandlers();
            txtUsername.InputText = _rememberedUsername;
            if (!DesignTimeHelper.IsDesignTime(this))
            {
                // Nút đăng nhập nhanh và nút ngôn ngữ được tạo sau lần dàn trang đầu tiên:
                // dàn lại ngay và khi form hiện ra, để form mở lại (đổi ngôn ngữ) không bị lệch.
                ApplyResponsiveLoginLayout();
                Shown += (_, _) => ApplyResponsiveLoginLayout();
            }
        }

        private void LoadAssets()
        {
            string iconDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons");
            string imageDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Images");

            TrySetImage(Path.Combine(imageDir, "poster.png"), photo =>
            {
                using (photo)
                    picPoster.Image = UI.LotusArt.ComposePoster(photo, UI.AppTheme.BrandName,
                        L.T("Hệ thống quản lý bán hàng\nvà điều hành cửa hàng bánh mì"), showBrand: false);
            });
            TrySetImage(Path.Combine(iconDir, "icon_user_clean.png"), image => txtUsername.LeftIcon = image);
            TrySetImage(Path.Combine(iconDir, "icon_lock_clean.png"), image => txtPassword.LeftIcon = image);
            TrySetImage(Path.Combine(iconDir, "icon_login_clean.png"), image => btnLogin.ButtonIcon = image);
            TrySetImage(Path.Combine(iconDir, "icon_info_clean.png"), image => picInfoIcon.Image = image);

            string eyeOpen = Path.Combine(iconDir, "icon_eye_clean.png");
            string eyeSlash = Path.Combine(iconDir, "icon_eyeslash_clean.png");
            if (File.Exists(eyeOpen) && File.Exists(eyeSlash))
                txtPassword.SetEyeIcons(Image.FromFile(eyeOpen), Image.FromFile(eyeSlash));

            UI.AppTheme.ApplyAppIcon(this);
        }

        private static void TrySetImage(string path, Action<Image> setter)
        {
            if (!File.Exists(path)) return;
            try { setter(Image.FromFile(path)); }
            catch { }
        }

        private void SetupEventHandlers()
        {
            // Vai trò lấy từ tài khoản, người dùng không phải tự chọn (Krug: đừng bắt người dùng nghĩ).
            // "Quên mật khẩu" không còn là link dẫn vào ngõ cụt: thông tin hiển thị sẵn ở lblInfo.
            divider.Visible = false;
            btnRoleAdmin.Visible = false;
            btnRoleManager.Visible = false;
            btnRoleStaff.Visible = false;
            lnkForgotPassword.Visible = false;
            // Tên tiệm/logo đã nằm trong poster hoa sen; bỏ nhãn trùng lặp và icon màu nâu cũ.
            lblBrand.Visible = false;
            lblBrandSub.Visible = false;
            picInfoIcon.Visible = false;
            btnLogin.Click += btnLogin_Click;
            TaoNutDangNhapNhanh();
            TaoNutNgonNgu();
        }

        private void TaoNutDangNhapNhanh()
        {
            quickLogin = new TableLayoutPanel
            {
                Name = "quickLogin",
                ColumnCount = 3,
                RowCount = 3,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            for (int i = 0; i < 3; i++)
            {
                quickLogin.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
                quickLogin.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
            }

            foreach (var (user, label, col, row, span) in TaiKhoanNhanh)
            {
                bool laAdmin = user == "admin";
                var nut = new Controls.ModernButton
                {
                    Name = "btnQuick_" + user,
                    Text = label,
                    Tag = user,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(3),
                    Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
                    BorderRadius = 6,
                    BorderWidth = laAdmin ? 0 : 1,
                    ForeColor = laAdmin ? Color.White : UI.AppTheme.PrimaryDarker,
                    NormalColor = laAdmin ? UI.AppTheme.Primary : Color.White,
                    HoverColor = laAdmin ? UI.AppTheme.PrimaryDark : UI.AppTheme.PrimaryLight,
                    PressedColor = laAdmin ? UI.AppTheme.PrimaryDarker : UI.AppTheme.PrimarySelect,
                    BorderColor = laAdmin ? Color.Transparent : UI.AppTheme.PrimarySoft,
                    Cursor = Cursors.Hand
                };
                nut.Click += (_, _) => DangNhapNhanh(user);
                quickLogin.Controls.Add(nut, col, row);
                if (span > 1)
                    quickLogin.SetRowSpan(nut, span);
            }

            loginContentPanel.Controls.Add(quickLogin);
        }

        /// <summary>Liên kết đổi ngôn ngữ ở góc phải trên của khung đăng nhập.</summary>
        private void TaoNutNgonNgu()
        {
            lnkNgonNgu = new LinkLabel
            {
                Name = "lnkNgonNgu",
                Text = L.IsVietnamese ? "🌐 English" : "🌐 Tiếng Việt",
                AutoSize = true,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 10F),
                LinkBehavior = LinkBehavior.HoverUnderline,
                LinkColor = UI.AppTheme.Primary,
                ActiveLinkColor = UI.AppTheme.PrimaryDark,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            lnkNgonNgu.LinkClicked += (_, _) =>
            {
                L.SetLanguage(L.IsVietnamese ? L.English : L.Vietnamese);
                _rememberedUsername = txtUsername.InputText;
                DialogResult = DialogResult.Retry;   // Program mở lại màn hình đăng nhập bằng ngôn ngữ mới
                Close();
            };
            loginContentPanel.Controls.Add(lnkNgonNgu);
            lnkNgonNgu.BringToFront();
            DatViTriNutNgonNgu();
        }

        private void DatViTriNutNgonNgu()
        {
            if (lnkNgonNgu == null) return;
            lnkNgonNgu.Left = Math.Max(8, loginContentPanel.ClientSize.Width - lnkNgonNgu.PreferredWidth - 16);
            lnkNgonNgu.Top = 12;
        }

        private void ApplyResponsiveLoginLayout()
        {
            DatViTriNutNgonNgu();
            int panelWidth = loginContentPanel.ClientSize.Width;
            if (panelWidth <= 0)
                return;

            const int quickHeight = 132;
            const int inputHeight = 48;
            const int gap = 18;
            int blockHeight = 40 + 8 + 28 + gap + inputHeight + gap + inputHeight + gap
                + 26 + gap + 46 + gap + quickHeight + 12 + 36;
            int y = Math.Max(20, (loginContentPanel.ClientSize.Height - blockHeight) / 2);

            int fieldWidth = Math.Min(390, Math.Max(300, panelWidth - 64));
            int fieldLeft = Math.Max(32, (panelWidth - fieldWidth) / 2);
            int titleWidth = Math.Min(440, Math.Max(300, panelWidth - 48));
            int titleLeft = Math.Max(24, (panelWidth - titleWidth) / 2);

            lblTitle.SetBounds(titleLeft, y, titleWidth, 40);
            y += 40 + 6;
            lblSubtitle.SetBounds(titleLeft, y, titleWidth, 28);
            y += 28 + gap;
            txtUsername.SetBounds(fieldLeft, y, fieldWidth, inputHeight);
            y += inputHeight + gap;
            txtPassword.SetBounds(fieldLeft, y, fieldWidth, inputHeight);
            y += inputHeight + gap;
            chkRemember.SetBounds(fieldLeft, y, 190, 26);
            lnkForgotPassword.Left = fieldLeft + fieldWidth - lnkForgotPassword.Width;
            lnkForgotPassword.Top = y;
            y += 26 + gap;
            btnLogin.SetBounds(fieldLeft, y, fieldWidth, 46);
            y += 46 + gap;
            if (quickLogin != null)
                quickLogin.SetBounds(fieldLeft, y, fieldWidth, quickHeight);
            y += quickHeight + 12;
            // Đo chiều cao thật của dòng thông tin (chữ dài hơn hoặc màn hình phóng to thì xuống 2 dòng).
            int infoHeight = Math.Max(36, TextRenderer.MeasureText(lblInfo.Text, lblInfo.Font,
                new Size(fieldWidth, int.MaxValue), TextFormatFlags.WordBreak).Height + 6);
            lblInfo.SetBounds(fieldLeft, y, fieldWidth, infoHeight);
            lblInfo.TextAlign = ContentAlignment.MiddleCenter;
        }

        private void DangNhapNhanh(string username)
        {
            txtUsername.InputText = username;
            txtPassword.InputText = MatKhauMau;
            btnLogin_Click(btnLogin, EventArgs.Empty);
        }

        private void btnLogin_Click(object? sender, EventArgs e)
        {
            string username = txtUsername.InputText.Trim();
            string password = txtPassword.InputText;

            if (string.IsNullOrWhiteSpace(username))
            {
                ShowWarning(L.T("Vui lòng nhập tên đăng nhập."));
                txtUsername.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                ShowWarning(L.T("Vui lòng nhập mật khẩu."));
                txtPassword.Focus();
                return;
            }

            SetLoginBusy(true);
            try
            {
                LoginStatus status = _authService.TryLogin(username, password, out _);
                switch (status)
                {
                    case LoginStatus.Locked:
                        MessageBox.Show(
                            L.T("Tài khoản hoặc nhân viên đã ngừng hoạt động. Vui lòng liên hệ quản trị viên."),
                            L.T("Tài khoản bị khóa"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        return;

                    case LoginStatus.TemporarilyLocked:
                        MessageBox.Show(
                            L.T("Tài khoản đang bị tạm khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau."),
                            L.T("Tài khoản tạm khóa"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        txtPassword.InputText = string.Empty;
                        return;

                    case LoginStatus.InvalidCredentials:
                        MessageBox.Show(
                            L.T("Tên đăng nhập hoặc mật khẩu không chính xác."),
                            L.T("Đăng nhập thất bại"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        txtPassword.InputText = string.Empty;
                        txtPassword.Focus();
                        return;

                    case LoginStatus.Success:
                        _rememberedUsername = chkRemember.Checked ? username : string.Empty;
                        DialogResult = DialogResult.OK;
                        Close();
                        return;
                }
            }
            catch (Exception ex)
            {
                UI.ErrorMessages.Show(this, L.T("Không đăng nhập được"), ex);
            }
            finally
            {
                if (!IsDisposed)
                    SetLoginBusy(false);
            }
        }

        private void SetLoginBusy(bool busy)
        {
            txtUsername.Enabled = !busy;
            txtPassword.Enabled = !busy;
            chkRemember.Enabled = !busy;
            btnLogin.Enabled = !busy;
            btnLogin.Text = busy ? L.T("Đang xác thực...") : L.T("Đăng nhập");
            if (quickLogin != null)
                quickLogin.Enabled = !busy;
            UseWaitCursor = busy;
        }

        private static void ShowWarning(string message)
        {
            MessageBox.Show(message, L.T("Thông tin chưa đầy đủ"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.FromArgb(22, UI.AppTheme.Primary), 1.2f);
            using var brush = new SolidBrush(Color.FromArgb(18, UI.AppTheme.Primary));
            DrawWheatStalk(e.Graphics, pen, brush, Width - 18, Height - 30, -55, 6);
            DrawWheatStalk(e.Graphics, pen, brush, 12, Height - 50, 45, 5);
        }

        private static void DrawWheatStalk(Graphics graphics, Pen pen, Brush brush,
            float x, float y, float angle, int grains)
        {
            var state = graphics.Save();
            graphics.TranslateTransform(x, y);
            graphics.RotateTransform(angle);
            graphics.DrawLine(pen, 0, 0, 0, -80);
            for (int i = 0; i < grains; i++)
            {
                float grainY = -15 - i * 11;
                graphics.FillEllipse(brush, -7, grainY - 3, 7, 12);
                graphics.FillEllipse(brush, 0, grainY - 3, 7, 12);
            }
            graphics.Restore(state);
        }
    }
}
