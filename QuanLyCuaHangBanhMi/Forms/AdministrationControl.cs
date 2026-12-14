using System;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class AdministrationControl : UserControl
    {
        private bool _applyingPermissions;
        private bool _tabLoaded;   // LoadSelectedTab đã chạy cho lần chuyển tab hiện tại chưa

        public AdministrationControl()
        {
            InitializeComponent();
            tabAdministration.SelectedIndexChanged += LoadSelectedTab;
        }

        public void ApplyPermissionsAndLoad()
        {
            _applyingPermissions = true;
            try
            {
                SetTabAvailability(tabAccounts, UserSession.HasPermission("SYS_ACCOUNT"));
                SetTabAvailability(tabRoles, UserSession.HasPermission("SYS_ROLE"));
                SetTabAvailability(tabBranches, UserSession.HasPermission("SYS_BRANCH"));
                SetTabAvailability(tabShifts, UserSession.HasPermission("SYS_SHIFT"));
                SetTabAvailability(tabShiftSchedule, UserSession.HasPermission("SYS_SHIFT"));
            }
            finally
            {
                _applyingPermissions = false;
            }

        }

        public void NavigateToSection(bool accounts, bool roles, bool branches, bool shifts, bool schedule = false)
        {
            TabPage page = schedule ? tabShiftSchedule : accounts ? tabAccounts :
                roles ? tabRoles : branches ? tabBranches : tabShifts;
            if (!tabAdministration.TabPages.Contains(page))
                throw new UnauthorizedAccessException(L.T("Bạn không có quyền truy cập chức năng này."));
            _tabLoaded = false;
            tabAdministration.SelectedTab = page;
            // TabControl chưa tạo handle (khu quản trị còn ẩn) thì không phát SelectedIndexChanged,
            // và chọn lại đúng tab đang mở cũng không phát; khi đó tự nạp dữ liệu.
            if (!_tabLoaded)
                LoadSelectedTab(this, EventArgs.Empty);
        }

        /// <summary>Ẩn hàng tab ngang khi sidebar con đã đảm nhận việc chọn mục.</summary>
        public void HideTabHeaders()
        {
            tabAdministration.Appearance = TabAppearance.FlatButtons;
            tabAdministration.ItemSize = new System.Drawing.Size(0, 1);
            tabAdministration.SizeMode = TabSizeMode.Fixed;
        }

        private void LoadSelectedTab(object? sender, EventArgs e)
        {
            if (_applyingPermissions) return;
            _tabLoaded = true;
            if (tabAdministration.SelectedTab == tabAccounts)
                accountManagement.LoadData();
            else if (tabAdministration.SelectedTab == tabRoles)
                roleManagement.LoadData();
            else if (tabAdministration.SelectedTab == tabBranches)
                branchManagement.LoadData();
            else if (tabAdministration.SelectedTab == tabShifts)
                shiftManagement.LoadData();
            else if (tabAdministration.SelectedTab == tabShiftSchedule)
                shiftSchedule.LoadData();
        }

        private void SetTabAvailability(TabPage page, bool allowed)
        {
            bool exists = tabAdministration.TabPages.Contains(page);
            if (allowed && !exists)
                tabAdministration.TabPages.Add(page);
            else if (!allowed && exists)
                tabAdministration.TabPages.Remove(page);
        }
    }
}
