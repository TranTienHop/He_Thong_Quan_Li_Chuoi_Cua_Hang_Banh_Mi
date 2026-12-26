using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Controls;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.UI;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class AdministrationDashboardControl : UserControl
    {
        private readonly List<(DashboardActionTile Tile, string Permission)> _homeTiles = new();
        private TableLayoutPanel _tblAdminHomeCards = null!;

        public AdministrationDashboardControl()
        {
            InitializeComponent();
            lblUser.Text = $"{UserSession.FullName} · {UserSession.RoleName}";
            btnHome.Click += (_, _) => ShowHome();
            btnAccounts.Click += (_, _) => ShowSection("SYS_ACCOUNT", L.T("Tài khoản"), tabAccounts: true);
            btnRoles.Click += (_, _) => ShowSection("SYS_ROLE", L.T("Vai trò & quyền"), tabRoles: true);
            btnBranches.Click += (_, _) => ShowSection("SYS_BRANCH", L.T("Chi nhánh"), tabBranches: true);
            btnShifts.Click += (_, _) => ShowSection("SYS_SHIFT", L.T("Ca làm"), tabShifts: true);

            if (!DesignTimeHelper.IsDesignTime(this))
                BuildModernHomeOverview();

            ShowHome();
        }

        private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

        private void BuildModernHomeOverview()
        {
            topbar.Paint += (_, e) =>
            {
                using var pen = new Pen(AppTheme.Border, 1f);
                e.Graphics.DrawLine(pen, 0, topbar.Height - 1, topbar.Width, topbar.Height - 1);
            };
            lblBreadcrumb.ForeColor = AppTheme.Text;
            lblBreadcrumb.Font = AppTheme.Subtitle;
            lblUser.ForeColor = AppTheme.TextMuted;

            homePanel.BackColor = AppTheme.Background;
            homePanel.Padding = new Padding(S(8));
            lblWelcome.ForeColor = AppTheme.Text;
            lblWelcome.Font = AppTheme.Display;
            lblWelcome.Location = new Point(S(8), S(8));

            lblSubtitle.ForeColor = AppTheme.TextMuted;
            lblSubtitle.Font = AppTheme.Body;
            lblSubtitle.Location = new Point(S(10), lblWelcome.Bottom + S(6));
            lblSubtitle.Text = L.T("Quản lý tài khoản, phân quyền vai trò, chi nhánh và lịch ca làm việc.");

            _tblAdminHomeCards = new TableLayoutPanel
            {
                Location = new Point(S(8), lblSubtitle.Bottom + S(20)),
                Size = new Size(Math.Max(600, homePanel.ClientSize.Width - S(16)), S(212)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ColumnCount = 3,
                RowCount = 2,
                BackColor = AppTheme.Background
            };
            for (int c = 0; c < 3; c++)
                _tblAdminHomeCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            for (int r = 0; r < 2; r++)
                _tblAdminHomeCards.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            homePanel.Controls.Add(_tblAdminHomeCards);
            void LayoutHome()
            {
                lblSubtitle.Top = lblWelcome.Bottom + S(6);
                _tblAdminHomeCards.Top = lblSubtitle.Bottom + S(20);
                _tblAdminHomeCards.Width = Math.Max(480, homePanel.ClientSize.Width - S(16));
            }
            lblWelcome.SizeChanged += (_, _) => LayoutHome();
            lblSubtitle.SizeChanged += (_, _) => LayoutHome();
            homePanel.SizeChanged += (_, _) => LayoutHome();

            AddAdminCard("SYS_ACCOUNT", L.T("Tài khoản"), L.T("Tạo mới, khóa và đặt lại mật khẩu"),
                DashboardIconKind.Accounts, () => ShowSection("SYS_ACCOUNT", L.T("Tài khoản"), tabAccounts: true));
            AddAdminCard("SYS_ROLE", L.T("Vai trò và quyền"), L.T("Thiết lập quyền truy cập theo chức vụ"),
                DashboardIconKind.Roles, () => ShowSection("SYS_ROLE", L.T("Vai trò & quyền"), tabRoles: true));
            AddAdminCard("SYS_BRANCH", L.T("Chi nhánh"), L.T("Quản lý cửa hàng và lò bánh mì"),
                DashboardIconKind.Branches, () => ShowSection("SYS_BRANCH", L.T("Chi nhánh"), tabBranches: true));
            AddAdminCard("SYS_SHIFT", L.T("Ca làm"), L.T("Cấu hình khung giờ các ca trong ngày"),
                DashboardIconKind.Shifts, () => ShowSection("SYS_SHIFT", L.T("Ca làm"), tabShifts: true));
            AddAdminCard("SYS_SHIFT", L.T("Lịch phân ca"), L.T("Phân công nhân viên theo ca và chi nhánh"),
                DashboardIconKind.Schedule, () => ShowSection("SYS_SHIFT", L.T("Lịch phân ca"), tabSchedule: true));

            RefreshAdminHomeTiles();
        }

        private void AddAdminCard(string permission, string title, string subtitle, DashboardIconKind icon, Action onClick)
        {
            var tile = new DashboardActionTile
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, S(12), S(12)),
                Title = title,
                Subtitle = subtitle,
                IconKind = icon
            };
            tile.Click += (_, _) => onClick();
            _homeTiles.Add((tile, permission));
        }

        private void RefreshAdminHomeTiles()
        {
            if (_tblAdminHomeCards == null) return;
            _tblAdminHomeCards.Controls.Clear();
            int idx = 0;
            foreach (var (tile, permission) in _homeTiles)
            {
                if (!UserSession.HasPermission(permission)) continue;
                int col = idx % 3;
                int row = idx / 3;
                if (row >= _tblAdminHomeCards.RowCount) break;
                _tblAdminHomeCards.Controls.Add(tile, col, row);
                idx++;
            }
        }

        /// <summary>
        /// Điều hướng do sidebar chính của FormMain đảm nhận: ẩn sidebar riêng của trang Quản trị
        /// (tránh hai thanh điều hướng cạnh nhau) và nhãn người dùng trùng với thanh tiêu đề.
        /// </summary>
        public void UseExternalNavigation()
        {
            sidebar.Visible = false;
            rootLayout.ColumnStyles[0].Width = 0;
            lblUser.Visible = false;
            administration.HideTabHeaders();
        }

        /// <summary>Mở một mục quản trị theo key của sidebar ("admin", "admin.accounts"…).</summary>
        public void OpenSection(string key)
        {
            switch (key)
            {
                case "admin.accounts": ShowSection("SYS_ACCOUNT", L.T("Tài khoản"), tabAccounts: true); break;
                case "admin.roles": ShowSection("SYS_ROLE", L.T("Vai trò và quyền"), tabRoles: true); break;
                case "admin.branches": ShowSection("SYS_BRANCH", L.T("Chi nhánh"), tabBranches: true); break;
                case "admin.shifts": ShowSection("SYS_SHIFT", L.T("Ca làm"), tabShifts: true); break;
                case "admin.schedule": ShowSection("SYS_SHIFT", L.T("Lịch phân ca"), tabSchedule: true); break;
                default: ShowHome(); break;
            }
        }

        public void ApplyPermissionsAndLoad()
        {
            btnAccounts.Visible = UserSession.HasPermission("SYS_ACCOUNT");
            btnRoles.Visible = UserSession.HasPermission("SYS_ROLE");
            btnBranches.Visible = UserSession.HasPermission("SYS_BRANCH");
            btnShifts.Visible = UserSession.HasPermission("SYS_SHIFT");
            RefreshAdminHomeTiles();
            administration.ApplyPermissionsAndLoad();
        }

        private void ShowHome()
        {
            administration.Visible = false;
            homePanel.Visible = true;
            lblBreadcrumb.Text = L.T("Trang chủ  ›  Quản trị hệ thống");
            SetSelected(btnHome);
        }

        private void ShowSection(string permission, string title,
            bool tabAccounts = false, bool tabRoles = false,
            bool tabBranches = false, bool tabShifts = false, bool tabSchedule = false)
        {
            if (!UserSession.HasPermission(permission))
            {
                MessageBox.Show(L.T("Bạn không có quyền truy cập chức năng này."),
                    L.T("Không đủ quyền"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            administration.NavigateToSection(tabAccounts, tabRoles, tabBranches, tabShifts, tabSchedule);
            homePanel.Visible = false;
            administration.Visible = true;
            lblBreadcrumb.Text = L.F("Trang chủ  ›  {0}", title);
            SetSelected(tabAccounts ? btnAccounts :
                tabRoles ? btnRoles : tabBranches ? btnBranches : btnShifts);
        }

        private void SetSelected(Button selected)
        {
            foreach (Button button in new[] { btnHome, btnAccounts, btnRoles, btnBranches, btnShifts })
            {
                button.BackColor = ReferenceEquals(button, selected)
                    ? AppTheme.Primary
                    : AppTheme.Sidebar;
            }
        }
    }
}
