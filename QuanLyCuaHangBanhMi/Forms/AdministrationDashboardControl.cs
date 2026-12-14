using System;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class AdministrationDashboardControl : UserControl
    {
        public AdministrationDashboardControl()
        {
            InitializeComponent();
            lblUser.Text = $"{UserSession.FullName} · {UserSession.RoleName}";
            btnHome.Click += (_, _) => ShowHome();
            btnAccounts.Click += (_, _) => ShowSection("SYS_ACCOUNT", L.T("Tài khoản"), tabAccounts: true);
            btnRoles.Click += (_, _) => ShowSection("SYS_ROLE", L.T("Vai trò & quyền"), tabRoles: true);
            btnBranches.Click += (_, _) => ShowSection("SYS_BRANCH", L.T("Chi nhánh"), tabBranches: true);
            btnShifts.Click += (_, _) => ShowSection("SYS_SHIFT", L.T("Ca làm"), tabShifts: true);
            ShowHome();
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
                    ? QuanLyCuaHangBanhMi.UI.AppTheme.Primary
                    : QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar;
            }
        }
    }
}
