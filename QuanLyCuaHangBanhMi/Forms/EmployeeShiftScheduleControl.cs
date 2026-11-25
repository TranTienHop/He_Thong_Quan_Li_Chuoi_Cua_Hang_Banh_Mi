using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class EmployeeShiftScheduleControl : UserControl
    {
        private bool _loading;

        public EmployeeShiftScheduleControl()
        {
            InitializeComponent();
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleGrid(dgvSchedule);
            QuanLyCuaHangBanhMi.UI.AppTheme.EmptyMessage(dgvSchedule,
                "Chưa có lịch phân ca trong khoảng ngày này. Chọn nhân viên, ca và ngày làm rồi bấm \"Phân ca\".");
            dgvSchedule.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0 || dgvSchedule.Columns[e.ColumnIndex].Name != nameof(LichPhanCaDong.TrangThai) || e.Value is not string ma) return;
                e.Value = ma switch { "DaXep" => "Đã xếp", "Huy" => "Đã hủy", _ => ma };
                e.FormattingApplied = true;
            };
            cboBranch.SelectedIndexChanged += async (_, _) =>
            {
                if (_loading) return;
                await LoadEmployeesAsync();
                await LoadScheduleAsync();
            };
            dtpFrom.ValueChanged += async (_, _) => await LoadScheduleAsync();
            dtpTo.ValueChanged += async (_, _) => await LoadScheduleAsync();
            btnReload.Click += (_, _) => LoadData();
            btnAssign.Click += (_, _) => AssignShift();
            btnAddShift.Click += (_, _) => CreateShiftType();
            btnEditShift.Click += (_, _) => EditShiftType();
            btnToggleShift.Click += (_, _) => ToggleShiftType();
            btnCancel.Click += (_, _) => CancelSelectedAssignment();
        }

        public async void LoadData()
        {
            if (DesignMode) return;

            try
            {
                List<LuaChon> branches = await LichPhanCaService.ChiNhanhAsync();
                _loading = true;
                cboBranch.DisplayMember = nameof(LuaChon.TenHienThi);
                cboBranch.ValueMember = nameof(LuaChon.Ma);
                cboBranch.DataSource = branches;
                _loading = false;

                if (cboBranch.Items.Count == 0)
                    throw new InvalidOperationException("Không có chi nhánh hoạt động để xếp lịch.");

                await LoadShiftTypesAsync();
                await LoadEmployeesAsync();
                await LoadScheduleAsync();
            }
            catch (Exception ex)
            {
                _loading = false;
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Không thể tải lịch phân ca",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadShiftTypesAsync()
        {
            List<DanhMucCaDong> shiftTypes = await LichPhanCaService.DanhMucCaAsync();
            cboShift.DisplayMember = nameof(DanhMucCaDong.HienThi);
            cboShift.ValueMember = nameof(DanhMucCaDong.MaCaLam);
            cboShift.DataSource = shiftTypes;
            bool hasShiftTypes = shiftTypes.Count > 0;
            btnAssign.Enabled = hasShiftTypes;
            btnEditShift.Enabled = hasShiftTypes;
            btnToggleShift.Enabled = hasShiftTypes;
        }

        private async Task LoadEmployeesAsync()
        {
            if (cboBranch.SelectedValue is not int branchId)
                return;

            try
            {
                List<LuaChon> employees = await LichPhanCaService.NhanVienAsync(branchId);
                cboEmployee.DisplayMember = nameof(LuaChon.TenHienThi);
                cboEmployee.ValueMember = nameof(LuaChon.Ma);
                cboEmployee.DataSource = employees;
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Không thể tải nhân viên",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadScheduleAsync()
        {
            if (_loading || cboBranch.SelectedValue is not int branchId)
                return;

            try
            {
                List<LichPhanCaDong> schedule = await LichPhanCaService.LichAsync(
                    dtpFrom.Value.Date, dtpTo.Value.Date, branchId);
                dgvSchedule.DataSource = schedule;
                HideColumn("MaLich");
                DatTieuDeCot();
                lblCount.Text = cboShift.Items.Count == 0
                    ? "Chưa có danh mục ca làm; hãy tạo ca trước khi phân công."
                    : $"{schedule.Count:N0} lịch phân ca";
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Không thể tải lịch phân ca",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void AssignShift()
        {
            if (cboBranch.SelectedValue is null || cboEmployee.SelectedValue is null ||
                cboShift.SelectedValue is null)
            {
                MessageBox.Show("Vui lòng chọn chi nhánh, nhân viên và ca làm.",
                    "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (cboShift.SelectedItem is not DanhMucCaDong shift || !shift.DangHoatDong)
                    throw new InvalidOperationException("Chỉ có thể phân công ca đang hoạt động.");

                await LichPhanCaService.XepCaAsync(
                    Convert.ToInt32(cboEmployee.SelectedValue),
                    Convert.ToInt32(cboShift.SelectedValue),
                    Convert.ToInt32(cboBranch.SelectedValue),
                    dtpWorkDate.Value.Date,
                    txtNote.Text);
                txtNote.Clear();
                if (dtpWorkDate.Value.Date < dtpFrom.Value.Date ||
                    dtpWorkDate.Value.Date > dtpTo.Value.Date)
                {
                    _loading = true;
                    dtpFrom.Value = dtpWorkDate.Value.Date;
                    dtpTo.Value = dtpWorkDate.Value.Date;
                    _loading = false;
                }
                await LoadScheduleAsync();
                MessageBox.Show("Đã phân công ca làm.", "Thành công",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Không thể phân công ca",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void CreateShiftType()
        {
            using Form dialog = CreateShiftTypeDialog(null, out TextBox code, out TextBox name,
                out DateTimePicker start, out DateTimePicker end);
            KiemTraCaLam(dialog, code, name, start, end);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                await LichPhanCaService.ThemCaAsync(code.Text, name.Text,
                    start.Value.TimeOfDay, end.Value.TimeOfDay);
                await LoadShiftTypesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Không thể tạo ca làm",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void EditShiftType()
        {
            if (cboShift.SelectedItem is not DanhMucCaDong selected)
            {
                MessageBox.Show("Vui lòng chọn ca làm cần sửa.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using Form dialog = CreateShiftTypeDialog(selected, out TextBox code, out TextBox name,
                out DateTimePicker start, out DateTimePicker end);
            KiemTraCaLam(dialog, code, name, start, end);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                await LichPhanCaService.SuaCaAsync(selected.MaCaLam,
                    code.Text, name.Text, start.Value.TimeOfDay, end.Value.TimeOfDay);
                await LoadShiftTypesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Không thể cập nhật ca làm",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void ToggleShiftType()
        {
            if (cboShift.SelectedItem is not DanhMucCaDong selected)
            {
                MessageBox.Show("Vui lòng chọn ca làm cần đổi trạng thái.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool active = selected.DangHoatDong;
            string action = active ? "ngừng sử dụng" : "kích hoạt";
            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(FindForm(), $"{char.ToUpper(action[0]) + action[1..]} ca '{selected.TenCa}'?",
                    char.ToUpper(action[0]) + action[1..], destructive: active))
                return;

            try
            {
                await LichPhanCaService.DoiTrangThaiCaAsync(selected.MaCaLam);
                await LoadShiftTypesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Không thể đổi trạng thái ca",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static Form CreateShiftTypeDialog(DanhMucCaDong? selected, out TextBox code,
            out TextBox name, out DateTimePicker start, out DateTimePicker end)
        {
            var dialog = new Form
            {
                Text = selected is null ? "Thêm ca làm" : "Sửa ca làm",
                ClientSize = new System.Drawing.Size(460, 280),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                StartPosition = FormStartPosition.CenterParent,
                Font = new System.Drawing.Font("Segoe UI", 9.5F)
            };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(16)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 5; i++)
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

            code = new TextBox { Dock = DockStyle.Fill, MaxLength = 30 };
            name = new TextBox { Dock = DockStyle.Fill, MaxLength = 100 };
            start = CreateTimePicker();
            end = CreateTimePicker();
            if (selected is not null)
            {
                code.Text = selected.MaCode;
                name.Text = selected.TenCa;
                start.Value = DateTime.Today.Add(selected.GioBatDau);
                end.Value = DateTime.Today.Add(selected.GioKetThuc);
            }

            AddRow(layout, 0, "Mã ca *", code);
            AddRow(layout, 1, "Tên ca *", name);
            AddRow(layout, 2, "Giờ bắt đầu *", start);
            AddRow(layout, 3, "Giờ kết thúc *", end);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft
            };
            var save = new Button { Text = "Lưu", DialogResult = DialogResult.OK, AutoSize = true };
            var cancel = new Button { Text = "Hủy", DialogResult = DialogResult.Cancel, AutoSize = true };
            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 1, 4);
            dialog.AcceptButton = save;
            dialog.CancelButton = cancel;
            dialog.Controls.Add(layout);
            return dialog;
        }

        private static void KiemTraCaLam(Form dialog, TextBox code, TextBox name, DateTimePicker start, DateTimePicker end)
        {
            new UI.BoKiemTraNhap()
                .Them(code, () => KiemTraDuLieu.Ma(code.Text, "mã ca", 1, 30))
                .Them(name, () => KiemTraDuLieu.BatBuoc(name.Text, "tên ca", 100))
                .Them(end, () => end.Value.TimeOfDay == start.Value.TimeOfDay ? "Giờ kết thúc không được trùng giờ bắt đầu." : null)
                .ChanDongKhiSai(dialog);
        }

        private static DateTimePicker CreateTimePicker() => new()
        {
            Dock = DockStyle.Left,
            Format = DateTimePickerFormat.Time,
            ShowUpDown = true,
            Value = DateTime.Today.AddHours(8)
        };

        private static void AddRow(TableLayoutPanel layout, int row, string text, Control control)
        {
            layout.Controls.Add(new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            }, 0, row);
            control.Margin = new Padding(3, 7, 3, 7);
            layout.Controls.Add(control, 1, row);
        }

        private async void CancelSelectedAssignment()
        {
            if (dgvSchedule.CurrentRow?.DataBoundItem is not LichPhanCaDong row)
            {
                MessageBox.Show("Vui lòng chọn lịch cần hủy.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!string.Equals(row.TrangThai, "DaXep", StringComparison.Ordinal))
            {
                MessageBox.Show("Chỉ lịch đang ở trạng thái Đã xếp mới được hủy.",
                    "Không thể hủy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(FindForm(), "Hủy lịch phân ca đã chọn?", "Hủy lịch",
                    destructive: true, cancelText: "Giữ lại"))
                return;

            try
            {
                await LichPhanCaService.HuyLichAsync(row.MaLich);
                await LoadScheduleAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Không thể hủy lịch",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Tiêu đề cột theo ngôn ngữ người dùng (không để lộ tên thuộc tính như NgayLam, MaNhanVien).</summary>
        private void DatTieuDeCot()
        {
            (string Cot, string TieuDe, string? DinhDang)[] cot =
            {
                (nameof(LichPhanCaDong.NgayLam), "Ngày làm", "ddd dd/MM/yyyy"),
                (nameof(LichPhanCaDong.TenChiNhanh), "Chi nhánh", null),
                (nameof(LichPhanCaDong.MaNhanVien), "Mã NV", null),
                (nameof(LichPhanCaDong.HoTen), "Nhân viên", null),
                (nameof(LichPhanCaDong.MaCa), "Mã ca", null),
                (nameof(LichPhanCaDong.TenCa), "Ca", null),
                (nameof(LichPhanCaDong.GioBatDau), "Bắt đầu", @"hh\:mm"),
                (nameof(LichPhanCaDong.GioKetThuc), "Kết thúc", @"hh\:mm"),
                (nameof(LichPhanCaDong.TrangThai), "Trạng thái", null),
                (nameof(LichPhanCaDong.GhiChu), "Ghi chú", null),
            };
            foreach (var (ten, tieuDe, dinhDang) in cot)
            {
                if (dgvSchedule.Columns[ten] is not DataGridViewColumn c) continue;
                c.HeaderText = tieuDe;
                if (dinhDang != null) c.DefaultCellStyle.Format = dinhDang;
            }
            if (dgvSchedule.Columns[nameof(LichPhanCaDong.NgayLam)] is DataGridViewColumn ngay)
                ngay.DefaultCellStyle.FormatProvider = new System.Globalization.CultureInfo("vi-VN");
        }

        private void HideColumn(string name)
        {
            if (dgvSchedule.Columns[name] is DataGridViewColumn column)
                column.Visible = false;
        }
    }
}
