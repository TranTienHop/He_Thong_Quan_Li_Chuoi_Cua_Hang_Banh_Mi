using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class RoleManagementControl : UserControl
    {
        private readonly System.Windows.Forms.Timer _searchTimer = new() { Interval = 300 };
        private readonly List<RoleMenuOption> _menuOptions = new();
        private bool _loadingSelection;

        public RoleManagementControl()
        {
            InitializeComponent();
            _searchTimer.Tick += async (_, _) => { _searchTimer.Stop(); await LoadRolesSafeAsync(); };
            txtSearch.TextChanged += (_, _) => { _searchTimer.Stop(); _searchTimer.Start(); };
            btnReload.Click += (_, _) => LoadData();
            btnAdd.Click += (_, _) => AddRole();
            btnEdit.Click += (_, _) => EditSelectedRole();
            btnSavePermissions.Click += (_, _) => SaveSelectedPermissions();
            dgvRoles.SelectionChanged += (_, _) => LoadSelectedPermissions();
            dgvRoles.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditSelectedRole(); };
        }

        public async void LoadData()
        {
            if (DesignMode) return;
            try
            {
                await LoadMenusAsync();
                await LoadRolesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Không tải được dữ liệu vai trò: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex),
                    L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadMenusAsync()
        {
            List<MenuQuyenDong> menus = await VaiTroService.MenuAsync();
            _menuOptions.Clear();
            foreach (MenuQuyenDong m in menus)
                _menuOptions.Add(new RoleMenuOption(m.MaMenu, m.MaCode, m.TenHienThi, m.TenNhom));
        }

        private async Task LoadRolesSafeAsync()
        {
            try { await LoadRolesAsync(); }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Không tải được danh sách vai trò: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex),
                    L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadRolesAsync()
        {
            int? selectedId = GetSelectedRoleId();
            List<VaiTroDong> roles = await VaiTroService.TimKiemAsync(txtSearch.Text.Trim());
            _loadingSelection = true;
            dgvRoles.DataSource = roles;
            HideColumn("MaVaiTro");
            SetHeader("MaCode", L.T("Mã vai trò"));
            SetHeader("TenVaiTro", L.T("Tên vai trò"));
            SetHeader("MoTa", L.T("Mô tả"));
            SetHeader("SoQuyen", L.T("Số quyền"));
            SetHeader("SoTaiKhoan", L.T("Tài khoản"));
            FormatGrid();
            lblRecordCount.Text = L.F("{0:N0} vai trò", roles.Count);
            RestoreSelection(selectedId);
            _loadingSelection = false;
            LoadSelectedPermissions();
        }

        private int _permissionRequest;

        private async void LoadSelectedPermissions()
        {
            if (_loadingSelection) return;
            int request = ++_permissionRequest;
            clbPermissions.Items.Clear();
            if (!TryGetSelectedRole(out int roleId, out string code, out string name, out _))
            {
                lblSelectedRole.Text = L.T("Chọn vai trò để xem quyền");
                btnSavePermissions.Enabled = false;
                return;
            }

            try
            {
                var assigned = (await VaiTroService.QuyenAsync(roleId)).ToHashSet();
                if (request != _permissionRequest) return; // người dùng đã chọn vai trò khác trong lúc chờ
                foreach (RoleMenuOption option in _menuOptions)
                    clbPermissions.Items.Add(option, assigned.Contains(option.Id));
                lblSelectedRole.Text = $"{name} ({code})";
                btnSavePermissions.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Không tải được phân quyền: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex),
                    L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void AddRole()
        {
            using Form dialog = CreateRoleDialog(L.T("Thêm vai trò"), true, null, null, null,
                Array.Empty<int>(), out TextBox txtCode, out TextBox txtName,
                out TextBox txtDescription, out CheckedListBox permissions);
            KiemTraVaiTro(dialog, txtCode, txtName, txtDescription);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                await VaiTroService.TaoAsync(new RoleCreateModel
                {
                    Code = txtCode.Text.Trim(),
                    Name = txtName.Text.Trim(),
                    Description = txtDescription.Text.Trim(),
                    PermissionIds = GetCheckedPermissionIds(permissions)
                });
                await LoadRolesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể thêm vai trò"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void EditSelectedRole()
        {
            if (!TryGetSelectedRole(out int roleId, out string code, out string name, out string description))
            {
                ShowRoleSelectionRequired();
                return;
            }
            IReadOnlyList<int> assigned;
            try
            {
                assigned = await VaiTroService.QuyenAsync(roleId);
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không tải được phân quyền"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using Form dialog = CreateRoleDialog(L.T("Cập nhật vai trò"), false, code, name, description,
                assigned, out _, out TextBox txtName, out TextBox txtDescription, out CheckedListBox permissions);
            KiemTraVaiTro(dialog, null, txtName, txtDescription);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                await VaiTroService.CapNhatAsync(new RoleUpdateModel
                {
                    RoleId = roleId,
                    Name = txtName.Text.Trim(),
                    Description = txtDescription.Text.Trim(),
                    PermissionIds = GetCheckedPermissionIds(permissions)
                });
                await LoadRolesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể cập nhật vai trò"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void SaveSelectedPermissions()
        {
            if (!TryGetSelectedRole(out int roleId, out _, out string name, out string description))
            {
                ShowRoleSelectionRequired();
                return;
            }
            try
            {
                await VaiTroService.CapNhatAsync(new RoleUpdateModel
                {
                    RoleId = roleId,
                    Name = name,
                    Description = description,
                    PermissionIds = GetCheckedPermissionIds(clbPermissions)
                });
                MessageBox.Show(L.T("Đã lưu phân quyền."), L.T("Thành công"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                await LoadRolesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể lưu phân quyền"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private bool TryGetSelectedRole(out int roleId, out string code, out string name, out string description)
        {
            roleId = 0;
            code = name = description = string.Empty;
            if (dgvRoles.CurrentRow?.DataBoundItem is not VaiTroDong row)
                return false;

            roleId = row.MaVaiTro;
            code = row.MaCode;
            name = row.TenVaiTro;
            description = row.MoTa;
            return true;
        }

        private static void KiemTraVaiTro(Form dialog, TextBox? txtCode, TextBox txtName, TextBox txtDescription)
        {
            var kt = new UI.BoKiemTraNhap();
            if (txtCode != null)
                kt.Them(txtCode, () => KiemTraDuLieu.Ma(txtCode.Text, L.T("mã vai trò"), 2, 30)
                    ?? (txtCode.Text.Contains('-') ? L.T("Mã vai trò chỉ gồm chữ không dấu, số và dấu gạch dưới.") : null));
            kt.Them(txtName, () => KiemTraDuLieu.BatBuoc(txtName.Text, L.T("tên vai trò"), 100))
              .Them(txtDescription, () => KiemTraDuLieu.KhongBatBuoc(txtDescription.Text, L.T("mô tả"), 255))
              .ChanDongKhiSai(dialog);
        }

        private void ShowRoleSelectionRequired()
        {
            lblSelectedRole.Text = L.T("Vui lòng chọn một vai trò.");
            dgvRoles.Focus();
        }

        private int? GetSelectedRoleId() =>
            dgvRoles.CurrentRow?.DataBoundItem is VaiTroDong row ? row.MaVaiTro : null;

        private void RestoreSelection(int? roleId)
        {
            if (roleId == null || dgvRoles.Rows.Count == 0) return;
            foreach (DataGridViewRow row in dgvRoles.Rows)
            {
                if (row.DataBoundItem is VaiTroDong data && data.MaVaiTro == roleId)
                {
                    row.Selected = true;
                    dgvRoles.CurrentCell = row.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible);
                    break;
                }
            }
        }

        private static IReadOnlyList<int> GetCheckedPermissionIds(CheckedListBox list) =>
            list.CheckedItems.Cast<RoleMenuOption>().Select(item => item.Id).ToArray();

        private Form CreateRoleDialog(string title, bool allowCode, string? code, string? name,
            string? description, IEnumerable<int> assignedIds, out TextBox txtCode, out TextBox txtName,
            out TextBox txtDescription, out CheckedListBox permissions)
        {
            var dialog = new Form
            {
                Text = title,
                ClientSize = new Size(620, 600),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                StartPosition = FormStartPosition.CenterParent,
                Font = new Font("Segoe UI", 9.5F)
            };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                Padding = new Padding(18)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            dialog.Controls.Add(layout);

            txtCode = new TextBox { Dock = DockStyle.Fill, Text = code ?? string.Empty, MaxLength = 30, ReadOnly = !allowCode };
            txtName = new TextBox { Dock = DockStyle.Fill, Text = name ?? string.Empty, MaxLength = 100 };
            txtDescription = new TextBox { Dock = DockStyle.Fill, Text = description ?? string.Empty, MaxLength = 255, Multiline = true };
            permissions = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false };

            var assigned = assignedIds.ToHashSet();
            foreach (RoleMenuOption option in _menuOptions)
                permissions.Items.Add(option, assigned.Contains(option.Id));

            AddDialogControl(layout, 0, L.T("Mã vai trò *"), txtCode);
            AddDialogControl(layout, 1, L.T("Tên vai trò *"), txtName);
            AddDialogControl(layout, 2, L.T("Mô tả"), txtDescription);
            AddDialogControl(layout, 3, L.T("Quyền chức năng"), permissions);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var save = new Button { Text = L.T("Lưu"), DialogResult = DialogResult.OK, Width = 95, Height = 34 };
            var cancel = new Button { Text = L.T("Hủy"), DialogResult = DialogResult.Cancel, Width = 95, Height = 34 };
            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 0, 4);
            layout.SetColumnSpan(buttons, 2);
            dialog.AcceptButton = save;
            dialog.CancelButton = cancel;
            return dialog;
        }

        private static void AddDialogControl(TableLayoutPanel layout, int row, string label, Control control)
        {
            layout.Controls.Add(new Label
            {
                Text = label,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, row);
            control.Margin = new Padding(3, 7, 3, 7);
            layout.Controls.Add(control, 1, row);
        }

        private void HideColumn(string name)
        {
            DataGridViewColumn? column = dgvRoles.Columns[name];
            if (column != null) column.Visible = false;
        }

        private void SetHeader(string name, string text)
        {
            DataGridViewColumn? column = dgvRoles.Columns[name];
            if (column != null) column.HeaderText = text;
        }

        private void FormatGrid()
        {
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleGrid(dgvRoles);
        }

        private sealed record RoleMenuOption(int Id, string Code, string Name, string Group)
        {
            public override string ToString() => $"{(string.IsNullOrWhiteSpace(Group) ? L.T("Khác") : Group)} · {Name} ({Code})";
        }
    }
}
