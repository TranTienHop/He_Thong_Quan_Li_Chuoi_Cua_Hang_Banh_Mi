using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class ShiftManagementControl : UserControl
    {
        private bool _initialized;

        public ShiftManagementControl()
        {
            InitializeComponent();
            dtpFrom.Value = DateTime.Today.AddDays(-30);
            dtpTo.Value = DateTime.Today;
            cboStatus.Items.AddRange(new object[] { "Tất cả trạng thái", "Đang mở", "Đã đóng", "Đã duyệt" });
            cboStatus.SelectedIndex = 0;
            dtpFrom.ValueChanged += (_, _) => ReloadIfInitialized();
            dtpTo.ValueChanged += (_, _) => ReloadIfInitialized();
            cboBranch.SelectedIndexChanged += (_, _) => ReloadIfInitialized();
            cboStatus.SelectedIndexChanged += (_, _) => ReloadIfInitialized();
            btnReload.Click += (_, _) => LoadData();
            btnOpen.Click += (_, _) => OpenShift();
            btnClose.Click += (_, _) => CloseSelectedShift();
            btnApprove.Click += (_, _) => ApproveSelectedShift();
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleGrid(dgvShifts);
            QuanLyCuaHangBanhMi.UI.AppTheme.EmptyMessage(dgvShifts,
                L.T("Không có ca làm nào trong khoảng ngày và chi nhánh đã chọn. Thử chọn \"Từ ngày\" sớm hơn."));
            // Hiện trạng thái bằng lời thay cho mã lưu trong CSDL.
            dgvShifts.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0 || dgvShifts.Columns[e.ColumnIndex].Name != "TrangThai" || e.Value is not string ma) return;
                e.Value = ma switch { "DangMo" => "Đang mở", "DaDong" => "Đã đóng", "DaDuyet" => "Đã duyệt", _ => ma };
                e.FormattingApplied = true;
            };
        }

        public async void LoadData()
        {
            if (DesignMode) return;
            try
            {
                if (!_initialized)
                {
                    await BindBranchesAsync();
                    _initialized = true;
                }

                int selectedBranch = ReadSelectedInt(cboBranch);
                string? status = cboStatus.SelectedIndex switch
                {
                    1 => "DangMo",
                    2 => "DaDong",
                    3 => "DaDuyet",
                    _ => null
                };
                List<CaLamDong> shifts = await CaLamService.TimKiemAsync(dtpFrom.Value.Date, dtpTo.Value.Date,
                    selectedBranch > 0 ? selectedBranch : null, status);
                dgvShifts.DataSource = shifts;
                HideColumn("MaChiNhanh");
                HideColumn("MaNhanVien");
                SetHeader("MaCa", L.T("Mã ca"));
                SetHeader("TenChiNhanh", L.T("Chi nhánh"));
                SetHeader("MaCodeNhanVien", L.T("Mã NV"));
                SetHeader("HoTen", L.T("Nhân viên"));
                SetHeader("GioMo", L.T("Giờ mở"));
                SetHeader("GioDong", L.T("Giờ đóng"));
                SetHeader("TienDauCa", L.T("Đầu ca"));
                SetHeader("TienHeThong", L.T("Hệ thống"));
                SetHeader("TienThucDem", L.T("Thực đếm"));
                SetHeader("ChenhLech", L.T("Chênh lệch"));
                SetHeader("TrangThai", L.T("Trạng thái"));
                SetHeader("GhiChu", "Ghi chú");
                HideColumn("TienCuoiCa");
                FormatGrid();
                lblRecordCount.Text = L.F("{0:N0} ca làm", shifts.Count);
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Không tải được danh sách ca làm: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex),
                    L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task BindBranchesAsync()
        {
            List<LuaChon> choices = await CaLamService.ChiNhanhAsync();
            choices.Insert(0, new LuaChon(0, L.T("Tất cả chi nhánh")));
            cboBranch.DisplayMember = nameof(LuaChon.TenHienThi);
            cboBranch.ValueMember = nameof(LuaChon.Ma);
            cboBranch.DataSource = choices;
        }

        private async void OpenShift()
        {
            try
            {
                List<LuaChon> branches = await CaLamService.ChiNhanhAsync();
                using Form dialog = CreateOpenDialog(branches, out ComboBox branch,
                    out ComboBox employee, out NumericUpDown openingCash, out TextBox note);
                async Task LoadEmployeesAsync()
                {
                    int branchId = ReadSelectedInt(branch);
                    employee.DisplayMember = nameof(LuaChon.TenHienThi);
                    employee.ValueMember = nameof(LuaChon.Ma);
                    employee.DataSource = branchId > 0 ? await CaLamService.NhanVienAsync(branchId) : null;
                }
                branch.SelectedIndexChanged += async (_, _) =>
                {
                    try { await LoadEmployeesAsync(); }
                    catch (Exception ex) { MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                };
                await LoadEmployeesAsync();
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                await CaLamService.MoCaAsync(new ShiftOpenModel
                {
                    BranchId = ReadSelectedInt(branch),
                    EmployeeId = ReadSelectedInt(employee),
                    OpeningCash = openingCash.Value,
                    Note = note.Text.Trim()
                });
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể mở ca"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void CloseSelectedShift()
        {
            if (!TryGetSelectedShift(out int shiftId, out string status)) return;
            if (!string.Equals(status, "DangMo", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(L.T("Chỉ ca đang mở mới có thể đóng."), L.T("Thông báo"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using Form dialog = CreateCloseDialog(out NumericUpDown countedCash, out TextBox note);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                await CaLamService.DongCaAsync(new ShiftCloseModel
                {
                    ShiftId = shiftId,
                    CountedCash = countedCash.Value,
                    Note = note.Text.Trim()
                });
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể đóng ca"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void ApproveSelectedShift()
        {
            if (!TryGetSelectedShift(out int shiftId, out string status)) return;
            if (!string.Equals(status, "DaDong", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(L.T("Chỉ ca đã đóng mới có thể duyệt."), L.T("Thông báo"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(FindForm(), L.T("Duyệt ca đã chọn? Sau khi duyệt, số liệu ca sẽ được chốt."), L.T("Duyệt ca")))
                return;

            try
            {
                await CaLamService.DuyetCaAsync(shiftId);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể duyệt ca"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private bool TryGetSelectedShift(out int shiftId, out string status)
        {
            shiftId = 0;
            status = string.Empty;
            if (dgvShifts.CurrentRow?.DataBoundItem is not CaLamDong row)
            {
                MessageBox.Show(L.T("Vui lòng chọn một ca làm."), L.T("Thông báo"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            shiftId = row.MaCa;
            status = row.TrangThai;
            return true;
        }

        private static Form CreateOpenDialog(List<LuaChon> branches, out ComboBox branch,
            out ComboBox employee, out NumericUpDown openingCash, out TextBox note)
        {
            Form dialog = CreateDialog(L.T("Mở ca làm"), 540, 360);
            TableLayoutPanel layout = CreateDialogLayout();
            dialog.Controls.Add(layout);
            branch = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = nameof(LuaChon.TenHienThi), ValueMember = nameof(LuaChon.Ma), DataSource = branches };
            employee = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            openingCash = CreateMoneyInput();
            note = new TextBox { Dock = DockStyle.Fill, MaxLength = 255, Multiline = true };
            AddDialogRow(layout, 0, L.T("Chi nhánh *"), branch, 45);
            AddDialogRow(layout, 1, L.T("Nhân viên *"), employee, 45);
            AddDialogRow(layout, 2, L.T("Tiền đầu ca *"), openingCash, 45);
            AddDialogRow(layout, 3, "Ghi chú", note, 80);
            AddDialogButtons(dialog, layout, 4);
            return dialog;
        }

        private static Form CreateCloseDialog(out NumericUpDown countedCash, out TextBox note)
        {
            Form dialog = CreateDialog(L.T("Đóng ca làm"), 520, 265);
            TableLayoutPanel layout = CreateDialogLayout();
            dialog.Controls.Add(layout);
            countedCash = CreateMoneyInput();
            note = new TextBox { Dock = DockStyle.Fill, MaxLength = 255, Multiline = true };
            AddDialogRow(layout, 0, L.T("Tiền thực đếm *"), countedCash, 45);
            AddDialogRow(layout, 1, "Ghi chú", note, 80);
            AddDialogButtons(dialog, layout, 2);
            return dialog;
        }

        private static NumericUpDown CreateMoneyInput() => new()
        {
            Dock = DockStyle.Fill,
            DecimalPlaces = 0,
            ThousandsSeparator = true,
            Maximum = 999999999999999m,
            Minimum = 0m,
            Increment = 10000m
        };

        private static Form CreateDialog(string title, int width, int height) => new()
        {
            Text = title, ClientSize = new Size(width, height), FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent,
            Font = new Font("Segoe UI", 9.5F)
        };

        private static TableLayoutPanel CreateDialogLayout()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(18) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return layout;
        }

        private static void AddDialogRow(TableLayoutPanel layout, int row, string label, Control control, int height)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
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
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            layout.Controls.Add(buttons, 0, row);
            layout.SetColumnSpan(buttons, 2);
            dialog.AcceptButton = save;
            dialog.CancelButton = cancel;
        }

        private void ReloadIfInitialized()
        {
            if (_initialized) LoadData();
        }

        private static int ReadSelectedInt(ComboBox combo) =>
            combo.SelectedValue == null || combo.SelectedValue == DBNull.Value
                ? 0
                : Convert.ToInt32(combo.SelectedValue);

        private void HideColumn(string name)
        {
            DataGridViewColumn? column = dgvShifts.Columns[name];
            if (column != null) column.Visible = false;
        }

        private void SetHeader(string name, string text)
        {
            DataGridViewColumn? column = dgvShifts.Columns[name];
            if (column != null) column.HeaderText = text;
        }

        private void FormatGrid()
        {
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleGrid(dgvShifts);
            foreach (string name in new[] { "TienDauCa", "TienHeThong", "TienThucDem", "ChenhLech" })
            {
                DataGridViewColumn? column = dgvShifts.Columns[name];
                if (column != null) column.DefaultCellStyle.Format = "N0";
            }
            foreach (string name in new[] { "GioMo", "GioDong" })
            {
                DataGridViewColumn? column = dgvShifts.Columns[name];
                if (column != null) column.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
            }
        }
    }
}
