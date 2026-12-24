using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Domain;

namespace QuanLyCuaHangBanhMi.Forms
{
    /// <summary>
    /// Form tùy chỉnh món kiểu POS: nhóm tùy chọn dạng ô lớn (mức cay/đá, topping…), nút Thêm.
    /// </summary>
    public sealed partial class FormTuyChinhMon : Form
    {
        // Màu lấy từ AppTheme: ô đang chọn tô magenta nhạt + viền magenta (thay cho xanh dương riêng).
        private static readonly Color SelectFill = QuanLyCuaHangBanhMi.UI.AppTheme.PrimarySelect;
        private static readonly Color SelectBorder = QuanLyCuaHangBanhMi.UI.AppTheme.Primary;
        private static readonly Color TileBorder = Color.FromArgb(210, 214, 220);
        private static readonly Color TextDark = QuanLyCuaHangBanhMi.UI.AppTheme.Text;
        private static readonly Color TextMuted = QuanLyCuaHangBanhMi.UI.AppTheme.TextMuted;
        private static readonly Color Success = QuanLyCuaHangBanhMi.UI.AppTheme.Success;

        private readonly CultureInfo _vn;
        private readonly List<OptionSection> _sections = new();
        private decimal _giaBan;
        private DataTable _promoTable = new();
        private decimal _cartNenBefore;
        private bool _isPos = true;
        private bool _isCombo;
        private int _quantity = 1;
        private int _maxQty = 99;

        public string NoteText => BuildNote();
        public int Quantity => _quantity;
        public decimal ExtraPrice => SelectedExtrasTotal();
        public decimal UnitPrice => _giaBan + ExtraPrice;
        /// <summary>Các tùy chọn (topping) khách đã chọn, không gồm lựa chọn mặc định.</summary>
        public IReadOnlyList<TuyChonMon> SelectedOptions =>
            _sections.SelectMany(s => s.Items).Where(i => i.Selected && !i.Item.MacDinh).Select(i => i.Item).ToList();
        public int? SuggestedPromoId { get; private set; }

        public FormTuyChinhMon()
        {
            _vn = new CultureInfo("vi-VN");
            InitializeComponent();
            Localization.UiTranslator.Apply(this); // dịch giao diện theo ngôn ngữ đang chọn
            // Nút "Thêm" là hành động chính duy nhất của hộp thoại: magenta đặc như mọi nút chính khác.
            Font fontThem = btnThem.Font;
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleButton(btnThem, QuanLyCuaHangBanhMi.UI.AppTheme.ButtonKind.Primary);
            btnThem.Font = fontThem;                 // giữ chữ lớn cho màn hình cảm ứng
            btnThem.FlatAppearance.BorderSize = 0;
            ApplyBorderlessChrome();
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                SeedDesignerPreview();
        }

        /// <summary>
        /// Mở form cho một món. Danh sách tùy chọn do chính món tạo ra (mon.TaoNhomTuyChon) —
        /// đồ uống, bánh mì, combo mỗi loại trả về nhóm khác nhau.
        /// </summary>
        public FormTuyChinhMon(
            SanPhamBanHang mon,
            decimal? coTheBan,
            decimal cartNenBefore,
            DataTable promoTable,
            bool isPosSource,
            CultureInfo? vnCulture = null)
        {
            _vn = vnCulture ?? new CultureInfo("vi-VN");
            InitializeComponent();
            Localization.UiTranslator.Apply(this); // dịch giao diện theo ngôn ngữ đang chọn
            // Nút "Thêm" là hành động chính duy nhất của hộp thoại: magenta đặc như mọi nút chính khác.
            Font fontThem = btnThem.Font;
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleButton(btnThem, QuanLyCuaHangBanhMi.UI.AppTheme.ButtonKind.Primary);
            btnThem.Font = fontThem;                 // giữ chữ lớn cho màn hình cảm ứng
            btnThem.FlatAppearance.BorderSize = 0;
            ApplyBorderlessChrome();

            _giaBan = mon.GiaBan;
            _promoTable = promoTable;
            _cartNenBefore = cartNenBefore;
            _isPos = isPosSource;
            _isCombo = !mon.TinhVaoNenKhuyenMai;
            _maxQty = coTheBan.HasValue ? Math.Max(1, (int)Math.Floor(coTheBan.Value)) : 99;
            _quantity = 1;

            lblTitle.Text = L.F("{0}  {1}đ", mon.TenSanPham.ToUpperInvariant(), mon.GiaBan.ToString("N0", _vn));
            foreach (NhomTuyChon nhom in mon.TaoNhomTuyChon())
                _sections.Add(new OptionSection(nhom));
            RenderSections();
            UpdateQtyUi();
            RefreshPromoHint();
        }

        private void ApplyBorderlessChrome()
        {
            FormBorderStyle = FormBorderStyle.None;
            ControlBox = false;
            Padding = new Padding(1);
            Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(180, 180, 180), 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            };
        }

        private int S(int value) => (int)Math.Round(value * DeviceDpi / 96f);

        private void btnThem_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnClose_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            }
            return base.ProcessDialogKey(keyData);
        }

        private void btnQtyMinus_Click(object? sender, EventArgs e)
        {
            if (_quantity <= 1) return;
            _quantity--;
            UpdateQtyUi();
            RefreshPromoHint();
        }

        private void btnQtyPlus_Click(object? sender, EventArgs e)
        {
            if (_quantity >= _maxQty) return;
            _quantity++;
            UpdateQtyUi();
            RefreshPromoHint();
        }

        private void UpdateQtyUi()
        {
            lblQtyValue.Text = _quantity.ToString(_vn);
            btnQtyMinus.Enabled = _quantity > 1;
            btnQtyPlus.Enabled = _quantity < _maxQty;
            decimal total = UnitPrice * _quantity;
            btnThem.Text = L.F("Thêm  ·  {0}đ", total.ToString("N0", _vn));
        }

        private void SeedDesignerPreview()
        {
            _sections.Clear();
            foreach (NhomTuyChon nhom in DanhMucTuyChon.DoUong())
                _sections.Add(new OptionSection(nhom));
            RenderSections();
        }

        private void RenderSections()
        {
            flpSections.SuspendLayout();
            flpSections.Controls.Clear();
            int contentW = Math.Max(S(280), pnlScroll.ClientSize.Width - flpSections.Padding.Horizontal - S(8));

            foreach (var section in _sections)
            {
                flpSections.Controls.Add(new Label
                {
                    AutoSize = true,
                    Text = section.Title,
                    Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
                    ForeColor = TextDark,
                    Margin = new Padding(0, S(10), 0, S(6))
                });

                int gap = S(8);
                int tileH = S(72);

                if (section.Exclusive)
                {
                    // 1 hàng cố định: TableLayoutPanel — không bị FlowLayout xuống dòng
                    int cols = Math.Clamp(section.Items.Count, 1, 4);
                    var table = new TableLayoutPanel
                    {
                        ColumnCount = cols,
                        RowCount = 1,
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        Margin = new Padding(0, 0, 0, S(4)),
                        Width = contentW,
                        Padding = Padding.Empty
                    };
                    for (int c = 0; c < cols; c++)
                        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cols));
                    table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                    for (int i = 0; i < section.Items.Count && i < cols; i++)
                    {
                        var tile = CreateTile(section, section.Items[i], 0, tileH);
                        tile.Dock = DockStyle.Fill;
                        tile.Margin = new Padding(0, 0, i < cols - 1 ? gap : 0, gap);
                        table.Controls.Add(tile, i, 0);
                    }
                    flpSections.Controls.Add(table);
                }
                else
                {
                    int cols = 4;
                    int tileW = Math.Max(S(100), (contentW - gap * cols) / cols);
                    var grid = new FlowLayoutPanel
                    {
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        WrapContents = true,
                        Margin = new Padding(0, 0, 0, S(4)),
                        MaximumSize = new Size(contentW, 0),
                        MinimumSize = new Size(contentW, 0),
                        Width = contentW
                    };
                    foreach (var item in section.Items)
                    {
                        var tile = CreateTile(section, item, tileW, tileH);
                        grid.Controls.Add(tile);
                    }
                    flpSections.Controls.Add(grid);
                }
            }

            if (_sections.Count == 0)
            {
                flpSections.Controls.Add(new Label
                {
                    AutoSize = true,
                    Text = L.T("Không có tùy chọn — bấm Thêm để đưa món vào đơn."),
                    ForeColor = TextMuted,
                    Margin = new Padding(0, S(12), 0, 0)
                });
            }

            flpSections.ResumeLayout();
        }

        private Control CreateTile(OptionSection section, OptionItem item, int w, int h)
        {
            var tile = new Panel
            {
                Size = w > 0 ? new Size(w, h) : new Size(S(120), h),
                MinimumSize = new Size(0, h),
                Margin = new Padding(0, 0, S(8), S(8)),
                Cursor = Cursors.Hand,
                Tag = (section, item),
                BackColor = item.Selected ? SelectFill : Color.White
            };
            tile.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new Rectangle(0, 0, tile.Width - 1, tile.Height - 1);
                using var path = Rounded(rect, S(8));
                using var brush = new SolidBrush(item.Selected ? SelectFill : Color.White);
                using var pen = new Pen(item.Selected ? SelectBorder : TileBorder, item.Selected ? 2f : 1f);
                g.FillPath(brush, path);
                g.DrawPath(pen, path);

                var nameRect = new Rectangle(S(8), S(8), tile.Width - S(16), S(34));
                TextRenderer.DrawText(g, item.Label, new Font("Segoe UI", 9F), nameRect, TextDark,
                    TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix);

                string price = item.ExtraPrice <= 0 ? L.T("0đ") : item.ExtraPrice.ToString("N0", _vn) + "đ";
                var priceRect = new Rectangle(S(8), tile.Height - S(28), tile.Width - S(16), S(22));
                TextRenderer.DrawText(g, price, new Font("Segoe UI Semibold", 10F, FontStyle.Bold), priceRect, TextDark,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            tile.Click += (_, _) => ToggleItem(section, item);
            return tile;
        }

        private void ToggleItem(OptionSection section, OptionItem item)
        {
            if (section.Exclusive)
            {
                // Bấm lại ô đang chọn → bỏ chọn (về mặc định ẩn)
                bool turnOff = item.Selected;
                foreach (var o in section.Items) o.Selected = !turnOff && o == item;
            }
            else
            {
                item.Selected = !item.Selected;
            }
            // "Không chà bông" và "Thêm chà bông" không thể cùng chọn: chọn cái này thì bỏ cái kia.
            if (item.Selected && item.Item.ThanhPhan is string tp)
                foreach (var o in _sections.SelectMany(s => s.Items))
                    if (o != item && o.Item.ThanhPhan == tp) o.Selected = false;
            RenderSections();
            UpdateQtyUi();
            RefreshPromoHint();
        }

        private static GraphicsPath Rounded(Rectangle r, int radius)
        {
            float d = Math.Max(1, radius * 2);
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private decimal SelectedExtrasTotal() =>
            _sections.SelectMany(s => s.Items).Where(i => i.Selected).Sum(i => i.ExtraPrice);

        private string BuildNote()
        {
            var lines = new List<string>();
            foreach (var section in _sections)
            {
                foreach (var item in section.Items.Where(i => i.Selected))
                {
                    // Exclusive mặc định (option đầu / Cay vừa / Mặc định) không ghi vào đơn
                    if (item.Item.MacDinh) continue;
                    lines.Add(item.Item.DongGhiChu(_vn));
                }
            }
            string note = string.Join("\n", lines);
            return note.Length <= 255 ? note : note[..255];
        }

        private void RefreshPromoHint()
        {
            SuggestedPromoId = null;
            if (!_isPos)
            {
                lblPromo.Visible = false;
                return;
            }

            decimal addNen = _isCombo ? 0 : UnitPrice * _quantity;
            decimal nen = _cartNenBefore + addNen;
            int? bestId = null;
            decimal best = 0;
            string? bestName = null;
            foreach (DataRow p in _promoTable.Rows)
            {
                decimal d = FormOrder.CalculatePromoDiscount(p, nen);
                if (d > best)
                {
                    best = d;
                    bestId = p.Field<int>("MaKhuyenMai");
                    bestName = p.Field<string>("TenKhuyenMai");
                }
            }

            if (bestId.HasValue && best > 0)
            {
                SuggestedPromoId = bestId;
                lblPromo.Visible = true;
                lblPromo.ForeColor = Success;
                lblPromo.Text = L.F("🎁 {0} (−{1} đ)", bestName, best.ToString("N0", _vn));
            }
            else
            {
                // Không hiện chữ cảnh báo — chỉ hiện khi thực sự có KM áp dụng
                lblPromo.Visible = false;
                lblPromo.Text = "";
            }
        }

        /// <summary>Nhóm tùy chọn trên form: bọc NhomTuyChon của Domain + trạng thái chọn của giao diện.</summary>
        private sealed class OptionSection
        {
            public OptionSection(NhomTuyChon nhom)
            {
                Title = nhom.Ten;
                Exclusive = nhom.ChiChonMot;
                Items = nhom.TuyChon.Select(t => new OptionItem(t)).ToList();
            }

            public string Title { get; }
            public bool Exclusive { get; }
            public List<OptionItem> Items { get; }
        }

        /// <summary>Một ô tùy chọn: TuyChonMon (dữ liệu) + đang được chọn hay không (giao diện).</summary>
        private sealed class OptionItem
        {
            public OptionItem(TuyChonMon item)
            {
                Item = item;
                Selected = item.MacDinh;
            }

            public TuyChonMon Item { get; }
            public string Label => Item.Ten;
            public decimal ExtraPrice => Item.GiaThem;
            public bool Selected { get; set; }
        }
    }
}
