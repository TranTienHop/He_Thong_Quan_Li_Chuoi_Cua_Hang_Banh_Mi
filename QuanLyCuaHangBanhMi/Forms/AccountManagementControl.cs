using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Controls;
using QuanLyCuaHangBanhMi.Forms.Administration;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class AccountManagementControl : UserControl
    {
        private readonly UserManagementView _view;
        private readonly System.Windows.Forms.Timer _searchTimer;

        public AccountManagementControl()
        {
            InitializeComponent();
            Controls.Remove(rootLayout);
            rootLayout.Dispose();
            _view = new UserManagementView { Dock = DockStyle.Fill };
            Controls.Add(_view);
            _searchTimer = new System.Windows.Forms.Timer(components) { Interval = 300 };
            _searchTimer.Tick += (_, _) => { _searchTimer.Stop(); LoadData(); };
            _view.SearchBox.TextChanged += (_, _) => { _searchTimer.Stop(); _searchTimer.Start(); };
            _view.StatusFilter.SelectedIndexChanged += (_, _) => LoadData();
            _view.AddButton.Click += (_, _) => CreateAccount();
            _view.EditButton.Click += (_, _) => ResetSelectedPassword();
            _view.LockButton.Click += (_, _) => ToggleSelectedStatus();
            _view.RowEditClicked += (_, _) => ResetSelectedPassword();
            _view.RowToggleStatusClicked += (_, _) => ToggleSelectedStatus();
            _view.UsersGrid.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && !_view.IsActionColumn(e.ColumnIndex))
                    ResetSelectedPassword();
            };
        }

        private readonly TaiKhoanService _accounts = TaiKhoanService.TaoMacDinh();

        public async void LoadData()
        {
            if (DesignTimeHelper.IsDesignTime(this)) return;
            try
            {
                bool? active = _view.StatusFilter.SelectedIndex switch { 1 => true, 2 => false, _ => null };
                string search = _view.SearchBox.Text.Trim();
                if (string.Equals(search, _view.SearchBox.Tag as string, StringComparison.Ordinal))
                    search = string.Empty;

                List<TaiKhoanDong> accounts = await _accounts.TimKiemAsync(search, active);
                DataTable display = CreateDisplayTable(accounts);
                _view.UsersGrid.DataSource = display;
                if (_view.UsersGrid.Columns["Ngày_tạo"] is DataGridViewColumn lastLogin)
                    lastLogin.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
                _view.SetRecordCount(display.Rows.Count);
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Không tải được danh sách tài khoản: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex),
                    L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void CreateAccount()
        {
            try
            {
                List<LuaChon> employees = await _accounts.NhanVienChuaCoTaiKhoanAsync();
                if (employees.Count == 0)
                {
                    MessageBox.Show(L.T("Không còn nhân viên hoạt động nào chưa có tài khoản."),
                        L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                List<LuaChon> roles = await _accounts.VaiTroAsync();
                using Form dialog = CreateAccountDialog(employees, roles,
                    out ComboBox cboEmployee, out ComboBox cboRole,
                    out TextBox txtUsername, out TextBox txtPassword,
                    out TextBox txtConfirm, out CheckBox chkActive);
                new UI.BoKiemTraNhap()
                    .Them(cboEmployee, () => cboEmployee.SelectedValue is int ? null : L.T("Chọn nhân viên."))
                    .Them(cboRole, () => cboRole.SelectedValue is int ? null : L.T("Chọn vai trò."))
                    .Them(txtUsername, () => KiemTraDuLieu.TenDangNhap(txtUsername.Text))
                    .Them(txtPassword, () => KiemTraDuLieu.MatKhau(txtPassword.Text))
                    .Them(txtConfirm, () => txtConfirm.Text == txtPassword.Text ? null : L.T("Mật khẩu xác nhận không khớp."))
                    .ChanDongKhiSai(dialog);

                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (cboEmployee.SelectedValue == null || cboRole.SelectedValue == null)
                    throw new InvalidOperationException(L.T("Vui lòng chọn nhân viên và vai trò."));
                if (txtPassword.Text != txtConfirm.Text)
                    throw new InvalidOperationException(L.T("Mật khẩu xác nhận không khớp."));

                await _accounts.TaoAsync(new AccountCreateModel
                {
                    EmployeeId = Convert.ToInt32(cboEmployee.SelectedValue),
                    RoleId = Convert.ToInt32(cboRole.SelectedValue),
                    Username = txtUsername.Text.Trim(),
                    Password = txtPassword.Text,
                    IsActive = chkActive.Checked
                });

                MessageBox.Show(L.T("Đã tạo tài khoản thành công."), L.T("Thành công"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể tạo tài khoản"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void ResetSelectedPassword()
        {
            if (!TryGetSelectedAccount(out int accountId, out string username, out _)) return;
            using Form dialog = CreatePasswordDialog(username, out TextBox txtPassword, out TextBox txtConfirm);
            new UI.BoKiemTraNhap()
                .Them(txtPassword, () => KiemTraDuLieu.MatKhau(txtPassword.Text))
                .Them(txtConfirm, () => txtConfirm.Text == txtPassword.Text ? null : L.T("Mật khẩu xác nhận không khớp."))
                .ChanDongKhiSai(dialog);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (txtPassword.Text != txtConfirm.Text)
            {
                MessageBox.Show(L.T("Mật khẩu xác nhận không khớp."), L.T("Thông báo"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                await _accounts.DatLaiMatKhauAsync(accountId, txtPassword.Text);
                MessageBox.Show(L.F("Đã đặt lại mật khẩu cho tài khoản '{0}'.", username), L.T("Thành công"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể đặt lại mật khẩu"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void ToggleSelectedStatus()
        {
            if (!TryGetSelectedAccount(out int accountId, out string username, out bool isActive)) return;
            string action = isActive ? L.T("khóa") : L.T("mở khóa");
            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(FindForm(), L.F("{0} tài khoản '{1}'?", char.ToUpper(action[0]) + action[1..], username),
                    char.ToUpper(action[0]) + action[1..], destructive: isActive))
                return;

            try
            {
                await _accounts.DoiTrangThaiAsync(accountId);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể thay đổi trạng thái"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private bool TryGetSelectedAccount(out int accountId, out string username, out bool isActive)
        {
            accountId = 0;
            username = string.Empty;
            isActive = false;
            if (_view.UsersGrid.CurrentRow?.DataBoundItem is not DataRowView row)
            {
                MessageBox.Show(L.T("Vui lòng chọn một tài khoản trong danh sách."), L.T("Thông báo"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            accountId = Convert.ToInt32(row["UserID"]);
            username = Convert.ToString(row["Tên_đăng_nhập"]) ?? string.Empty;
            isActive = string.Equals(Convert.ToString(row["Trạng_thái"]), "Đang hoạt động",
                StringComparison.Ordinal);
            return true;
        }

        private static DataTable CreateDisplayTable(List<TaiKhoanDong> accounts)
        {
            var display = new DataTable();
            display.Columns.Add("STT", typeof(int));
            display.Columns.Add("UserID", typeof(int));
            display.Columns.Add("Tên_đăng_nhập", typeof(string));
            display.Columns.Add("Nhân_viên", typeof(string));
            display.Columns.Add("Vai_trò", typeof(string));
            display.Columns.Add("Chi_nhánh", typeof(string));
            display.Columns.Add("Trạng_thái", typeof(string));
            display.Columns.Add("Ngày_tạo", typeof(object));
            display.Columns.Add("Thao_tác", typeof(string));

            int order = 1;
            foreach (TaiKhoanDong account in accounts)
            {
                DataRow row = display.NewRow();
                row["STT"] = order++;
                row["UserID"] = account.MaTaiKhoan;
                row["Tên_đăng_nhập"] = account.TenDangNhap;
                row["Nhân_viên"] = $"{account.MaCodeNhanVien} · {account.HoTen}";
                row["Vai_trò"] = account.TenVaiTro;
                row["Chi_nhánh"] = account.TenChiNhanh;
                row["Trạng_thái"] = account.DangHoatDong ? "Đang hoạt động" : "Đã khóa";
                row["Ngày_tạo"] = (object?)account.LanDangNhapCuoi ?? DBNull.Value;
                row["Thao_tác"] = string.Empty;
                display.Rows.Add(row);
            }

            return display;
        }

        private static Form CreateAccountDialog(List<LuaChon> employees, List<LuaChon> roles,
            out ComboBox cboEmployee, out ComboBox cboRole, out TextBox txtUsername,
            out TextBox txtPassword, out TextBox txtConfirm, out CheckBox chkActive)
        {
            var dialog = CreateDialog(L.T("Thêm tài khoản"), 510, 390);
            var layout = CreateDialogLayout();
            dialog.Controls.Add(layout);
            cboEmployee = CreateCombo(employees);
            cboRole = CreateCombo(roles);
            txtUsername = new TextBox { Dock = DockStyle.Fill, MaxLength = 50 };
            txtPassword = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true, MaxLength = 100 };
            txtConfirm = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true, MaxLength = 100 };
            chkActive = new CheckBox { Text = L.T("Cho phép đăng nhập"), Checked = true, AutoSize = true };
            AddDialogRow(layout, 0, L.T("Nhân viên *"), cboEmployee);
            AddDialogRow(layout, 1, L.T("Vai trò *"), cboRole);
            AddDialogRow(layout, 2, L.T("Tên đăng nhập *"), txtUsername);
            AddDialogRow(layout, 3, L.T("Mật khẩu *"), txtPassword);
            AddDialogRow(layout, 4, L.T("Xác nhận *"), txtConfirm);
            AddDialogRow(layout, 5, L.T("Trạng thái"), chkActive);
            AddDialogButtons(dialog, layout, 6);
            return dialog;
        }

        private static Form CreatePasswordDialog(string username, out TextBox txtPassword, out TextBox txtConfirm)
        {
            var dialog = CreateDialog(L.T("Đặt lại mật khẩu"), 470, 245);
            var layout = CreateDialogLayout();
            dialog.Controls.Add(layout);
            txtPassword = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true, MaxLength = 100 };
            txtConfirm = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true, MaxLength = 100 };
            AddDialogRow(layout, 0, L.T("Tài khoản"), new Label { Text = username, AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
            AddDialogRow(layout, 1, L.T("Mật khẩu mới *"), txtPassword);
            AddDialogRow(layout, 2, L.T("Xác nhận *"), txtConfirm);
            AddDialogButtons(dialog, layout, 3);
            return dialog;
        }

        private static Form CreateDialog(string title, int width, int height) => new()
        {
            Text = title, ClientSize = new Size(width, height), FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent,
            Font = new Font("Segoe UI", 9.5F)
        };

        private static TableLayoutPanel CreateDialogLayout()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(18), AutoScroll = true };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return layout;
        }

        private static ComboBox CreateCombo(List<LuaChon> data) => new()
        {
            Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(LuaChon.TenHienThi), ValueMember = nameof(LuaChon.Ma), DataSource = data
        };

        private static void AddDialogRow(TableLayoutPanel layout, int row, string label, Control control)
        {
            layout.RowCount = Math.Max(layout.RowCount, row + 1);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
            layout.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
            control.Margin = new Padding(3, 7, 3, 7);
            layout.Controls.Add(control, 1, row);
        }

        private static void AddDialogButtons(Form dialog, TableLayoutPanel layout, int row)
        {
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var save = new Button { Text = L.T("Lưu"), DialogResult = DialogResult.OK, Width = 95, Height = 34 };
            var cancel = new Button { Text = L.T("Hủy"), DialogResult = DialogResult.Cancel, Width = 95, Height = 34 };
            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            layout.RowCount = Math.Max(layout.RowCount, row + 1);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            layout.Controls.Add(buttons, 0, row);
            layout.SetColumnSpan(buttons, 2);
            dialog.AcceptButton = save;
            dialog.CancelButton = cancel;
        }
    }
}
