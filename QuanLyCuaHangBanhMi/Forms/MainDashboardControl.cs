using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Controls;
using QuanLyCuaHangBanhMi.Data;
using QuanLyCuaHangBanhMi.Diagnostics;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.UI;

namespace QuanLyCuaHangBanhMi.Forms
{
    /// <summary>
    /// Trang Tổng quan (Dashboard chính) sau khi đăng nhập:
    /// gồm thanh điều khiển kỳ & chi nhánh, 5 thẻ KPI tương tác,
    /// cụm truy cập nhanh theo quyền, 2 biểu đồ phân tích và bảng top món bán chạy.
    /// </summary>
    public sealed class MainDashboardControl : UserControl
    {
        private const string PeriodToday = "today";
        private const string Period7Days = "7d";
        private const string Period30Days = "30d";
        private const string PeriodLatest = "latest";

        private readonly CultureInfo _vnCulture = new("vi-VN");
        private readonly System.Windows.Forms.Timer _clockTimer = new() { Interval = 1000 };

        private Panel _pnlHeader = null!;
        private Label _lblWelcome = null!;
        private Label _lblClock = null!;
        private Label _lblPeriodNotice = null!;
        private FlowLayoutPanel _flpHeaderControls = null!;
        private SegmentedPillBar _periodBar = null!;
        private ComboBox _cboBranch = null!;
        private ModernButton _btnRefresh = null!;

        private DashboardKpiCard _kpiRevenue = null!;
        private DashboardKpiCard _kpiOrders = null!;
        private DashboardKpiCard _kpiDiscount = null!;
        private DashboardKpiCard _kpiAov = null!;
        private DashboardKpiCard _kpiLowStock = null!;

        private TableLayoutPanel _tblQuick = null!;
        private Label _lblChartRevTitle = null!;
        private Label _lblChartRevSub = null!;
        private SegmentedPillBar _revChartModeBar = null!;
        private ReportChartView _chartRevenue = null!;

        private Label _lblChartCatTitle = null!;
        private Label _lblChartCatSub = null!;
        private ReportChartView _chartCategory = null!;

        private Label _lblTopTitle = null!;
        private Label _lblTopSub = null!;
        private LinkLabel _lnkTopMore = null!;
        private DataGridView _dgvTopProducts = null!;

        private bool _userSelectedPeriod;
        private bool _branchesLoaded;
        private bool _suppressEvents;
        private string _selectedPeriod = PeriodToday;

        public event EventHandler? OpenOrderRequested;
        public event EventHandler<string>? NavigateRequested;

        public MainDashboardControl()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            DoubleBuffered = true;
            BackColor = AppTheme.Background;

            BuildLayout();

            _clockTimer.Tick += (_, _) => UpdateClockLabel();
            _clockTimer.Start();
            Disposed += (_, _) => _clockTimer.Dispose();
        }

        private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

        private void BuildLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = AppTheme.Background,
                Padding = new Padding(22, 16, 22, 18)
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(118)));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(122)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            Controls.Add(root);

            // ================= 1. HEADER & CONTROLS =================
            _pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = S(72),
                BackColor = AppTheme.Background,
                Margin = new Padding(0, 0, 0, 6)
            };
            root.Controls.Add(_pnlHeader, 0, 0);

            _lblWelcome = new Label
            {
                AutoSize = true,
                ForeColor = AppTheme.Text,
                Font = AppTheme.Display,
                Location = new Point(0, 0),
                Text = L.T("Xin chào!")
            };

            _lblClock = new Label
            {
                AutoSize = true,
                ForeColor = AppTheme.TextMuted,
                Font = AppTheme.Body,
                Location = new Point(2, S(36)),
                Text = ""
            };

            _lblPeriodNotice = new Label
            {
                AutoSize = true,
                ForeColor = AppTheme.PrimaryDarker,
                BackColor = AppTheme.PrimaryLight,
                Font = AppTheme.Caption,
                Padding = new Padding(8, 3, 8, 3),
                Visible = false,
                Text = ""
            };

            _flpHeaderControls = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = AppTheme.Background,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            _periodBar = new SegmentedPillBar
            {
                Height = S(36),
                Margin = new Padding(0, 0, 8, 0)
            };
            _periodBar.SetItems(new[]
            {
                (PeriodToday, L.T("Hôm nay")),
                (Period7Days, L.T("7 ngày")),
                (Period30Days, L.T("30 ngày")),
                (PeriodLatest, L.T("Kỳ gần nhất"))
            }, _selectedPeriod);
            _periodBar.SelectedKeyChanged += (_, key) =>
            {
                if (_suppressEvents) return;
                _userSelectedPeriod = true;
                _selectedPeriod = key;
                LoadData();
            };

            _cboBranch = new ComboBox
            {
                Width = S(175),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = AppTheme.Body,
                Visible = UserSession.IsAdmin,
                Margin = new Padding(0, S(4), 8, 0)
            };
            _cboBranch.SelectedIndexChanged += (_, _) =>
            {
                if (_suppressEvents) return;
                LoadData();
            };

            _btnRefresh = new ModernButton
            {
                Text = L.T("⟳  Làm mới"),
                Size = new Size(S(112), S(36)),
                BorderRadius = 10,
                BorderWidth = 1,
                NormalColor = Color.White,
                HoverColor = AppTheme.PrimaryLight,
                PressedColor = AppTheme.PrimarySelect,
                BorderColor = AppTheme.Border,
                ForeColor = AppTheme.Text,
                Font = AppTheme.BodyBold,
                Margin = Padding.Empty
            };
            _btnRefresh.Click += (_, _) => LoadData();

            _flpHeaderControls.Controls.Add(_periodBar);
            _flpHeaderControls.Controls.Add(_cboBranch);
            _flpHeaderControls.Controls.Add(_btnRefresh);

            _pnlHeader.Controls.AddRange(new Control[]
            {
                _lblWelcome, _lblClock, _lblPeriodNotice, _flpHeaderControls
            });
            _pnlHeader.Resize += (_, _) => LayoutHeader();
            _lblWelcome.SizeChanged += (_, _) => LayoutHeader();
            _lblPeriodNotice.TextChanged += (_, _) => LayoutHeader();

            // ================= 2. 5 KPI CARDS =================
            var tblKpis = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = AppTheme.Background,
                Margin = new Padding(0, 2, 0, 8),
                Padding = Padding.Empty
            };
            for (int i = 0; i < 5; i++)
                tblKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            tblKpis.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Controls.Add(tblKpis, 0, 1);

            _kpiRevenue = CreateKpiCard(tblKpis, 0, L.T("DOANH THU HÔM NAY"), L.T("0 đ"),
                L.T("Thực thu sau giảm giá"), AppTheme.Primary, DashboardIconKind.Revenue,
                NavigationCatalog.CanAccessTab(5) ? () => NavigateRequested?.Invoke(this, "rpt.1") : null);

            string ordersTarget = UserSession.HasPermission(PermissionCodes.PosSearch)
                ? "sales.orders"
                : (NavigationCatalog.CanAccessTab(5) ? "rpt.1" : "");
            _kpiOrders = CreateKpiCard(tblKpis, 1, L.T("ĐƠN HOÀN THÀNH"), "0",
                L.T("Hóa đơn đã thanh toán"), AppTheme.Info, DashboardIconKind.Orders,
                !string.IsNullOrEmpty(ordersTarget) ? () => NavigateRequested?.Invoke(this, ordersTarget) : null);

            _kpiDiscount = CreateKpiCard(tblKpis, 2, L.T("GIẢM GIÁ"), L.T("0 đ"),
                L.T("Khuyến mãi & ưu đãi hạng"), AppTheme.Warning, DashboardIconKind.Discount,
                NavigationCatalog.CanAccessTab(3) ? () => NavigateRequested?.Invoke(this, "promos") : null);

            _kpiAov = CreateKpiCard(tblKpis, 3, L.T("TRUNG BÌNH / ĐƠN"), L.T("0 đ"),
                L.T("Giá trị đơn bình quân"), Color.FromArgb(13, 148, 136), DashboardIconKind.Average,
                NavigationCatalog.CanAccessTab(5) ? () => NavigateRequested?.Invoke(this, "rpt.1") : null);

            _kpiLowStock = CreateKpiCard(tblKpis, 4, L.T("NGUYÊN LIỆU SẮP HẾT"), "0",
                L.T("Kiểm tra cảnh báo tồn"), AppTheme.Danger, DashboardIconKind.LowStock,
                NavigationCatalog.CanAccessTab(4) ? () => NavigateRequested?.Invoke(this, "inv.5") : null);

            // ================= 3. QUICK ACCESS TILES =================
            var pnlQuick = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Background,
                Margin = new Padding(0, 2, 0, 8),
                Padding = Padding.Empty
            };
            root.Controls.Add(pnlQuick, 0, 2);

            var pnlQuickHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = S(28),
                BackColor = AppTheme.Background
            };
            pnlQuick.Controls.Add(pnlQuickHeader);

            var lblQuick = new Label
            {
                Text = L.T("TRUY CẬP NHANH"),
                Font = AppTheme.BodyBold,
                ForeColor = AppTheme.TextMuted,
                AutoSize = true,
                Location = new Point(0, S(2))
            };
            pnlQuickHeader.Controls.Add(lblQuick);

            if (UserSession.HasPermission(PermissionCodes.PosOrder))
            {
                var lblShortcutTip = new Label
                {
                    Text = L.T("Nhấn F2 để mở nhanh màn hình bán hàng"),
                    Font = AppTheme.Caption,
                    ForeColor = AppTheme.TextMuted,
                    AutoSize = true,
                    Anchor = AnchorStyles.Top | AnchorStyles.Right
                };
                pnlQuickHeader.Controls.Add(lblShortcutTip);
                pnlQuickHeader.Resize += (_, _) =>
                    lblShortcutTip.Location = new Point(Math.Max(180, pnlQuickHeader.Width - lblShortcutTip.PreferredWidth), S(4));
            }

            _tblQuick = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 1,
                BackColor = AppTheme.Background,
                Margin = Padding.Empty,
                Padding = new Padding(0, S(4), 0, 0)
            };
            _tblQuick.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            pnlQuick.Controls.Add(_tblQuick);
            _tblQuick.BringToFront();
            BuildQuickActions();

            // ================= 4. CHARTS & LEADERBOARD =================
            var tblBottom = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = AppTheme.Background,
                Margin = Padding.Empty
            };
            tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 41f));
            tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31f));
            tblBottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Controls.Add(tblBottom, 0, 3);

            // Card 1: Revenue Trend
            var cardRev = new RoundedCardPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 4, 6, 0),
                Padding = new Padding(16, 14, 16, 12)
            };
            tblBottom.Controls.Add(cardRev, 0, 0);

            var pnlRevHead = CreateCardHeader(out _lblChartRevTitle, out _lblChartRevSub,
                L.T("DOANH THU THEO NGÀY"), "");
            _revChartModeBar = new SegmentedPillBar
            {
                Height = S(28),
                Dock = DockStyle.Right
            };
            _revChartModeBar.SetItems(new[]
            {
                ("line", L.T("Đường")),
                ("bar", L.T("Cột"))
            }, "line");
            _revChartModeBar.SelectedKeyChanged += (_, mode) =>
            {
                _chartRevenue.ChartType = mode == "bar" ? ReportChartType.Bar : ReportChartType.Line;
                _chartRevenue.Invalidate();
            };
            pnlRevHead.Controls.Add(_revChartModeBar);

            _chartRevenue = new ReportChartView
            {
                Dock = DockStyle.Fill,
                Title = "",
                Subtitle = "",
                ChartType = ReportChartType.Line,
                BackColor = Color.White
            };
            cardRev.Controls.Add(_chartRevenue);
            cardRev.Controls.Add(pnlRevHead);

            // Card 2: Category Donut
            var cardCat = new RoundedCardPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 4, 6, 0),
                Padding = new Padding(16, 14, 16, 12)
            };
            tblBottom.Controls.Add(cardCat, 1, 0);

            var pnlCatHead = CreateCardHeader(out _lblChartCatTitle, out _lblChartCatSub,
                L.T("DOANH THU THEO DANH MỤC"), "");
            _chartCategory = new ReportChartView
            {
                Dock = DockStyle.Fill,
                Title = "",
                Subtitle = "",
                ChartType = ReportChartType.Pie,
                BackColor = Color.White
            };
            cardCat.Controls.Add(_chartCategory);
            cardCat.Controls.Add(pnlCatHead);

            // Card 3: Top Selling Products
            var cardTop = new RoundedCardPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 4, 0, 0),
                Padding = new Padding(16, 14, 16, 14)
            };
            tblBottom.Controls.Add(cardTop, 2, 0);

            var pnlTopHead = CreateCardHeader(out _lblTopTitle, out _lblTopSub,
                L.T("TOP MÓN BÁN CHẠY"), "");
            _lnkTopMore = new LinkLabel
            {
                Text = L.T("Chi tiết →"),
                AutoSize = true,
                Dock = DockStyle.Right,
                Font = AppTheme.BodyBold,
                LinkColor = AppTheme.Primary,
                ActiveLinkColor = AppTheme.PrimaryDark,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Visible = UserSession.HasPermission(PermissionCodes.ReportTopProduct),
                Padding = new Padding(0, S(2), 0, 0)
            };
            _lnkTopMore.LinkClicked += (_, _) => NavigateRequested?.Invoke(this, "rpt.2");
            pnlTopHead.Controls.Add(_lnkTopMore);

            _dgvTopProducts = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false
            };
            AppTheme.StyleGrid(_dgvTopProducts);
            _dgvTopProducts.ColumnHeadersHeight = S(34);
            _dgvTopProducts.RowTemplate.Height = S(35);
            _dgvTopProducts.CellPainting += TopProductsGrid_CellPainting;
            AppTheme.EmptyMessage(_dgvTopProducts, () => UserSession.HasPermission(PermissionCodes.ReportTopProduct)
                ? L.T("Chưa có món bán ra trong kỳ đã chọn.")
                : L.T("Cần quyền xem báo cáo món bán chạy."));

            cardTop.Controls.Add(_dgvTopProducts);
            cardTop.Controls.Add(pnlTopHead);
        }

        private Panel CreateCardHeader(out Label lblTitle, out Label lblSub, string title, string subtitle)
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = S(46),
                BackColor = Color.White
            };

            lblTitle = new Label
            {
                Text = title,
                Font = AppTheme.Subtitle,
                ForeColor = AppTheme.Text,
                AutoSize = true,
                Location = new Point(0, 0)
            };

            lblSub = new Label
            {
                Text = subtitle,
                Font = AppTheme.Caption,
                ForeColor = AppTheme.TextMuted,
                AutoSize = true,
                Location = new Point(0, S(23))
            };

            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);
            return header;
        }

        private static DashboardKpiCard CreateKpiCard(
            TableLayoutPanel parent, int col, string title, string value, string subtitle,
            Color accent, DashboardIconKind icon, Action? onClick)
        {
            var card = new DashboardKpiCard
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(col == 0 ? 0 : 6, 0, col == 4 ? 0 : 6, 0),
                Title = title,
                Value = value,
                Subtitle = subtitle,
                AccentColor = accent,
                IconKind = icon,
                Clickable = onClick != null
            };
            if (onClick != null)
                card.Click += (_, _) => onClick();
            parent.Controls.Add(card, col, 0);
            return card;
        }

        private void BuildQuickActions()
        {
            var actions = new List<(string Title, string Sub, string Hint, DashboardIconKind Icon, bool Primary, Action Click)>();

            if (UserSession.HasPermission(PermissionCodes.PosOrder))
                actions.Add((L.T("Bán hàng"), L.T("Tạo đơn & thanh toán"), "F2", DashboardIconKind.Pos, true,
                    () => OpenOrderRequested?.Invoke(this, EventArgs.Empty)));
            if (NavigationCatalog.CanAccessTab(1))
                actions.Add((L.T("Thực đơn"), L.T("Món, giá & công thức"), "", DashboardIconKind.Menu, false,
                    () => NavigateRequested?.Invoke(this, NavigationCatalog.Menu)));
            if (NavigationCatalog.CanAccessTab(2))
                actions.Add((L.T("Khách hàng"), L.T("Thành viên & tích điểm"), "", DashboardIconKind.Customers, false,
                    () => NavigateRequested?.Invoke(this, "customers")));
            if (NavigationCatalog.CanAccessTab(4))
                actions.Add((L.T("Kho"), L.T("Nhập xuất & kiểm kho"), "", DashboardIconKind.Inventory, false,
                    () => NavigateRequested?.Invoke(this, NavigationCatalog.Inventory)));
            if (actions.Count < 5 && NavigationCatalog.CanAccessTab(5))
                actions.Add((L.T("Báo cáo"), L.T("Doanh thu & xu hướng"), "", DashboardIconKind.Reports, false,
                    () => NavigateRequested?.Invoke(this, "rpt.0")));
            else if (actions.Count < 5 && NavigationCatalog.CanAccessTab(3))
                actions.Add((L.T("Khuyến mãi"), L.T("Ưu đãi & mã giảm giá"), "", DashboardIconKind.Promo, false,
                    () => NavigateRequested?.Invoke(this, "promos")));

            _tblQuick.Controls.Clear();
            _tblQuick.ColumnStyles.Clear();

            int count = Math.Max(1, actions.Count);
            _tblQuick.ColumnCount = count;
            float pct = 100f / count;
            for (int i = 0; i < count; i++)
                _tblQuick.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, pct));

            for (int i = 0; i < actions.Count; i++)
            {
                var a = actions[i];
                var tile = new DashboardActionTile
                {
                    Dock = DockStyle.Fill,
                    Margin = new Padding(i == 0 ? 0 : 6, 0, i == actions.Count - 1 ? 0 : 6, 0),
                    Title = a.Title,
                    Subtitle = a.Sub,
                    ShortcutHint = a.Hint,
                    IconKind = a.Icon,
                    IsPrimary = a.Primary
                };
                tile.Click += (_, _) => a.Click();
                _tblQuick.Controls.Add(tile, i, 0);
            }
        }

        private void LayoutHeader()
        {
            if (_pnlHeader == null || _pnlHeader.ClientSize.Width <= 0) return;

            int width = _pnlHeader.ClientSize.Width;
            _lblClock.Top = _lblWelcome.Bottom + S(2);

            if (_lblPeriodNotice.Visible)
            {
                _lblPeriodNotice.Left = _lblClock.Right + S(10);
                _lblPeriodNotice.Top = _lblClock.Top - S(2);
            }

            int rightX = width - _flpHeaderControls.Width;
            int leftEnd = _lblPeriodNotice.Visible ? _lblPeriodNotice.Right : _lblClock.Right;
            bool stackControls = rightX < Math.Max(_lblWelcome.Right, leftEnd) + S(16);

            if (stackControls)
            {
                int row2Top = Math.Max(_lblClock.Bottom, _lblPeriodNotice.Visible ? _lblPeriodNotice.Bottom : 0) + S(8);
                _flpHeaderControls.Location = new Point(0, row2Top);
                int desiredH = row2Top + _flpHeaderControls.Height + S(4);
                if (_pnlHeader.Height != desiredH) _pnlHeader.Height = desiredH;
            }
            else
            {
                _flpHeaderControls.Location = new Point(Math.Max(0, rightX), S(8));
                int desiredH = Math.Max(S(64), _lblClock.Bottom + S(6));
                if (_pnlHeader.Height != desiredH) _pnlHeader.Height = desiredH;
            }
        }

        private void UpdateClockLabel()
        {
            if (_lblClock == null) return;
            CultureInfo culture = L.IsVietnamese ? _vnCulture : CultureInfo.GetCultureInfo("en-US");
            string role = string.IsNullOrWhiteSpace(UserSession.RoleName) ? "" : "  ·  " + UserSession.RoleName;
            _lblClock.Text = DateTime.Now.ToString("dddd, dd/MM/yyyy  ·  HH:mm:ss", culture) + role;
            LayoutHeader();
        }

        public void LoadData()
        {
            if (DesignTimeHelper.IsDesignTime(this)) return;

            try
            {
                _lblWelcome.Text = L.F("Xin chào, {0}!", UserSession.FullName);
                UpdateClockLabel();
                EnsureBranchesLoaded();

                int branchId = GetSelectedBranchId();
                DateTime today = DateTime.Today;

                // Lần mở đầu: nếu hôm nay và 30 ngày qua chưa có đơn, tự chuyển sang kỳ dữ liệu gần nhất (nếu có)
                if (!_userSelectedPeriod && UserSession.HasPermission(PermissionCodes.ReportRevenue))
                {
                    var todayRev = ReportService.GetRevenueSummary(today, today, branchId);
                    if (todayRev.TotalOrders == 0)
                    {
                        var recent30 = ReportService.GetRevenueSummary(today.AddDays(-29), today, branchId);
                        if (recent30.TotalOrders > 0)
                        {
                            _selectedPeriod = Period30Days;
                        }
                        else if (ReportService.GetLatestPaidOrderDate(branchId) != null)
                        {
                            _selectedPeriod = PeriodLatest;
                        }
                    }

                    _suppressEvents = true;
                    _periodBar.SelectedKey = _selectedPeriod;
                    _suppressEvents = false;
                }

                (DateTime from, DateTime to, string periodBadge) = ResolveDateRange(today, branchId);

                if (string.IsNullOrEmpty(periodBadge))
                {
                    _lblPeriodNotice.Visible = false;
                }
                else
                {
                    _lblPeriodNotice.Text = periodBadge;
                    _lblPeriodNotice.Visible = true;
                }
                LayoutHeader();

                // 1. Nạp KPI doanh thu
                string periodText = from == to
                    ? from.ToString("dd/MM/yyyy")
                    : $"{from:dd/MM} – {to:dd/MM/yyyy}";

                if (UserSession.HasPermission(PermissionCodes.ReportRevenue))
                {
                    var summary = ReportService.GetRevenueSummary(from, to, branchId);
                    _kpiRevenue.Title = _selectedPeriod == PeriodToday ? L.T("DOANH THU HÔM NAY") : L.T("DOANH THU KỲ CHỌN");
                    _kpiRevenue.Value = summary.TotalRevenue.ToString("N0", _vnCulture) + " đ";
                    _kpiRevenue.Subtitle = periodText;

                    _kpiOrders.Value = summary.TotalOrders.ToString("N0", _vnCulture);
                    _kpiOrders.Subtitle = L.T("Hóa đơn đã thanh toán");

                    _kpiDiscount.Value = summary.TotalDiscount.ToString("N0", _vnCulture) + " đ";
                    _kpiDiscount.Subtitle = L.T("Khuyến mãi & ưu đãi hạng");

                    _kpiAov.Value = summary.AverageOrderValue.ToString("N0", _vnCulture) + " đ";
                    _kpiAov.Subtitle = L.T("Giá trị đơn bình quân");
                }
                else
                {
                    string noPerm = L.T("Cần quyền xem báo cáo doanh thu");
                    _kpiRevenue.Value = "—";
                    _kpiRevenue.Subtitle = noPerm;
                    _kpiOrders.Value = "—";
                    _kpiOrders.Subtitle = noPerm;
                    _kpiDiscount.Value = "—";
                    _kpiDiscount.Subtitle = noPerm;
                    _kpiAov.Value = "—";
                    _kpiAov.Subtitle = noPerm;
                }

                // 2. Nạp KPI cảnh báo tồn kho hiện tại
                int lowStock = 0;
                if (UserSession.HasPermission(PermissionCodes.InventoryWarning)
                    || UserSession.HasPermission(PermissionCodes.ReportStock))
                {
                    DataTable inv = ReportService.GetInventoryConsumptionReport(branchId, true, "", today.AddDays(-7), today);
                    lowStock = inv.Rows.Count;
                }

                _kpiLowStock.Value = lowStock.ToString("N0", _vnCulture);
                if (lowStock > 0)
                {
                    _kpiLowStock.AccentColor = AppTheme.Danger;
                    _kpiLowStock.ValueColor = AppTheme.Danger;
                    _kpiLowStock.IconKind = DashboardIconKind.LowStock;
                    _kpiLowStock.Subtitle = L.T("Cần bổ sung ngay");
                }
                else
                {
                    _kpiLowStock.AccentColor = AppTheme.Success;
                    _kpiLowStock.ValueColor = AppTheme.Success;
                    _kpiLowStock.IconKind = DashboardIconKind.CheckShield;
                    _kpiLowStock.Subtitle = L.T("Tất cả trên định mức");
                }

                // 3. Nạp Top món bán chạy
                DataTable top = UserSession.HasPermission(PermissionCodes.ReportTopProduct)
                    ? ReportService.GetBestSellerReport(from, to, branchId, 0, 8, true)
                    : new DataTable();

                _lblTopTitle.Text = _selectedPeriod == PeriodToday ? L.T("TOP MÓN BÁN CHẠY HÔM NAY") : L.T("TOP MÓN BÁN CHẠY");
                _lblTopSub.Text = periodText;
                BindTopProductsGrid(top);

                // 4. Nạp Biểu đồ
                LoadCharts(from, to, today, branchId);
            }
            catch (Exception ex)
            {
                ApplicationLogger.Error("Loading main dashboard failed.", ex);
                _kpiRevenue.Value = "—";
                _kpiOrders.Value = "—";
                _kpiDiscount.Value = "—";
                _kpiAov.Value = "—";
                _kpiLowStock.Value = "—";
                MessageBox.Show(L.T("Không tải được dữ liệu tổng quan: ") + ErrorMessages.Friendly(ex),
                    L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void EnsureBranchesLoaded()
        {
            if (!UserSession.IsAdmin || _branchesLoaded) return;
            try
            {
                _suppressEvents = true;
                DataTable dt = ReportService.GetBranches();
                _cboBranch.DataSource = dt;
                _cboBranch.DisplayMember = "TenChiNhanh";
                _cboBranch.ValueMember = "MaChiNhanh";
                if (_cboBranch.Items.Count > 0) _cboBranch.SelectedIndex = 0;
                _branchesLoaded = true;
            }
            catch (Exception ex)
            {
                ApplicationLogger.Error("Loading dashboard branches failed.", ex);
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private int GetSelectedBranchId()
        {
            if (!UserSession.IsAdmin) return UserSession.MaChiNhanh;
            return _cboBranch.SelectedValue is int id ? id : 0;
        }

        private (DateTime From, DateTime To, string Notice) ResolveDateRange(DateTime today, int branchId)
        {
            switch (_selectedPeriod)
            {
                case Period7Days:
                    return (today.AddDays(-6), today, "");
                case Period30Days:
                    return (today.AddDays(-29), today, "");
                case PeriodLatest:
                    if (ReportService.GetLatestPaidOrderDate(branchId) is DateTime latest)
                    {
                        DateTime start = latest.AddDays(-29);
                        string note = L.F("Kỳ gần nhất có đơn: {0:dd/MM} – {1:dd/MM/yyyy}", start, latest);
                        return (start, latest, note);
                    }
                    return (today.AddDays(-29), today, "");
                default:
                    return (today, today, "");
            }
        }

        private void BindTopProductsGrid(DataTable top)
        {
            _dgvTopProducts.DataSource = top;
            foreach (DataGridViewColumn col in _dgvTopProducts.Columns)
            {
                string ht = col.HeaderText;
                if (ht.Contains("SKU") || ht == "ĐVT" || ht.StartsWith("Danh", StringComparison.OrdinalIgnoreCase))
                {
                    col.Visible = false;
                }
                else if (ht.StartsWith("Hạng"))
                {
                    col.HeaderText = "#";
                    col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    col.Width = S(38);
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                }
                else if (ht.StartsWith("Tên"))
                {
                    col.HeaderText = L.T("Món");
                    col.FillWeight = 210;
                }
                else if (ht.StartsWith("Số Lượng", StringComparison.OrdinalIgnoreCase))
                {
                    col.HeaderText = L.T("SL");
                    col.FillWeight = 48;
                    col.DefaultCellStyle.Format = "N0";
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (ht.StartsWith("Doanh", StringComparison.OrdinalIgnoreCase))
                {
                    col.HeaderText = L.T("Doanh thu");
                    col.FillWeight = 95;
                    col.DefaultCellStyle.Format = "N0";
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (ht.StartsWith("Tỷ", StringComparison.OrdinalIgnoreCase))
                {
                    col.HeaderText = "%";
                    col.FillWeight = 52;
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        private void LoadCharts(DateTime from, DateTime to, DateTime today, int branchId)
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportRevenue))
            {
                _lblChartRevSub.Text = _lblChartCatSub.Text = L.T("Cần quyền xem báo cáo doanh thu");
                _chartRevenue.DataPoints = new();
                _chartCategory.DataPoints = new();
                _chartRevenue.Invalidate();
                _chartCategory.Invalidate();
                return;
            }

            DateTime chartFrom = from;
            DateTime chartTo = to;

            // Khi xem "Hôm nay", biểu đồ đường lấy 30 ngày gần nhất (hoặc tính đến ngày có đơn gần nhất) để thấy xu hướng.
            if (_selectedPeriod == PeriodToday)
            {
                chartTo = today;
                chartFrom = today.AddDays(-29);
                var daily = ReportService.GetDailyRevenueChartData(chartFrom, chartTo, branchId);
                if (daily.Count == 0 && ReportService.GetLatestPaidOrderDate(branchId) is DateTime latest)
                {
                    chartTo = latest;
                    chartFrom = latest.AddDays(-29);
                }
            }

            string chartPeriod = $"{chartFrom:dd/MM} – {chartTo:dd/MM/yyyy}" +
                                 (chartTo < today && _selectedPeriod == PeriodToday ? L.T(" (đến ngày có hóa đơn gần nhất)") : "");

            _lblChartRevSub.Text = chartPeriod;
            _chartRevenue.DataPoints = ReportService.GetDailyRevenueChartData(chartFrom, chartTo, branchId);
            _chartRevenue.Invalidate();

            string catPeriod = from == to ? from.ToString("dd/MM/yyyy") : $"{from:dd/MM} – {to:dd/MM/yyyy}";
            var catData = ReportService.GetCategoryRevenueChartData(from, to, branchId);
            if (catData.Count == 0 && _selectedPeriod == PeriodToday)
            {
                catData = ReportService.GetCategoryRevenueChartData(chartFrom, chartTo, branchId);
                catPeriod = chartPeriod;
            }

            _lblChartCatSub.Text = catPeriod;
            _chartCategory.DataPoints = catData;
            _chartCategory.Invalidate();
        }

        private void TopProductsGrid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            DataGridViewColumn col = _dgvTopProducts.Columns[e.ColumnIndex];
            if (col.Name != "Hạng" && col.HeaderText != "#") return;

            e.PaintBackground(e.CellBounds, true);
            e.Paint(e.CellBounds, DataGridViewPaintParts.Border);

            if (e.Graphics != null && e.Value != null)
            {
                int rank = 0;
                int.TryParse(e.Value.ToString(), out rank);
                string text = rank > 0 ? rank.ToString() : e.Value.ToString() ?? "";

                Color bg = rank switch
                {
                    1 => Color.FromArgb(254, 243, 199),
                    2 => Color.FromArgb(226, 232, 240),
                    3 => Color.FromArgb(255, 237, 213),
                    _ => Color.Transparent
                };
                Color fg = rank switch
                {
                    1 => Color.FromArgb(180, 83, 9),
                    2 => Color.FromArgb(71, 85, 105),
                    3 => Color.FromArgb(194, 65, 12),
                    _ => AppTheme.TextMuted
                };

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                int size = S(22);
                Rectangle badge = new Rectangle(
                    e.CellBounds.X + (e.CellBounds.Width - size) / 2,
                    e.CellBounds.Y + (e.CellBounds.Height - size) / 2,
                    size, size);

                if (bg != Color.Transparent)
                {
                    using var path = DashboardVectorIcons.CreateRoundedRect(badge, size / 2f);
                    using var b = new SolidBrush(bg);
                    e.Graphics.FillPath(b, path);
                }

                TextRenderer.DrawText(e.Graphics, text, AppTheme.BodyBold, badge, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            e.Handled = true;
        }
    }
}
