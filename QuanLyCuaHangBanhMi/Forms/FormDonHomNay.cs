using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.Services.Abstractions;

namespace QuanLyCuaHangBanhMi.Forms
{
    /// <summary>
    /// Danh sách đơn đã bán trong ngày của chi nhánh, xem chi tiết món và in lại hóa đơn.
    /// </summary>
    public sealed partial class FormDonHomNay : Form
    {
        private readonly CultureInfo _vnCulture = new CultureInfo("vi-VN");
        private readonly int _maChiNhanh;
        private readonly IOrderService _orderService;

        public FormDonHomNay(IOrderService orderService, int maChiNhanh, string tenChiNhanh)
        {
            _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
            _maChiNhanh = maChiNhanh;
            InitializeComponent();
            Localization.UiTranslator.Apply(this); // dịch giao diện theo ngôn ngữ đang chọn
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleButton(btnReload, QuanLyCuaHangBanhMi.UI.AppTheme.ButtonKind.Secondary);
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleGrid(dgvOrders);
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleGrid(dgvDetails);
            QuanLyCuaHangBanhMi.UI.AppTheme.EmptyMessage(dgvOrders, L.T("Không có đơn hàng nào trong ngày đã chọn."));
            QuanLyCuaHangBanhMi.UI.AppTheme.EmptyMessage(dgvDetails, L.T("Chọn một đơn ở bảng trên để xem chi tiết món."));
            Text = L.T("Đơn hàng trong ngày — ") + tenChiNhanh;

            // AutoScaleMode.Dpi không co giãn chiều cao tiêu đề / dòng của DataGridView và thanh chia
            foreach (var dgv in new[] { dgvOrders, dgvDetails })
            {
                dgv.AutoGenerateColumns = false;
                dgv.ColumnHeadersHeight = S(dgv.ColumnHeadersHeight);
                dgv.RowTemplate.Height = S(dgv.RowTemplate.Height);
                foreach (DataGridViewColumn col in dgv.Columns)
                    if (!string.IsNullOrEmpty(col.DefaultCellStyle.Format))
                        col.DefaultCellStyle.FormatProvider = _vnCulture;
            }
            splOrders.SplitterWidth = S(splOrders.SplitterWidth);
        }

        private int S(int value) => (int)Math.Round(value * DeviceDpi / 96f);

        private void FormDonHomNay_Load(object? sender, EventArgs e)
        {
            if (!UserSession.HasPermission(PermissionCodes.PosSearch))
            {
                MessageBox.Show(L.T("Tài khoản không có quyền tra cứu hóa đơn."), L.T("Không đủ quyền"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
                return;
            }

            btnPrint.Visible = UserSession.HasPermission(PermissionCodes.PosPrint);
            splOrders.SplitterDistance = (int)(splOrders.Height * 0.62);
            LoadOrders();
        }

        private void dtpDate_ValueChanged(object? sender, EventArgs e) => LoadOrders();

        private void btnReload_Click(object? sender, EventArgs e) => LoadOrders();

        private void dgvOrders_SelectionChanged(object? sender, EventArgs e) => LoadDetails();

        private void dgvOrders_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) PrintSelected();
        }

        private void btnPrint_Click(object? sender, EventArgs e) => PrintSelected();

        private void btnClose_Click(object? sender, EventArgs e) => Close();

        private void LoadOrders()
        {
            try
            {
                var dt = _orderService.GetOrdersByDate(_maChiNhanh, dtpDate.Value.Date);

                dgvOrders.DataSource = dt;

                var done = dt.AsEnumerable().Where(r => r.Field<string>("TrangThaiDon") == "HoanThanh").ToList();
                decimal doanhThu = done.Sum(r => r.Field<decimal>("TongThanhToan") - r.Field<decimal>("PhiShip"));
                lblSummary.Text = L.F("{0:N0} đơn hoàn thành  •  Doanh thu {1} đ (không tính ship)", done.Count, doanhThu.ToString("N0", _vnCulture));
                LoadDetails();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải danh sách đơn: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int? SelectedOrderId()
        {
            var row = (dgvOrders.CurrentRow?.DataBoundItem as DataRowView)?.Row;
            return row?.Field<int>("MaHoaDon");
        }

        private void LoadDetails()
        {
            int? maHoaDon = SelectedOrderId();
            btnPrint.Enabled = maHoaDon.HasValue;
            if (!maHoaDon.HasValue)
            {
                dgvDetails.DataSource = null;
                return;
            }

            try
            {
                dgvDetails.DataSource = _orderService.GetOrderDetails(maHoaDon.Value);
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải chi tiết đơn: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PrintSelected()
        {
            if (!UserSession.HasPermission(PermissionCodes.PosPrint))
            {
                MessageBox.Show(L.T("Tài khoản không có quyền in hóa đơn."), L.T("Không đủ quyền"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int? maHoaDon = SelectedOrderId();
            if (maHoaDon.HasValue) ReceiptPrinter.ShowPreview(this, maHoaDon.Value);
        }

        private void dgvOrders_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.Value is not string code || e.CellStyle == null) return;
            switch (dgvOrders.Columns[e.ColumnIndex].Name)
            {
                case "colNguonDon":
                    e.Value = FormOrder.SourceText(code);
                    e.FormattingApplied = true;
                    break;
                case "colLoaiDon":
                    e.Value = FormOrder.OrderTypeText(code);
                    e.FormattingApplied = true;
                    break;
                case "colHinhThuc":
                    e.Value = string.Join(", ", code.Split(',', StringSplitOptions.TrimEntries).Select(QuanLyCuaHangBanhMi.Domain.ThanhToan.TenHinhThuc));
                    e.FormattingApplied = true;
                    break;
                case "colTrangThaiDon":
                    bool done = code == "HoanThanh";
                    e.Value = done ? L.T("Hoàn thành") : code == "DaHuy" ? L.T("Đã hủy") : code;
                    e.CellStyle.ForeColor = done ? Color.FromArgb(39, 174, 96) : Color.FromArgb(192, 57, 43);
                    e.FormattingApplied = true;
                    break;
            }
        }
    }
}
