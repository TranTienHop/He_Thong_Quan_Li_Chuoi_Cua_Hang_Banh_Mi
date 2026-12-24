using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.UI_QLKho;

namespace QuanLyCuaHangBanhMi.Forms
{
    /// <summary>
    /// Công thức của một món (mở từ Thực đơn → Sản phẩm): nguyên liệu và định lượng cho 1 phần,
    /// kèm bảng tính thử "bán N phần thì tồn kho còn bao nhiêu". Phần tính thử chỉ để xem;
    /// kho chỉ bị trừ thật khi thanh toán hóa đơn (OrderRepository.DeductStock).
    /// </summary>
    public sealed class FormCongThucMon : Form
    {
        /// <summary>Một dòng trên lưới: định lượng sửa được, ba cột tồn kho tự tính lại.</summary>
        private sealed class Dong
        {
            public int MaNguyenLieu { get; init; }
            public string TenNguyenLieu { get; init; } = "";
            public string TenDonVi { get; init; } = "";
            public decimal DinhLuong { get; set; }
            public decimal TonHienTai { get; set; }
            public decimal TruKho { get; set; }
            public decimal TonMoi { get; set; }
        }

        private readonly MenuService _menu;
        private readonly int _maSanPham;
        private readonly string _tenMon;
        private readonly BindingList<Dong> _dong = new();
        private Dictionary<int, decimal> _ton = new();
        private bool _dangNap, _daSua;
        private int _lanTon;

        private readonly ComboBox _cboChiNhanh = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280 };
        private readonly NumericUpDown _numSoPhan = new() { Minimum = 1, Maximum = 10000, Value = 1, Width = 90 };
        private readonly ComboBox _cboNguyenLieu = new()
        {
            Width = 300, DropDownStyle = ComboBoxStyle.DropDown,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems
        };
        private readonly NumericUpDown _numDinhLuong = new() { Minimum = 0, Maximum = 100000, DecimalPlaces = 3, Width = 110 };
        private readonly Label _lblDonVi = new() { AutoSize = true, Text = "—" };
        private readonly DataGridView _dgv = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        private readonly Label _lblTomTat = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Button _btnLuu = new() { Text = "Lưu công thức", Width = 150, Enabled = false };

        /// <summary>Đã lưu ít nhất một lần (màn hình Thực đơn cần nạp lại).</summary>
        public bool DaLuu { get; private set; }

        public FormCongThucMon(MenuService menu, int maSanPham, string tenMon)
        {
            _menu = menu;
            _maSanPham = maSanPham;
            _tenMon = tenMon;
            DungGiaoDien();

            Load += (_, _) => NapDuLieu();
            _cboChiNhanh.SelectedIndexChanged += (_, _) => { if (!_dangNap) NapTon(); };
            _numSoPhan.ValueChanged += (_, _) => TinhLai();
            _cboNguyenLieu.SelectedIndexChanged += (_, _) =>
                _lblDonVi.Text = _cboNguyenLieu.SelectedItem is NguyenLieuLuaChon nl ? nl.TenDonVi : "—";
            _btnLuu.Click += (_, _) => Luu();
            _dgv.CellValidating += KiemTraDinhLuong;
            _dgv.CellEndEdit += (_, e) =>
            {
                _dgv.Rows[e.RowIndex].ErrorText = "";
                DanhDauSua();
            };
            _dgv.DataError += (_, e) => e.ThrowException = false;
            _dgv.CellFormatting += ToMauTonMoi;
            FormClosing += (_, e) =>
            {
                if (_daSua && !Msg.Hoi("Công thức đang sửa chưa được lưu.\nĐóng và bỏ các thay đổi?", "Bỏ thay đổi", phaHuy: true))
                    e.Cancel = true;
            };
        }

        // ------------------------------------------------------------------ giao diện

        private void DungGiaoDien()
        {
            Text = $"Công thức món: {_tenMon}";
            Size = new Size(1000, 660);
            MinimumSize = new Size(860, 480);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            Font = Theme.Base;
            BackColor = Theme.Background;

            var btnThem = new Button { Text = "Thêm", Width = 90 };
            var btnXoa = new Button { Text = "Xóa dòng", Width = 110 };
            var btnDong = new Button { Text = "Đóng", Width = 90 };
            btnThem.StylePrimary(); _btnLuu.StylePrimary(); btnXoa.StyleSecondary(); btnDong.StyleSecondary();
            btnThem.Click += (_, _) => ThemDong();
            btnXoa.Click += (_, _) => XoaDong();
            btnDong.Click += (_, _) => Close();

            _dgv.ApplyTheme();
            _dgv.ReadOnly = false;
            _dgv.AllowUserToAddRows = false;
            _dgv.AllowUserToDeleteRows = false;
            ThemCot(nameof(Dong.TenNguyenLieu), "Nguyên liệu", 200);
            ThemCot(nameof(Dong.TenDonVi), "Đơn vị", 60);
            ThemCot(nameof(Dong.DinhLuong), "Định lượng / 1 phần", 105, "0.######", choSua: true);
            ThemCot(nameof(Dong.TonHienTai), "Tồn hiện tại", 95, "#,##0.###");
            ThemCot(nameof(Dong.TruKho), "Trừ kho", 85, "#,##0.###");
            ThemCot(nameof(Dong.TonMoi), "Tồn mới", 95, "#,##0.###");
            _dgv.DataSource = _dong;

            var tinhThu = Hang(Nhan("Tính thử tại"), _cboChiNhanh, Nhan("khi bán"), _numSoPhan, Nhan("phần"));
            var them = Hang(Nhan("Nguyên liệu"), _cboNguyenLieu, Nhan("Định lượng"), _numDinhLuong, _lblDonVi, btnThem, btnXoa);
            _lblDonVi.Margin = new Padding(0, 9, 12, 0);

            var phai = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
            phai.Controls.Add(btnDong);
            phai.Controls.Add(_btnLuu);
            var chan = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            chan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            chan.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270));
            chan.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            chan.Controls.Add(_lblTomTat, 0, 0);
            chan.Controls.Add(phai, 1, 0);

            var tlp = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12) };
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            tlp.Controls.Add(them, 0, 0);
            tlp.Controls.Add(tinhThu, 0, 1);
            tlp.Controls.Add(_dgv, 0, 2);
            tlp.Controls.Add(chan, 0, 3);
            Controls.Add(tlp);
        }

        private static Label Nhan(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(0, 9, 6, 0) };

        private static FlowLayoutPanel Hang(params Control[] o)
        {
            var p = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
            foreach (Control c in o)
            {
                if (c is ComboBox or NumericUpDown) c.Margin = new Padding(0, 5, 12, 0);
                p.Controls.Add(c);
            }
            return p;
        }

        private void ThemCot(string ten, string tieuDe, float rong, string? dinhDang = null, bool choSua = false)
        {
            var cot = new DataGridViewTextBoxColumn
            {
                Name = ten, DataPropertyName = ten, HeaderText = tieuDe, FillWeight = rong,
                ReadOnly = !choSua, SortMode = DataGridViewColumnSortMode.NotSortable
            };
            _dgv.Columns.Add(cot);
            if (dinhDang != null) cot.AsNumber(dinhDang);
        }

        // ------------------------------------------------------------------ dữ liệu

        private async void NapDuLieu()
        {
            try
            {
                _dangNap = true;
                List<LuaChon> chiNhanh = (await _menu.ChiNhanhLuaChonAsync()).Where(c => c.Ma > 0).ToList();
                _cboChiNhanh.BindList(chiNhanh, nameof(LuaChon.TenHienThi), nameof(LuaChon.Ma));
                if (chiNhanh.Any(c => c.Ma == UserSession.MaChiNhanh)) _cboChiNhanh.SelectedValue = UserSession.MaChiNhanh;
                _cboChiNhanh.Enabled = UserSession.IsAdmin;

                _cboNguyenLieu.BindList(await _menu.NguyenLieuLuaChonAsync(),
                    nameof(NguyenLieuLuaChon.TenNguyenLieu), nameof(NguyenLieuLuaChon.MaNguyenLieu));
                BoChonNguyenLieu();

                foreach (CongThucDong c in await _menu.CongThucAsync(_maSanPham))
                    _dong.Add(new Dong
                    {
                        MaNguyenLieu = c.MaNguyenLieu, TenNguyenLieu = c.TenNguyenLieu,
                        TenDonVi = c.TenDonVi, DinhLuong = c.SoLuongTrenMotPhan
                    });
            }
            catch (Exception ex)
            {
                // Chưa đọc được công thức cũ thì không cho sửa tiếp: lưu lúc này sẽ ghi đè mất công thức.
                Msg.Loi(ex);
                Close();
                return;
            }
            finally { _dangNap = false; }
            NapTon();
        }

        private async void NapTon()
        {
            if (_cboChiNhanh.SelectedValue is not int maChiNhanh) { TinhLai(); return; }
            int lan = ++_lanTon;
            try
            {
                var ton = await _menu.TonNguyenLieuAsync(maChiNhanh);
                if (lan != _lanTon) return;   // đã chọn chi nhánh khác trong lúc chờ
                _ton = ton;
            }
            catch (Exception ex) { Msg.Loi(ex); }
            TinhLai();
        }

        /// <summary>Tồn mới = tồn hiện tại − định lượng × số phần (làm tròn 3 số lẻ như cột tồn trong CSDL).</summary>
        private void TinhLai()
        {
            foreach (Dong d in _dong)
            {
                d.TonHienTai = _ton.GetValueOrDefault(d.MaNguyenLieu);
                d.TruKho = Math.Round(d.DinhLuong * _numSoPhan.Value, 3, MidpointRounding.AwayFromZero);
                d.TonMoi = d.TonHienTai - d.TruKho;
            }
            _dgv.Invalidate();

            if (_dong.Count == 0)
            {
                _lblTomTat.ForeColor = Theme.Warning;
                _lblTomTat.Text = "Món chưa có công thức. Thêm nguyên liệu cho 1 phần, ví dụ thịt 50 g, pate 30 g.";
                return;
            }
            Dong it = _dong.MinBy(d => Math.Floor(d.TonHienTai / d.DinhLuong))!;
            decimal lamDuoc = Math.Max(0, Math.Floor(it.TonHienTai / it.DinhLuong));
            bool thieu = _dong.Any(d => d.TonMoi < 0);
            _lblTomTat.ForeColor = thieu ? Theme.Danger : _daSua ? Theme.Warning : Theme.Muted;
            _lblTomTat.Text = $"Tồn hiện tại đủ làm {lamDuoc:N0} phần (hết trước: {it.TenNguyenLieu})."
                + (_daSua ? "\n● Có thay đổi chưa lưu." : "\nKho chỉ trừ thật khi thanh toán hóa đơn.");
        }

        private void ToMauTonMoi(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || _dgv.Columns[e.ColumnIndex].Name != nameof(Dong.TonMoi)) return;
            if (e.Value is decimal v && v < 0) e.CellStyle!.ForeColor = Theme.Danger;
        }

        // ------------------------------------------------------------------ sửa công thức

        private void DanhDauSua()
        {
            _daSua = true;
            _btnLuu.Enabled = true;
            TinhLai();
        }

        private void ThemDong()
        {
            if (_cboNguyenLieu.SelectedItem is not NguyenLieuLuaChon nl)
            {
                Msg.Bao("Hãy chọn nguyên liệu trong danh sách.");
                _cboNguyenLieu.Focus();
                return;
            }
            if (_numDinhLuong.Value <= 0)
            {
                Msg.Bao("Định lượng cho 1 phần phải lớn hơn 0.");
                _numDinhLuong.Focus();
                return;
            }
            if (_dong.Any(d => d.MaNguyenLieu == nl.MaNguyenLieu))
            {
                Msg.Bao($"\"{nl.TenNguyenLieu}\" đã có trong công thức, hãy sửa định lượng ngay trên bảng.");
                return;
            }
            _dong.Add(new Dong
            {
                MaNguyenLieu = nl.MaNguyenLieu, TenNguyenLieu = nl.TenNguyenLieu,
                TenDonVi = nl.TenDonVi, DinhLuong = _numDinhLuong.Value
            });
            _numDinhLuong.Value = 0;
            _cboNguyenLieu.Focus();
            BoChonNguyenLieu();
            DanhDauSua();
        }

        /// <summary>
        /// ComboBox có DataSource đôi khi nhảy về dòng đầu ở lần đặt -1 thứ nhất, nên đặt hai lần
        /// để không thêm nhầm nguyên liệu đầu danh sách.
        /// </summary>
        private void BoChonNguyenLieu()
        {
            _cboNguyenLieu.SelectedIndex = -1;
            _cboNguyenLieu.SelectedIndex = -1;
            _cboNguyenLieu.Text = "";
            _lblDonVi.Text = "—";
        }

        private void XoaDong()
        {
            if (_dgv.CurrentRow?.DataBoundItem is not Dong d) return;
            _dong.Remove(d);
            DanhDauSua();
        }

        private void KiemTraDinhLuong(object? sender, DataGridViewCellValidatingEventArgs e)
        {
            if (_dgv.Columns[e.ColumnIndex].Name != nameof(Dong.DinhLuong) || !_dgv.IsCurrentCellInEditMode) return;
            // Chỉ nhận dấu thập phân theo máy (vi-VN là dấu phẩy) để "0.5" không bị hiểu nhầm thành 5.
            bool ok = decimal.TryParse(Convert.ToString(e.FormattedValue), NumberStyles.AllowDecimalPoint,
                                       CultureInfo.CurrentCulture, out decimal v) && v > 0;
            if (ok) return;
            e.Cancel = true;
            _dgv.Rows[e.RowIndex].ErrorText = "Định lượng phải là số lớn hơn 0 (phần thập phân dùng dấu phẩy, ví dụ 0,5). Nhấn Esc để hoàn lại.";
        }

        private async void Luu()
        {
            if (!_dgv.EndEdit()) return;   // ô đang sửa chưa hợp lệ
            try
            {
                _btnLuu.Enabled = false;
                await _menu.LuuCongThucAsync(_maSanPham, _dong.Select(d => (d.MaNguyenLieu, d.DinhLuong)).ToList());
                _daSua = false;
                DaLuu = true;
                TinhLai();
                _lblTomTat.ForeColor = Theme.Success;
                _lblTomTat.Text = $"Đã lưu công thức \"{_tenMon}\" lúc {DateTime.Now:HH:mm:ss}.\nTừ đơn kế tiếp, kho sẽ trừ theo công thức này.";
            }
            catch (Exception ex)
            {
                _btnLuu.Enabled = true;
                Msg.Loi(ex);
            }
        }
    }
}
