using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.UI_QLKho;

namespace QuanLyCuaHangBanhMi.Forms
{
    /// <summary>
    /// Trang Thực đơn → Công thức: bên trái chọn món, bên phải xem và sửa công thức của món đó.
    /// Trang này không thêm, xóa món hay sửa giá; các việc đó ở trang Sản phẩm và Giá theo chi nhánh.
    /// </summary>
    public sealed class TrangCongThucControl : UserControl
    {
        private readonly MenuService _menu;
        private readonly CongThucMonEditor _editor;
        private readonly TextBox _txtTim = new() { Dock = DockStyle.Fill, MaxLength = 200, PlaceholderText = "Tìm tên món hoặc SKU..." };
        private readonly DataGridView _dgvMon = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        private readonly Label _lblMon = new() { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
        private readonly System.Windows.Forms.Timer _choTim = new() { Interval = 280 };

        private int _maDangMo;
        private bool _dangNap, _dangHoi;
        private int _lanNap;

        public TrangCongThucControl(MenuService menu)
        {
            _menu = menu;
            _editor = new CongThucMonEditor(menu, hienTonKho: false) { Dock = DockStyle.Fill };
            DungGiaoDien();

            _choTim.Tick += async (_, _) => { _choTim.Stop(); await NapDanhSach(); };
            _txtTim.TextChanged += (_, _) => { _choTim.Stop(); _choTim.Start(); };
            // Chờ lưới xử lý xong cú bấm rồi mới đổi món, vì có thể phải hỏi "bỏ thay đổi?".
            _dgvMon.SelectionChanged += (_, _) => { if (!_dangNap && IsHandleCreated) BeginInvoke(ChuyenMon); };
            _dgvMon.CellFormatting += HienSoNguyenLieu;
            _editor.DaLuu += async (_, _) => await NapDanhSach();
            Disposed += (_, _) => _choTim.Dispose();
        }

        /// <summary>Gọi mỗi lần mở trang: món và công thức có thể vừa đổi ở màn hình khác.</summary>
        public async void MoTrang()
        {
            if (_editor.CoThayDoi || _editor.DangLuu)
            {
                await NapDanhSach();   // giữ nguyên phần đang sửa dở
                return;
            }
            await NapDanhSach(moLaiMon: true);
        }

        private void DungGiaoDien()
        {
            Font = Theme.Base;
            BackColor = Theme.Background;

            _dgvMon.ApplyTheme();
            _dgvMon.ReadOnly = true;
            _dgvMon.MultiSelect = false;
            _dgvMon.AllowUserToAddRows = false;
            ThemCot(nameof(MonCongThucDong.TenSanPham), "Tên món", 58);
            ThemCot(nameof(MonCongThucDong.SoNguyenLieu), "Công thức", 42);

            _lblMon.Font = new Font(Theme.Base.FontFamily, 12F, FontStyle.Bold);
            _lblMon.Padding = new Padding(12, 0, 0, 0);
            _txtTim.Margin = new Padding(0, 8, 12, 8);
            _dgvMon.Margin = new Padding(0, 0, 12, 0);
            _editor.Margin = Padding.Empty;

            var tlp = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            tlp.Controls.Add(_txtTim, 0, 0);
            tlp.Controls.Add(_lblMon, 1, 0);
            tlp.Controls.Add(_dgvMon, 0, 1);
            tlp.Controls.Add(_editor, 1, 1);
            Controls.Add(tlp);
        }

        private void ThemCot(string ten, string tieuDe, float rong) =>
            _dgvMon.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = ten, DataPropertyName = ten, HeaderText = tieuDe, FillWeight = rong,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });

        private void HienSoNguyenLieu(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || _dgvMon.Columns[e.ColumnIndex].Name != nameof(MonCongThucDong.SoNguyenLieu)) return;
            if (e.Value is not int so) return;
            e.Value = so > 0 ? $"{so} nguyên liệu" : "Chưa có";
            if (so == 0) e.CellStyle!.ForeColor = Theme.Warning;
            e.FormattingApplied = true;
        }

        /// <summary>Nạp danh sách món và giữ dòng của món đang mở. Chưa mở món nào thì mở món đầu tiên.</summary>
        private async Task NapDanhSach(bool moLaiMon = false)
        {
            int lan = ++_lanNap;
            string tuKhoa = _txtTim.Text;
            List<MonCongThucDong> mon;
            try { mon = await _menu.MonCoCongThucAsync(tuKhoa); }
            catch (Exception ex)
            {
                if (lan == _lanNap && !IsDisposed) Msg.Loi(ex);
                return;
            }
            if (lan != _lanNap || IsDisposed) return;

            // Món đang mở vừa bị ngừng bán hoặc đổi loại: không còn gì để sửa.
            if (moLaiMon && tuKhoa.Trim().Length == 0 && mon.All(m => m.MaSanPham != _maDangMo)) DongMon();

            _dangNap = true;
            try
            {
                _dgvMon.DataSource = mon;
                ChonDongDangMo();
            }
            finally { _dangNap = false; }

            MonCongThucDong? canMo = _maDangMo == 0 ? mon.FirstOrDefault()
                : moLaiMon ? mon.FirstOrDefault(m => m.MaSanPham == _maDangMo) : null;
            if (canMo != null) await MoMon(canMo);
        }

        private void ChonDongDangMo()
        {
            DataGridViewRow? dong = _dgvMon.Rows.Cast<DataGridViewRow>()
                .FirstOrDefault(r => r.DataBoundItem is MonCongThucDong m && m.MaSanPham == _maDangMo);
            _dgvMon.CurrentCell = dong?.Cells[0];
            if (dong == null) _dgvMon.ClearSelection();
        }

        private async void ChuyenMon()
        {
            if (_dangHoi || _dangNap || IsDisposed) return;
            if (_dgvMon.CurrentRow?.DataBoundItem is not MonCongThucDong mon || mon.MaSanPham == _maDangMo) return;

            _dangHoi = true;
            bool duocDoi;
            try { duocDoi = _editor.XacNhanBo(); }
            finally { _dangHoi = false; }

            if (duocDoi) { await MoMon(mon); return; }
            _dangNap = true;
            try { ChonDongDangMo(); }   // ở lại món đang sửa
            finally { _dangNap = false; }
        }

        private async Task MoMon(MonCongThucDong mon)
        {
            _maDangMo = mon.MaSanPham;
            _lblMon.Text = mon.TenSanPham;
            _dangNap = true;
            try { ChonDongDangMo(); }
            finally { _dangNap = false; }
            // Đọc lỗi thì bỏ đánh dấu để bấm lại món đó là thử lại được.
            if (!await _editor.MoMonAsync(mon.MaSanPham, mon.TenSanPham) && _maDangMo == mon.MaSanPham && !_editor.DangMo) DongMon();
        }

        private void DongMon()
        {
            _maDangMo = 0;
            _lblMon.Text = "";
            _editor.DongMon();
            _dangNap = true;
            try { ChonDongDangMo(); }   // bỏ chọn dòng để bấm lại chính món đó vẫn mở được
            finally { _dangNap = false; }
        }
    }
}
