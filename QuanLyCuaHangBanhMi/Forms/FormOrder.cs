using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Domain;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.Services.Abstractions;

namespace QuanLyCuaHangBanhMi.Forms
{
    /// <summary>
    /// Màn hình nhân viên order món cho khách: chọn món → giỏ hàng → khuyến mãi / điểm → thanh toán.
    /// Lưu HoaDon + ChiTiet_HoaDon + ThanhToan_HoaDon và trừ kho theo công thức trong 1 transaction.
    /// </summary>
    public partial class FormOrder : Form
    {
        // Quy định tích/đổi điểm và phí ship đọc từ bảng CauHinh_BanHang (không viết cứng trong form).
        private QuyDinhBanHang _quyDinh = QuyDinhBanHang.MacDinh;

        private static readonly Color Amber = QuanLyCuaHangBanhMi.UI.AppTheme.Primary;
        private static readonly Color AmberDark = QuanLyCuaHangBanhMi.UI.AppTheme.PrimaryDark;
        private static readonly Color AmberLight = QuanLyCuaHangBanhMi.UI.AppTheme.PrimaryLight;
        private static readonly Color AmberSelect = QuanLyCuaHangBanhMi.UI.AppTheme.PrimarySelect;
        private static readonly Color CheckoutYellow = QuanLyCuaHangBanhMi.UI.AppTheme.Primary;
        private static readonly Color PageBack = Color.FromArgb(244, 245, 247);
        private static readonly Color MenuBack = Color.FromArgb(248, 246, 242);
        private static readonly Color TextDark = Color.FromArgb(44, 62, 80);
        private static readonly Color TextMuted = Color.FromArgb(127, 140, 141);
        private static readonly Color Danger = QuanLyCuaHangBanhMi.UI.AppTheme.Danger;
        private static readonly Color Success = QuanLyCuaHangBanhMi.UI.AppTheme.Success;
        private static readonly Color BorderGray = Color.FromArgb(214, 219, 223);
        private static readonly Color NavSidebar = QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar;
        private static readonly Color NavActive = QuanLyCuaHangBanhMi.UI.AppTheme.Primary;

        /// <summary>OOP: phụ thuộc interface nghiệp vụ (POS), không gọi thẳng Repository.</summary>
        private readonly IOrderService _orderService = new OrderServiceImpl();

        /// <summary>Sidebar hamburger — Dock Left, đẩy UI bán hàng sang phải.</summary>
        private Panel? _navFlyout;
        private static readonly Color[] CategoryPalette =
        {
            QuanLyCuaHangBanhMi.UI.AppTheme.Primary, Color.FromArgb(124, 58, 237), Color.FromArgb(13, 148, 136),
            Color.FromArgb(37, 99, 235), Color.FromArgb(22, 163, 74), Color.FromArgb(225, 29, 72),
            Color.FromArgb(100, 116, 139), Color.FromArgb(202, 138, 4), Color.FromArgb(8, 145, 178)
        };

        private static (string Code, string Text)[] OrderSources => new (string Code, string Text)[]
        {
            ("POS", L.T("Tại quầy")), ("Grab", "GrabFood"), ("ShopeeFood", "ShopeeFood")
        };

        private readonly CultureInfo _vnCulture = new CultureInfo("vi-VN");
        /// <summary>Đơn hàng đang bán (DonHang ◆ ChiTietDonHang ◇ SanPhamBanHang) — thay cho DataTable giỏ hàng.</summary>
        private readonly DonHang _donHang = new DonHang();
        private DataTable _productTable = new DataTable();
        private DataTable _promoTable = new DataTable();
        private readonly Dictionary<int, Color> _categoryColors = new();
        private readonly List<ParkedOrder> _parkedOrders = new();
        private readonly Font _cartNameFont = new Font("Segoe UI Semibold", 10F);
        private readonly Font _cartNoteFont = new Font("Segoe UI", 8.5F, FontStyle.Italic);
        private readonly Font _emptyCartFont = new Font("Segoe UI", 10.5F, FontStyle.Italic);

        // Chi nhánh của nhân viên đăng nhập
        private int _maChiNhanh;
        private string _maCodeChiNhanh = "";
        private string _tenChiNhanh = "";
        private string _shiftText = "";

        // Trạng thái đơn đang order
        private int _selectedCategoryId;
        private string _orderType = "MangDi";
        private int? _tableNo; // 1–4 bàn vỉa hè khi Tại bàn
        private string _paymentMethod = "TienMat";
        private FlowLayoutPanel flpTables = null!;
        private readonly List<Button> _tableButtons = new();
        private int? _maKhuyenMai;
        // Khách hàng của đơn: đọc từ đối tượng KhachHangThanhVien thay vì 4 biến rời.
        private int? _maKhachHang => _donHang.KhachHang?.MaKhachHang;
        private string _tenKhachHang => _donHang.KhachHang?.HoTen ?? "";
        private decimal _phanTramGiamHang => _donHang.KhachHang?.PhanTramGiam ?? 0;
        private bool _isRecalculating;
        private bool _skipCloseConfirm;
        private Size _lastTileSize;
        private decimal _lastQuickCashTotal = -1;

        // Kết quả tính tiền gần nhất
        private decimal _tienHang, _tienGiamKhuyenMai, _tienGiamHang, _tienDoiDiem, _phiShip, _tongThanhToan;
        private int _diemTru, _diemCong;

        private bool _isFittingCategories;
        private string _customerInfoText = "";

        // Khu thanh toán kiểu POS (build động trong RebuildCheckoutPanel)
        private TextBox txtVoucherCode = null!;
        private TextBox txtBillNote = null!;
        private CheckBox chkEInvoice = null!;
        private TextBox txtSubtotalBox = null!;
        private TextBox txtDiscountBox = null!;
        private TextBox txtPayableBox = null!;
        private TextBox txtChangeBox = null!;
        private FlowLayoutPanel flpPayRadios = null!;
        private readonly List<RadioButton> _payRadios = new();

        /// <summary>true khi người dùng bấm Đăng xuất (FormMain / Program quay lại màn hình đăng nhập).</summary>
        public bool IsLoggedOut { get; private set; }

        /// <summary>Tab FormMain cần mở sau khi đóng Order (0 Tổng quan, 1 Thực đơn … 6 Nhân viên).</summary>
        /// <summary>Mục sidebar người dùng chọn trong menu POS; FormMain mở mục này khi POS đóng.</summary>
        public string? RequestedNavKey { get; private set; }

        private sealed class ParkedOrder
        {
            public DateTime Time { get; init; }
            public DonHang Items { get; init; } = null!;
            public string CustomerPhone { get; init; } = "";
            public string CustomerName { get; init; } = "";
            public string Source { get; init; } = "POS";
            public string OrderType { get; init; } = "MangDi";
            public int? TableNo { get; init; }
            public string Address { get; init; } = "";
            public decimal ShipFee { get; init; }
            public int? PromoId { get; init; }
            public decimal Total { get; init; }
        }

        public FormOrder()
        {
            InitializeComponent();
            Localization.UiTranslator.Apply(this); // dịch giao diện theo ngôn ngữ đang chọn
            QuanLyCuaHangBanhMi.UI.AppTheme.ApplyAppIcon(this);
            GanThanhTieuDe();
            SetupOrderScreen();
            SetupTakeawayHeader();
            RebuildCheckoutPanel();
        }

        #region ======================== TIỆN ÍCH CHUNG ========================
        private Button? _btnPhongTo;

        /// <summary>Bỏ khung Windows; thanh hồng (đơn hàng, đồng hồ) là thanh tiêu đề.</summary>
        private void GanThanhTieuDe()
        {
            FormBorderStyle = FormBorderStyle.None;
            tlpHeader.Padding = new Padding(8, 0, 0, 0);
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(138)));
            tlpHeader.ColumnCount = tlpHeader.ColumnStyles.Count;

            var cumNut = new TableLayoutPanel
            {
                ColumnCount = 3,
                RowCount = 1,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = tlpHeader.BackColor
            };
            cumNut.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            cumNut.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            cumNut.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            cumNut.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));

            cumNut.Controls.Add(NutCuaSo("—", () => WindowState = FormWindowState.Minimized), 0, 0);
            _btnPhongTo = NutCuaSo("□", DoiPhongTo);
            cumNut.Controls.Add(_btnPhongTo, 1, 0);
            var dong = NutCuaSo("✕", Close);
            dong.FlatAppearance.MouseOverBackColor = Color.FromArgb(196, 43, 28);
            dong.FlatAppearance.MouseDownBackColor = Color.FromArgb(160, 30, 20);
            cumNut.Controls.Add(dong, 2, 0);

            tlpHeader.Controls.Add(cumNut, 5, 0);

            // Cột giữa (đang trống): tên tiệm — chi nhánh, thay cho tiêu đề cửa sổ Windows.
            var lblTieuDe = new Label
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(12, 0, 12, 0),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                UseMnemonic = false
            };
            void CapNhatTieuDe() =>
                lblTieuDe.Text = string.IsNullOrWhiteSpace(_tenChiNhanh) ? L.T("BÁNH MÌ NGON") : L.F("BÁNH MÌ NGON  ·  {0}", _tenChiNhanh);
            CapNhatTieuDe();
            TextChanged += (_, _) => CapNhatTieuDe();
            tlpHeader.Controls.Add(lblTieuDe, 2, 0);

            tlpHeader.MouseDown += KeoThanhTieuDe;
            lblTieuDe.MouseDown += KeoThanhTieuDe;
            lblClock.MouseDown += KeoThanhTieuDe;
            Resize += (_, _) =>
            {
                if (_btnPhongTo != null)
                    _btnPhongTo.Text = WindowState == FormWindowState.Maximized ? "❐" : "□";
            };
        }

        private Button NutCuaSo(string text, Action click)
        {
            var nut = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(194, 24, 124),
                Font = new Font("Segoe UI", 11F),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            nut.FlatAppearance.BorderSize = 0;
            nut.FlatAppearance.MouseOverBackColor = Color.FromArgb(158, 16, 101);
            nut.FlatAppearance.MouseDownBackColor = Color.FromArgb(122, 10, 78);
            nut.Click += (_, _) => click();
            return nut;
        }

        private void DoiPhongTo()
        {
            if (WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Normal;
                return;
            }
            MaximizedBounds = Screen.FromHandle(Handle).WorkingArea;
            WindowState = FormWindowState.Maximized;
        }

        private void KeoThanhTieuDe(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (e.Clicks >= 2)
            {
                DoiPhongTo();
                return;
            }
            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }

        /// <summary>Giữ WS_MINIMIZEBOX để bấm biểu tượng trên taskbar vẫn thu nhỏ / khôi phục được cửa sổ không viền.</summary>
        protected override CreateParams CreateParams
        {
            get
            {
                const int wsMinimizeBox = 0x20000;
                var cp = base.CreateParams;
                cp.Style |= wsMinimizeBox;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            MaximizedBounds = Screen.FromHandle(Handle).WorkingArea;
        }

        protected override void WndProc(ref Message m)
        {
            const int wmNcHitTest = 0x84;
            if (m.Msg == wmNcHitTest && WindowState != FormWindowState.Maximized)
            {
                base.WndProc(ref m);
                if ((int)m.Result == 1)
                {
                    Point p = PointToClient(Cursor.Position);
                    const int g = 6;
                    bool left = p.X <= g;
                    bool right = p.X >= ClientSize.Width - g;
                    bool top = p.Y <= g;
                    bool bottom = p.Y >= ClientSize.Height - g;
                    m.Result = (left, right, top, bottom) switch
                    {
                        (true, _, true, _) => (IntPtr)13,
                        (_, true, true, _) => (IntPtr)14,
                        (true, _, _, true) => (IntPtr)16,
                        (_, true, _, true) => (IntPtr)17,
                        (true, _, _, _) => (IntPtr)10,
                        (_, true, _, _) => (IntPtr)11,
                        (_, _, true, _) => (IntPtr)12,
                        (_, _, _, true) => (IntPtr)15,
                        _ => m.Result
                    };
                }
                return;
            }
            base.WndProc(ref m);
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);


        private int S(int value) => (int)Math.Round(value * DeviceDpi / 96f);

        private string Money(decimal value) => value.ToString("N0", _vnCulture) + " đ";

        /// <summary>Hình thức thanh toán đang chọn, dưới dạng đối tượng (đa hình theo lớp con).</summary>
        private ThanhToan HinhThucDangChon => ThanhToan.Tao(_paymentMethod, _tongThanhToan);

        internal static string SourceText(string code) => code switch
        {
            "POS" => L.T("Tại quầy"),
            "Grab" => "GrabFood",
            "ShopeeFood" => "ShopeeFood",
            _ => code
        };

        internal static string OrderTypeText(string code) => code switch
        {
            "TaiQuay" => L.T("Tại bàn"),
            "MangDi" => L.T("Mang về"),
            "GiaoHang" => L.T("Giao hàng"),
            _ => code
        };

        internal static string RemoveDiacritics(string text)
        {
            string normalized = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (char c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC).Replace('đ', 'd').Replace('Đ', 'D').ToLowerInvariant();
        }

        /// <summary>Đổi một dòng khuyến mãi (DataTable của màn hình) sang value object của Domain.</summary>
        internal static KhuyenMaiDonHang ToKhuyenMai(DataRow promo) => new(
            promo.Field<int>("MaKhuyenMai"),
            promo.Field<string>("TenKhuyenMai") ?? "",
            promo.Field<string>("LoaiGiam") ?? "",
            promo.Field<decimal>("GiaTriGiam"),
            promo.IsNull("GiamToiDa") ? null : promo.Field<decimal>("GiamToiDa"),
            promo.Field<decimal>("DonToiThieu"));

        /// <summary>Tiền giảm của một chương trình trên nền khuyến mãi — luật nằm ở Domain.KhuyenMaiDonHang.</summary>
        internal static decimal CalculatePromoDiscount(DataRow promo, decimal nen) => ToKhuyenMai(promo).TinhTienGiam(nen);

        private static Color Blend(Color a, Color b, float amountOfB)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * amountOfB),
                (int)(a.G + (b.G - a.G) * amountOfB),
                (int)(a.B + (b.B - a.B) * amountOfB));
        }

        private static void SetToggleState(Button btn, bool active)
        {
            btn.BackColor = active ? Amber : Color.White;
            btn.ForeColor = active ? Color.White : TextDark;
            btn.FlatAppearance.BorderColor = active ? Amber : BorderGray;
            btn.FlatAppearance.MouseOverBackColor = active ? AmberDark : AmberLight;
        }

        #endregion

        #region ======================== DỰNG GIAO DIỆN ========================

        // Khung giao diện tĩnh nằm trong FormOrder.Designer.cs (mở bằng Designer để kéo thả).
        // Ở đây chỉ còn phần phụ thuộc dữ liệu: bảng giỏ hàng, định dạng vi-VN, danh sách nguồn đơn.
        private void SetupOrderScreen()
        {
            // AutoScaleMode.Dpi không co giãn độ rộng cột / chiều cao tiêu đề / padding của DataGridView
            foreach (DataGridViewColumn col in dgvCart.Columns)
            {
                if (col.AutoSizeMode != DataGridViewAutoSizeColumnMode.Fill) col.Width = S(col.Width);
                var pad = col.DefaultCellStyle.Padding;
                col.DefaultCellStyle.Padding = new Padding(S(pad.Left), S(pad.Top), S(pad.Right), S(pad.Bottom));
            }
            dgvCart.ColumnHeadersHeight = S(dgvCart.ColumnHeadersHeight);
            dgvCart.RowTemplate.Height = S(dgvCart.RowTemplate.Height);

            foreach (DataGridViewColumn col in new DataGridViewColumn[] { colPrice, colQty, colDiscount, colTotal })
                col.HeaderCell.Style.Alignment = col.DefaultCellStyle.Alignment;
            colPrice.DefaultCellStyle.FormatProvider = _vnCulture;
            colDiscount.DefaultCellStyle.FormatProvider = _vnCulture;
            colTotal.DefaultCellStyle.FormatProvider = _vnCulture;

            // Cột: Tên món | Đơn giá | − SL + | Giảm giá | Thành tiền | ⋯
            dgvCart.AutoGenerateColumns = false;
            dgvCart.DataSource = _donHang.ChiTiet;

            cboSource.Items.AddRange(OrderSources.Select(src => (object)src.Text).ToArray());
        }

        /// <summary>Header takeaway-first: Mang về mặc định, Tại bàn + chọn bàn 1–4, Giao ẩn chi tiết tới khi cần.</summary>
        private void SetupTakeawayHeader()
        {
            flpTables = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(S(6), 2, S(4), 2),
                Visible = false
            };
            _tableButtons.Clear();
            for (int i = 1; i <= 4; i++)
            {
                int no = i;
                var btn = new Button
                {
                    Text = L.F("Bàn {0}", no),
                    Tag = no,
                    Size = new Size(S(56), S(30)),
                    Margin = new Padding(1, 1, 1, 1),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    BackColor = Color.White,
                    ForeColor = TextDark,
                    TabStop = false
                };
                btn.FlatAppearance.BorderColor = BorderGray;
                btn.Click += (_, _) => SetTableNo(no);
                _tableButtons.Add(btn);
                flpTables.Controls.Add(btn);
            }

            // Chèn chip bàn ngay sau nút Tại bàn
            int idxTai = flpOrderType.Controls.GetChildIndex(btnTypeTaiQuay);
            flpOrderType.Controls.Add(flpTables);
            flpOrderType.Controls.SetChildIndex(flpTables, idxTai + 1);

            SetOrderType("MangDi");
        }

        private void SetTableNo(int? no)
        {
            _tableNo = no;
            for (int i = 0; i < _tableButtons.Count; i++)
                SetToggleState(_tableButtons[i], _tableNo == i + 1);
        }

        /// <summary>
        /// Khu vực thanh toán/hóa đơn (~40%): hộp vàng (voucher + ghi chú | tổng tiền) + radio TT + nút hành động.
        /// </summary>
        private void RebuildCheckoutPanel()
        {
            Color yellowBorder = QuanLyCuaHangBanhMi.UI.AppTheme.Primary;
            Color yellowBtn = QuanLyCuaHangBanhMi.UI.AppTheme.Primary;
            Color yellowBtnHover = QuanLyCuaHangBanhMi.UI.AppTheme.PrimaryDark;
            Color panelBg = Color.FromArgb(245, 245, 245);

            // Ẩn layout cũ (giữ control để logic cũ vẫn tham chiếu được)
            tlpPaymentOptions.Visible = false;
            tlpTotals.Visible = false;
            btnPayTienMat.Visible = btnPayChuyenKhoan.Visible = btnPayThe.Visible = btnPayVi.Visible = false;
            flpQuickCash.Visible = false;
            lblPoints.Visible = numRedeemPoints.Visible = lblRedeemHint.Visible = false;

            tlpCheckout.SuspendLayout();
            tlpCheckout.Controls.Clear();
            tlpCheckout.ColumnCount = 1;
            tlpCheckout.ColumnStyles.Clear();
            tlpCheckout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpCheckout.RowCount = 3;
            tlpCheckout.RowStyles.Clear();
            tlpCheckout.RowStyles.Add(new RowStyle(SizeType.Percent, 58F)); // hộp hóa đơn
            tlpCheckout.RowStyles.Add(new RowStyle(SizeType.Percent, 27F)); // hình thức TT
            tlpCheckout.RowStyles.Add(new RowStyle(SizeType.Percent, 15F)); // Xóa / Cất / Thanh toán

            // ----- Hộp vàng: trái voucher/ghi chú, phải tổng tiền -----
            var pnlBill = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(S(6)),
                Margin = new Padding(0, 0, 0, S(4))
            };
            pnlBill.Paint += (_, e) =>
            {
                using var pen = new Pen(yellowBorder, 2f);
                e.Graphics.DrawRectangle(pen, 1, 1, pnlBill.Width - 3, pnlBill.Height - 3);
            };

            var tlpBill = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.White,
                Padding = new Padding(S(4))
            };
            tlpBill.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            tlpBill.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));

            // Left: Voucher + Ghi chú + checkbox
            var tlpLeft = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Margin = new Padding(0, 0, S(6), 0)
            };
            tlpLeft.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(78)));
            tlpLeft.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Absolute, S(28)));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Absolute, S(26)));

            tlpLeft.Controls.Add(MakeCaption("Voucher KM"), 0, 0);
            txtVoucherCode = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F),
                Margin = new Padding(0, 1, 0, 1)
            };
            tlpLeft.Controls.Add(txtVoucherCode, 1, 0);

            tlpLeft.Controls.Add(MakeCaption("Ghi chú"), 0, 1);
            txtBillNote = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Segoe UI", 9F),
                Margin = new Padding(0, 2, 0, 2)
            };
            tlpLeft.Controls.Add(txtBillNote, 1, 1);

            chkEInvoice = new CheckBox
            {
                Text = L.T("Xuất Hóa đơn điện tử"),
                AutoSize = true,
                Dock = DockStyle.Left,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = TextDark,
                Margin = new Padding(0)
            };
            tlpLeft.SetColumnSpan(chkEInvoice, 2);
            tlpLeft.Controls.Add(chkEInvoice, 0, 2);

            // Right: totals
            var tlpRight = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                Margin = new Padding(S(4), 0, 0, 0)
            };
            tlpRight.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            tlpRight.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
            for (int i = 0; i < 5; i++)
                tlpRight.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));

            txtSubtotalBox = MakeMoneyBox(readOnly: true);
            txtDiscountBox = MakeMoneyBox(readOnly: true);
            txtPayableBox = MakeMoneyBox(readOnly: true);
            txtCustomerMoney.Parent?.Controls.Remove(txtCustomerMoney);
            txtCustomerMoney.Dock = DockStyle.Fill;
            txtCustomerMoney.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            txtCustomerMoney.TextAlign = HorizontalAlignment.Right;
            txtCustomerMoney.PlaceholderText = "0";
            txtCustomerMoney.Margin = new Padding(0, 1, 0, 1);
            txtChangeBox = MakeMoneyBox(readOnly: true);

            AddBillRow(tlpRight, 0, L.T("Thành tiền"), txtSubtotalBox);
            AddBillRow(tlpRight, 1, L.T("Giảm giá / KM"), txtDiscountBox);
            AddBillRow(tlpRight, 2, L.T("Phải trả"), txtPayableBox);
            AddBillRow(tlpRight, 3, L.T("Tiền khách đưa"), txtCustomerMoney);
            AddBillRow(tlpRight, 4, L.T("Tiền thừa"), txtChangeBox);

            // Overlay mã GD khi không phải tiền mặt
            txtPaymentRef.Parent?.Controls.Remove(txtPaymentRef);
            txtPaymentRef.Dock = DockStyle.Fill;
            txtPaymentRef.Visible = false;
            txtPaymentRef.Margin = new Padding(0, 1, 0, 1);
            // đặt cùng ô với tiền khách đưa — toggle visibility
            var pnlCashOrRef = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 1, 0, 1) };
            txtCustomerMoney.Dock = DockStyle.Fill;
            txtPaymentRef.Dock = DockStyle.Fill;
            pnlCashOrRef.Controls.Add(txtPaymentRef);
            pnlCashOrRef.Controls.Add(txtCustomerMoney);
            tlpRight.Controls.Remove(txtCustomerMoney);
            tlpRight.Controls.Add(pnlCashOrRef, 1, 3);

            tlpBill.Controls.Add(tlpLeft, 0, 0);
            tlpBill.Controls.Add(tlpRight, 1, 0);
            pnlBill.Controls.Add(tlpBill);
            tlpCheckout.Controls.Add(pnlBill, 0, 0);

            // ----- Radio hình thức thanh toán -----
            var pnlPayHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = panelBg,
                Padding = new Padding(S(4), S(2), S(4), S(2)),
                Margin = new Padding(0, 0, 0, S(2))
            };
            flpPayRadios = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = panelBg,
                WrapContents = true,
                AutoScroll = true
            };
            _payRadios.Clear();
            string[][] payGrid =
            {
                new[] { "TienMat", L.T("Tiền mặt") },
                new[] { "ShopeePay", "ShopeePay" },
                new[] { "NowFoody", "Now/Foody" },
                new[] { "beFood", "beFood" },
                new[] { "The", L.T("Thẻ") },
                new[] { "VNPay", "VNPay" },
                new[] { "Grab", "Grab" },
                new[] { "GoFood", "GoFood" },
                new[] { "ZaloPay", "ZaloPay" },
                new[] { "Momo", "Momo" },
            };
            foreach (var p in payGrid)
            {
                var rb = new RadioButton
                {
                    Text = p[1],
                    Tag = p[0],
                    AutoSize = true,
                    Font = new Font("Segoe UI", 8.5F),
                    ForeColor = TextDark,
                    Margin = new Padding(S(2), S(1), S(10), S(1)),
                    Checked = p[0] == "TienMat"
                };
                rb.CheckedChanged += (_, _) =>
                {
                    if (!rb.Checked) return;
                    SetPaymentMethod((string)rb.Tag!);
                };
                _payRadios.Add(rb);
                flpPayRadios.Controls.Add(rb);
            }
            pnlPayHost.Controls.Add(flpPayRadios);
            tlpCheckout.Controls.Add(pnlPayHost, 0, 1);

            // ----- Khuyến mại: giữa vùng thông tin (60%) và thanh toán (40%) -----
            if (tlpOrder.RowStyles.Count > 4)
                tlpOrder.RowStyles[4] = new RowStyle(SizeType.Absolute, S(44));
            btnPromo.Parent?.Controls.Remove(btnPromo);
            StyleYellowAction(btnPromo, yellowBtn, yellowBtnHover);
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleButton(btnPromo, QuanLyCuaHangBanhMi.UI.AppTheme.ButtonKind.Secondary);
            btnPromo.Text = L.T("🎁  Khuyến mại  (F4)");
            btnPromo.Dock = DockStyle.Fill;
            btnPromo.Margin = new Padding(0, S(4), 0, S(4));
            tlpOrder.Controls.Add(btnPromo, 0, 4);

            // ----- Nút dưới: Xóa 12% + Cất 12% sát trái | Thanh toán 35% sát phải -----
            tlpActions.Parent?.Controls.Remove(tlpActions);
            tlpActions.Dock = DockStyle.Fill;
            tlpActions.Margin = new Padding(0);
            tlpActions.ColumnCount = 4;
            tlpActions.ColumnStyles.Clear();
            tlpActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16F)); // Xóa đơn
            tlpActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16F)); // Cất (F8)
            tlpActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F)); // khoảng trống giữa
            tlpActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F)); // Thanh toán
            tlpActions.Controls.Clear();

            // Thứ bậc nút (Refactoring UI): chỉ "Thanh toán" là nút chính; Xóa/Cất là nút phụ.
            StyleYellowAction(btnClearOrder, yellowBtn, yellowBtnHover);
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleButton(btnClearOrder, QuanLyCuaHangBanhMi.UI.AppTheme.ButtonKind.Danger);
            btnClearOrder.Text = L.T("Xóa đơn");
            btnClearOrder.Margin = new Padding(0, 2, 2, 2);

            StyleYellowAction(btnParkOrder, yellowBtn, yellowBtnHover);
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleButton(btnParkOrder, QuanLyCuaHangBanhMi.UI.AppTheme.ButtonKind.Secondary);
            btnParkOrder.Text = L.T("Cất  (F8)");
            btnParkOrder.Margin = new Padding(0, 2, 2, 2);

            StyleYellowAction(btnCheckout, yellowBtn, yellowBtnHover);
            btnCheckout.Text = L.T("💵  Thanh toán  (F9)");
            btnCheckout.ForeColor = Color.White;
            btnCheckout.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
            btnCheckout.Margin = new Padding(2, 2, 0, 2);

            // Giữ chkPrintReceipt ẩn nhưng vẫn dùng khi thanh toán
            chkPrintReceipt.Visible = false;
            chkPrintReceipt.Checked = true;

            tlpActions.Controls.Add(btnClearOrder, 0, 0);
            tlpActions.Controls.Add(btnParkOrder, 1, 0);
            tlpActions.Controls.Add(new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty }, 2, 0);
            tlpActions.Controls.Add(btnCheckout, 3, 0);
            tlpCheckout.Controls.Add(tlpActions, 0, 2);

            tlpCheckout.ResumeLayout();

            SyncBillBoxesFromLabels();
            SetPaymentMethod(_paymentMethod);
        }

        private static Label MakeCaption(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = TextDark,
            Margin = new Padding(0, 4, 4, 0)
        };

        private static TextBox MakeMoneyBox(bool readOnly) => new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = readOnly,
            TextAlign = HorizontalAlignment.Right,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Text = "0",
            Margin = new Padding(0, 1, 0, 1),
            BorderStyle = BorderStyle.FixedSingle
        };

        private static void AddBillRow(TableLayoutPanel tlp, int row, string caption, Control value)
        {
            tlp.Controls.Add(new Label
            {
                Text = caption,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = TextDark,
                Margin = new Padding(0, 4, 4, 0)
            }, 0, row);
            tlp.Controls.Add(value, 1, row);
        }

        private static void StyleYellowAction(Button btn, Color bg, Color hover)
        {
            btn.BackColor = bg;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = hover;
            btn.Dock = DockStyle.Fill;
            btn.Cursor = Cursors.Hand;
            btn.Margin = new Padding(2);
            btn.UseVisualStyleBackColor = false;
        }

        private void SyncBillBoxesFromLabels()
        {
            if (txtSubtotalBox == null) return;
            txtSubtotalBox.Text = StripMoneySuffix(lblSubtotal.Text);
            txtDiscountBox.Text = StripMoneySuffix(lblDiscount.Text).TrimStart('-').Trim();
            if (txtDiscountBox.Text.Length == 0) txtDiscountBox.Text = "0";
            txtPayableBox.Text = StripMoneySuffix(lblFinal.Text);
        }

        private static string StripMoneySuffix(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "0";
            return text.Replace(" đ", "", StringComparison.OrdinalIgnoreCase).Trim();
        }

        #endregion

        #region ======================== SỰ KIỆN GIAO DIỆN ========================

        private void btnMenu_Click(object? sender, EventArgs e) => ShowMainMenu();

        private void btnOrders_Click(object? sender, EventArgs e) => ShowOrdersMenu();

        private void btnSettings_Click(object? sender, EventArgs e) => ShowSettingsMenu();

        private void tmrClock_Tick(object? sender, EventArgs e) => UpdateClock();

        // Thanh cuộn đẩy ra ngoài khung; vẫn cuộn bằng con lăn chuột
        private void pnlCategoryHost_Resize(object? sender, EventArgs e)
        {
            int padL = pnlCategoryHost.Padding.Left;
            int padT = pnlCategoryHost.Padding.Top;
            int innerW = Math.Max(1, pnlCategoryHost.ClientSize.Width - padL - pnlCategoryHost.Padding.Right);
            int innerH = Math.Max(1, pnlCategoryHost.ClientSize.Height - padT - pnlCategoryHost.Padding.Bottom);
            flpCategories.SetBounds(padL, padT,
                innerW + SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi), innerH);
            FitCategoryTiles();
        }

        private void flpProducts_Resize(object? sender, EventArgs e) => ResizeProductTiles();

        private void txtCustomerPhone_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            FindCustomer(false);
        }

        private void btnFindCustomer_Click(object? sender, EventArgs e) => FindCustomer(false);

        private void btnClearCustomer_Click(object? sender, EventArgs e)
        {
            txtCustomerPhone.Clear();
            SetCustomer(null);
        }

        // Tag của nút = mã HinhThucNhan (TaiQuay / MangDi / GiaoHang)
        private void btnOrderType_Click(object? sender, EventArgs e)
        {
            if (sender is Button { Tag: string code }) SetOrderType(code);
        }

        private void cboSource_SelectedIndexChanged(object? sender, EventArgs e) => OnSourceChanged();

        private void numShipFee_ValueChanged(object? sender, EventArgs e) => Recalculate();

        private void dgvCart_DataError(object? sender, DataGridViewDataErrorEventArgs e) => e.ThrowException = false;

        private void btnPromo_Click(object? sender, EventArgs e) => OpenPromoDialog();

        private void numRedeemPoints_ValueChanged(object? sender, EventArgs e) => Recalculate();

        // Tag của nút = HinhThuc trong ThanhToan_HoaDon (TienMat / ChuyenKhoan / The / Vi)
        private void btnPayment_Click(object? sender, EventArgs e)
        {
            if (!DemandPermission(PermissionCodes.PosPayment)) return;
            if (sender is Button { Tag: string code }) SetPaymentMethod(code);
        }

        private void txtCustomerMoney_TextChanged(object? sender, EventArgs e) => CalculateChange();

        private void txtCustomerMoney_Leave(object? sender, EventArgs e)
        {
            if (TryParseMoney(txtCustomerMoney.Text, out decimal value))
                txtCustomerMoney.Text = value.ToString("N0", _vnCulture);
        }

        private void txtCustomerMoney_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            Checkout();
        }

        private void btnClearOrder_Click(object? sender, EventArgs e) => ClearOrderWithConfirm();

        private void btnParkOrder_Click(object? sender, EventArgs e) => ParkCurrentOrder(true);

        private void btnCheckout_Click(object? sender, EventArgs e) => Checkout();

        #endregion

        #region ======================== TẢI DỮ LIỆU ========================

        private void FormOrder_Load(object? sender, EventArgs e)
        {
            if (!DemandPermission(PermissionCodes.PosOrder))
            {
                _skipCloseConfirm = true;
                Close();
                return;
            }

            ApplyOrderPermissions();
            if (!LoadBranchInfo())
            {
                IsLoggedOut = true;
                _skipCloseConfirm = true;
                Close();
                return;
            }

            LoadShiftInfo();
            LoadPromotions();
            LoadProducts();
            ResetOrder();
            UpdateParkedButton();
            UpdateClock();
            tmrClock.Start();
            ActiveControl = flpProducts;
        }

        private void ApplyOrderPermissions()
        {
            bool canUseCustomer = UserSession.HasPermission(PermissionCodes.PosCustomer);
            txtCustomerPhone.Enabled = canUseCustomer;
            btnFindCustomer.Enabled = canUseCustomer;
            btnClearCustomer.Enabled = canUseCustomer;
            numRedeemPoints.Enabled = canUseCustomer;

            bool canPay = UserSession.HasPermission(PermissionCodes.PosPayment);
            foreach (Control control in flpPayRadios.Controls)
                control.Enabled = canPay;
            btnPayTienMat.Enabled = canPay;
            btnPayChuyenKhoan.Enabled = canPay;
            btnPayThe.Enabled = canPay;
            btnPayVi.Enabled = canPay;
            btnCheckout.Enabled = canPay && !_donHang.Trong;

            chkPrintReceipt.Checked = UserSession.HasPermission(PermissionCodes.PosPrint);
        }

        private static bool DemandPermission(string permission)
        {
            if (UserSession.HasPermission(permission)) return true;
            MessageBox.Show(L.T("Tài khoản không có quyền thực hiện thao tác này."), L.T("Không đủ quyền"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private bool LoadBranchInfo()
        {
            try
            {
                var branch = _orderService.GetBranchByEmployee(UserSession.EmployeeID);
                if (branch == null)
                {
                    MessageBox.Show(L.T("Không xác định được chi nhánh của nhân viên đang đăng nhập."), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }

                _maChiNhanh = branch.MaChiNhanh;
                _maCodeChiNhanh = branch.MaCode;
                _tenChiNhanh = branch.TenChiNhanh;
                Text = L.F("Bánh Mì Ngon — Order bán hàng — {0}", _tenChiNhanh);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải thông tin chi nhánh: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void LoadShiftInfo()
        {
            try
            {
                _shiftText = _orderService.GetOpenShiftText(_maChiNhanh);
            }
            catch (Exception ex)
            {
                _shiftText = L.T("Không đọc được ca làm: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex);
            }
        }

        private void LoadPromotions()
        {
            try
            {
                _quyDinh = _orderService.LayQuyDinhBanHang();
                _promoTable = _orderService.GetActivePromotions(_maChiNhanh);
            }
            catch (Exception ex)
            {
                _promoTable = new DataTable();
                MessageBox.Show(L.T("Lỗi tải khuyến mãi / quy định bán hàng: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadProducts()
        {
            try
            {
                _productTable = _orderService.GetPosMenu(_maChiNhanh);

                _categoryColors.Clear();
                var categories = _productTable.AsEnumerable()
                    .Select(r => (Id: r.Field<int>("MaDanhMuc"), Name: r.Field<string>("TenDanhMuc") ?? ""))
                    .Distinct()
                    .OrderBy(c => CategorySortOrder(c.Name))
                    .ThenBy(c => c.Name)
                    .ToList();
                for (int i = 0; i < categories.Count; i++)
                    _categoryColors[categories[i].Id] = CategoryPalette[i % CategoryPalette.Length];

                if (_selectedCategoryId != 0 && !categories.Any(c => c.Id == _selectedCategoryId))
                    _selectedCategoryId = 0;

                RenderCategoryButtons(categories);
                RenderProductTiles();
                RefreshCartStockLimits();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải thực đơn: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateClock()
        {
            lblClock.Text = DateTime.Now.ToString("HH:mm  dd/MM/yyyy");
        }

        #endregion

        #region ======================== THỰC ĐƠN ========================

        /// <summary>
        /// Signature → Combo → truyền thống → cá → bò & xúc xích → ngọt → nước → (Tất cả cuối).
        /// </summary>
        private static int CategorySortOrder(string tenDanhMuc)
        {
            string ten = RemoveDiacritics(tenDanhMuc);
            if (ten == "signature") return 0;
            if (ten == "combo") return 1;
            if (ten.Contains("truyen thong")) return 2;
            if (ten.Contains("banh mi ca")) return 3;
            if (ten.Contains("xuc xich") || ten.Contains("banh mi bo")) return 4;
            if (ten.Contains("ngot")) return 5;
            if (ten == "nuoc" || ten.Contains("pha che") || ten.Contains("dong chai")) return 6;
            return 90;
        }

        private void RenderCategoryButtons(List<(int Id, string Name)> categories)
        {
            flpCategories.SuspendLayout();
            while (flpCategories.Controls.Count > 0)
                flpCategories.Controls[0].Dispose();

            void AddTile(int id, string name, Color color)
            {
                var tile = new CategoryTile
                {
                    CategoryId = id,
                    CategoryName = name,
                    AccentColor = color,
                    IsSelected = id == _selectedCategoryId,
                    Margin = new Padding(S(2), S(3), S(2), S(3))
                };
                tile.Click += (s, e) => SelectCategory(id);
                flpCategories.Controls.Add(tile);
            }

            foreach (var c in categories)
                AddTile(c.Id, c.Name, _categoryColors[c.Id]);
            AddTile(0, "Tất cả", Amber);

            flpCategories.ResumeLayout();
            FitCategoryTiles();
        }

        private void SelectCategory(int id)
        {
            if (id == _selectedCategoryId) return;
            _selectedCategoryId = id;
            foreach (var tile in flpCategories.Controls.OfType<CategoryTile>())
                tile.IsSelected = tile.CategoryId == id;
            RenderProductTiles();
        }

        private void FitCategoryTiles()
        {
            if (_isFittingCategories) return;
            var tiles = flpCategories.Controls.OfType<CategoryTile>().ToList();
            if (tiles.Count == 0) return;

            int sidePad = S(2);
            int width = pnlCategoryHost.ClientSize.Width - pnlCategoryHost.Padding.Horizontal - sidePad * 2;
            if (width <= 0) return;

            int availH = Math.Max(1, pnlCategoryHost.ClientSize.Height - pnlCategoryHost.Padding.Vertical);
            int marginV = tiles.Sum(t => t.Margin.Vertical);
            int preferredSum = tiles.Sum(t => t.PreferredHeightFor(width));
            int extra = Math.Max(0, availH - preferredSum - marginV);
            int extraEach = extra / tiles.Count;
            int rem = extra % tiles.Count;

            _isFittingCategories = true;
            try
            {
                flpCategories.SuspendLayout();
                foreach (var tile in tiles)
                {
                    int h = tile.PreferredHeightFor(width) + extraEach + (rem > 0 ? 1 : 0);
                    if (rem > 0) rem--;
                    tile.Margin = new Padding(sidePad, tile.Margin.Top, sidePad, tile.Margin.Bottom);
                    tile.Size = new Size(width, h);
                }
                flpCategories.ResumeLayout();
            }
            finally
            {
                _isFittingCategories = false;
            }
        }

        private IEnumerable<DataRow> VisibleProducts()
        {
            foreach (DataRow r in _productTable.Rows)
            {
                if (_selectedCategoryId != 0 && r.Field<int>("MaDanhMuc") != _selectedCategoryId) continue;
                yield return r;
            }
        }

        private void RenderProductTiles()
        {
            flpProducts.SuspendLayout();
            while (flpProducts.Controls.Count > 0)
                flpProducts.Controls[0].Dispose();

            Size tileSize = TileSize();
            _lastTileSize = tileSize;
            int count = 0;
            foreach (DataRow r in VisibleProducts())
            {
                flpProducts.Controls.Add(CreateProductTile(r, tileSize));
                count++;
            }

            if (count == 0)
            {
                flpProducts.Controls.Add(new Label
                {
                    Text = _productTable.Rows.Count == 0 ? L.T("Chi nhánh chưa có món nào đang bán.") : L.T("Danh mục này chưa có món."),
                    AutoSize = true,
                    Margin = new Padding(S(10)),
                    Font = new Font("Segoe UI", 10F, FontStyle.Italic),
                    ForeColor = TextMuted
                });
            }
            flpProducts.ResumeLayout();
        }

        private Size TileSize()
        {
            // Luôn chừa chỗ thanh cuộn dọc để số cột không nhảy và không bao giờ hiện cuộn ngang
            int available = flpProducts.Width - flpProducts.Padding.Horizontal
                            - SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi) - 1;
            int gap = S(10);
            // Ưu tiên thẻ to hơn: ~2–3 cột trên màn rộng
            int columns = Math.Max(2, available / (S(160) + gap));
            int width = Math.Max(S(140), available / columns - gap);
            return new Size(width, S(175));
        }

        private void ResizeProductTiles()
        {
            Size size = TileSize();
            if (size == _lastTileSize) return;
            _lastTileSize = size;

            flpProducts.SuspendLayout();
            foreach (Control c in flpProducts.Controls)
                if (c is ProductTile tile) tile.Size = size;
            flpProducts.ResumeLayout();
        }

        private ProductTile CreateProductTile(DataRow r, Size size)
        {
            // OOP: factory → abstract SanPhamBanHang (ThanhPham / Combo / KhongTruKho)
            ISanPhamBanHang mon = SanPhamBanHangFactory.FromPosMenuRow(r);

            var tile = new ProductTile
            {
                ItemName = mon.TenSanPham,
                PriceText = mon.GiaBan.ToString("N0", _vnCulture),
                StockText = mon.FormatTonKho(_vnCulture),
                IconText = mon.IconEmoji,
                IsOutOfStock = mon.HetHang,
                Size = size,
                Margin = new Padding(S(5)),
                Tag = r
            };
            tile.Click += (s, e) =>
            {
                int before = CartQuantityOf(r.Field<int>("MaSanPham"));
                if (TryAddProductWithOptions(r) && CartQuantityOf(r.Field<int>("MaSanPham")) > before)
                    tile.Flash();
            };
            return tile;
        }

        #endregion

        #region ======================== GIỎ HÀNG ========================

        private ChiTietDonHang? CartRowAt(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= dgvCart.Rows.Count) return null;
            return dgvCart.Rows[rowIndex].DataBoundItem as ChiTietDonHang;
        }

        private int CartQuantityOf(int maSanPham) => _donHang.SoLuongCua(maSanPham);

        private void CommitCartEdit()
        {
            dgvCart.EndEdit();
            if (BindingContext?[_donHang.ChiTiet] is CurrencyManager cm) cm.EndCurrentEdit();
        }

        /// <summary>Mở form tùy chỉnh theo công thức → thêm giỏ + tự áp KM tốt nhất.</summary>
        private bool TryAddProductWithOptions(DataRow product)
        {
            CommitCartEdit();
            int maSanPham = product.Field<int>("MaSanPham");
            string tenSanPham = product.Field<string>("TenSanPham") ?? "";
            decimal? canMake = product.IsNull("CoTheBan") ? null : Convert.ToDecimal(product["CoTheBan"]);

            if (canMake.HasValue && canMake.Value <= 0)
            {
                MessageBox.Show(L.F("\"{0}\" đã hết nguyên liệu tại chi nhánh.", tenSanPham),
                    L.T("Không đủ nguyên liệu"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            int remain = canMake.HasValue
                ? Math.Max(0, (int)Math.Floor(canMake.Value) - CartQuantityOf(maSanPham))
                : 99;
            if (remain <= 0)
            {
                MessageBox.Show(L.F("Chi nhánh chỉ còn đủ nguyên liệu cho {0:N0} phần \"{1}\".", canMake, tenSanPham),
                    L.T("Không đủ nguyên liệu"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // Bánh mì ngọt = hàng đóng gói sẵn → thêm thẳng vào giỏ, không mở form tùy chỉnh
            SanPhamBanHang mon = SanPhamBanHangFactory.FromPosMenuRow(product);
            if (mon.LaBanhNgot)
            {
                if (IsPosSource)
                    _maKhuyenMai = BestPromoId(CartNenForPromo() + product.Field<decimal>("GiaBan"));
                AddProductToCart(product, 1);
                return true;
            }

            var congThuc = LoadCongThuc(maSanPham);
            decimal nenBefore = CartNenForPromo();
            using var dlg = new FormTuyChinhMon(
                mon,
                canMake.HasValue ? remain : null,
                congThuc,
                nenBefore,
                _promoTable,
                IsPosSource,
                _vnCulture);

            if (dlg.ShowDialog(this) != DialogResult.OK) return false;

            int qty = Math.Min(dlg.Quantity, remain);
            if (qty <= 0) return false;

            _maKhuyenMai = dlg.SuggestedPromoId;
            AddProductToCart(product, qty, dlg.NoteText, dlg.UnitPrice, product.Field<decimal>("GiaBan") + dlg.ExtraPrice,
                dlg.SelectedOptions);
            return true;
        }

        private int? BestPromoId(decimal nen)
        {
            int? bestId = null;
            decimal best = 0;
            foreach (DataRow p in _promoTable.Rows)
            {
                decimal d = CalculatePromoDiscount(p, nen);
                if (d > best)
                {
                    best = d;
                    bestId = p.Field<int>("MaKhuyenMai");
                }
            }
            return bestId;
        }

        private List<(string TenNguyenLieu, decimal SoLuong)> LoadCongThuc(int maSanPham)
            => _orderService.GetRecipe(maSanPham);

        /// <summary>Nền tính khuyến mãi: mỗi loại món tự quyết định có được tính không (đa hình).</summary>
        private decimal CartNenForPromo() => _donHang.NenKhuyenMai;

        private void AddProductToCart(DataRow product, int quantity = 1, string? note = null, decimal? unitPrice = null,
            decimal? giaGoc = null, IReadOnlyList<TuyChonMon>? tuyChon = null)
        {
            CommitCartEdit();
            SanPhamBanHang mon = SanPhamBanHangFactory.FromPosMenuRow(product);

            string? loiTonKho = _donHang.KiemTraTonKho(mon, quantity, mon.CoTheBan);
            if (loiTonKho != null)
            {
                MessageBox.Show(loiTonKho, L.T("Không đủ nguyên liệu"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ChiTietDonHang dong = _donHang.ThemMon(mon, quantity, unitPrice, giaGoc, note, tuyChon);
            Recalculate();
            SelectCartRow(dong);
        }

        private void SelectCartRow(ChiTietDonHang dong)
        {
            foreach (DataGridViewRow gridRow in dgvCart.Rows)
            {
                if (ReferenceEquals(gridRow.DataBoundItem, dong))
                {
                    dgvCart.CurrentCell = gridRow.Cells["colName"];
                    break;
                }
            }
        }

        private void ChangeQuantity(ChiTietDonHang dong, int delta)
        {
            CommitCartEdit();
            int qty = dong.SoLuong + delta;
            if (qty > 999) return;
            if (delta > 0)
            {
                string? loi = _donHang.KiemTraTonKho(dong.Mon, delta, dong.CoTheBan);
                if (loi != null)
                {
                    MessageBox.Show(loi, L.T("Không đủ nguyên liệu"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            _donHang.DoiSoLuong(dong, qty);
            Recalculate();
            if (qty > 0) SelectCartRow(dong);
        }

        private void RemoveCartRow(ChiTietDonHang dong)
        {
            CommitCartEdit();
            _donHang.XoaMon(dong);
            Recalculate();
        }

        private void EditNote(ChiTietDonHang dong)
        {
            CommitCartEdit();
            using var dlg = new FormGhiChuMon(dong.TenSanPham, dong.GhiChu.Length == 0 ? null : dong.GhiChu);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            dong.GhiChu = dlg.NoteText;
            Recalculate();
            SelectCartRow(dong);
        }

        /// <summary>Cập nhật lại "còn làm được" của các món trong giỏ sau khi tải lại thực đơn.</summary>
        private void RefreshCartStockLimits()
        {
            _donHang.CapNhatTonKho(ma =>
            {
                DataRow? product = _productTable.AsEnumerable().FirstOrDefault(p => p.Field<int>("MaSanPham") == ma);
                return product == null || product.IsNull("CoTheBan") ? null : Convert.ToDecimal(product["CoTheBan"]);
            });
        }

        private void ShowCartRowMenu(ChiTietDonHang row, int rowIndex)
        {
            mnuCartRow.Items.Clear();
            mnuCartRow.Items.Add(L.T("📝  Ghi chú món..."), null, (s, e) => EditNote(row));
            mnuCartRow.Items.Add(L.T("➕  Thêm 1 phần"), null, (s, e) => ChangeQuantity(row, 1));
            mnuCartRow.Items.Add(L.T("➖  Bớt 1 phần"), null, (s, e) => ChangeQuantity(row, -1));
            mnuCartRow.Items.Add(new ToolStripSeparator());
            var removeItem = new ToolStripMenuItem(L.T("🗑  Xóa món khỏi đơn"), null, (s, e) => RemoveCartRow(row)) { ForeColor = Danger };
            mnuCartRow.Items.Add(removeItem);

            Rectangle rect = dgvCart.GetCellDisplayRectangle(dgvCart.Columns["colMore"]!.Index, rowIndex, false);
            mnuCartRow.Show(dgvCart, new Point(rect.Right, rect.Bottom), ToolStripDropDownDirection.BelowLeft);
        }

        private void dgvCart_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            ChiTietDonHang? row = CartRowAt(e.RowIndex);
            if (row == null || e.ColumnIndex < 0) return;

            switch (dgvCart.Columns[e.ColumnIndex].Name)
            {
                case "colMinus":
                    ChangeQuantity(row, -1);
                    break;
                case "colPlus":
                    ChangeQuantity(row, 1);
                    break;
                case "colMore":
                    ShowCartRowMenu(row, e.RowIndex);
                    break;
                case "colQty":
                    dgvCart.BeginEdit(true);
                    break;
            }
        }

        private void dgvCart_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics == null || dgvCart.Columns[e.ColumnIndex].Name != "colName") return;
            ChiTietDonHang? row = CartRowAt(e.RowIndex);
            if (row == null) return;

            e.PaintBackground(e.CellBounds, true);
            Rectangle bounds = e.CellBounds;
            bounds.Inflate(-S(6), -S(4));
            string name = row.TenSanPham;
            string note = row.GhiChu;

            int y = bounds.Y;
            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            int nameH = TextRenderer.MeasureText("Ag", _cartNameFont).Height;
            TextRenderer.DrawText(e.Graphics, name, _cartNameFont, new Rectangle(bounds.X, y, bounds.Width, nameH), TextDark, flags);
            y += nameH + S(1);

            if (note.Length > 0)
            {
                foreach (string line in note.Split(new[] { '\n', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    string text = line.StartsWith('+') ? line : "+ " + line;
                    int h = TextRenderer.MeasureText(text, _cartNoteFont).Height;
                    TextRenderer.DrawText(e.Graphics, text, _cartNoteFont, new Rectangle(bounds.X, y, bounds.Width, h), TextMuted, flags);
                    y += h;
                }
            }
            e.Handled = true;
        }

        private void dgvCart_CellValidating(object? sender, DataGridViewCellValidatingEventArgs e)
        {
            if (dgvCart.Columns[e.ColumnIndex].Name != "colQty" || !dgvCart.IsCurrentCellInEditMode) return;
            if (!int.TryParse(e.FormattedValue?.ToString(), out int qty) || qty < 1 || qty > 999)
            {
                MessageBox.Show(L.T("Số lượng phải là số nguyên từ 1 đến 999."), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dgvCart.CancelEdit();
            }
        }

        private void dgvCart_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
        {
            ChiTietDonHang? row = CartRowAt(e.RowIndex);
            if (row == null) return;

            if (row.CoTheBan is decimal max)
            {
                int total = CartQuantityOf(row.MaSanPham);
                if (total > max)
                {
                    int allowed = (int)Math.Max(1, row.SoLuong - (total - max));
                    row.SoLuong = allowed;
                    MessageBox.Show(L.F("Chi nhánh chỉ còn đủ nguyên liệu cho {0:N0} phần \"{1}\". Đã chỉnh số lượng về {2}.", max, row.TenSanPham, allowed),
                        L.T("Không đủ nguyên liệu"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            BeginInvoke(new Action(Recalculate));
        }

        private void dgvCart_KeyDown(object? sender, KeyEventArgs e)
        {
            ChiTietDonHang? row = CartRowAt(dgvCart.CurrentCell?.RowIndex ?? -1);
            if (row == null) return;

            switch (e.KeyCode)
            {
                case Keys.Delete:
                    RemoveCartRow(row);
                    e.Handled = true;
                    break;
                case Keys.Add:
                case Keys.Oemplus:
                    ChangeQuantity(row, 1);
                    e.Handled = true;
                    break;
                case Keys.Subtract:
                case Keys.OemMinus:
                    ChangeQuantity(row, -1);
                    e.Handled = true;
                    break;
            }
        }

        private void dgvCart_Paint(object? sender, PaintEventArgs e)
        {
            if (!_donHang.Trong) return;
            Rectangle rect = dgvCart.ClientRectangle;
            rect.Y += dgvCart.ColumnHeadersHeight;
            rect.Height -= dgvCart.ColumnHeadersHeight;
            TextRenderer.DrawText(e.Graphics, L.T("🛒  Chưa có món nào trong đơn\nBấm vào món ở thực đơn bên trái để thêm"),
                _emptyCartFont, rect, TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }

        private void UpdateCartRowHeights()
        {
            int nameH = TextRenderer.MeasureText("Ag", _cartNameFont).Height;
            int lineH = TextRenderer.MeasureText("Ag", _cartNoteFont).Height;
            foreach (DataGridViewRow gridRow in dgvCart.Rows)
            {
                if (gridRow.DataBoundItem is not ChiTietDonHang dong) continue;
                string note = dong.GhiChu;
                int optionLines = note.Length == 0
                    ? 0
                    : note.Split(new[] { '\n', ';' }, StringSplitOptions.RemoveEmptyEntries).Length;
                int height = S(8) + nameH + S(2) + optionLines * lineH + S(6);
                height = Math.Max(S(40), height);
                if (gridRow.Height != height) gridRow.Height = height;
            }
        }

        #endregion

        #region ======================== KHÁCH HÀNG / LOẠI ĐƠN / THANH TOÁN ========================

        private string SelectedSourceCode => cboSource.SelectedIndex >= 0 ? OrderSources[cboSource.SelectedIndex].Code : "POS";

        private bool IsPosSource => SelectedSourceCode == "POS";

        private void FindCustomer(bool silent)
        {
            if (!UserSession.HasPermission(PermissionCodes.PosCustomer))
            {
                if (!silent) DemandPermission(PermissionCodes.PosCustomer);
                return;
            }
            string phone = new string(txtCustomerPhone.Text.Where(char.IsDigit).ToArray());
            if (phone.Length == 0)
            {
                if (!silent)
                    MessageBox.Show(L.T("Vui lòng nhập số điện thoại khách hàng."), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtCustomerPhone.Focus();
                return;
            }

            try
            {
                var dt = _orderService.FindCustomerByPhone(phone);

                if (dt.Rows.Count == 0)
                {
                    SetCustomer(null);
                    if (!silent)
                        MessageBox.Show(L.F("Không tìm thấy khách hàng thân thiết có SĐT {0}.\nĐơn sẽ được tính là khách lẻ.", phone),
                            L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (!dt.Rows[0].Field<bool>("DangHoatDong"))
                {
                    SetCustomer(null);
                    MessageBox.Show(L.T("Thẻ khách hàng này đã ngưng sử dụng."), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                SetCustomer(dt.Rows[0]);
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tra cứu khách hàng: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetCustomer(DataRow? customer)
        {
            if (customer == null)
            {
                _donHang.GanKhachHang(null);
                _customerInfoText = L.T("Khách lẻ — nhập SĐT để tích điểm");
                lblCustomerInfo.ForeColor = TextMuted;
            }
            else
            {
                _donHang.GanKhachHang(new KhachHangThanhVien(
                    customer.Field<int>("MaKhachHang"),
                    customer.Field<string>("HoTen") ?? "",
                    customer.Field<string>("SoDienThoai"),
                    Convert.ToString(customer["TenHang"]) ?? "",
                    customer.Field<decimal>("PhanTramGiam"),
                    customer.Field<int>("DiemHienTai")));
                txtCustomerPhone.Text = customer.Field<string>("SoDienThoai");
                _customerInfoText = _donHang.KhachHang!.MoTa;
                lblCustomerInfo.ForeColor = AmberDark;
            }

            _isRecalculating = true;
            numRedeemPoints.Value = 0;
            numRedeemPoints.Enabled = _maKhachHang.HasValue;
            _isRecalculating = false;
            Recalculate();
        }

        private void SetOrderType(string orderType)
        {
            bool wasDelivery = _orderType == "GiaoHang";
            _orderType = orderType;
            bool delivery = orderType == "GiaoHang";
            bool atTable = orderType == "TaiQuay";

            SetToggleState(btnTypeTaiQuay, atTable);
            SetToggleState(btnTypeMangDi, orderType == "MangDi");
            SetToggleState(btnTypeGiaoHang, delivery);

            if (flpTables != null)
            {
                flpTables.Visible = atTable && IsPosSource;
                if (!atTable) SetTableNo(null);
                else if (!_tableNo.HasValue) SetTableNo(1); // mặc định Bàn 1
            }

            if (delivery && !wasDelivery && IsPosSource)
                numShipFee.Value = Math.Min(numShipFee.Maximum, _quyDinh.PhiShipNoiBoMacDinh);
            tlpDelivery.Visible = delivery;
            numShipFee.Enabled = delivery && IsPosSource;
            Recalculate();
        }

        private void OnSourceChanged()
        {
            bool isApp = !IsPosSource;
            foreach (var btn in new[] { btnTypeTaiQuay, btnTypeMangDi, btnTypeGiaoHang, btnPayTienMat, btnPayChuyenKhoan, btnPayThe, btnPayVi })
                btn.Enabled = !isApp;
            foreach (var rb in _payRadios)
                rb.Enabled = !isApp;
            if (flpTables != null)
                foreach (Control c in flpTables.Controls) c.Enabled = !isApp;

            if (isApp)
            {
                // Đơn app: luôn giao hàng, app thu tiền khách (ví), phí ship khách trả cho app
                numShipFee.Value = 0;
                SetOrderType("GiaoHang");
                string appPay = SelectedSourceCode switch
                {
                    "Grab" => "Grab",
                    "ShopeeFood" => "ShopeePay",
                    _ => "Momo"
                };
                SetPaymentMethod(appPay);
                txtPaymentRef.PlaceholderText = L.T("Mã đơn trên ") + SourceText(SelectedSourceCode);
            }
            else
            {
                if (_orderType == "GiaoHang") numShipFee.Value = Math.Min(numShipFee.Maximum, _quyDinh.PhiShipNoiBoMacDinh);
                // Quầy POS: mặc định mang về nếu đang bị khóa ở Giao từ app
                if (_orderType == "GiaoHang") SetOrderType("MangDi");
                else SetOrderType(_orderType);
                SetPaymentMethod("TienMat");
                txtPaymentRef.PlaceholderText = L.T("Mã giao dịch / 4 số cuối thẻ (nếu có)");
            }
        }

        private void SetPaymentMethod(string code)
        {
            _paymentMethod = code;
            SetToggleState(btnPayTienMat, code == "TienMat");
            SetToggleState(btnPayChuyenKhoan, code == "ChuyenKhoan");
            SetToggleState(btnPayThe, code == "The");
            ThanhToan hinhThuc = ThanhToan.Tao(code, _tongThanhToan);
            SetToggleState(btnPayVi, hinhThuc is ViDienTu);

            foreach (var rb in _payRadios)
            {
                bool on = string.Equals((string?)rb.Tag, code, StringComparison.Ordinal);
                if (rb.Checked != on) rb.Checked = on;
            }

            bool cash = hinhThuc.CanNhapTienKhachDua;
            lblMoneyCaption.Text = cash ? L.T("Khách đưa") : L.T("Mã GD");
            txtCustomerMoney.Visible = cash;
            txtPaymentRef.Visible = !cash;
            lblChange.Visible = cash;
            if (txtChangeBox != null) txtChangeBox.Enabled = cash;
            flpQuickCash.Enabled = cash;
            if (!cash) txtCustomerMoney.Clear();
            if (cash) txtPaymentRef.Clear();
            CalculateChange();
        }

        private void OpenPromoDialog()
        {
            CommitCartEdit();
            Recalculate();
            decimal nen = _donHang.NenKhuyenMai;

            using var dlg = new FormChonKhuyenMai(_promoTable, nen, _maKhuyenMai, IsPosSource);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _maKhuyenMai = dlg.SelectedPromoId;
                Recalculate();
            }
        }

        #endregion

        #region ======================== TÍNH TIỀN ========================

        private void Recalculate()
        {
            if (_isRecalculating) return;
            _isRecalculating = true;
            try
            {
                int soMon = _donHang.TongSoMon;
                DataRow? promo = _maKhuyenMai.HasValue
                    ? _promoTable.AsEnumerable().FirstOrDefault(p => p.Field<int>("MaKhuyenMai") == _maKhuyenMai.Value)
                    : null;
                if (_maKhuyenMai.HasValue && promo == null) _maKhuyenMai = null;

                // Toàn bộ luật tính tiền (khuyến mãi, hạng, đổi điểm, ship, tích điểm) nằm ở Domain.TinhTienDonHang;
                // OrderServiceImpl gọi lại đúng hàm này để kiểm tra trước khi lưu. Form chỉ hiển thị kết quả.
                KetQuaTinhTien kq = TinhTienDonHang.Tinh(_donHang, promo == null ? null : ToKhuyenMai(promo),
                    SelectedSourceCode, _orderType, numShipFee.Value, (int)numRedeemPoints.Value, _quyDinh);
                int maxPoints = kq.DiemDoiToiDa;
                numRedeemPoints.Maximum = maxPoints;          // ô nhập không cho vượt số điểm được đổi
                string promoNote = kq.TrangThaiKhuyenMai switch
                {
                    TrangThaiKhuyenMai.ChiApDungTaiQuay => L.T("chỉ áp dụng đơn tại quầy"),
                    TrangThaiKhuyenMai.ChuaDuDonToiThieu => L.F("cần đơn từ {0}", Money(promo!.Field<decimal>("DonToiThieu"))),
                    _ => ""
                };

                _tienHang = kq.TienHang;
                _tienGiamKhuyenMai = kq.TienGiamKhuyenMai;
                _tienGiamHang = kq.TienGiamHang;
                _diemTru = kq.DiemTru;
                _tienDoiDiem = kq.TienDoiDiem;
                _phiShip = kq.PhiShip;
                _tongThanhToan = kq.TongThanhToan;
                _diemCong = kq.DiemCong;

                // Phân bổ giảm giá xuống từng dòng (hiển thị cột Giảm giá / Thành tiền)
                _donHang.PhanBoGiam(kq.TongGiam);

                // ----- Hiển thị -----
                decimal tongGiam = _tienGiamKhuyenMai + _tienGiamHang + _tienDoiDiem;
                lblSubtotal.Text = Money(_tienHang);
                lblDiscount.Text = tongGiam > 0 ? "-" + Money(tongGiam) : L.T("0 đ");
                var kinds = new List<string>();
                var details = new List<string>();
                if (_tienGiamKhuyenMai > 0) { kinds.Add("KM"); details.Add(L.T("Khuyến mãi: -") + Money(_tienGiamKhuyenMai)); }
                if (_tienGiamHang > 0) { kinds.Add("hạng"); details.Add(L.F("Hạng thành viên {0:0.##}%: -", _phanTramGiamHang) + Money(_tienGiamHang)); }
                if (_tienDoiDiem > 0) { kinds.Add(L.T("điểm")); details.Add(L.F("Đổi {0:N0} điểm: -", _diemTru) + Money(_tienDoiDiem)); }
                lblDiscountCaption.Text = kinds.Count > 0 ? L.F("Giảm ({0})", string.Join(", ", kinds)) : L.T("Giảm giá");
                string discountTip = details.Count > 0 ? string.Join(Environment.NewLine, details) : L.T("Chưa có giảm giá");
                ttpOrder.SetToolTip(lblDiscountCaption, discountTip);
                ttpOrder.SetToolTip(lblDiscount, discountTip);
                lblShip.Text = Money(_phiShip);
                lblShipCaption.Visible = lblShip.Visible = _phiShip > 0;
                lblFinal.Text = Money(_tongThanhToan);
                SyncBillBoxesFromLabels();

                if (promo == null)
                {
                    btnPromo.Text = _promoTable.Rows.Count == 0 ? L.T("🎁  Không có khuyến mại") : L.T("🎁  Khuyến mại  (F4)");
                    btnPromo.ForeColor = QuanLyCuaHangBanhMi.UI.AppTheme.PrimaryDarker;
                }
                else if (_tienGiamKhuyenMai > 0)
                {
                    btnPromo.Text = $"🎁  {promo["TenKhuyenMai"]}  (F4)";
                    btnPromo.ForeColor = QuanLyCuaHangBanhMi.UI.AppTheme.Success;
                }
                else
                {
                    btnPromo.Text = $"🎁  ⚠ {promo["TenKhuyenMai"]} — {(promoNote.Length > 0 ? promoNote : L.T("chưa đủ điều kiện"))}  (F4)";
                    btnPromo.ForeColor = QuanLyCuaHangBanhMi.UI.AppTheme.Warning;
                }
                ttpOrder.SetToolTip(btnPromo, (promo == null ? L.T("Chọn khuyến mãi") : promo["TenKhuyenMai"]?.ToString()) + "  —  F4");

                lblRedeemHint.Text = _maKhachHang.HasValue ? $"/{maxPoints:N0}" : "";
                ttpOrder.SetToolTip(numRedeemPoints, _maKhachHang.HasValue
                    ? L.F("Đổi tối đa {0:N0} điểm cho đơn này (1 điểm = {1})", maxPoints, Money(_quyDinh.TienMotDiemDoi))
                    : L.T("Cần khách thành viên để đổi điểm"));
                lblCustomerInfo.Text = _maKhachHang.HasValue && _diemCong > 0
                    ? L.F("{0}  •  đơn này +{1:N0}", _customerInfoText, _diemCong)
                    : _customerInfoText;
                ttpOrder.SetToolTip(lblCustomerInfo, lblCustomerInfo.Text);

                dgvCart.Columns["colName"]!.HeaderText = soMon > 0 ? L.F("Tên món  ({0} món)", soMon) : L.T("Tên món");
                bool hasItems = !_donHang.Trong;
                btnCheckout.Enabled = hasItems && UserSession.HasPermission(PermissionCodes.PosPayment);
                btnClearOrder.Enabled = hasItems;
                btnParkOrder.Enabled = hasItems;

                UpdateCartRowHeights();
                UpdateQuickCash();
                CalculateChange();
                dgvCart.Invalidate();
            }
            finally
            {
                _isRecalculating = false;
            }
        }

        private void UpdateQuickCash()
        {
            if (_tongThanhToan == _lastQuickCashTotal) return;
            _lastQuickCashTotal = _tongThanhToan;

            flpQuickCash.SuspendLayout();
            while (flpQuickCash.Controls.Count > 0)
                flpQuickCash.Controls[0].Dispose();

            if (_tongThanhToan > 0)
            {
                var amounts = new SortedSet<decimal> { _tongThanhToan };
                foreach (decimal step in new[] { 10000m, 50000m, 100000m })
                    amounts.Add(Math.Ceiling(_tongThanhToan / step) * step);
                foreach (decimal note in new[] { 200000m, 500000m })
                    if (note > _tongThanhToan) amounts.Add(note);

                foreach (decimal amount in amounts.Take(5))
                {
                    var btn = new Button
                    {
                        Text = amount == _tongThanhToan ? L.T("Đủ tiền") : (amount / 1000m).ToString("N0", _vnCulture) + "k",
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        FlatStyle = FlatStyle.Flat,
                        BackColor = Color.White,
                        ForeColor = AmberDark,
                        Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                        Margin = new Padding(S(2), 0, 0, 0),
                        Padding = new Padding(S(2), 0, S(2), 0),
                        Cursor = Cursors.Hand,
                        TabStop = false
                    };
                    btn.FlatAppearance.BorderColor = Amber;
                    btn.Click += (s, e) => txtCustomerMoney.Text = amount.ToString("N0", _vnCulture);
                    flpQuickCash.Controls.Add(btn);
                }
            }
            flpQuickCash.ResumeLayout();
        }

        private static bool TryParseMoney(string text, out decimal value)
        {
            string digits = new string(text.Where(char.IsDigit).ToArray());
            return decimal.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        private void CalculateChange()
        {
            if (!HinhThucDangChon.CanNhapTienKhachDua)
            {
                lblChange.Text = "";
                if (txtChangeBox != null) txtChangeBox.Text = "0";
                return;
            }
            if (string.IsNullOrWhiteSpace(txtCustomerMoney.Text))
            {
                lblChange.Text = L.T("Thừa 0 đ");
                lblChange.ForeColor = TextMuted;
                if (txtChangeBox != null) { txtChangeBox.Text = "0"; txtChangeBox.ForeColor = TextMuted; }
                return;
            }
            if (!TryParseMoney(txtCustomerMoney.Text, out decimal given))
            {
                lblChange.Text = L.T("Không hợp lệ");
                lblChange.ForeColor = Danger;
                if (txtChangeBox != null) { txtChangeBox.Text = "?"; txtChangeBox.ForeColor = Danger; }
                return;
            }

            decimal change = given - _tongThanhToan;
            lblChange.Text = change >= 0 ? L.T("Thừa ") + Money(change) : L.T("Thiếu ") + Money(-change);
            lblChange.ForeColor = change >= 0 ? Success : Danger;
            if (txtChangeBox != null)
            {
                txtChangeBox.Text = Math.Abs(change).ToString("N0", _vnCulture);
                txtChangeBox.ForeColor = change >= 0 ? Success : Danger;
            }
        }

        #endregion

        #region ======================== ĐƠN CHỜ / XÓA ĐƠN ========================

        private void ResetOrder()
        {
            _donHang.XoaTatCaMon();
            _maKhuyenMai = null;
            txtCustomerPhone.Clear();
            txtAddress.Clear();
            txtPaymentRef.Clear();
            txtCustomerMoney.Clear();
            txtVoucherCode?.Clear();
            txtBillNote?.Clear();
            if (chkEInvoice != null) chkEInvoice.Checked = false;

            if (cboSource.SelectedIndex != 0)
                cboSource.SelectedIndex = 0;   // gọi OnSourceChanged → bật lại các nút
            SetTableNo(null);
            SetOrderType("MangDi");
            SetPaymentMethod("TienMat");
            SetCustomer(null);
        }

        private void ClearOrderWithConfirm()
        {
            if (_donHang.Trong) return;
            if (QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(this, L.T("Xóa toàn bộ món trong đơn đang order?"), L.T("Xóa đơn"), destructive: true, cancelText: L.T("Giữ lại")))
                ResetOrder();
        }

        private void ParkCurrentOrder(bool showMessage)
        {
            CommitCartEdit();
            if (_donHang.Trong)
            {
                if (showMessage)
                    MessageBox.Show(L.T("Đơn đang trống, không có gì để cất."), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _parkedOrders.Add(new ParkedOrder
            {
                Time = DateTime.Now,
                Items = _donHang.SaoChep(),
                CustomerPhone = _maKhachHang.HasValue ? txtCustomerPhone.Text.Trim() : "",
                CustomerName = _tenKhachHang,
                Source = SelectedSourceCode,
                OrderType = _orderType,
                TableNo = _orderType == "TaiQuay" ? _tableNo : null,
                Address = txtAddress.Text,
                ShipFee = numShipFee.Value,
                PromoId = _maKhuyenMai,
                Total = _tongThanhToan
            });
            ResetOrder();
            UpdateParkedButton();
        }

        private void UpdateParkedButton()
        {
            btnOrders.Text = _parkedOrders.Count > 0 ? L.F("Đơn hàng ({0})", _parkedOrders.Count) : L.T("Đơn hàng");
            // Có đơn chờ: nút đảo màu (nền trắng, chữ magenta đậm) để nổi trên thanh tiêu đề magenta,
            // thay cho màu xanh dương riêng trước đây — vẫn trong bộ màu thương hiệu.
            bool coDonCho = _parkedOrders.Count > 0;
            btnOrders.BackColor = coDonCho ? QuanLyCuaHangBanhMi.UI.AppTheme.Surface : AmberDark;
            btnOrders.ForeColor = coDonCho ? QuanLyCuaHangBanhMi.UI.AppTheme.PrimaryDarker : Color.White;
            btnOrders.FlatAppearance.MouseOverBackColor = coDonCho
                ? QuanLyCuaHangBanhMi.UI.AppTheme.PrimaryLight
                : Blend(btnOrders.BackColor, Color.Black, 0.08f);
        }

        private void ShowMainMenu()
        {
            EnsureNavFlyout();
            if (_navFlyout!.Visible)
                HideNavFlyout();
            else
                OpenNavFlyout();
        }

        private void OpenNavFlyout()
        {
            EnsureNavFlyout();
            _navFlyout!.Visible = true;
            _navFlyout.Width = S(QuanLyCuaHangBanhMi.Controls.ModuleRail.RailWidth + QuanLyCuaHangBanhMi.Controls.SubNavPanel.PanelWidth);
            // Dock Left + tlpBody Dock Fill → UI bán hàng tự thu sang phải
            PerformLayout();
        }

        private void HideNavFlyout()
        {
            if (_navFlyout == null) return;
            _navFlyout.Visible = false;
            PerformLayout();
        }

        private void EnsureNavFlyout()
        {
            if (_navFlyout != null) return;

            _navFlyout = new Panel
            {
                Name = "pnlNavSidebar",
                Dock = DockStyle.Left,
                Width = S(220),
                BackColor = NavSidebar,
                Visible = false
            };

            // Cùng điều hướng 2 tầng với FormMain: thanh module cha (Bán hàng đang chọn)
            // + sidebar con của module Bán hàng. Chọn mục khác thì quay về màn hình chính ở mục đó.
            var modules = QuanLyCuaHangBanhMi.UI.NavigationCatalog.BuildForCurrentUser();
            var salesModule = QuanLyCuaHangBanhMi.UI.NavigationCatalog.Find(modules, QuanLyCuaHangBanhMi.UI.NavigationCatalog.Sales);

            var rail = new QuanLyCuaHangBanhMi.Controls.ModuleRail { Dock = DockStyle.Left };
            rail.Width = rail.PreferredPanelWidth;
            rail.SetModules(modules);
            rail.ActiveKey = QuanLyCuaHangBanhMi.UI.NavigationCatalog.Sales;
            rail.ModuleSelected += (_, module) =>
            {
                if (module.Key == QuanLyCuaHangBanhMi.UI.NavigationCatalog.Pos)
                    HideNavFlyout(); // Đang ở màn hình bán hàng: chỉ đóng menu
                else if (module.Key != QuanLyCuaHangBanhMi.UI.NavigationCatalog.Sales)
                    OpenAdminModule(module.Key);
            };

            var subNav = new QuanLyCuaHangBanhMi.Controls.SubNavPanel { Dock = DockStyle.Fill, Module = salesModule };
            subNav.ItemSelected += (_, item) => OpenAdminModule(item.Key);

            _navFlyout.Controls.Add(rail);
            _navFlyout.Controls.Add(subNav);
            subNav.BringToFront();

            // Thứ tự dock: thanh tiêu đề (Top, hết chiều ngang) → menu trái (Left, nằm dưới tiêu đề) → tlpBody (Fill, phần còn lại).
            Controls.Add(_navFlyout);
            tlpHeader.SendToBack();
            tlpBody.BringToFront();
        }

        private void OpenAdminModule(string navKey)
        {
            if (!ConfirmDiscardPendingOrders(L.T("Chuyển sang quản lý"))) return;
            RequestedNavKey = navKey;
            _skipCloseConfirm = true;
            Close();
        }

        private void ShowOrdersMenu()
        {
            mnuOrders.Items.Clear();

            var parked = new ToolStripMenuItem(L.F("Đơn chờ ({0})", _parkedOrders.Count));
            if (_parkedOrders.Count == 0)
            {
                parked.DropDownItems.Add(new ToolStripMenuItem(L.T("Chưa có đơn nào đang chờ")) { Enabled = false });
            }
            else
            {
                for (int i = 0; i < _parkedOrders.Count; i++)
                {
                    ParkedOrder p = _parkedOrders[i];
                    int qty = p.Items.TongSoMon;
                    string text = L.F("#{0}   {1:HH:mm}   •   {2} món   •   {3}", i + 1, p.Time, qty, Money(p.Total));
                    if (p.CustomerName.Length > 0) text += "   •   " + p.CustomerName;
                    if (p.OrderType == "GiaoHang") text += "   •   Giao · " + SourceText(p.Source);
                    else if (p.OrderType == "TaiQuay" && p.TableNo.HasValue) text += L.F("   •   Bàn {0}", p.TableNo);
                    else if (p.OrderType == "MangDi") text += L.T("   •   Mang về");
                    parked.DropDownItems.Add(text, null, (s, e) => RestoreParkedOrder(p));
                }
                parked.DropDownItems.Add(new ToolStripSeparator());
                var clearAll = new ToolStripMenuItem(L.T("Xóa tất cả đơn chờ")) { ForeColor = Danger };
                clearAll.Click += (s, e) =>
                {
                    if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(this, L.F("Xóa {0} đơn đang chờ?", _parkedOrders.Count), L.F("Xóa {0} đơn", _parkedOrders.Count), destructive: true, cancelText: L.T("Giữ lại"))) return;
                    _parkedOrders.Clear();
                    UpdateParkedButton();
                };
                parked.DropDownItems.Add(clearAll);
            }
            mnuOrders.Items.Add(parked);
            if (UserSession.HasPermission(PermissionCodes.PosSearch))
                mnuOrders.Items.Add(L.T("Đơn trong ngày"), null, (s, e) => OpenTodayOrders());
            mnuOrders.Show(btnOrders, new Point(0, btnOrders.Height));
        }

        private void ShowSettingsMenu()
        {
            mnuSettings.Items.Clear();
            mnuSettings.Items.Add(new ToolStripMenuItem(UserSession.FullName) { Enabled = false });
            if (_tenChiNhanh.Length > 0)
                mnuSettings.Items.Add(new ToolStripMenuItem(_tenChiNhanh) { Enabled = false });
            if (_shiftText.Length > 0)
                mnuSettings.Items.Add(new ToolStripMenuItem(_shiftText) { Enabled = false });
            mnuSettings.Items.Add(new ToolStripSeparator());
            var logout = new ToolStripMenuItem(L.T("Đăng xuất")) { ForeColor = Danger };
            logout.Click += (s, e) => Logout();
            mnuSettings.Items.Add(logout);
            mnuSettings.Show(btnSettings, new Point(0, btnSettings.Height));
        }

        private void ShowParkedMenu() => ShowOrdersMenu();

        private void RestoreParkedOrder(ParkedOrder parked)
        {
            if (!_donHang.Trong)
            {
                if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(this, L.T("Đơn đang order sẽ được cất vào danh sách chờ để mở đơn đã chọn."),
                        L.T("Cất và mở đơn"), L.T("Mở đơn chờ"))) return;
                ParkCurrentOrder(false);
            }

            _parkedOrders.Remove(parked);
            ResetOrder();

            _donHang.NapDongTu(parked.Items);
            RefreshCartStockLimits();

            int sourceIndex = Array.FindIndex(OrderSources, s => s.Code == parked.Source);
            cboSource.SelectedIndex = Math.Max(0, sourceIndex);
            SetOrderType(parked.OrderType);
            if (parked.OrderType == "TaiQuay") SetTableNo(parked.TableNo ?? 1);
            txtAddress.Text = parked.Address;
            numShipFee.Value = Math.Min(numShipFee.Maximum, parked.ShipFee);
            _maKhuyenMai = parked.PromoId;
            if (parked.CustomerPhone.Length > 0)
            {
                txtCustomerPhone.Text = parked.CustomerPhone;
                FindCustomer(true);
            }

            UpdateParkedButton();
            Recalculate();
        }

        #endregion

        #region ======================== THANH TOÁN & LƯU HÓA ĐƠN ========================

        private void Checkout()
        {
            CommitCartEdit();
            Recalculate();

            // Nhân viên kiểm tra có được lập đơn này không (NhanVien ··> DonHang).
            string? loiNhanVien = NhanVienBanHang.HienTai().KiemTraLapDon(_donHang);
            if (loiNhanVien != null)
            {
                MessageBox.Show(loiNhanVien, L.T("Chưa thể thanh toán"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string loaiDon = _orderType;
            string diaChi = txtAddress.Text.Trim();
            if (loaiDon == "TaiQuay")
            {
                if (!_tableNo.HasValue)
                {
                    MessageBox.Show(L.T("Chọn bàn (1–4) cho đơn tại bàn vỉa hè."), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                diaChi = L.F("Bàn {0}", _tableNo);
            }
            if (loaiDon == "GiaoHang" && diaChi.Length == 0)
            {
                MessageBox.Show(L.T("Đơn giao hàng cần nhập địa chỉ giao."), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtAddress.Focus();
                return;
            }

            // Thanh toán là một đối tượng: lớp con tự biết cần tiền khách đưa không và tự kiểm tra hợp lệ.
            decimal tienKhachDua = _tongThanhToan;
            if (HinhThucDangChon.CanNhapTienKhachDua && !string.IsNullOrWhiteSpace(txtCustomerMoney.Text)
                && !TryParseMoney(txtCustomerMoney.Text, out tienKhachDua))
            {
                MessageBox.Show(L.T("Số tiền khách đưa không hợp lệ."), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCustomerMoney.Focus();
                return;
            }
            ThanhToan thanhToan = ThanhToan.Tao(_paymentMethod, _tongThanhToan, tienKhachDua, txtPaymentRef.Text);
            string? loiThanhToan = thanhToan.KiemTra();
            if (loiThanhToan != null)
            {
                MessageBox.Show(loiThanhToan, L.T("Chưa thể thanh toán"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                if (thanhToan.CanNhapTienKhachDua) txtCustomerMoney.Focus();
                return;
            }

            // Không hỏi lại "Xác nhận thanh toán": tổng tiền, hình thức và tiền thối đã hiện sẵn trên hoá đơn,
            // hộp xác nhận lặp lại mỗi đơn chỉ khiến thu ngân bấm Yes theo phản xạ (Norman).
            string nguonDon = SelectedSourceCode;

            int? maKhuyenMai = _tienGiamKhuyenMai > 0 ? _maKhuyenMai : null;
            int maHoaDon;
            string maDon;
            try
            {
                var checkout = _orderService.Checkout(new CheckoutRequest
                {
                    MaChiNhanh = _maChiNhanh,
                    MaCodeChiNhanh = _maCodeChiNhanh,
                    MaThuNgan = UserSession.EmployeeID,
                    MaKhachHang = _maKhachHang,
                    MaKhuyenMai = maKhuyenMai,
                    NguonDon = nguonDon,
                    LoaiDon = loaiDon,
                    DiaChiGiao = diaChi,
                    HinhThucThanhToan = thanhToan.MaLuuDb,
                    MaThamChieu = thanhToan.MaThamChieuLuu,
                    TienHang = _tienHang,
                    TienGiam = (maKhuyenMai.HasValue ? _tienGiamKhuyenMai : 0) + _tienGiamHang + _tienDoiDiem,
                    PhiShip = _phiShip,
                    TongThanhToan = _tongThanhToan,
                    DiemCong = _diemCong,
                    DiemTru = _diemTru,
                    ChiTiet = _donHang.ChiTiet.ToList()
                }, _vnCulture);
                maHoaDon = checkout.MaHoaDon;
                maDon = checkout.MaDon;
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể thanh toán"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                LoadProducts();
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi lưu hóa đơn: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var done = new StringBuilder();
            done.AppendLine(L.F("Đã thanh toán đơn {0}", maDon));
            done.AppendLine();
            done.AppendLine(L.F("Tổng tiền:  {0}", Money(_tongThanhToan)));
            if (thanhToan is TienMat tienMat)
                done.AppendLine(L.F("Tiền thối lại:  {0}", Money(tienMat.TienThoi)));
            if (_maKhachHang.HasValue)
                done.AppendLine(L.F("Điểm tích lũy:  +{0:N0}", _diemCong) + (_diemTru > 0 ? $"  /  -{_diemTru:N0}" : ""));
            MessageBox.Show(done.ToString(), L.T("✅ Thanh toán thành công"), MessageBoxButtons.OK, MessageBoxIcon.Information);

            // Xuất hóa đơn qua interface IXuatHoaDon: POS không cần biết đó là in giấy hay file điện tử.
            var cachXuat = new List<IXuatHoaDon>();
            if (chkPrintReceipt.Checked && UserSession.HasPermission(PermissionCodes.PosPrint))
                cachXuat.Add(new InHoaDonGiay());
            if (chkEInvoice != null && chkEInvoice.Checked && UserSession.HasPermission(PermissionCodes.PosPrint))
                cachXuat.Add(new HoaDonDienTu());
            foreach (IXuatHoaDon xuat in cachXuat)
                xuat.Xuat(this, maHoaDon, thanhToan);

            ResetOrder();
            LoadProducts();
            LoadShiftInfo();
        }

        #endregion

        #region ======================== HEADER: LỊCH SỬ / ĐĂNG XUẤT / PHÍM TẮT ========================

        private void OpenTodayOrders()
        {
            if (!DemandPermission(PermissionCodes.PosSearch)) return;
            using var dlg = new FormDonHomNay(_maChiNhanh, _tenChiNhanh);
            dlg.ShowDialog(this);
        }

        private bool ConfirmDiscardPendingOrders(string action)
        {
            CommitCartEdit();
            if (_donHang.Trong && _parkedOrders.Count == 0) return true;

            var parts = new List<string>();
            if (!_donHang.Trong) parts.Add(L.T("đơn đang order"));
            if (_parkedOrders.Count > 0) parts.Add(L.F("{0} đơn chờ", _parkedOrders.Count));
            return QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(this, L.F("Còn {0} chưa thanh toán sẽ bị mất.", string.Join(L.T(" và "), parts)),
                action, destructive: true, cancelText: L.T("Quay lại"));
        }

        private void Logout()
        {
            if (!ConfirmDiscardPendingOrders(L.T("Đăng xuất"))) return;
            IsLoggedOut = true;
            _skipCloseConfirm = true;
            Close();
        }

        private void FormOrder_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (_skipCloseConfirm || e.CloseReason != CloseReason.UserClosing) return;
            if (!ConfirmDiscardPendingOrders(L.T("Thoát chương trình")))
                e.Cancel = true;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && _navFlyout != null && _navFlyout.Visible)
            {
                HideNavFlyout();
                return true;
            }

            switch (keyData)
            {
                case Keys.F3:
                    if (!DemandPermission(PermissionCodes.PosCustomer)) return true;
                    txtCustomerPhone.Focus();
                    txtCustomerPhone.SelectAll();
                    return true;
                case Keys.F4:
                    OpenPromoDialog();
                    return true;
                case Keys.F8:
                    ParkCurrentOrder(true);
                    return true;
                case Keys.F9:
                    Checkout();
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        #endregion
    }
}
