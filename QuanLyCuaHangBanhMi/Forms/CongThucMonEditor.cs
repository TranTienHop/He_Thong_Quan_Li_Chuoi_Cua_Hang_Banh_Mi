using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Domain;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.UI_QLKho;

namespace QuanLyCuaHangBanhMi.Forms
{
    /// <summary>
    /// Khung xem và sửa công thức của một món: nguyên liệu và định lượng cho 1 phần.
    /// Trang Thực đơn → Công thức chỉ dùng phần công thức; cửa sổ mở từ Thực đơn → Sản phẩm có thêm bảng
    /// tính thử "bán N phần thì tồn kho còn bao nhiêu". Phần tính thử chỉ để xem; kho chỉ bị trừ thật khi thanh toán
    /// hóa đơn (OrderRepository.DeductStock).
    /// </summary>
    public sealed class CongThucMonEditor : UserControl
    {
        /// <summary>Một dòng trên lưới: định lượng sửa được, ba cột tồn kho tự tính lại.</summary>
        private sealed class Dong
        {
            public int MaNguyenLieu { get; init; }
            public string TenNguyenLieu { get; init; } = "";
            public string TenDonVi { get; init; } = "";
            public LoaiThanhPhan? Loai { get; init; }
            public decimal DinhLuong { get; set; }
            public decimal TonHienTai { get; set; }
            public decimal TruKho { get; set; }
            public decimal TonMoi { get; set; }
        }

        private readonly MenuService _menu;
        private readonly bool _hienTonKho;
        private int _maSanPham;
        private string _tenMon = "";
        private readonly BindingList<Dong> _dong = new();
        private Dictionary<int, decimal> _ton = new();
        private List<NguyenLieuLuaChon> _tatCaNguyenLieu = new();
        private SanPhamBanHang? _mon;
        private bool _dangNap, _daSua;
        private int _lanTon, _lanMo;
        private decimal _dinhLuongTruocKhiSua;

        private readonly ComboBox _cboChiNhanh = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280 };
        private readonly NumericUpDown _numSoPhan = new() { Minimum = 1, Maximum = 10000, Value = 1, Width = 90 };
        private readonly ComboBox _cboNguyenLieu = new()
        {
            Width = 260, DropDownStyle = ComboBoxStyle.DropDown,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems
        };
        private readonly NumericUpDown _numDinhLuong = new() { Minimum = 0, Maximum = 100000, DecimalPlaces = 3, Width = 110 };
        private readonly Label _lblDonVi = new() { AutoSize = true, Text = "—" };
        private readonly DataGridView _dgv = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        private readonly Label _lblTomTat = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        private readonly TableLayoutPanel _khung = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12) };
        private readonly Button _btnLuu = new() { Text = "Lưu công thức", Width = 150, Enabled = false };

        /// <summary>Vừa lưu xong một công thức (màn hình chứa khung này cần nạp lại danh sách).</summary>
        public event EventHandler? DaLuu;

        /// <summary>Có thay đổi chưa lưu.</summary>
        public bool CoThayDoi => _daSua || _dgv.IsCurrentCellDirty;

        /// <summary>Đang mở công thức của một món.</summary>
        public bool DangMo => _maSanPham > 0;

        /// <summary>Đang ghi xuống CSDL: chưa được đổi món hay đóng.</summary>
        public bool DangLuu { get; private set; }

        /// <param name="hienTonKho">Có hiện phần tính thử tồn kho hay chỉ hiện công thức.</param>
        /// <param name="nutThem">Nút của màn hình chứa khung (ví dụ Đóng), xếp cạnh nút Lưu.</param>
        public CongThucMonEditor(MenuService menu, bool hienTonKho, Button? nutThem = null)
        {
            _menu = menu;
            _hienTonKho = hienTonKho;
            DungGiaoDien(nutThem);
            DongMon();

            _cboChiNhanh.SelectedIndexChanged += (_, _) => { if (!_dangNap) NapTon(); };
            _numSoPhan.ValueChanged += (_, _) => TinhLai();
            _cboNguyenLieu.SelectedIndexChanged += (_, _) =>
                _lblDonVi.Text = _cboNguyenLieu.SelectedItem is NguyenLieuLuaChon nl ? nl.TenDonVi : "—";
            _btnLuu.Click += (_, _) => Luu();
            _dgv.CellValidating += KiemTraDinhLuong;
            _dgv.CellBeginEdit += (_, e) =>
                _dinhLuongTruocKhiSua = (_dgv.Rows[e.RowIndex].DataBoundItem as Dong)?.DinhLuong ?? 0;
            _dgv.CellEndEdit += (_, e) =>
            {
                _dgv.Rows[e.RowIndex].ErrorText = "";
                // Chỉ bấm vào ô rồi thoát ra thì không tính là đã sửa.
                if (_dgv.Rows[e.RowIndex].DataBoundItem is Dong d && d.DinhLuong != _dinhLuongTruocKhiSua) DanhDauSua();
            };
            _dgv.DataError += (_, e) => e.ThrowException = false;
            _dgv.CellFormatting += ToMauTonMoi;
        }

        /// <summary>true nếu được phép bỏ công thức đang mở (không có thay đổi, hoặc người dùng đồng ý bỏ).</summary>
        public bool XacNhanBo()
        {
            if (DangLuu || !_dgv.EndEdit()) return false;   // ô đang sửa chưa hợp lệ
            return !_daSua || Msg.Hoi($"Công thức \"{_tenMon}\" đang sửa chưa được lưu.\nBỏ các thay đổi?", "Bỏ thay đổi", phaHuy: true);
        }

        // ------------------------------------------------------------------ giao diện

        private void DungGiaoDien(Button? nutThem)
        {
            Font = Theme.Base;
            BackColor = Theme.Background;

            var btnThem = new Button { Text = "Thêm", Width = 90 };
            var btnXoa = new Button { Text = "Xóa dòng", Width = 110 };
            btnThem.StylePrimary(); _btnLuu.StylePrimary(); btnXoa.StyleSecondary();
            foreach (Button? b in new[] { btnThem, btnXoa, _btnLuu, nutThem })
            {
                if (b == null) continue;
                b.MinimumSize = b.Size;   // màn hình phóng to chữ thì nút nở theo, không bị cắt chữ
                b.AutoSize = true;
            }
            btnThem.Click += (_, _) => ThemDong();
            btnXoa.Click += (_, _) => XoaDong();

            _dgv.ApplyTheme();
            _dgv.ReadOnly = false;
            _dgv.AllowUserToAddRows = false;
            _dgv.AllowUserToDeleteRows = false;
            ThemCot(nameof(Dong.TenNguyenLieu), "Nguyên liệu", 155);
            ThemCot(nameof(Dong.TenDonVi), "Đơn vị", 72);
            ThemCot(nameof(Dong.DinhLuong), _hienTonKho ? "Lượng/phần" : "Định lượng / 1 phần", 112, "0.######", choSua: true);
            if (_hienTonKho)
            {
                ThemCot(nameof(Dong.TonHienTai), "Tồn hiện tại", 118, "#,##0.###");
                ThemCot(nameof(Dong.TruKho), "Trừ kho", 85, "#,##0.###");
                ThemCot(nameof(Dong.TonMoi), "Tồn mới", 88, "#,##0.###");
            }
            _dgv.DataSource = _dong;

            var them = Hang(Nhan("Nguyên liệu"), _cboNguyenLieu, Nhan("Định lượng"), _numDinhLuong, _lblDonVi, btnThem, btnXoa);
            _lblDonVi.Margin = new Padding(0, 9, 12, 0);

            var phai = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, AutoSize = true };
            if (nutThem != null) phai.Controls.Add(nutThem);
            phai.Controls.Add(_btnLuu);
            var chan = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            chan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            chan.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            chan.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            chan.Controls.Add(_lblTomTat, 0, 0);
            chan.Controls.Add(phai, 1, 0);

            _khung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _khung.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _khung.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _khung.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _khung.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            _khung.Controls.Add(them, 0, 0);
            if (_hienTonKho)
                _khung.Controls.Add(Hang(Nhan("Tính thử tại"), _cboChiNhanh, Nhan("khi bán"), _numSoPhan, Nhan("phần")), 0, 1);
            _khung.Controls.Add(_dgv, 0, 2);
            _khung.Controls.Add(chan, 0, 3);
            Controls.Add(_khung);
        }

        private static Label Nhan(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(0, 9, 6, 0) };

        private static FlowLayoutPanel Hang(params Control[] o)
        {
            var p = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6),
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink   // hẹp thì tự xuống dòng
            };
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

        /// <summary>Không mở món nào: khung trống và bị khóa.</summary>
        public void DongMon()
        {
            _lanMo++;   // bỏ kết quả của lần mở đang chờ
            _maSanPham = 0;
            _tenMon = "";
            _daSua = false;
            _dong.Clear();
            _btnLuu.Enabled = false;
            _khung.Enabled = false;
            _lblTomTat.ForeColor = Theme.Muted;
            _lblTomTat.Text = "Chọn một món để xem công thức.";
        }

        /// <summary>
        /// Đọc công thức của món và đưa lên lưới. Đọc lỗi thì đóng món lại và trả về false: nếu cho sửa tiếp
        /// trên lưới trống, lần lưu sau sẽ ghi đè mất công thức cũ.
        /// </summary>
        public async Task<bool> MoMonAsync(int maSanPham, string tenMon)
        {
            DongMon();
            int lan = _lanMo;
            _lblTomTat.Text = "Đang tải công thức…";
            try
            {
                List<LuaChon>? chiNhanh = _hienTonKho && _cboChiNhanh.DataSource == null
                    ? (await _menu.ChiNhanhLuaChonAsync()).Where(c => c.Ma > 0).ToList() : null;
                SanPhamBanHang mon = await _menu.MonAsync(maSanPham);
                List<NguyenLieuLuaChon> nguyenLieu = await _menu.NguyenLieuLuaChonAsync();
                List<CongThucDong> congThuc = await _menu.CongThucAsync(maSanPham);
                if (lan != _lanMo || IsDisposed) return false;   // đã chuyển sang món khác trong lúc chờ

                _dangNap = true;
                if (chiNhanh != null)
                {
                    _cboChiNhanh.BindList(chiNhanh, nameof(LuaChon.TenHienThi), nameof(LuaChon.Ma));
                    if (chiNhanh.Any(c => c.Ma == UserSession.MaChiNhanh)) _cboChiNhanh.SelectedValue = UserSession.MaChiNhanh;
                    _cboChiNhanh.Enabled = UserSession.IsAdmin;
                }

                // Chỉ đưa vào danh sách những nguyên liệu hợp với loại món (bánh mì thì không có đá, đào ngâm…).
                _mon = mon;
                _tatCaNguyenLieu = nguyenLieu;
                _cboNguyenLieu.BindList(nguyenLieu.Where(n => mon.NhanNguyenLieu(n.Loai)).ToList(),
                    nameof(NguyenLieuLuaChon.TenNguyenLieu), nameof(NguyenLieuLuaChon.MaNguyenLieu));
                BoChonNguyenLieu();
                _numDinhLuong.Value = 0;

                foreach (CongThucDong c in congThuc)
                    _dong.Add(new Dong
                    {
                        MaNguyenLieu = c.MaNguyenLieu, TenNguyenLieu = c.TenNguyenLieu,
                        TenDonVi = c.TenDonVi, Loai = c.Loai, DinhLuong = c.SoLuongTrenMotPhan
                    });
                _maSanPham = maSanPham;
                _tenMon = tenMon;
                _khung.Enabled = true;
            }
            catch (Exception ex)
            {
                if (lan != _lanMo || IsDisposed) return false;
                DongMon();
                Msg.Loi(ex);
                return false;
            }
            finally { _dangNap = false; }
            NapTon();
            return true;
        }

        private async void NapTon()
        {
            if (!_hienTonKho || _cboChiNhanh.SelectedValue is not int maChiNhanh) { TinhLai(); return; }
            int lan = ++_lanTon;
            try
            {
                var ton = await _menu.TonNguyenLieuAsync(maChiNhanh);
                if (lan != _lanTon || IsDisposed) return;   // đã chọn chi nhánh khác trong lúc chờ
                _ton = ton;
            }
            catch (Exception ex) { Msg.Loi(ex); }
            TinhLai();
        }

        /// <summary>Tồn mới = tồn hiện tại − định lượng × số phần (làm tròn 3 số lẻ như cột tồn trong CSDL).</summary>
        private void TinhLai()
        {
            if (_maSanPham == 0) return;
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
            string? saiLoai = _mon?.KiemTraCongThuc(_dong.Select(d => (d.TenNguyenLieu, d.Loai)));
            if (saiLoai != null)
            {
                _lblTomTat.ForeColor = Theme.Danger;
                _lblTomTat.Text = saiLoai + "\nHãy chọn dòng tô đỏ, bấm Xóa dòng rồi lưu lại.";
                return;
            }
            if (!_hienTonKho)
            {
                _lblTomTat.ForeColor = Theme.Warning;
                _lblTomTat.Text = _daSua ? "● Có thay đổi chưa lưu." : "";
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
            if (e.RowIndex < 0) return;
            if (_dgv.Rows[e.RowIndex].DataBoundItem is Dong d && _mon?.NhanNguyenLieu(d.Loai) == false)
            {
                e.CellStyle!.ForeColor = e.CellStyle.SelectionForeColor = Theme.Danger;   // nguyên liệu không hợp loại món
                return;
            }
            if (_dgv.Columns[e.ColumnIndex].Name != nameof(Dong.TonMoi)) return;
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
                string go = _cboNguyenLieu.Text.Trim();
                NguyenLieuLuaChon? khongHop = _tatCaNguyenLieu.FirstOrDefault(n => string.Equals(n.TenNguyenLieu, go, StringComparison.CurrentCultureIgnoreCase));
                Msg.Bao((khongHop != null ? _mon?.KiemTraCongThuc(new[] { (khongHop.TenNguyenLieu, khongHop.Loai) }) : null)
                    ?? "Hãy chọn nguyên liệu trong danh sách.");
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
                TenDonVi = nl.TenDonVi, Loai = nl.Loai, DinhLuong = _numDinhLuong.Value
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
            if (_maSanPham == 0 || !_dgv.EndEdit()) return;   // ô đang sửa chưa hợp lệ
            try
            {
                _btnLuu.Enabled = false;
                _khung.Enabled = false;   // không cho sửa hay đổi món giữa lúc đang lưu
                DangLuu = true;
                await _menu.LuuCongThucAsync(_maSanPham, _dong.Select(d => (d.MaNguyenLieu, d.DinhLuong)).ToList());
                _daSua = false;
                TinhLai();
                _lblTomTat.ForeColor = Theme.Success;
                _lblTomTat.Text = $"Đã lưu công thức \"{_tenMon}\" lúc {DateTime.Now:HH:mm:ss}.\nTừ đơn kế tiếp, kho sẽ trừ theo công thức này.";
                DaLuu?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                _btnLuu.Enabled = true;
                Msg.Loi(ex);
            }
            finally
            {
                DangLuu = false;
                _khung.Enabled = true;
            }
        }
    }
}
