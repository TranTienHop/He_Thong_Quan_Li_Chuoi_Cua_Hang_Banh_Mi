using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class BranchManagementControl : UserControl
    {
        private readonly System.Windows.Forms.Timer _searchTimer = new() { Interval = 300 };

        public BranchManagementControl()
        {
            InitializeComponent();
            cboType.Items.AddRange(new object[] { "Tất cả loại", "Cửa hàng", "Lò / kho tổng" });
            cboStatus.Items.AddRange(new object[] { "Tất cả trạng thái", "Đang hoạt động", "Đã khóa" });
            cboType.SelectedIndex = 0;
            cboStatus.SelectedIndex = 0;
            _searchTimer.Tick += (_, _) => { _searchTimer.Stop(); LoadData(); };
            txtSearch.TextChanged += (_, _) => { _searchTimer.Stop(); _searchTimer.Start(); };
            cboType.SelectedIndexChanged += (_, _) => LoadData();
            cboStatus.SelectedIndexChanged += (_, _) => LoadData();
            btnReload.Click += (_, _) => LoadData();
            btnAdd.Click += (_, _) => AddBranch();
            btnEdit.Click += (_, _) => EditSelectedBranch();
            btnToggleStatus.Click += (_, _) => ToggleSelectedStatus();
            dgvBranches.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditSelectedBranch(); };
        }

        public async void LoadData()
        {
            if (DesignMode) return;
            try
            {
                byte? type = cboType.SelectedIndex switch { 1 => (byte)1, 2 => (byte)2, _ => null };
                bool? active = cboStatus.SelectedIndex switch { 1 => true, 2 => false, _ => null };
                List<ChiNhanhDong> branches = await ChiNhanhService.TimKiemAsync(txtSearch.Text.Trim(), active, type);
                dgvBranches.DataSource = branches;
                HideColumn("MaChiNhanh");
                HideColumn("LoaiChiNhanh");
                SetHeader("MaCode", L.T("Mã CN"));
                SetHeader("TenChiNhanh", L.T("Tên chi nhánh"));
                SetHeader("TenLoai", L.T("Loại"));
                if (dgvBranches.Columns["TenLoai"] is DataGridViewColumn loai)
                    loai.DisplayIndex = dgvBranches.Columns["TenChiNhanh"]!.DisplayIndex + 1;
                SetHeader("DiaChi", "Địa chỉ");
                SetHeader("SoDienThoai", L.T("Điện thoại"));
                SetHeader("DangHoatDong", L.T("Hoạt động"));
                SetHeader("SoNhanVien", L.T("Nhân viên"));
                SetHeader("SoCaDangMo", L.T("Ca đang mở"));
                FormatGrid();
                lblRecordCount.Text = L.F("{0:N0} chi nhánh", branches.Count);
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Không tải được danh sách chi nhánh: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex),
                    L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void AddBranch()
        {
            using Form dialog = CreateBranchDialog(L.T("Thêm chi nhánh"), true, null,
                out TextBox txtCode, out TextBox txtName, out ComboBox cboBranchType,
                out TextBox txtAddress, out TextBox txtPhone, out CheckBox chkActive);
            KiemTraChiNhanh(dialog, txtCode, txtName, txtAddress, txtPhone);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                await ChiNhanhService.TaoAsync(new BranchCreateModel
                {
                    Code = txtCode.Text.Trim(),
                    Name = txtName.Text.Trim(),
                    Type = Convert.ToByte(cboBranchType.SelectedValue),
                    Address = txtAddress.Text.Trim(),
                    Phone = txtPhone.Text.Trim(),
                    IsActive = chkActive.Checked
                });
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể thêm chi nhánh"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void EditSelectedBranch()
        {
            if (!TryGetSelected(out ChiNhanhDong row)) return;
            using Form dialog = CreateBranchDialog(L.T("Cập nhật chi nhánh"), false, row,
                out _, out TextBox txtName, out ComboBox cboBranchType,
                out TextBox txtAddress, out TextBox txtPhone, out _);
            KiemTraChiNhanh(dialog, null, txtName, txtAddress, txtPhone);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                await ChiNhanhService.CapNhatAsync(new BranchUpdateModel
                {
                    BranchId = row.MaChiNhanh,
                    Name = txtName.Text.Trim(),
                    Type = Convert.ToByte(cboBranchType.SelectedValue),
                    Address = txtAddress.Text.Trim(),
                    Phone = txtPhone.Text.Trim()
                });
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể cập nhật chi nhánh"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void ToggleSelectedStatus()
        {
            if (!TryGetSelected(out ChiNhanhDong row)) return;
            int branchId = row.MaChiNhanh;
            string name = row.TenChiNhanh;
            bool active = row.DangHoatDong;
            string action = active ? L.T("khóa") : L.T("mở khóa");
            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(FindForm(), L.F("{0} chi nhánh '{1}'?", char.ToUpper(action[0]) + action[1..], name),
                    char.ToUpper(action[0]) + action[1..], destructive: active))
                return;

            try
            {
                await ChiNhanhService.DoiTrangThaiAsync(branchId);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể thay đổi trạng thái"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static void KiemTraChiNhanh(Form dialog, TextBox? txtCode, TextBox txtName, TextBox txtAddress, TextBox txtPhone)
        {
            var kt = new UI.BoKiemTraNhap();
            if (txtCode != null) kt.Them(txtCode, () => KiemTraDuLieu.Ma(txtCode.Text, L.T("mã chi nhánh"), 2, 20));
            kt.Them(txtName, () => KiemTraDuLieu.BatBuoc(txtName.Text, L.T("tên chi nhánh"), 200))
              .Them(txtAddress, () => KiemTraDuLieu.KhongBatBuoc(txtAddress.Text, L.T("địa chỉ"), 255))
              .Them(txtPhone, () => KiemTraDuLieu.SoDienThoai(txtPhone.Text, batBuoc: false))
              .ChanDongKhiSai(dialog);
        }

        private bool TryGetSelected(out ChiNhanhDong row)
        {
            if (dgvBranches.CurrentRow?.DataBoundItem is ChiNhanhDong selected)
            {
                row = selected;
                return true;
            }
            row = null!;
            MessageBox.Show(L.T("Vui lòng chọn một chi nhánh."), L.T("Thông báo"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        private static Form CreateBranchDialog(string title, bool allowCode, ChiNhanhDong? row,
            out TextBox txtCode, out TextBox txtName, out ComboBox cboBranchType,
            out TextBox txtAddress, out TextBox txtPhone, out CheckBox chkActive)
        {
            var dialog = new Form
            {
                Text = title, ClientSize = new Size(560, 430), FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent,
                Font = new Font("Segoe UI", 9.5F)
            };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(18) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            dialog.Controls.Add(layout);

            txtCode = new TextBox { Dock = DockStyle.Fill, MaxLength = 20, ReadOnly = !allowCode, Text = row?.MaCode ?? "" };
            txtName = new TextBox { Dock = DockStyle.Fill, MaxLength = 200, Text = row?.TenChiNhanh ?? "" };
            cboBranchType = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cboBranchType.DataSource = new[] { new { Id = (byte)1, Name = "Cửa hàng" }, new { Id = (byte)2, Name = "Lò / kho tổng" } };
            cboBranchType.ValueMember = "Id";
            cboBranchType.DisplayMember = "Name";
            cboBranchType.SelectedValue = row?.LoaiChiNhanh ?? (byte)1;
            txtAddress = new TextBox { Dock = DockStyle.Fill, MaxLength = 255, Multiline = true, Text = row?.DiaChi ?? "" };
            txtPhone = new TextBox { Dock = DockStyle.Fill, MaxLength = 20, Text = row?.SoDienThoai ?? "" };
            chkActive = new CheckBox { Text = "Đang hoạt động", AutoSize = true, Checked = row == null || row.DangHoatDong, Enabled = allowCode };
            AddRow(layout, 0, L.T("Mã chi nhánh *"), txtCode, 45);
            AddRow(layout, 1, L.T("Tên chi nhánh *"), txtName, 45);
            AddRow(layout, 2, L.T("Loại *"), cboBranchType, 45);
            AddRow(layout, 3, "Địa chỉ", txtAddress, 85);
            AddRow(layout, 4, L.T("Điện thoại"), txtPhone, 45);
            AddRow(layout, 5, L.T("Trạng thái"), chkActive, 45);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var save = new Button { Text = L.T("Lưu"), DialogResult = DialogResult.OK, Width = 95, Height = 34 };
            var cancel = new Button { Text = L.T("Hủy"), DialogResult = DialogResult.Cancel, Width = 95, Height = 34 };
            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            layout.Controls.Add(buttons, 0, 6);
            layout.SetColumnSpan(buttons, 2);
            dialog.AcceptButton = save;
            dialog.CancelButton = cancel;
            return dialog;
        }

        private static void AddRow(TableLayoutPanel layout, int row, string label, Control control, int height)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            layout.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
            control.Margin = new Padding(3, 7, 3, 7);
            layout.Controls.Add(control, 1, row);
        }

        private void HideColumn(string name)
        {
            DataGridViewColumn? column = dgvBranches.Columns[name];
            if (column != null) column.Visible = false;
        }

        private void SetHeader(string name, string text)
        {
            DataGridViewColumn? column = dgvBranches.Columns[name];
            if (column != null) column.HeaderText = text;
        }

        private void FormatGrid()
        {
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleGrid(dgvBranches);
        }
    }
}
