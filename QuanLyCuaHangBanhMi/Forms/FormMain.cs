using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data;
using QuanLyCuaHangBanhMi.Diagnostics;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.Services.Abstractions;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class FormMain : Form
    {
        private readonly CultureInfo _vnCulture = new CultureInfo("vi-VN");
        private readonly int _startTab;

        /// <summary>true khi người dùng đăng xuất (Program quay lại màn hình đăng nhập).</summary>
        public bool IsLoggedOut { get; private set; }

        /// <summary>true khi người dùng đổi ngôn ngữ (Program mở lại FormMain, không cần đăng nhập lại).</summary>
        public bool IsLanguageChanged { get; private set; }

        private Button _btnNgonNgu = null!;

        /// <param name="startTab">0=Tổng quan, 1=Thực đơn, 2=Khách, 3=KM, 4=Kho, 5=Báo cáo, 6=Nhân viên</param>
        private readonly IOrderService _orderService;

        public FormMain(IOrderService orderService, int startTab = 0)
        {
            _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
            _startTab = Math.Clamp(startTab, 0, 6);
            InitializeComponent();
            Localization.UiTranslator.Apply(this); // dịch giao diện theo ngôn ngữ đang chọn
            ApplyBrandHeader();
            SetupSidebar();
        }

        // ======================== ĐIỀU HƯỚNG 2 TẦNG ========================
        // Tầng 1: thanh module cha (Tổng quan, Bán hàng, Quản trị, Quản lý kho, Báo cáo thống kê).
        // Tầng 2: sidebar con liệt kê chức năng của module đang chọn.

        private QuanLyCuaHangBanhMi.Controls.ModuleRail _rail = null!;
        private QuanLyCuaHangBanhMi.Controls.SubNavPanel _subNav = null!;
        private IReadOnlyList<UI.NavItem> _modules = Array.Empty<UI.NavItem>();
        private readonly Dictionary<string, string> _lastChildByModule = new();
        private string _activeKey = UI.NavigationCatalog.Dashboard;
        private bool _subNavHidden;
        private TabPage _tabHost = null!;
        private Form? _hostedForm;

        private static string SubNavStateFile => System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "QuanLyCuaHangBanhMi", "subnav-hidden.txt");

        private void SetupSidebar()
        {
            panelSidebar.Controls.Clear();
            panelSidebar.BackColor = UI.AppTheme.Sidebar;

            _rail = new QuanLyCuaHangBanhMi.Controls.ModuleRail { Dock = DockStyle.Left };
            _rail.Width = _rail.PreferredPanelWidth;
            _rail.ModuleSelected += (_, module) => NavigateTo(module);

            _subNav = new QuanLyCuaHangBanhMi.Controls.SubNavPanel { Dock = DockStyle.Fill };
            _subNav.ItemSelected += (_, item) => NavigateTo(item);

            // Thêm trước = dock trước: thanh module nằm sát trái, sidebar con bên phải nó.
            panelSidebar.Controls.Add(_rail);
            panelSidebar.Controls.Add(_subNav);
            _subNav.BringToFront();

            // Trang chứa các form được mở ngay trong màn hình chính (kho, tra cứu đơn).
            _tabHost = new TabPage { BackColor = UI.AppTheme.Background };
            tabMain.TabPages.Add(_tabHost);

            // Báo cáo đã có sidebar con nên bỏ thanh tab ngang cũ ở đầu trang báo cáo.
            if (btnSubNavDashboard?.Parent != null) btnSubNavDashboard.Parent.Visible = false;

            try { _subNavHidden = System.IO.File.Exists(SubNavStateFile) && System.IO.File.ReadAllText(SubNavStateFile).Trim() == "1"; }
            catch { /* không đọc được thì hiện sidebar con như mặc định */ }
            panelSidebar.Visible = true;
            UpdateSidebarWidth();
        }

        private void UpdateSidebarWidth()
        {
            bool showSub = !_subNavHidden && _subNav.Module != null;
            _subNav.Visible = showSub;
            panelSidebar.Width = _rail.Width + (showSub ? _subNav.PreferredPanelWidth : 0);
        }

        private void ToggleSubNav()
        {
            _subNavHidden = !_subNavHidden;
            UpdateSidebarWidth();
            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SubNavStateFile)!);
                System.IO.File.WriteAllText(SubNavStateFile, _subNavHidden ? "1" : "0");
            }
            catch { /* chỉ là tiện ích nhớ trạng thái */ }
        }

        /// <summary>Điểm điều hướng duy nhất: module cha, chức năng con, hay yêu cầu từ màn hình bán hàng.</summary>
        private void NavigateTo(UI.NavItem item)
        {
            // Bấm module cha: mở lại chức năng con dùng gần nhất, hoặc chức năng đầu tiên.
            if (item.Children.Count > 0)
            {
                UI.NavItem? child = UI.NavigationCatalog.Find(_modules, _lastChildByModule.GetValueOrDefault(item.Key))
                                    ?? UI.NavigationCatalog.DefaultChild(item);
                if (child != null) NavigateTo(child);
                return;
            }

            if (item.Key == UI.NavigationCatalog.Pos)
            {
                OpenOrderScreen();
                return;
            }

            SetActive(item);

            if (item.Key == "sales.orders")
                ShowHosted(CreateTodayOrdersForm());
            else if (item.Key.StartsWith("inv.", StringComparison.Ordinal))
                ShowHosted(CreateWarehouseForm(int.Parse(item.Key[4..])));
            else if (item.Key.StartsWith("menu.", StringComparison.Ordinal))
            {
                ShowTab(1);
                ucMenuManagement.ShowSection(int.Parse(item.Key[5..]));
            }
            else if (item.Key.StartsWith("rpt.", StringComparison.Ordinal))
            {
                _currentReportSubIndex = int.Parse(item.Key[4..]);
                ShowTab(5);
            }
            else if (item.Key.StartsWith("admin.", StringComparison.Ordinal))
            {
                ShowTab(6);
                administration.OpenSection(item.Key);
            }
            else
                ShowTab(item.Tab ?? 0);
        }

        private void NavigateTo(string key)
        {
            UI.NavItem? item = UI.NavigationCatalog.Find(_modules, key)
                               ?? UI.NavigationCatalog.Find(_modules, UI.NavigationCatalog.Dashboard);
            if (item != null) NavigateTo(item);
        }

        private void SetActive(UI.NavItem item)
        {
            UI.NavItem module = item.Parent ?? item;
            _activeKey = item.Key;
            _rail.ActiveKey = module.Key;
            _subNav.Module = module.Children.Count > 0 ? module : null;
            _subNav.ActiveKey = item.Key;
            if (item.Parent != null) _lastChildByModule[module.Key] = item.Key;
            UpdateSidebarWidth();
        }

        /// <summary>Nhúng một form vào vùng nội dung thay vì mở cửa sổ riêng.</summary>
        private void ShowHosted(Form? form)
        {
            DisposeHosted();
            if (form == null) return;

            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.WindowState = FormWindowState.Normal;
            form.MinimumSize = Size.Empty;
            form.Dock = DockStyle.Fill;
            _tabHost.Controls.Add(form);
            tabMain.SelectedTab = _tabHost;
            form.Show();
            _hostedForm = form;
        }

        private void DisposeHosted()
        {
            if (_hostedForm == null) return;
            Form old = _hostedForm;
            _hostedForm = null;
            _tabHost.Controls.Remove(old);
            old.Dispose();
        }

        private static Form CreateWarehouseForm(int functionId) => functionId switch
        {
            1 => new FormNguyenLieu(),
            2 => new FormNhapXuatKho(),
            3 => new FormDieuChuyen(),
            4 => new FormKiemKho(),
            5 => new FormCanhBaoTon(),
            6 => new FormNhaCungCap(),
            _ => new FormThietBi()
        };

        private Form? CreateTodayOrdersForm()
        {
            try
            {
                var branch = _orderService.GetBranchByEmployee(UserSession.EmployeeID);
                if (branch == null)
                {
                    MessageBox.Show(this, L.T("Không xác định được chi nhánh của tài khoản đang đăng nhập."),
                        L.T("Tra cứu đơn hàng"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return null;
                }
                var form = new FormDonHomNay(_orderService, branch.MaChiNhanh, branch.TenChiNhanh);
                // Đang nằm trong màn hình chính nên không cần nút Đóng.
                foreach (Control c in form.Controls.Find("btnClose", true)) c.Visible = false;
                return form;
            }
            catch (Exception ex)
            {
                UI.ErrorMessages.Show(this, L.T("Không mở được tra cứu đơn hàng"), ex);
                return null;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F2 && UserSession.HasPermission(PermissionCodes.PosOrder))
            {
                OpenOrderScreen();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Logo hoa sen + tên tiệm trên thanh tiêu đề; nút Đăng xuất là nút phụ, không phải nút đỏ.</summary>
        private void ApplyBrandHeader()
        {
            UI.AppTheme.ApplyAppIcon(this);
            BackColor = UI.AppTheme.Background;

            FormBorderStyle = FormBorderStyle.None;
            TaoNutCuaSo();
            var logo = new QuanLyCuaHangBanhMi.Controls.LotusLogo { OnDark = true, Location = new Point(62, 12), Size = new Size(42, 42) };
            panelTop.Controls.Add(logo);
            lblHeaderTitle.Left = logo.Right + 8;
            lblHeaderTitle.Text = L.T("BÁNH MÌ NGON");
            lblHeaderTitle.Font = UI.AppTheme.Title;
            lblHeaderTitle.Top = (panelTop.Height - lblHeaderTitle.PreferredHeight) / 2;
            lblUserInfo.Font = UI.AppTheme.Body;
            // Bấm vào tên người dùng để mở Hồ sơ cá nhân (UC-24).
            lblUserInfo.Cursor = Cursors.Hand;
            lblUserInfo.MouseEnter += (_, _) => lblUserInfo.Font = new Font(UI.AppTheme.Body, FontStyle.Underline);
            lblUserInfo.MouseLeave += (_, _) => lblUserInfo.Font = UI.AppTheme.Body;
            lblUserInfo.Click += (_, _) => MoHoSoCaNhan();
            new ToolTip().SetToolTip(lblUserInfo, L.T("Hồ sơ cá nhân — xem và sửa thông tin của bạn"));

            btnLogout.BackColor = UI.AppTheme.Primary;
            btnLogout.ForeColor = Color.White;
            btnLogout.Font = UI.AppTheme.BodyBold;
            btnLogout.FlatAppearance.BorderSize = 1;
            btnLogout.FlatAppearance.BorderColor = Color.FromArgb(235, 160, 205);
            btnLogout.FlatAppearance.MouseOverBackColor = UI.AppTheme.PrimaryDark;
            btnLogout.FlatAppearance.MouseDownBackColor = UI.AppTheme.PrimaryDarker;
            btnLogout.Width = 110;
            TaoNutNgonNgu();

            panelTop.Resize += (_, _) => LayoutHeaderRight();
            panelTop.MouseDown += KeoThanhTieuDe;
            lblHeaderTitle.MouseDown += KeoThanhTieuDe;
            logo.MouseDown += KeoThanhTieuDe;
            panelTop.Resize += (_, _) => LayoutHeaderRight();
            Resize += (_, _) => CapNhatNutPhongTo();
            LayoutHeaderRight();
        }

        private Button _btnThuNho = null!;
        private Button _btnPhongTo = null!;
        private Button _btnDongCuaSo = null!;

        private void TaoNutCuaSo()
        {
            _btnThuNho = NutCuaSo("—", () => WindowState = FormWindowState.Minimized);
            _btnPhongTo = NutCuaSo("□", DoiPhongTo);
            _btnDongCuaSo = NutCuaSo("✕", Close);
            _btnDongCuaSo.FlatAppearance.MouseOverBackColor = Color.FromArgb(196, 43, 28);
            _btnDongCuaSo.FlatAppearance.MouseDownBackColor = Color.FromArgb(160, 30, 20);
            panelTop.Controls.Add(_btnDongCuaSo);
            panelTop.Controls.Add(_btnPhongTo);
            panelTop.Controls.Add(_btnThuNho);
        }

        private Button NutCuaSo(string text, Action click)
        {
            var nut = new Button
            {
                Text = text,
                Width = 46,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = UI.AppTheme.Primary,
                Font = new Font("Segoe UI", 11F),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            nut.FlatAppearance.BorderSize = 0;
            nut.FlatAppearance.MouseOverBackColor = UI.AppTheme.PrimaryDark;
            nut.FlatAppearance.MouseDownBackColor = UI.AppTheme.PrimaryDarker;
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

        private void CapNhatNutPhongTo()
        {
            if (_btnPhongTo == null) return;
            _btnPhongTo.Text = WindowState == FormWindowState.Maximized ? "❐" : "□";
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
        /// <summary>Canh "Xin chào…" và nút Đăng xuất về bên phải, không chồng lên nhau.</summary>
        /// <summary>Canh nút cửa sổ, Đăng xuất và tên người dùng sát mép phải.</summary>
        private void LayoutHeaderRight()
        {
            int right = panelTop.ClientSize.Width;
            foreach (Button nut in new[] { _btnDongCuaSo, _btnPhongTo, _btnThuNho })
            {
                if (nut == null) continue;
                nut.Height = panelTop.Height;
                nut.Top = 0;
                nut.Left = right - nut.Width;
                right = nut.Left;
            }
            btnLogout.Left = right - btnLogout.Width - 12;
            int truocLogout = btnLogout.Left;
            if (_btnNgonNgu != null)
            {
                _btnNgonNgu.Height = btnLogout.Height;
                _btnNgonNgu.Top = btnLogout.Top;
                _btnNgonNgu.Left = btnLogout.Left - _btnNgonNgu.Width - 8;
                truocLogout = _btnNgonNgu.Left;
            }
            lblUserInfo.Left = truocLogout - lblUserInfo.PreferredWidth - 16;
            lblUserInfo.Top = (panelTop.Height - lblUserInfo.PreferredHeight) / 2;
        }

        private void MoHoSoCaNhan()
        {
            using var hoSo = new FormHoSoCaNhan();
            hoSo.ShowDialog(this);
            if (hoSo.DaLuu)
            {
                lblUserInfo.Text = $"{UserSession.FullName} · {UserSession.RoleName}";
                LayoutHeaderRight();
            }
        }

        private void FormMain_Load(object sender, EventArgs e)
        {
            lblUserInfo.Text = $"{UserSession.FullName} · {UserSession.RoleName}";
            LayoutHeaderRight();

            // InitializeComponent() đã dựng toàn bộ nội dung tab. Không khởi tạo lại ở đây:
            // lần khởi tạo thứ hai tạo các grid nằm phía sau grid đang hiển thị, khiến
            // DataSource được gán đúng nhưng người dùng vẫn chỉ nhìn thấy grid rỗng.
            ApplyNavigationPermissions();
            ApplyInventoryPermissions();
            ApplyReportPermissions();

            // Sau đăng nhập luôn vào Dashboard; chỉ nhảy tab khác khi được yêu cầu rõ ràng
            NavigateToTab(_startTab);
        }

        /// <summary>Nút đổi ngôn ngữ (Tiếng Việt ⇄ English) trên thanh tiêu đề, cạnh nút Đăng xuất.</summary>
        private void TaoNutNgonNgu()
        {
            _btnNgonNgu = new Button
            {
                Text = L.IsVietnamese ? "🌐 English" : "🌐 Tiếng Việt",
                Width = 120,
                FlatStyle = FlatStyle.Flat,
                BackColor = UI.AppTheme.Primary,
                ForeColor = Color.White,
                Font = UI.AppTheme.BodyBold,
                Cursor = Cursors.Hand,
                TabStop = false,
                Anchor = btnLogout.Anchor
            };
            _btnNgonNgu.FlatAppearance.BorderSize = 1;
            _btnNgonNgu.FlatAppearance.BorderColor = Color.FromArgb(235, 160, 205);
            _btnNgonNgu.FlatAppearance.MouseOverBackColor = UI.AppTheme.PrimaryDark;
            _btnNgonNgu.FlatAppearance.MouseDownBackColor = UI.AppTheme.PrimaryDarker;
            // Rộng theo chữ thật (đã tính độ phóng to màn hình) để không bị cắt chữ.
            _btnNgonNgu.Width = Math.Max(120, TextRenderer.MeasureText(_btnNgonNgu.Text, _btnNgonNgu.Font).Width + 32);
            new ToolTip().SetToolTip(_btnNgonNgu, L.T("Đổi ngôn ngữ giao diện"));
            _btnNgonNgu.Click += (_, _) => DoiNgonNgu();
            btnLogout.Parent!.Controls.Add(_btnNgonNgu);
        }

        private void DoiNgonNgu()
        {
            L.SetLanguage(L.IsVietnamese ? L.English : L.Vietnamese);
            IsLanguageChanged = true;
            Close();
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(this, L.T("Đăng xuất khỏi hệ thống?"), L.T("Đăng xuất"))) return;

            IsLoggedOut = true;
            Close();
        }

        private void btnHamburger_Click(object? sender, EventArgs e)
        {
            // Thanh module luôn hiện; ☰ ẩn / hiện sidebar con để có thêm chỗ cho nội dung.
            ToggleSubNav();
        }

        private void btnNav_Click(object sender, EventArgs e)
        {
            if (sender == btnNavPOS)
            {
                if (!UserSession.HasPermission(PermissionCodes.PosOrder)) return;
                OpenOrderScreen();
                return;
            }
            if (sender != btnNavIngredients)
            {
                // Thu gọn submenu kho nếu chuyển sang module khác
                panelSubmenuIngredients.Visible = false;
                btnNavIngredients.Text = L.T("🥬  Kho Nguyên Liệu  ▾");
            }
            if (sender == btnNavDashboard) NavigateToTab(0);
            else if (sender == btnNavProducts) NavigateToTab(1);
            else if (sender == btnNavCustomers) NavigateToTab(2);
            else if (sender == btnNavPromos) NavigateToTab(3);
            else if (sender == btnNavIngredients)
            {
                ToggleIngredientsSubmenu();
            }
            else if (sender == btnNavReports) NavigateToTab(5);
            else if (sender == btnNavEmployees) NavigateToTab(6);
        }

        private void ToggleIngredientsSubmenu()
        {
            bool willOpen = !panelSubmenuIngredients.Visible;
            panelSubmenuIngredients.Visible = willOpen;
            btnNavIngredients.Text = willOpen ? L.T("🥬  Kho Nguyên Liệu  ▴") : L.T("🥬  Kho Nguyên Liệu  ▾");
            // Chuyển sang màn hình kho và giữ sidebar mở
            NavigateToTab(4);
        }

        private void btnSubIng_Click(object? sender, EventArgs e)
        {
            if (sender is not Button btn) return;
            if (btn == btnSubIngFormula) OpenWarehouseFunction(1, L.T("Nguyên liệu - công thức"));
            else if (btn == btnSubIngImportExport) OpenWarehouseFunction(2, L.T("Nhập/xuất kho"));
            else if (btn == btnSubIngTransfer) OpenWarehouseFunction(3, L.T("Điều chuyển kho"));
            else if (btn == btnSubIngStockTake) OpenWarehouseFunction(4, L.T("Kiểm kho"));
            else if (btn == btnSubIngLowStock) OpenWarehouseFunction(5, L.T("Cảnh báo tồn thấp"));
            else if (btn == btnSubIngSuppliers) OpenWarehouseFunction(6, L.T("Nhà cung cấp"));
            else if (btn == btnSubIngDevices) OpenWarehouseFunction(7, L.T("Thiết bị"));
        }

        /// <summary>0=Tổng quan, 1=Thực đơn, 2=Khách, 3=KM, 4=Kho, 5=Báo cáo, 6=Nhân viên</summary>
        /// <summary>Mở một tab (từ ô truy cập nhanh, lúc khởi động…): đi qua NavigateTo để sidebar khớp.</summary>
        public void NavigateToTab(int tabIndex) => NavigateTo(UI.NavigationCatalog.KeyForTab(tabIndex));

        private void ShowTab(int tabIndex)
        {
            DisposeHosted();
            var navButtons = new[]
            {
                btnNavDashboard, btnNavProducts, btnNavCustomers, btnNavPromos,
                btnNavIngredients, btnNavReports, btnNavEmployees
            };
            int tab = Math.Clamp(tabIndex, 0, navButtons.Length - 1);
            if (!CanAccessTab(tab)) tab = 0;
            SwitchTab(tab, navButtons[tab]);
            LoadTabData(tab);
        }

        /// <summary>
        /// Tải dữ liệu đúng thời điểm người dùng mở chức năng. Không phụ thuộc vào lần tải
        /// ban đầu của Form, đồng thời tránh truy vấn tất cả module khi chúng chưa được dùng.
        /// </summary>
        private void LoadTabData(int tabIndex)
        {
            switch (tabIndex)
            {
                case 0: LoadDashboardTab(); break;
                case 1: LoadProductsTab(); break;
                case 2: LoadCustomersTab(); break;
                case 3: LoadPromosTab(); break;
                case 4: LoadIngredientsTab(); break;
                case 5: LoadReportsTab(); break;
                case 6: LoadEmployeesTab(); break;
            }
        }


        // ======================== MENU CHÍNH (MenuStrip) ========================
        private void OpenOrderScreen()
        {
            if (!UserSession.HasPermission(PermissionCodes.PosOrder)) return;
            string returnKey = _activeKey;
            using var orderForm = new FormOrder(_orderService);
            Hide();
            orderForm.ShowDialog(this);

            if (orderForm.IsLoggedOut)
            {
                IsLoggedOut = true;
                Close();
                return;
            }

            Show();
            Activate();

            NavigateTo(orderForm.RequestedNavKey ?? returnKey);
        }

        private void ApplyNavigationPermissions()
        {
            _modules = UI.NavigationCatalog.BuildForCurrentUser();
            _rail.SetModules(_modules);
            btnNavProducts.Visible = CanAccessTab(1);
            btnNavCustomers.Visible = CanAccessTab(2);
            btnNavPromos.Visible = CanAccessTab(3);
            btnNavIngredients.Visible = CanAccessTab(4);
            btnNavReports.Visible = CanAccessTab(5);
            btnNavEmployees.Visible = CanAccessTab(6);
        }

        private static bool CanAccessTab(int tabIndex) => UI.NavigationCatalog.CanAccessTab(tabIndex);

        private static bool HasAnyPermission(params string[] codes) =>
            codes.Any(UserSession.HasPermission);

        private void SwitchTab(int tabIndex, Button activeBtn)
        {
            tabMain.SelectedIndex = tabIndex;
            SetNavButtonStyle(btnNavPOS, false);

            var buttons = new[]
            {
                btnNavDashboard, btnNavProducts, btnNavCustomers, btnNavPromos,
                btnNavIngredients, btnNavReports, btnNavEmployees
            };
            foreach (var btn in buttons)
                SetNavButtonStyle(btn, btn == activeBtn);
        }

        private static void SetNavButtonStyle(Button btn, bool active)
        {
            if (active)
            {
                btn.BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.Primary;
                btn.ForeColor = Color.White;
                btn.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            }
            else
            {
                btn.BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar;
                btn.ForeColor = QuanLyCuaHangBanhMi.UI.AppTheme.SidebarText;
                btn.Font = new Font("Segoe UI", 11F, FontStyle.Regular);
            }
        }

        #region ======================== 0. DASHBOARD TỔNG QUAN ========================

        private Label lblDashWelcome = null!;
        private Label lblDashClock = null!;
        private Label lblDashRevenue = null!;
        private Label lblDashOrders = null!;
        private Label lblDashDiscount = null!;
        private Label lblDashAov = null!;
        private Label lblDashLowStock = null!;
        private DataGridView dgvDashTopProducts = null!;
        private ReportChartView chartDashDoanhThu = null!;
        private ReportChartView chartDashDanhMuc = null!;
        private readonly System.Windows.Forms.Timer _dashClockTimer = new() { Interval = 1000 };

        private void InitializeDashboardTab()
        {
            // Nền xám nhạt, góc vuông, không đổ bóng
            Color pageBg = Color.FromArgb(244, 246, 248);
            Color cardBorder = Color.FromArgb(220, 225, 230);
            tabDashboard.BackColor = pageBg;
            tabDashboard.Padding = new Padding(0);
            tabDashboard.Controls.Clear();

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = pageBg,
                Padding = new Padding(20, 16, 20, 16)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 168));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            tabDashboard.Controls.Add(root);

            // ----- Header: chào + đồng hồ + Làm mới -----
            var pnlHeader = new Panel { Dock = DockStyle.Fill, BackColor = pageBg };
            root.Controls.Add(pnlHeader, 0, 0);

            lblDashWelcome = new Label
            {
                AutoSize = true,
                ForeColor = Color.FromArgb(33, 37, 41),
                Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold),
                Location = new Point(0, 4),
                Text = L.T("Xin chào!")
            };
            lblDashClock = new Label
            {
                AutoSize = true,
                ForeColor = Color.FromArgb(108, 117, 125),
                Font = new Font("Segoe UI", 10F),
                Location = new Point(2, 44),
                Text = ""
            };
            var btnRefreshDash = new Button
            {
                Text = L.T("⟳  Làm mới"),
                Size = new Size(118, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlHeader.Width - 118, 18),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(55, 65, 75),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F),
                Cursor = Cursors.Hand
            };
            btnRefreshDash.FlatAppearance.BorderColor = cardBorder;
            btnRefreshDash.FlatAppearance.BorderSize = 1;
            btnRefreshDash.Click += (s, e) => LoadDashboardTab();
            pnlHeader.Resize += (s, e) => btnRefreshDash.Left = Math.Max(280, pnlHeader.Width - btnRefreshDash.Width);
            // Dòng ngày giờ luôn nằm ngay dưới lời chào (không chồng chữ khi màn hình phóng to).
            lblDashWelcome.SizeChanged += (s, e) => lblDashClock.Top = lblDashWelcome.Bottom;
            lblDashClock.Top = lblDashWelcome.Bottom;
            pnlHeader.Controls.AddRange(new Control[] { lblDashWelcome, lblDashClock, btnRefreshDash });

            // ----- 5 KPI cards (trắng + icon màu, góc vuông) -----
            var tblKpis = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = pageBg,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            for (int i = 0; i < 5; i++)
                tblKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            root.Controls.Add(tblKpis, 0, 1);

            lblDashRevenue = CreateDashKpiCard(tblKpis, 0, "💰", L.T("DOANH THU HÔM NAY"), L.T("0 đ"),
                QuanLyCuaHangBanhMi.UI.AppTheme.Primary);
            lblDashOrders = CreateDashKpiCard(tblKpis, 1, "🧾", L.T("ĐƠN HOÀN THÀNH"), "0",
                QuanLyCuaHangBanhMi.UI.AppTheme.Primary);
            lblDashDiscount = CreateDashKpiCard(tblKpis, 2, "🏷", L.T("GIẢM GIÁ"), L.T("0 đ"),
                QuanLyCuaHangBanhMi.UI.AppTheme.Primary);
            lblDashAov = CreateDashKpiCard(tblKpis, 3, "📈", L.T("TRUNG BÌNH / ĐƠN"), L.T("0 đ"),
                QuanLyCuaHangBanhMi.UI.AppTheme.Primary);
            lblDashLowStock = CreateDashKpiCard(tblKpis, 4, "⚠", L.T("NGUYÊN LIỆU SẮP HẾT"), "0",
                QuanLyCuaHangBanhMi.UI.AppTheme.Danger);

            // ----- Truy cập nhanh -----
            var pnlQuick = new Panel { Dock = DockStyle.Fill, BackColor = pageBg, Padding = new Padding(0, 8, 0, 0) };
            root.Controls.Add(pnlQuick, 0, 2);

            var lblQuick = new Label
            {
                Text = L.T("TRUY CẬP NHANH"),
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(33, 37, 41),
                AutoSize = true,
                Location = new Point(0, 0)
            };
            pnlQuick.Controls.Add(lblQuick);

            var tblQuick = new TableLayoutPanel
            {
                Location = new Point(0, 28),
                Height = 120,
                ColumnCount = 5,
                RowCount = 1,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = pageBg
            };
            for (int i = 0; i < 5; i++)
                tblQuick.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            pnlQuick.Controls.Add(tblQuick);
            pnlQuick.Resize += (s, e) => tblQuick.Width = Math.Max(400, pnlQuick.ClientSize.Width);

            void AddQuick(int col, string icon, string caption, Color bg, Action action)
            {
                var b = CreateDashShortcut(icon, caption, bg, action);
                b.Margin = new Padding(col == 0 ? 0 : 4, 0, col == 4 ? 0 : 4, 0);
                tblQuick.Controls.Add(b, col, 0);
            }

            int quickColumn = 0;
            if (UserSession.HasPermission(PermissionCodes.PosOrder))
                AddQuick(quickColumn++, "🛒", L.T("Bán hàng"), QuanLyCuaHangBanhMi.UI.AppTheme.Primary, () =>
                {
                    OpenOrderScreen();
                });
            if (CanAccessTab(1))
                AddQuick(quickColumn++, "🥪", L.T("Thực đơn"), QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar, () => NavigateToTab(1));
            if (CanAccessTab(2))
                AddQuick(quickColumn++, "👤", L.T("Khách hàng"), QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar, () => NavigateToTab(2));
            if (CanAccessTab(4))
                AddQuick(quickColumn++, "🥬", L.T("Kho"), QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar, () => NavigateToTab(4));
            if (quickColumn < 5 && CanAccessTab(5))
                AddQuick(quickColumn, "📊", L.T("Báo cáo"), QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar, () => NavigateToTab(5));
            else if (quickColumn < 5 && CanAccessTab(3))
                AddQuick(quickColumn, "🎁", L.T("Khuyến mãi"), QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar, () => NavigateToTab(3));

            // ----- Hàng dưới: 2 biểu đồ GDI+ (dữ liệu thật từ CSDL) + bảng top món -----
            var tblBottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = pageBg, Margin = new Padding(0) };
            tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27f));
            tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33f));
            tblBottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Controls.Add(tblBottom, 0, 3);

            chartDashDoanhThu = new ReportChartView
            {
                Dock = DockStyle.Fill, Margin = new Padding(0, 4, 6, 0),
                Title = L.T("DOANH THU THEO NGÀY"), ChartType = ReportChartType.Line
            };
            chartDashDanhMuc = new ReportChartView
            {
                Dock = DockStyle.Fill, Margin = new Padding(6, 4, 6, 0),
                Title = L.T("DOANH THU THEO DANH MỤC"), ChartType = ReportChartType.Pie
            };
            tblBottom.Controls.Add(chartDashDoanhThu, 0, 0);
            tblBottom.Controls.Add(chartDashDanhMuc, 1, 0);

            // ----- Bảng top món -----
            var pnlTop = new Panel { Dock = DockStyle.Fill, BackColor = pageBg, Padding = new Padding(0, 4, 0, 0), Margin = new Padding(6, 0, 0, 0) };
            tblBottom.Controls.Add(pnlTop, 2, 0);

            var lblTop = new Label
            {
                Text = L.T("TOP MÓN BÁN CHẠY HÔM NAY"),
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(33, 37, 41),
                AutoSize = true,
                Location = new Point(0, 0)
            };
            pnlTop.Controls.Add(lblTop);

            var pnlGridHost = new Panel
            {
                Location = new Point(0, 28),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            pnlTop.Controls.Add(pnlGridHost);
            pnlTop.Resize += (s, e) =>
            {
                pnlGridHost.Width = Math.Max(200, pnlTop.ClientSize.Width);
                pnlGridHost.Height = Math.Max(80, pnlTop.ClientSize.Height - 28);
            };

            dgvDashTopProducts = new DataGridView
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
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Color.FromArgb(230, 233, 237),
                Font = new Font("Segoe UI", 9.5F),
                RowHeadersVisible = false,
                ColumnHeadersHeight = 36,
                RowTemplate = { Height = 32 }
            };
            UI.AppTheme.StyleGrid(dgvDashTopProducts);
            UI.AppTheme.EmptyMessage(dgvDashTopProducts, () => UserSession.HasPermission(PermissionCodes.ReportTopProduct)
                ? L.T("Hôm nay chưa có đơn hàng nào. Món bán chạy sẽ hiện ở đây sau đơn đầu tiên.")
                : L.T("Cần quyền xem báo cáo món bán chạy."));
            pnlGridHost.Controls.Add(dgvDashTopProducts);

            _dashClockTimer.Tick -= DashClockTick;
            _dashClockTimer.Tick += DashClockTick;
            _dashClockTimer.Start();
        }

        private void DashClockTick(object? sender, EventArgs e)
        {
            if (lblDashClock == null) return;
            string role = string.IsNullOrWhiteSpace(UserSession.RoleName) ? "" : " · " + UserSession.RoleName;
            lblDashClock.Text = DateTime.Now.ToString("dddd, dd/MM/yyyy · HH:mm:ss", L.IsVietnamese ? _vnCulture : System.Globalization.CultureInfo.GetCultureInfo("en-US")) + role;
        }

        /// <summary>Thẻ KPI trắng, icon màu bên trái — góc vuông, viền mỏng, không bóng.</summary>
        private static Label CreateDashKpiCard(
            TableLayoutPanel parent, int col, string icon, string title, string value, Color accent)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(col == 0 ? 0 : 6, 0, col == 4 ? 0 : 6, 0),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(0)
            };

            var pnlIcon = new Panel
            {
                Size = new Size(44, 44),
                Location = new Point(12, 24),
                BackColor = accent
            };
            var lblIcon = new Label
            {
                Text = icon,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI Emoji", 14F),
                ForeColor = Color.White
            };
            pnlIcon.Controls.Add(lblIcon);

            var lblT = new Label
            {
                Text = title,
                AutoSize = true,
                ForeColor = Color.FromArgb(108, 117, 125),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                Location = new Point(66, 18)
            };
            var lblV = new Label
            {
                Text = value,
                AutoSize = true,
                ForeColor = accent,
                Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
                Location = new Point(66, 42)
            };

            card.Controls.AddRange(new Control[] { pnlIcon, lblT, lblV });
            // FixedSingle vẽ viền 1px; để khớp màu border nhẹ hơn thì paint lại cạnh nếu cần — dùng mặc định.
            parent.Controls.Add(card, col, 0);
            return lblV;
        }

        private static Button CreateDashShortcut(string icon, string caption, Color bg, Action onClick)
        {
            var btn = new Button
            {
                Text = icon + Environment.NewLine + caption,
                Dock = DockStyle.Fill,
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };
            // Chỉ "Bán hàng" là ô chính (nền magenta); các ô còn lại là nút phụ để không tranh sự chú ý.
            bool primary = bg.ToArgb() == UI.AppTheme.Primary.ToArgb();
            UI.AppTheme.StyleButton(btn, primary ? UI.AppTheme.ButtonKind.Primary : UI.AppTheme.ButtonKind.Secondary);
            btn.Font = UI.AppTheme.Subtitle;
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void LoadDashboardTab()
        {
            if (lblDashWelcome == null) return;

            try
            {
                lblDashWelcome.Text = L.F("Xin chào, {0}!", UserSession.FullName);
                DashClockTick(null, EventArgs.Empty);

                DateTime today = DateTime.Today;
                int branchId = UserSession.IsAdmin ? 0 : UserSession.MaChiNhanh;
                if (UserSession.HasPermission(PermissionCodes.ReportRevenue))
                {
                    var summary = ReportService.GetRevenueSummary(today, today, branchId);
                    lblDashRevenue.Text = summary.TotalRevenue.ToString("N0", _vnCulture) + " đ";
                    lblDashOrders.Text = summary.TotalOrders.ToString("N0", _vnCulture);
                    lblDashDiscount.Text = summary.TotalDiscount.ToString("N0", _vnCulture) + " đ";
                    lblDashAov.Text = summary.AverageOrderValue.ToString("N0", _vnCulture) + " đ";
                }
                else
                {
                    lblDashRevenue.Text = "—";
                    lblDashOrders.Text = "—";
                    lblDashDiscount.Text = "—";
                    lblDashAov.Text = "—";
                }

                int lowStock = 0;
                try
                {
                    if (UserSession.HasPermission(PermissionCodes.InventoryWarning)
                        || UserSession.HasPermission(PermissionCodes.ReportStock))
                    {
                        var inv = ReportService.GetInventoryConsumptionReport(branchId, true, "", today.AddDays(-7), today);
                        lowStock = inv.Rows.Count;
                    }
                }
                catch (Exception ex)
                {
                    ApplicationLogger.Error("Loading dashboard low-stock count failed.", ex);
                    throw;
                }
                lblDashLowStock.Text = lowStock.ToString("N0", _vnCulture);

                DataTable top = UserSession.HasPermission(PermissionCodes.ReportTopProduct)
                    ? ReportService.GetBestSellerReport(today, today, branchId, 0, 8, true)
                    : new DataTable();
                dgvDashTopProducts.DataSource = top;
                foreach (DataGridViewColumn col in dgvDashTopProducts.Columns)
                {
                    string ht = col.HeaderText;
                    if (ht.Contains("SKU") || ht == "ĐVT" || ht.StartsWith("Danh", StringComparison.OrdinalIgnoreCase))
                        col.Visible = false;
                    else if (ht.StartsWith("Hạng")) { col.HeaderText = "#"; col.FillWeight = 30; }
                    else if (ht.StartsWith("Tên")) { col.HeaderText = L.T("Món"); col.FillWeight = 220; }
                    else if (ht.StartsWith("Số Lượng", StringComparison.OrdinalIgnoreCase)) { col.HeaderText = L.T("SL"); col.FillWeight = 45; }
                    else if (ht.StartsWith("Doanh", StringComparison.OrdinalIgnoreCase)) { col.HeaderText = L.T("Doanh thu"); col.FillWeight = 90; }
                    else if (ht.StartsWith("Tỷ", StringComparison.OrdinalIgnoreCase)) { col.HeaderText = "%"; col.FillWeight = 45; }
                }
                NapBieuDoTongQuan(branchId);
                foreach (DataGridViewColumn col in dgvDashTopProducts.Columns)
                {
                    if (col.ValueType == typeof(decimal) || col.HeaderText.Contains("VNĐ") || col.HeaderText.Contains("Thu")
                        || col.HeaderText.Contains("%") || col.HeaderText.Contains("Trọng"))
                        col.DefaultCellStyle.Format = "N0";
                    if (col.HeaderText.Contains("%") || col.HeaderText.Contains("Trọng"))
                        col.DefaultCellStyle.Format = "N1";
                }
            }
            catch (Exception ex)
            {
                lblDashRevenue.Text = "—";
                lblDashOrders.Text = "—";
                lblDashDiscount.Text = "—";
                lblDashAov.Text = "—";
                lblDashLowStock.Text = "—";
                MessageBox.Show(L.T("Không tải được dữ liệu tổng quan: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Thông báo"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        /// <summary>
        /// Biểu đồ Tổng quan: doanh thu theo ngày và theo danh mục trong 30 ngày gần nhất.
        /// Nếu 30 ngày qua chưa có hóa đơn (vd dữ liệu mẫu tháng 9) thì lấy 30 ngày tính đến hóa đơn gần nhất.
        /// </summary>
        private void NapBieuDoTongQuan(int branchId)
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportRevenue))
            {
                chartDashDoanhThu.Subtitle = chartDashDanhMuc.Subtitle = L.T("Cần quyền xem báo cáo doanh thu");
                chartDashDoanhThu.DataPoints = new();
                chartDashDanhMuc.DataPoints = new();
                chartDashDoanhThu.Invalidate();
                chartDashDanhMuc.Invalidate();
                return;
            }

            DateTime den = DateTime.Today;
            var theoNgay = ReportService.GetDailyRevenueChartData(den.AddDays(-29), den, branchId);
            if (theoNgay.Count == 0 && ReportService.GetLatestPaidOrderDate(branchId) is DateTime ganNhat)
            {
                den = ganNhat;
                theoNgay = ReportService.GetDailyRevenueChartData(den.AddDays(-29), den, branchId);
            }
            DateTime tu = den.AddDays(-29);
            string kyBaoCao = $"{tu:dd/MM} – {den:dd/MM/yyyy}" + (den < DateTime.Today ? L.T(" (đến ngày có hóa đơn gần nhất)") : "");

            chartDashDoanhThu.Subtitle = kyBaoCao;
            chartDashDoanhThu.DataPoints = theoNgay;
            chartDashDanhMuc.Subtitle = kyBaoCao;
            chartDashDanhMuc.DataPoints = ReportService.GetCategoryRevenueChartData(tu, den, branchId);
            chartDashDoanhThu.Invalidate();
            chartDashDanhMuc.Invalidate();
        }

        #endregion

        #region ======================== 1. MODULE QUẢN LÝ THỰC ĐƠN ========================

        // UI + logic thực đơn nằm trong MenuManagementControl (từ QuanLiThucDon).
        private MenuManagementControl ucMenuManagement = null!;

        private void InitializeProductsTab()
        {
            tabProducts.BackColor = UI.AppTheme.Background;
            tabProducts.Controls.Clear();
            ucMenuManagement = new MenuManagementControl { Dock = DockStyle.Fill, Name = "ucMenuManagement" };
            ucMenuManagement.HideSectionButtons();
            tabProducts.Controls.Add(ucMenuManagement);
        }

        private void LoadProductsTab()
        {
            try
            {
                ucMenuManagement?.LoadMenuData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải thực đơn: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region ======================== 1b. MODULE KHÁCH HÀNG ========================

        private DataGridView dgvCustomers = null!;
        private TextBox txtCustSearch = null!;
        private TextBox txtCustName = null!;
        private TextBox txtCustPhone = null!;
        private TextBox txtCustEmail = null!;
        private TextBox txtCustNote = null!;
        private ComboBox cboCustTier = null!;
        private NumericUpDown numCustPoints = null!;
        private CheckBox chkCustActive = null!;
        private Label lblCustDataStatus = null!;
        private int _selectedCustomerId = 0;

        private void InitializeCustomersTab()
        {
            tabCustomers.BackColor = UI.AppTheme.Background;

            var split = CreateResponsiveEditorSplit("splitCustomers");
            tabCustomers.Controls.Add(split);
            InitializeResponsiveEditorSplit(split);

            var grpList = new GroupBox
            {
                Text = L.T("Danh sách khách hàng thân thiết"),
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Padding = new Padding(10)
            };
            split.Panel1.Controls.Add(grpList);

            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 44 };
            var lblSearch = new Label
            {
                Text = L.T("Tìm SĐT / tên:"),
                Location = new Point(10, 12),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F)
            };
            txtCustSearch = new TextBox
            {
                Location = new Point(120, 8),
                Size = new Size(280, 28),
                Font = new Font("Segoe UI", 9.5F),
                PlaceholderText = L.T("Nhập để lọc...")
            };
            txtCustSearch.TextChanged += (s, e) => LoadCustomersTab();
            lblCustDataStatus = new Label
            {
                Dock = DockStyle.Right,
                Width = 260,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 9F)
            };
            pnlSearch.Controls.AddRange(new Control[] { lblSearch, txtCustSearch, lblCustDataStatus });

            dgvCustomers = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                Font = new Font("Segoe UI", 9.5F),
                AllowUserToAddRows = false,
                RowHeadersVisible = false
            };
            UI.AppTheme.StyleGrid(dgvCustomers);
            UI.AppTheme.EmptyMessage(dgvCustomers, () => string.IsNullOrWhiteSpace(txtCustSearch.Text)
                ? L.T("Chưa có khách hàng thành viên. Nhập thông tin bên phải rồi bấm \"Thêm mới\".")
                : L.T("Không tìm thấy khách hàng khớp với \"") + txtCustSearch.Text.Trim() + "\".");
            dgvCustomers.CellClick += (s, e) => BindCustomerToForm();
            grpList.Controls.Add(pnlSearch);
            grpList.Controls.Add(dgvCustomers);
            // DockStyle.Fill phải đứng trước DockStyle.Top trong z-order để bảng
            // nhận phần diện tích còn lại, thay vì nằm dưới panel tìm kiếm.
            dgvCustomers.BringToFront();

            var grpForm = new GroupBox
            {
                Text = L.T("Thông tin khách hàng"),
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Padding = new Padding(15)
            };
            split.Panel2.Controls.Add(grpForm);

            int y = 30;
            var l1 = new Label { Text = L.T("Họ tên:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            txtCustName = new TextBox { Location = new Point(20, y + 22), Size = new Size(280, 26), Font = new Font("Segoe UI", 9.5F) };

            y += 60;
            var l2 = new Label { Text = L.T("Số điện thoại:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            txtCustPhone = new TextBox { Location = new Point(20, y + 22), Size = new Size(280, 26), Font = new Font("Segoe UI", 9.5F), MaxLength = 20 };

            y += 60;
            var l3 = new Label { Text = L.T("Hạng thành viên:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            cboCustTier = new ComboBox
            {
                Location = new Point(20, y + 22),
                Size = new Size(280, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5F)
            };

            y += 60;
            var l4 = new Label { Text = L.T("Điểm hiện tại:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            numCustPoints = new NumericUpDown
            {
                Location = new Point(20, y + 22),
                Size = new Size(280, 26),
                Maximum = 1_000_000,
                Font = new Font("Segoe UI", 9.5F),
                ThousandsSeparator = true
            };

            y += 60;
            var l5 = new Label { Text = "Email:", Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            txtCustEmail = new TextBox { Location = new Point(20, y + 22), Size = new Size(280, 26), Font = new Font("Segoe UI", 9.5F), MaxLength = 150 };

            y += 60;
            var l6 = new Label { Text = L.T("Ghi chú / thẻ nhận:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            txtCustNote = new TextBox { Location = new Point(20, y + 22), Size = new Size(280, 26), Font = new Font("Segoe UI", 9.5F), MaxLength = 255 };

            y += 55;
            chkCustActive = new CheckBox
            {
                Text = "Đang hoạt động",
                Location = new Point(20, y),
                AutoSize = true,
                Checked = true,
                Font = new Font("Segoe UI", 9.5F)
            };

            y += 40;
            var btnAdd = MakeActionButton(L.T("Thêm mới"), new Point(20, y), new Size(130, 36), UI.AppTheme.ButtonKind.Primary);
            btnAdd.Click += (s, e) => SaveCustomer(isNew: true);
            var btnEdit = MakeActionButton(L.T("Cập nhật"), new Point(160, y), new Size(140, 36), UI.AppTheme.ButtonKind.Secondary);
            btnEdit.Click += (s, e) => SaveCustomer(isNew: false);

            y += 45;
            var btnDelete = MakeActionButton(L.T("Ngưng KH"), new Point(20, y), new Size(130, 36), UI.AppTheme.ButtonKind.Danger);
            btnDelete.Click += (s, e) => DeactivateCustomer();
            var btnReset = MakeActionButton(L.T("Làm mới"), new Point(160, y), new Size(140, 36), UI.AppTheme.ButtonKind.Tertiary);
            btnReset.Click += (s, e) => ResetCustomerForm();

            grpForm.Controls.AddRange(new Control[]
            {
                l1, txtCustName, l2, txtCustPhone, l3, cboCustTier,
                l4, numCustPoints, l5, txtCustEmail, l6, txtCustNote, chkCustActive,
                btnAdd, btnEdit, btnDelete, btnReset
            });
        }

        private readonly KhachHangService _customerService = KhachHangService.TaoMacDinh();

        // Kiểm tra ô nhập bằng ErrorProvider; tạo một lần khi tab đã dựng xong control.
        private UI.BoKiemTraNhap? _ktKhachHang;
        private UI.BoKiemTraNhap KtKhachHang => _ktKhachHang ??= new UI.BoKiemTraNhap(this)
            .Them(txtCustName, () => KiemTraDuLieu.HoTen(txtCustName.Text))
            .Them(txtCustPhone, () => KiemTraDuLieu.SoDienThoai(txtCustPhone.Text, batBuoc: true))
            .Them(cboCustTier, () => cboCustTier.SelectedValue is int ? null : L.T("Chọn hạng thành viên."))
            .Them(txtCustEmail, () => KiemTraDuLieu.Email(txtCustEmail.Text))
            .Them(txtCustNote, () => KiemTraDuLieu.KhongBatBuoc(txtCustNote.Text, L.T("ghi chú"), 255));

        private async void LoadCustomersTab()
        {
            _ = KtKhachHang;
            try
            {
                if (cboCustTier.DataSource == null)
                {
                    cboCustTier.DisplayMember = nameof(LuaChon.TenHienThi);
                    cboCustTier.ValueMember = nameof(LuaChon.Ma);
                    cboCustTier.DataSource = await _customerService.HangThanhVienAsync();
                }

                List<KhachHangDong> khachHang = await _customerService.TimKiemAsync(txtCustSearch?.Text ?? "");
                dgvCustomers.DataSource = khachHang;
                lblCustDataStatus.Text = khachHang.Count == 0
                    ? L.T("Không có khách hàng phù hợp.")
                    : L.F("Đã tải {0:N0} khách hàng.", khachHang.Count);
                lblCustDataStatus.ForeColor = khachHang.Count == 0 ? Color.DarkOrange : Color.SeaGreen;
                if (dgvCustomers.Columns[nameof(KhachHangDong.DiemHienTai)] is DataGridViewColumn diem)
                    diem.DefaultCellStyle.Format = "N0";
            }
            catch (Exception ex)
            {
                dgvCustomers.DataSource = null;
                lblCustDataStatus.Text = L.T("Tải dữ liệu thất bại.");
                lblCustDataStatus.ForeColor = Color.Firebrick;
                ApplicationLogger.Error("Loading customers in FormMain failed.", ex);
                MessageBox.Show(L.T("Lỗi tải khách hàng: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindCustomerToForm()
        {
            if (dgvCustomers.CurrentRow?.DataBoundItem is not KhachHangDong kh) return;
            _selectedCustomerId = kh.MaKhachHang;
            txtCustName.Text = kh.HoTen;
            txtCustPhone.Text = kh.SoDienThoai;
            cboCustTier.SelectedValue = kh.MaHang;
            numCustPoints.Value = Math.Min(kh.DiemHienTai, numCustPoints.Maximum);
            txtCustEmail.Text = kh.Email;
            txtCustNote.Text = kh.GhiChu;
            chkCustActive.Checked = kh.DangHoatDong;
        }

        private void ResetCustomerForm()
        {
            _ktKhachHang?.XoaHet();
            _selectedCustomerId = 0;
            txtCustName.Clear();
            txtCustPhone.Clear();
            txtCustEmail.Clear();
            txtCustNote.Clear();
            numCustPoints.Value = 0;
            chkCustActive.Checked = true;
            if (cboCustTier.Items.Count > 0) cboCustTier.SelectedIndex = 0;
        }

        private async void SaveCustomer(bool isNew)
        {
            if (!UserSession.HasPermission(PermissionCodes.PosCustomer)) return;
            if (!isNew && _selectedCustomerId == 0)
            {
                MessageBox.Show(L.T("Vui lòng chọn khách cần cập nhật!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!KtKhachHang.HopLe()) return;

            var model = new CustomerSaveModel
            {
                CustomerId = isNew ? 0 : _selectedCustomerId,
                MaHang = cboCustTier.SelectedValue is int maHang ? maHang : 0,
                HoTen = txtCustName.Text,
                SoDienThoai = txtCustPhone.Text,
                Diem = (int)numCustPoints.Value,
                Email = txtCustEmail.Text,
                GhiChu = txtCustNote.Text,
                DangHoatDong = chkCustActive.Checked
            };

            try
            {
                await _customerService.LuuAsync(model);
                MessageBox.Show(isNew ? L.T("Thêm khách hàng thành công!") : L.T("Cập nhật khách hàng thành công!"), L.T("Thông báo"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadCustomersTab();
                ResetCustomerForm();
            }
            catch (Exception ex)
            {
                string loi = QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex);
                // Lỗi phát hiện ở service (vd trùng SĐT) hiện ngay cạnh ô liên quan.
                if (loi.Contains("điện thoại", StringComparison.OrdinalIgnoreCase)) KtKhachHang.BaoLoi(txtCustPhone, loi);
                else if (loi.Contains("Email", StringComparison.OrdinalIgnoreCase)) KtKhachHang.BaoLoi(txtCustEmail, loi);
                MessageBox.Show(loi, L.T("Chưa lưu khách hàng"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void DeactivateCustomer()
        {
            if (!UserSession.HasPermission(PermissionCodes.PosCustomer)) return;
            if (_selectedCustomerId == 0)
            {
                MessageBox.Show(L.T("Vui lòng chọn khách cần ngưng!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(this, L.T("Ngưng hoạt động khách hàng này? Lịch sử mua hàng và điểm vẫn được giữ."), L.T("Ngưng hoạt động"), destructive: true))
                return;

            try
            {
                await _customerService.NgungHoatDongAsync(_selectedCustomerId);
                MessageBox.Show(L.T("Đã ngưng khách hàng!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadCustomersTab();
                ResetCustomerForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region ======================== 1c. MODULE CHƯƠNG TRÌNH KHUYẾN MÃI ========================

        private DataGridView dgvPromos = null!;
        private TextBox txtPromoCode = null!;
        private TextBox txtPromoName = null!;
        private ComboBox cboPromoType = null!;
        private ComboBox cboPromoBranch = null!;
        private NumericUpDown numPromoValue = null!;
        private NumericUpDown numPromoMax = null!;
        private NumericUpDown numPromoMinOrder = null!;
        private DateTimePicker dtpPromoStart = null!;
        private DateTimePicker dtpPromoEnd = null!;
        private CheckBox chkPromoActive = null!;
        private CheckBox chkPromoNoMax = null!;
        private Label lblPromoDataStatus = null!;
        private int _selectedPromoId = 0;

        private void InitializePromosTab()
        {
            tabPromos.BackColor = UI.AppTheme.Background;

            var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 760 };
            tabPromos.Controls.Add(split);

            var grpList = new GroupBox
            {
                Text = L.T("Danh sách chương trình khuyến mãi"),
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Padding = new Padding(10)
            };
            split.Panel1.Controls.Add(grpList);

            dgvPromos = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                Font = new Font("Segoe UI", 9.5F),
                AllowUserToAddRows = false,
                RowHeadersVisible = false
            };
            UI.AppTheme.StyleGrid(dgvPromos);
            UI.AppTheme.EmptyMessage(dgvPromos, L.T("Chưa có chương trình khuyến mãi. Nhập thông tin bên phải rồi bấm \"Thêm mới\"."));
            dgvPromos.CellClick += (s, e) => BindPromoToForm();
            grpList.Controls.Add(dgvPromos);

            lblPromoDataStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 8, 0),
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 9F)
            };
            grpList.Controls.Add(lblPromoDataStatus);
            lblPromoDataStatus.BringToFront();

            var grpForm = new GroupBox
            {
                Text = L.T("Thông tin chương trình"),
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Padding = new Padding(8)
            };
            split.Panel2.Controls.Add(grpForm);

            var pnlPromoForm = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8) };
            grpForm.Controls.Add(pnlPromoForm);

            int y = 28;
            var l1 = new Label { Text = L.T("Mã KM:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            txtPromoCode = new TextBox { Location = new Point(20, y + 22), Size = new Size(280, 26), Font = new Font("Segoe UI", 9.5F), MaxLength = 30 };

            y += 56;
            var l2 = new Label { Text = L.T("Tên chương trình:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            txtPromoName = new TextBox { Location = new Point(20, y + 22), Size = new Size(280, 26), Font = new Font("Segoe UI", 9.5F), MaxLength = 200 };

            y += 56;
            var l3 = new Label { Text = L.T("Loại giảm:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            cboPromoType = new ComboBox
            {
                Location = new Point(20, y + 22),
                Size = new Size(280, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5F)
            };
            cboPromoType.Items.AddRange(new object[] { "PhanTram — %", "SoTien — Số tiền" });
            cboPromoType.SelectedIndex = 0;
            cboPromoType.SelectedIndexChanged += (s, e) => UpdatePromoValueLimits();

            y += 56;
            var l4 = new Label { Text = L.T("Giá trị giảm:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            numPromoValue = new NumericUpDown
            {
                Location = new Point(20, y + 22),
                Size = new Size(280, 26),
                Maximum = 10_000_000,
                DecimalPlaces = 2,
                Font = new Font("Segoe UI", 9.5F)
            };

            y += 56;
            var l5 = new Label { Text = L.T("Giảm tối đa (chỉ %):"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            numPromoMax = new NumericUpDown
            {
                Location = new Point(20, y + 22),
                Size = new Size(180, 26),
                Maximum = 10_000_000,
                DecimalPlaces = 0,
                Increment = 1000,
                Font = new Font("Segoe UI", 9.5F)
            };
            chkPromoNoMax = new CheckBox
            {
                Text = L.T("Không trần"),
                Location = new Point(210, y + 24),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F)
            };
            chkPromoNoMax.CheckedChanged += (s, e) =>
            {
                numPromoMax.Enabled = !chkPromoNoMax.Checked;
                if (chkPromoNoMax.Checked) numPromoMax.Value = 0;
            };

            y += 56;
            var l6 = new Label { Text = L.T("Đơn tối thiểu (đ):"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            numPromoMinOrder = new NumericUpDown
            {
                Location = new Point(20, y + 22),
                Size = new Size(280, 26),
                Maximum = 50_000_000,
                DecimalPlaces = 0,
                Increment = 1000,
                Font = new Font("Segoe UI", 9.5F)
            };

            y += 56;
            var l7 = new Label { Text = L.T("Chi nhánh áp dụng:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            cboPromoBranch = new ComboBox
            {
                Location = new Point(20, y + 22),
                Size = new Size(280, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5F)
            };

            y += 56;
            var l8 = new Label { Text = L.T("Ngày bắt đầu:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            dtpPromoStart = new DateTimePicker
            {
                Location = new Point(20, y + 22),
                Size = new Size(280, 26),
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd/MM/yyyy HH:mm",
                ShowUpDown = true,
                Font = new Font("Segoe UI", 9.5F)
            };

            y += 56;
            var l9 = new Label { Text = L.T("Ngày kết thúc:"), Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
            dtpPromoEnd = new DateTimePicker
            {
                Location = new Point(20, y + 22),
                Size = new Size(280, 26),
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd/MM/yyyy HH:mm",
                ShowUpDown = true,
                Font = new Font("Segoe UI", 9.5F)
            };

            y += 52;
            chkPromoActive = new CheckBox
            {
                Text = "Đang hoạt động",
                Location = new Point(20, y),
                AutoSize = true,
                Checked = true,
                Font = new Font("Segoe UI", 9.5F)
            };

            y += 36;
            var btnAdd = MakeActionButton(L.T("Thêm mới"), new Point(20, y), new Size(130, 36), UI.AppTheme.ButtonKind.Primary);
            btnAdd.Click += (s, e) => SavePromo(isNew: true);
            var btnEdit = MakeActionButton(L.T("Cập nhật"), new Point(160, y), new Size(140, 36), UI.AppTheme.ButtonKind.Secondary);
            btnEdit.Click += (s, e) => SavePromo(isNew: false);

            y += 45;
            var btnDelete = MakeActionButton(L.T("Tắt KM"), new Point(20, y), new Size(130, 36), UI.AppTheme.ButtonKind.Danger);
            btnDelete.Click += (s, e) => DeactivatePromo();
            var btnReset = MakeActionButton(L.T("Làm mới"), new Point(160, y), new Size(140, 36), UI.AppTheme.ButtonKind.Tertiary);
            btnReset.Click += (s, e) => ResetPromoForm();

            pnlPromoForm.Controls.AddRange(new Control[]
            {
                l1, txtPromoCode, l2, txtPromoName, l3, cboPromoType, l4, numPromoValue,
                l5, numPromoMax, chkPromoNoMax, l6, numPromoMinOrder, l7, cboPromoBranch,
                l8, dtpPromoStart, l9, dtpPromoEnd, chkPromoActive,
                btnAdd, btnEdit, btnDelete, btnReset
            });

            UpdatePromoValueLimits();
        }

        private void UpdatePromoValueLimits()
        {
            bool percent = cboPromoType.SelectedIndex == 0;
            if (percent)
            {
                numPromoValue.Maximum = 100;
                numPromoValue.DecimalPlaces = 2;
                if (numPromoValue.Value > 100) numPromoValue.Value = 100;
                numPromoMax.Enabled = !chkPromoNoMax.Checked;
                chkPromoNoMax.Enabled = true;
            }
            else
            {
                numPromoValue.Maximum = 10_000_000;
                numPromoValue.DecimalPlaces = 0;
                chkPromoNoMax.Checked = true;
                chkPromoNoMax.Enabled = false;
                numPromoMax.Enabled = false;
            }
        }

        private readonly KhuyenMaiService _promotionService = KhuyenMaiService.TaoMacDinh();

        private UI.BoKiemTraNhap? _ktKhuyenMai;
        private UI.BoKiemTraNhap KtKhuyenMai => _ktKhuyenMai ??= new UI.BoKiemTraNhap(this)
            .Them(txtPromoCode, () => KiemTraDuLieu.Ma(txtPromoCode.Text, L.T("mã khuyến mãi"), 3, 30))
            .Them(txtPromoName, () => KiemTraDuLieu.BatBuoc(txtPromoName.Text, L.T("tên chương trình"), 200))
            .Them(numPromoValue, () => numPromoValue.Value <= 0 ? L.T("Giá trị giảm phải lớn hơn 0.")
                : cboPromoType.SelectedIndex == 0 && numPromoValue.Value > 100 ? L.T("Giảm theo phần trăm tối đa 100%.") : null)
            .Them(dtpPromoEnd, () => dtpPromoEnd.Value <= dtpPromoStart.Value ? L.T("Ngày kết thúc phải sau ngày bắt đầu.") : null);

        private async void LoadPromosTab()
        {
            _ = KtKhuyenMai;
            try
            {
                if (cboPromoBranch.DataSource == null)
                {
                    cboPromoBranch.DisplayMember = nameof(LuaChon.TenHienThi);
                    cboPromoBranch.ValueMember = nameof(LuaChon.Ma);
                    cboPromoBranch.DataSource = await _promotionService.ChiNhanhLuaChonAsync();
                }

                List<KhuyenMaiDong> khuyenMai = await _promotionService.TatCaAsync();
                dgvPromos.DataSource = khuyenMai;
                lblPromoDataStatus.Text = khuyenMai.Count == 0
                    ? L.T("Chưa có chương trình khuyến mãi.")
                    : L.F("Đã tải {0:N0} chương trình khuyến mãi.", khuyenMai.Count);
                lblPromoDataStatus.ForeColor = khuyenMai.Count == 0 ? Color.DarkOrange : Color.SeaGreen;
                foreach (string col in new[] { nameof(KhuyenMaiDong.GiaTriGiam), nameof(KhuyenMaiDong.GiamToiDa), nameof(KhuyenMaiDong.DonToiThieu) })
                    if (dgvPromos.Columns[col] != null) dgvPromos.Columns[col].DefaultCellStyle.Format = "N0";
                foreach (string col in new[] { nameof(KhuyenMaiDong.NgayBatDau), nameof(KhuyenMaiDong.NgayKetThuc) })
                    if (dgvPromos.Columns[col] != null) dgvPromos.Columns[col].DefaultCellStyle.Format = "dd/MM/yyyy";
            }
            catch (Exception ex)
            {
                dgvPromos.DataSource = null;
                lblPromoDataStatus.Text = L.T("Tải dữ liệu thất bại.");
                lblPromoDataStatus.ForeColor = Color.Firebrick;
                ApplicationLogger.Error("Loading promotions in FormMain failed.", ex);
                MessageBox.Show(L.T("Lỗi tải khuyến mãi: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindPromoToForm()
        {
            if (dgvPromos.CurrentRow?.DataBoundItem is not KhuyenMaiDong km) return;
            _selectedPromoId = km.MaKhuyenMai;
            txtPromoCode.Text = km.MaCode;
            txtPromoName.Text = km.TenKhuyenMai;
            cboPromoType.SelectedIndex = km.LoaiGiam == "SoTien" ? 1 : 0;
            UpdatePromoValueLimits();
            numPromoValue.Value = Math.Min(km.GiaTriGiam, numPromoValue.Maximum);

            chkPromoNoMax.Checked = km.GiamToiDa == null;
            numPromoMax.Value = km.GiamToiDa is decimal tran ? Math.Min(tran, numPromoMax.Maximum) : 0;

            numPromoMinOrder.Value = Math.Min(km.DonToiThieu, numPromoMinOrder.Maximum);
            cboPromoBranch.SelectedValue = km.MaChiNhanh ?? 0;
            dtpPromoStart.Value = km.NgayBatDau;
            dtpPromoEnd.Value = km.NgayKetThuc;
            chkPromoActive.Checked = km.DangHoatDong;
        }

        private void ResetPromoForm()
        {
            _ktKhuyenMai?.XoaHet();
            _selectedPromoId = 0;
            txtPromoCode.Clear();
            txtPromoName.Clear();
            cboPromoType.SelectedIndex = 0;
            numPromoValue.Value = 10;
            chkPromoNoMax.Checked = false;
            numPromoMax.Value = 30000;
            numPromoMinOrder.Value = 50000;
            if (cboPromoBranch.Items.Count > 0) cboPromoBranch.SelectedIndex = 0;
            dtpPromoStart.Value = DateTime.Today.AddHours(6);
            dtpPromoEnd.Value = DateTime.Today.AddMonths(1).AddHours(21);
            chkPromoActive.Checked = true;
            UpdatePromoValueLimits();
        }

        private async void SavePromo(bool isNew)
        {
            if (!isNew && _selectedPromoId == 0)
            {
                MessageBox.Show(L.T("Vui lòng chọn chương trình cần cập nhật!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!KtKhuyenMai.HopLe()) return;

            string loai = cboPromoType.SelectedIndex == 0 ? "PhanTram" : "SoTien";
            var model = new PromoSaveModel
            {
                PromoId = isNew ? 0 : _selectedPromoId,
                Code = txtPromoCode.Text,
                Name = txtPromoName.Text,
                LoaiGiam = loai,
                GiaTri = numPromoValue.Value,
                GiamToiDa = !chkPromoNoMax.Checked && numPromoMax.Value > 0 ? numPromoMax.Value : null,
                DonToiThieu = numPromoMinOrder.Value,
                MaChiNhanh = cboPromoBranch.SelectedValue is int maCN ? maCN : null,
                NgayBatDau = dtpPromoStart.Value,
                NgayKetThuc = dtpPromoEnd.Value,
                DangHoatDong = chkPromoActive.Checked
            };

            try
            {
                await _promotionService.LuuAsync(model);
                MessageBox.Show(isNew ? L.T("Thêm chương trình KM thành công!") : L.T("Cập nhật chương trình KM thành công!"), L.T("Thông báo"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadPromosTab();
                ResetPromoForm();
            }
            catch (Exception ex)
            {
                string loi = QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex);
                if (loi.Contains("Mã khuyến mãi", StringComparison.OrdinalIgnoreCase)) KtKhuyenMai.BaoLoi(txtPromoCode, loi);
                MessageBox.Show(loi, L.T("Chưa lưu khuyến mãi"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void DeactivatePromo()
        {
            if (_selectedPromoId == 0)
            {
                MessageBox.Show(L.T("Vui lòng chọn chương trình cần tắt!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(this, L.T("Tắt chương trình khuyến mãi này? Thu ngân sẽ không áp dụng được nữa."), L.T("Tắt khuyến mãi"), destructive: true))
                return;

            try
            {
                await _promotionService.TatAsync(_selectedPromoId);
                MessageBox.Show(L.T("Đã tắt chương trình KM!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadPromosTab();
                ResetPromoForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>Nút trong khung nhập liệu, dùng đúng 4 cấp nút của AppTheme.</summary>
        private static Button MakeActionButton(string text, Point location, Size size, UI.AppTheme.ButtonKind kind)
        {
            var btn = new Button { Text = text, Location = location, Size = size };
            UI.AppTheme.StyleButton(btn, kind);
            return btn;
        }

        /// <summary>
        /// Tạo vùng danh sách + biểu mẫu có panel nhập liệu bên phải giữ kích thước ổn định.
        /// SplitterDistance không được gán tại đây vì SplitContainer mới tạo chỉ rộng 150 px;
        /// WinForms sẽ ép giá trị và giữ tỷ lệ sai khi control được phóng ra kích thước thật.
        /// </summary>
        private static SplitContainer CreateResponsiveEditorSplit(string name) => new SplitContainer
        {
            Name = name,
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel2,
            SplitterWidth = 6,
            TabStop = false
        };

        private static void InitializeResponsiveEditorSplit(SplitContainer split)
        {
            const int minimumListWidth = 480;
            const int minimumEditorWidth = 320;
            const int preferredEditorWidth = 340;
            bool initialized = false;

            void ApplyInitialDistance()
            {
                if (initialized) return;

                int availableWidth = split.ClientSize.Width - split.SplitterWidth;
                if (availableWidth < minimumListWidth + minimumEditorWidth) return;

                split.Panel1MinSize = minimumListWidth;
                split.Panel2MinSize = minimumEditorWidth;
                split.SplitterDistance = Math.Clamp(
                    availableWidth - preferredEditorWidth,
                    minimumListWidth,
                    availableWidth - minimumEditorWidth);
                initialized = true;
            }

            split.HandleCreated += (_, _) => ApplyInitialDistance();
            split.SizeChanged += (_, _) => ApplyInitialDistance();
            ApplyInitialDistance();
        }

        #endregion

        #region ======================== 2. MODULE KHO NGUYÊN LIỆU (DANH SÁCH 7 CHỨC NĂNG) ========================

        private void InitializeIngredientsTab()
        {
            // Trang danh sách 7 chức năng kho đã bỏ: các chức năng nằm trong sidebar con của "Quản lý kho"
            // và mở ngay trong vùng nội dung.
            tabIngredients.Controls.Clear();
            tabIngredients.BackColor = UI.AppTheme.Background;
        }

        /// <summary>Mở chức năng kho ngay trong màn hình chính và tô sáng mục tương ứng ở sidebar con.</summary>
        public void OpenWarehouseFunction(int functionId, string functionName) => NavigateTo($"inv.{functionId}");

        private void ApplyInventoryPermissions()
        {
            // Module kho dùng form riêng; quyền được kiểm tra trong từng form chức năng.
        }

        private void LoadIngredientsTab()
        {
            // Giao diện danh sách tĩnh, không cần load lại DB
        }

        #endregion

        #region ======================== 4. MODULE BÁO CÁO & THỐNG KÊ (ADMIN) ========================

        // Sub-navigation buttons
        private Button btnSubNavRev = null!;
        private Button btnSubNavBestSeller = null!;
        private Button btnSubNavInventory = null!;
        private Button btnSubNavChart = null!;
        private Button btnSubNavExport = null!;
        private Panel pnlReportSubContainer = null!;

        // 5 View Panels
        private Panel pnlSubRev = null!;
        private Panel pnlSubBestSeller = null!;
        private Panel pnlSubInventory = null!;
        private Panel pnlSubChart = null!;
        private Panel pnlSubExport = null!;

        // 1. Controls Báo Cáo Doanh Thu
        private DateTimePicker dtpRevFrom = null!;
        private DateTimePicker dtpRevTo = null!;
        private ComboBox cboRevBranch = null!;
        private ComboBox cboRevMode = null!;
        private Label lblRevTotalAmount = null!;
        private Label lblRevTotalOrders = null!;
        private Label lblRevTotalDiscount = null!;
        private Label lblRevAov = null!;
        private DataGridView dgvRevenue = null!;

        // 2. Controls Sản Phẩm Best Seller
        private DateTimePicker dtpTopFrom = null!;
        private DateTimePicker dtpTopTo = null!;
        private ComboBox cboTopBranch = null!;
        private ComboBox cboTopCategory = null!;
        private ComboBox cboTopLimit = null!;
        private ComboBox cboTopSortBy = null!;
        private Label lblTop1Name = null!;
        private Label lblTop1RevName = null!;
        private Label lblTopTotalSold = null!;
        private DataGridView dgvBestSeller = null!;

        // 3. Controls Tồn Kho & Tiêu Hao
        private ComboBox cboInvBranch = null!;
        private ComboBox cboInvStatus = null!;
        private TextBox txtInvSearch = null!;
        private DateTimePicker dtpInvFrom = null!;
        private DateTimePicker dtpInvTo = null!;
        private Label lblInvTotalItems = null!;
        private Label lblInvLowStockCount = null!;
        private Label lblInvTotalConsumed = null!;
        private Label lblInvTotalImported = null!;
        private DataGridView dgvInventory = null!;

        // 0. Controls Dashboard Tổng Quan Báo Cáo
        private Panel pnlSubDashboard = null!;
        private Button btnSubNavDashboard = null!;
        private ComboBox cboRptDashPeriodPreset = null!;
        private DateTimePicker dtpRptDashFrom = null!;
        private DateTimePicker dtpRptDashTo = null!;
        private ComboBox cboRptDashBranch = null!;
        private Label lblRptDashTotalRevenue = null!;
        private Label lblRptDashTotalOrders = null!;
        private Label lblRptDashTotalItems = null!;
        private Label lblRptDashAov = null!;
        private Label lblRptDashTotalDiscount = null!;
        private ReportChartView chartRptDashRevenueTrend = null!;
        private ReportChartView chartRptDashBranch = null!;
        private ReportChartView chartRptDashTopDishes = null!;
        private ReportChartView chartRptDashCategory = null!;

        // 4. Controls Biểu Đồ Phân Tích
        private ComboBox cboChartType = null!;
        private DateTimePicker dtpChartFrom = null!;
        private DateTimePicker dtpChartTo = null!;
        private ComboBox cboChartBranch = null!;
        private ReportChartView chartAnalyticsView = null!;

        // 5. Controls Xuất File Báo Cáo
        private RadioButton rdoExpRev = null!;
        private RadioButton rdoExpBestSeller = null!;
        private RadioButton rdoExpInv = null!;
        private DateTimePicker dtpExpFrom = null!;
        private DateTimePicker dtpExpTo = null!;
        private ComboBox cboExpBranch = null!;
        private RadioButton rdoExpExcel = null!;
        private RadioButton rdoExpPdf = null!;
        private RadioButton rdoExpCsv = null!;
        private RadioButton rdoExpHtml = null!;
        private ProgressBar prgExport = null!;
        private Label lblExpStatus = null!;
        private DataGridView dgvExpPreview = null!;

        private int _currentReportSubIndex = 0;

        private void InitializeReportsTab()
        {
            tabReports.BackColor = UI.AppTheme.Background;

            // ================= SUB-NAVIGATION BAR =================
            var pnlSubNav = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar,
                Padding = new Padding(10, 5, 10, 5)
            };
            tabReports.Controls.Add(pnlSubNav);

            btnSubNavDashboard = CreateSubNavButton(L.T("📈 Dashboard Tổng Quan"), 0, 205);
            btnSubNavRev = CreateSubNavButton(L.T("💰 Báo Cáo Doanh Thu"), 1, 195);
            btnSubNavBestSeller = CreateSubNavButton(L.T("🏆 Sản Phẩm Best Seller"), 2, 200);
            btnSubNavInventory = CreateSubNavButton(L.T("📦 Tồn Kho & Tiêu Hao"), 3, 195);
            btnSubNavChart = CreateSubNavButton(L.T("📊 Biểu Đồ Phân Tích"), 4, 185);
            btnSubNavExport = CreateSubNavButton(L.T("📑 Xuất File Báo Cáo"), 5, 180);

            pnlSubNav.Controls.AddRange(new Control[]
            {
                btnSubNavDashboard, btnSubNavRev, btnSubNavBestSeller, btnSubNavInventory, btnSubNavChart, btnSubNavExport
            });

            // Container chứa 6 panels con
            pnlReportSubContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UI.AppTheme.Background
            };
            tabReports.Controls.Add(pnlReportSubContainer);
            pnlReportSubContainer.BringToFront();

            // Khởi tạo 6 view panels
            InitializeDashboardSubView();
            InitializeRevenueSubView();
            InitializeBestSellerSubView();
            InitializeInventorySubView();
            InitializeChartSubView();
            InitializeExportSubView();

            // Mặc định mở view Dashboard Tổng Quan
            SwitchReportSubTab(0);
        }

        private Button CreateSubNavButton(string text, int index, int width = 200)
        {
            var btn = new Button
            {
                Text = text,
                Dock = DockStyle.Left,
                Width = width,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = QuanLyCuaHangBanhMi.UI.AppTheme.SidebarText,
                BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) => SwitchReportSubTab(index);
            return btn;
        }

        private void SwitchReportSubTab(int index)
        {
            bool allowed = index == 0
                ? CanAccessTab(5)
                : UserSession.HasPermission(ReportPermissionForIndex(index));
            if (!allowed)
                return;

            _currentReportSubIndex = index;

            var buttons = new[] { btnSubNavDashboard, btnSubNavRev, btnSubNavBestSeller, btnSubNavInventory, btnSubNavChart, btnSubNavExport };
            var panels = new[] { pnlSubDashboard, pnlSubRev, pnlSubBestSeller, pnlSubInventory, pnlSubChart, pnlSubExport };

            for (int i = 0; i < buttons.Length; i++)
            {
                if (i == index)
                {
                    buttons[i].BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.Primary;
                    buttons[i].ForeColor = Color.White;
                    panels[i].BringToFront();
                    panels[i].Visible = true;
                }
                else
                {
                    buttons[i].BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar;
                    buttons[i].ForeColor = QuanLyCuaHangBanhMi.UI.AppTheme.SidebarText;
                    panels[i].Visible = false;
                }
            }

            // Nạp dữ liệu khi chuyển tab
            switch (index)
            {
                case 0: LoadDashboardReport(); break;
                case 1: LoadRevenueReport(); break;
                case 2: LoadBestSellerReport(); break;
                case 3: LoadInventoryReport(); break;
                case 4: LoadChartReport(); break;
                case 5: LoadExportPreview(); break;
            }
        }

        private static string ReportPermissionForIndex(int index) => index switch
        {
            0 => PermissionCodes.ReportRevenue, // dashboard overview
            1 => PermissionCodes.ReportRevenue,
            2 => PermissionCodes.ReportTopProduct,
            3 => PermissionCodes.ReportStock,
            4 => PermissionCodes.ReportChart,
            5 => PermissionCodes.ReportExport,
            _ => string.Empty
        };

        private void ApplyReportPermissions()
        {
            var buttons = new[] { btnSubNavDashboard, btnSubNavRev, btnSubNavBestSeller, btnSubNavInventory, btnSubNavChart, btnSubNavExport };
            int firstAllowed = -1;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool allowed = i == 0
                    ? CanAccessTab(5)
                    : UserSession.HasPermission(ReportPermissionForIndex(i));
                buttons[i].Visible = allowed;
                if (allowed && firstAllowed < 0) firstAllowed = i;
            }

            rdoExpRev.Enabled = UserSession.HasPermission(PermissionCodes.ReportRevenue);
            rdoExpBestSeller.Enabled = UserSession.HasPermission(PermissionCodes.ReportTopProduct);
            rdoExpInv.Enabled = UserSession.HasPermission(PermissionCodes.ReportStock);

            if (firstAllowed >= 0)
            {
                _currentReportSubIndex = firstAllowed;
                SwitchReportSubTab(firstAllowed);
            }
        }

        #region --------------- 4.0 VIEW: DASHBOARD TỔNG QUAN BÁO CÁO ---------------

        private void InitializeDashboardSubView()
        {
            pnlSubDashboard = new Panel { Dock = DockStyle.Fill, BackColor = UI.AppTheme.Background };
            pnlReportSubContainer.Controls.Add(pnlSubDashboard);

            // 1. Filter Bar
            var pnlFilter = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, Padding = new Padding(12, 10, 12, 10) };
            pnlSubDashboard.Controls.Add(pnlFilter);

            var lblPreset = new Label { Text = L.T("Kỳ báo cáo:"), Location = new Point(12, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboRptDashPeriodPreset = new ComboBox { Location = new Point(95, 13), Size = new Size(185, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
            cboRptDashPeriodPreset.Items.AddRange(new object[]
            {
                "⚡ Dữ liệu mẫu (Tháng 9/2026)",
                "📅 Hôm nay",
                "📅 7 ngày gần nhất",
                "📅 Tháng này",
                "📅 Tháng trước",
                "⚙️ Tùy chọn khoảng ngày"
            });
            cboRptDashPeriodPreset.SelectedIndex = 0;

            var lblFrom = new Label { Text = L.T("Từ:"), Location = new Point(290, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            dtpRptDashFrom = new DateTimePicker { Location = new Point(320, 13), Size = new Size(110, 26), Format = DateTimePickerFormat.Short, Value = new DateTime(2026, 9, 1), Font = new Font("Segoe UI", 9.5F) };

            var lblTo = new Label { Text = L.T("Đến:"), Location = new Point(438, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            dtpRptDashTo = new DateTimePicker { Location = new Point(475, 13), Size = new Size(110, 26), Format = DateTimePickerFormat.Short, Value = new DateTime(2026, 9, 30), Font = new Font("Segoe UI", 9.5F) };

            var lblBranch = new Label { Text = L.T("Chi nhánh:"), Location = new Point(595, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboRptDashBranch = new ComboBox { Location = new Point(670, 13), Size = new Size(165, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };

            cboRptDashPeriodPreset.SelectedIndexChanged += (s, e) =>
            {
                DateTime today = DateTime.Today;
                switch (cboRptDashPeriodPreset.SelectedIndex)
                {
                    case 0: // Tháng 9/2026
                        dtpRptDashFrom.Value = new DateTime(2026, 9, 1);
                        dtpRptDashTo.Value = new DateTime(2026, 9, 30);
                        break;
                    case 1: // Hôm nay
                        dtpRptDashFrom.Value = today;
                        dtpRptDashTo.Value = today;
                        break;
                    case 2: // 7 ngày qua
                        dtpRptDashFrom.Value = today.AddDays(-6);
                        dtpRptDashTo.Value = today;
                        break;
                    case 3: // Tháng này
                        dtpRptDashFrom.Value = new DateTime(today.Year, today.Month, 1);
                        dtpRptDashTo.Value = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
                        break;
                    case 4: // Tháng trước
                        DateTime prev = today.AddMonths(-1);
                        dtpRptDashFrom.Value = new DateTime(prev.Year, prev.Month, 1);
                        dtpRptDashTo.Value = new DateTime(prev.Year, prev.Month, DateTime.DaysInMonth(prev.Year, prev.Month));
                        break;
                }
                LoadDashboardReport();
            };

            var btnFilter = CreateActionButton(L.T("🔍 Tra Cứu"), Color.FromArgb(41, 128, 185), new Point(845, 11), 95);
            btnFilter.Click += (s, e) => LoadDashboardReport();

            var btnExportExcel = CreateActionButton(L.T("📊 Xuất Excel"), Color.FromArgb(39, 174, 96), new Point(948, 11), 105);
            btnExportExcel.Click += (s, e) => ExportDashboardExcel();

            var btnExportPdf = CreateActionButton(L.T("📕 Xuất PDF"), QuanLyCuaHangBanhMi.UI.AppTheme.Primary, new Point(1060, 11), 95);
            btnExportPdf.Click += (s, e) => ExportDashboardPdf();

            pnlFilter.Controls.AddRange(new Control[]
            {
                lblPreset, cboRptDashPeriodPreset, lblFrom, dtpRptDashFrom, lblTo, dtpRptDashTo,
                lblBranch, cboRptDashBranch, btnFilter, btnExportExcel, btnExportPdf
            });

            // 2. KPI Cards Panel
            var pnlCards = new Panel { Dock = DockStyle.Top, Height = 95, BackColor = UI.AppTheme.Background, Padding = new Padding(12, 10, 12, 10) };
            pnlSubDashboard.Controls.Add(pnlCards);

            CreateKpiCard(pnlCards, L.T("TỔNG THỰC THU"), out lblRptDashTotalRevenue, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 12, 10, 240, 75);
            CreateKpiCard(pnlCards, L.T("TỔNG ĐƠN HÀNG"), out lblRptDashTotalOrders, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 258, 10, 210, 75);
            CreateKpiCard(pnlCards, L.T("SỐ LƯỢNG MÓN BÁN"), out lblRptDashTotalItems, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 474, 10, 210, 75);
            CreateKpiCard(pnlCards, L.T("GIÁ TRỊ ĐƠN TRUNG BÌNH (AOV)"), out lblRptDashAov, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 690, 10, 240, 75);
            CreateKpiCard(pnlCards, L.T("TỔNG TIỀN GIẢM GIÁ"), out lblRptDashTotalDiscount, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 936, 10, 220, 75);

            // 3. Vùng chứa 4 Biểu Đồ Thống Kê (2x2 Grid)
            var tableCharts = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 2,
                Padding = new Padding(12, 4, 12, 12),
                BackColor = UI.AppTheme.Background
            };
            tableCharts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tableCharts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tableCharts.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tableCharts.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            chartRptDashRevenueTrend = new ReportChartView { Dock = DockStyle.Fill, Margin = new Padding(4) };
            chartRptDashBranch = new ReportChartView { Dock = DockStyle.Fill, Margin = new Padding(4) };
            chartRptDashTopDishes = new ReportChartView { Dock = DockStyle.Fill, Margin = new Padding(4) };
            chartRptDashCategory = new ReportChartView { Dock = DockStyle.Fill, Margin = new Padding(4) };

            tableCharts.Controls.Add(chartRptDashRevenueTrend, 0, 0);
            tableCharts.Controls.Add(chartRptDashBranch, 1, 0);
            tableCharts.Controls.Add(chartRptDashTopDishes, 0, 1);
            tableCharts.Controls.Add(chartRptDashCategory, 1, 1);

            pnlSubDashboard.Controls.Add(tableCharts);
            tableCharts.BringToFront();
        }

        private void LoadDashboardReport()
        {
            try
            {
                int branchId = 0;
                if (cboRptDashBranch.SelectedValue is int bId) branchId = bId;

                DateTime from = dtpRptDashFrom.Value;
                DateTime to = dtpRptDashTo.Value;

                // 1. Chỉ số KPI
                var summary = ReportService.GetDashboardSummary(from, to, branchId);
                lblRptDashTotalRevenue.Text = summary.TotalRevenue.ToString("N0", _vnCulture) + " đ";
                lblRptDashTotalOrders.Text = summary.TotalOrders.ToString("N0", _vnCulture) + L.T(" đơn");
                lblRptDashTotalItems.Text = summary.TotalItemsSold.ToString("N0", _vnCulture) + L.T(" món");
                lblRptDashAov.Text = summary.AverageOrderValue.ToString("N0", _vnCulture) + L.T(" đ/đơn");
                lblRptDashTotalDiscount.Text = summary.TotalDiscount.ToString("N0", _vnCulture) + " đ";

                string periodStr = L.F("Thời gian: {0:dd/MM/yyyy} - {1:dd/MM/yyyy}", from, to);
                string branchText = cboRptDashBranch.Text;

                // 2. Biểu đồ doanh thu theo ngày
                chartRptDashRevenueTrend.Title = L.T("DOANH THU THEO NGÀY");
                chartRptDashRevenueTrend.Subtitle = $"{periodStr} | {branchText}";
                chartRptDashRevenueTrend.ChartType = ReportChartType.Bar;
                chartRptDashRevenueTrend.DataPoints = ReportService.GetDailyRevenueChartData(from, to, branchId);
                chartRptDashRevenueTrend.Invalidate();

                // 3. Biểu đồ doanh thu theo chi nhánh
                chartRptDashBranch.Title = L.T("DOANH THU THEO CHI NHÁNH");
                chartRptDashBranch.Subtitle = periodStr;
                chartRptDashBranch.ChartType = ReportChartType.Bar;
                chartRptDashBranch.DataPoints = ReportService.GetBranchRevenueChartData(from, to);
                chartRptDashBranch.Invalidate();

                // 4. Biểu đồ món bán chạy
                chartRptDashTopDishes.Title = L.T("TOP 10 MÓN BÁN CHẠY NHẤT");
                chartRptDashTopDishes.Subtitle = $"{periodStr} | {branchText}";
                chartRptDashTopDishes.ChartType = ReportChartType.HorizontalBar;
                chartRptDashTopDishes.DataPoints = ReportService.GetTopProductsChartData(from, to, branchId, 10);
                chartRptDashTopDishes.Invalidate();

                // 5. Biểu đồ cơ cấu doanh thu theo danh mục
                chartRptDashCategory.Title = L.T("CƠ CẤU DOANH THU THEO DANH MỤC");
                chartRptDashCategory.Subtitle = $"{periodStr} | {branchText}";
                chartRptDashCategory.ChartType = ReportChartType.Pie;
                chartRptDashCategory.DataPoints = ReportService.GetCategoryRevenueChartData(from, to, branchId);
                chartRptDashCategory.Invalidate();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi cập nhật Dashboard: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ExportDashboardExcel()
        {
            try
            {
                int branchId = 0;
                if (cboRptDashBranch.SelectedValue is int bId) branchId = bId;

                DateTime from = dtpRptDashFrom.Value;
                DateTime to = dtpRptDashTo.Value;
                string period = $"{from:dd/MM/yyyy} - {to:dd/MM/yyyy}";
                string branchText = cboRptDashBranch.Text;

                DataTable dt = ReportService.GetRevenueReport(from, to, branchId, false);
                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show(L.T("Không có dữ liệu trong khoảng thời gian đã chọn để xuất!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var kpis = new Dictionary<string, string>
                {
                    { "Tổng Thực Thu", lblRptDashTotalRevenue.Text },
                    { "Tổng Đơn Hàng", lblRptDashTotalOrders.Text },
                    { "Tổng Món Đã Bán", lblRptDashTotalItems.Text },
                    { "Giá Trị Đơn Trung Bình", lblRptDashAov.Text },
                    { "Tổng Tiền Giảm Giá", lblRptDashTotalDiscount.Text }
                };

                await ReportExportHelper.ExportToExcelAsync(
                    dt, L.T("Báo Cáo Tổng Quan Dashboard Doanh Thu"), period, branchText, kpis, null, null,
                    savedPath => ReportExportHelper.PromptOpenFile(savedPath));
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi xuất Excel Dashboard: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ExportDashboardPdf()
        {
            try
            {
                int branchId = 0;
                if (cboRptDashBranch.SelectedValue is int bId) branchId = bId;

                DateTime from = dtpRptDashFrom.Value;
                DateTime to = dtpRptDashTo.Value;
                string period = $"{from:dd/MM/yyyy} - {to:dd/MM/yyyy}";
                string branchText = cboRptDashBranch.Text;

                DataTable dt = ReportService.GetRevenueReport(from, to, branchId, false);
                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show(L.T("Không có dữ liệu trong khoảng thời gian đã chọn để xuất!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var kpis = new Dictionary<string, string>
                {
                    { "Tổng Thực Thu", lblRptDashTotalRevenue.Text },
                    { "Tổng Đơn Hàng", lblRptDashTotalOrders.Text },
                    { "Tổng Món Đã Bán", lblRptDashTotalItems.Text },
                    { "Giá Trị Đơn Trung Bình", lblRptDashAov.Text },
                    { "Tổng Tiền Giảm Giá", lblRptDashTotalDiscount.Text }
                };

                await ReportExportHelper.ExportToPdfAsync(
                    dt, L.T("Báo Cáo Tổng Quan Dashboard Doanh Thu"), period, branchText, kpis, null, null,
                    savedPath => ReportExportHelper.PromptOpenFile(savedPath));
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi xuất PDF Dashboard: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region --------------- 4.1 VIEW: BÁO CÁO DOANH THU ---------------

        private void InitializeRevenueSubView()
        {
            pnlSubRev = new Panel { Dock = DockStyle.Fill, BackColor = UI.AppTheme.Background };
            pnlReportSubContainer.Controls.Add(pnlSubRev);

            // 1. Filter Bar
            var pnlFilter = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, Padding = new Padding(12, 10, 12, 10) };
            pnlSubRev.Controls.Add(pnlFilter);

            var lblFrom = new Label { Text = L.T("Từ ngày:"), Location = new Point(12, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            dtpRevFrom = new DateTimePicker { Location = new Point(78, 13), Size = new Size(115, 26), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-29), Font = new Font("Segoe UI", 9.5F) };

            var lblTo = new Label { Text = L.T("Đến ngày:"), Location = new Point(200, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            dtpRevTo = new DateTimePicker { Location = new Point(275, 13), Size = new Size(115, 26), Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 9.5F) };

            var lblBranch = new Label { Text = L.T("Chi nhánh:"), Location = new Point(400, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboRevBranch = new ComboBox { Location = new Point(475, 13), Size = new Size(175, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };

            var lblMode = new Label { Text = "Xem theo:", Location = new Point(660, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboRevMode = new ComboBox { Location = new Point(735, 13), Size = new Size(160, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
            cboRevMode.Items.AddRange(new object[] { "📅 Tổng hợp theo ngày", "🧾 Chi tiết từng hóa đơn" });
            cboRevMode.SelectedIndex = 0;
            cboRevMode.SelectedIndexChanged += (s, e) => LoadRevenueReport();

            var btnFilter = CreateActionButton(L.T("🔍 Tra Cứu"), Color.FromArgb(41, 128, 185), new Point(905, 11), 95);
            btnFilter.Click += (s, e) => LoadRevenueReport();

            var btnQuickMonth = CreateActionButton(L.T("⚡ 30 Ngày"), Color.FromArgb(52, 73, 94), new Point(1005, 11), 105);
            btnQuickMonth.Click += (s, e) =>
            {
                dtpRevFrom.Value = DateTime.Today.AddDays(-29);
                dtpRevTo.Value = DateTime.Today;
                LoadRevenueReport();
            };

            var btnExportCsv = CreateActionButton(L.T("📊 Xuất Excel"), Color.FromArgb(39, 174, 96), new Point(1115, 11), 100);
            btnExportCsv.Click += (s, e) => ExportRevenueData(false);

            var btnExportHtml = CreateActionButton("🖨️ In / PDF", QuanLyCuaHangBanhMi.UI.AppTheme.Primary, new Point(1220, 11), 95);
            btnExportHtml.Click += (s, e) => ExportRevenueData(true);

            pnlFilter.Controls.AddRange(new Control[]
            {
                lblFrom, dtpRevFrom, lblTo, dtpRevTo, lblBranch, cboRevBranch,
                lblMode, cboRevMode, btnFilter, btnQuickMonth, btnExportCsv, btnExportHtml
            });

            // 2. KPI Cards Panel
            var pnlCards = new Panel { Dock = DockStyle.Top, Height = 95, BackColor = UI.AppTheme.Background, Padding = new Padding(12, 10, 12, 10) };
            pnlSubRev.Controls.Add(pnlCards);

            CreateKpiCard(pnlCards, L.T("TỔNG THỰC THU"), out lblRevTotalAmount, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 12, 10, 290, 75);
            CreateKpiCard(pnlCards, L.T("TỔNG ĐƠN HOÀN THÀNH"), out lblRevTotalOrders, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 312, 10, 240, 75);
            CreateKpiCard(pnlCards, L.T("TỔNG TIỀN GIẢM GIÁ"), out lblRevTotalDiscount, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 562, 10, 240, 75);
            CreateKpiCard(pnlCards, L.T("GIÁ TRỊ ĐƠN TRUNG BÌNH (AOV)"), out lblRevAov, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 812, 10, 280, 75);

            // 3. DataGridView Doanh thu
            var pnlGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 12, 12) };
            pnlSubRev.Controls.Add(pnlGrid);
            pnlGrid.BringToFront();

            dgvRevenue = CreateStandardGrid();
            pnlGrid.Controls.Add(dgvRevenue);
        }

        private void LoadRevenueReport()
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportRevenue)) return;
            try
            {
                int branchId = 0;
                if (cboRevBranch.SelectedValue is int bId) branchId = bId;

                DateTime from = dtpRevFrom.Value;
                DateTime to = dtpRevTo.Value;
                bool detailed = (cboRevMode.SelectedIndex == 1);

                // Nạp KPI
                var summary = ReportService.GetRevenueSummary(from, to, branchId);
                lblRevTotalAmount.Text = summary.TotalRevenue.ToString("N0", _vnCulture) + " đ";
                lblRevTotalOrders.Text = summary.TotalOrders.ToString("N0", _vnCulture) + L.T(" đơn");
                lblRevTotalDiscount.Text = summary.TotalDiscount.ToString("N0", _vnCulture) + " đ";
                lblRevAov.Text = summary.AverageOrderValue.ToString("N0", _vnCulture) + L.T(" đ/đơn");

                // Nạp Grid
                DataTable dt = ReportService.GetRevenueReport(from, to, branchId, detailed);
                dgvRevenue.DataSource = dt;

                // Format tiền
                string[] moneyCols = { "Tổng Tiền Hàng (VNĐ)", "Giảm Giá (VNĐ)", "Phí Ship (VNĐ)", "Doanh Thu Thực (VNĐ)", "Tiền Hàng (VNĐ)", "Thực Thu (VNĐ)" };
                foreach (var c in moneyCols)
                {
                    if (dgvRevenue.Columns[c] != null)
                        dgvRevenue.Columns[c].DefaultCellStyle = new DataGridViewCellStyle
                        {
                            Format = "N0",
                            Alignment = DataGridViewContentAlignment.MiddleRight
                        };
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải báo cáo doanh thu: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ExportRevenueData(bool isPdf)
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportRevenue)
                || !UserSession.HasPermission(PermissionCodes.ReportExport)) return;
            if (dgvRevenue.DataSource is not DataTable dt || dt.Rows.Count == 0)
            {
                MessageBox.Show(L.T("Không có dữ liệu để xuất!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string period = $"{dtpRevFrom.Value:dd/MM/yyyy} - {dtpRevTo.Value:dd/MM/yyyy}";
            string branchName = cboRevBranch.Text;
            var kpis = new Dictionary<string, string>
            {
                { "Tổng Thực Thu", lblRevTotalAmount.Text },
                { "Tổng Đơn Hoàn Thành", lblRevTotalOrders.Text },
                { "Tổng Giảm Giá", lblRevTotalDiscount.Text },
                { "Giá Trị Đơn Trung Bình", lblRevAov.Text }
            };

            if (isPdf)
            {
                await ReportExportHelper.ExportToPdfAsync(
                    dt, L.T("Báo Cáo Doanh Thu Bán Hàng"), period, branchName, kpis, null, null,
                    savedPath => ReportExportHelper.PromptOpenFile(savedPath));
            }
            else
            {
                await ReportExportHelper.ExportToExcelAsync(
                    dt, L.T("Báo Cáo Doanh Thu Bán Hàng"), period, branchName, kpis, null, null,
                    savedPath => ReportExportHelper.PromptOpenFile(savedPath));
            }
        }

        #endregion

        #region --------------- 4.2 VIEW: SẢN PHẨM BEST SELLER ---------------

        private void InitializeBestSellerSubView()
        {
            pnlSubBestSeller = new Panel { Dock = DockStyle.Fill, BackColor = UI.AppTheme.Background };
            pnlReportSubContainer.Controls.Add(pnlSubBestSeller);

            // Filter Bar
            var pnlFilter = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, Padding = new Padding(12, 10, 12, 10) };
            pnlSubBestSeller.Controls.Add(pnlFilter);

            var lblFrom = new Label { Text = L.T("Từ:"), Location = new Point(12, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            dtpTopFrom = new DateTimePicker { Location = new Point(45, 13), Size = new Size(110, 26), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-29), Font = new Font("Segoe UI", 9.5F) };

            var lblTo = new Label { Text = L.T("Đến:"), Location = new Point(160, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            dtpTopTo = new DateTimePicker { Location = new Point(200, 13), Size = new Size(110, 26), Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 9.5F) };

            var lblBranch = new Label { Text = L.T("Chi nhánh:"), Location = new Point(318, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboTopBranch = new ComboBox { Location = new Point(390, 13), Size = new Size(155, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };

            var lblCat = new Label { Text = L.T("Danh mục:"), Location = new Point(552, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboTopCategory = new ComboBox { Location = new Point(625, 13), Size = new Size(155, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };

            var lblLimit = new Label { Text = L.T("Hiển thị:"), Location = new Point(788, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboTopLimit = new ComboBox { Location = new Point(848, 13), Size = new Size(85, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
            cboTopLimit.Items.AddRange(new object[] { "Top 5", "Top 10", "Top 20", "Tất cả" });
            cboTopLimit.SelectedIndex = 1; // Top 10

            var lblSort = new Label { Text = L.T("Xếp theo:"), Location = new Point(940, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboTopSortBy = new ComboBox { Location = new Point(1008, 13), Size = new Size(115, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
            cboTopSortBy.Items.AddRange(new object[] { "Số lượng bán", "Doanh thu" });
            cboTopSortBy.SelectedIndex = 0;

            var btnFilter = CreateActionButton(L.T("🔍 Lọc"), Color.FromArgb(41, 128, 185), new Point(1130, 11), 75);
            btnFilter.Click += (s, e) => LoadBestSellerReport();

            var btnExportCsv = CreateActionButton("📊 Excel", Color.FromArgb(39, 174, 96), new Point(1210, 11), 80);
            btnExportCsv.Click += (s, e) => ExportBestSellerData(false);

            pnlFilter.Controls.AddRange(new Control[]
            {
                lblFrom, dtpTopFrom, lblTo, dtpTopTo, lblBranch, cboTopBranch,
                lblCat, cboTopCategory, lblLimit, cboTopLimit, lblSort, cboTopSortBy,
                btnFilter, btnExportCsv
            });

            // KPI Cards Panel
            var pnlCards = new Panel { Dock = DockStyle.Top, Height = 95, BackColor = UI.AppTheme.Background, Padding = new Padding(12, 10, 12, 10) };
            pnlSubBestSeller.Controls.Add(pnlCards);

            CreateKpiCard(pnlCards, L.T("🥇 SẢN PHẨM BÁN CHẠY NHẤT"), out lblTop1Name, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 12, 10, 360, 75);
            CreateKpiCard(pnlCards, L.T("💎 DOANH THU CAO NHẤT"), out lblTop1RevName, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 382, 10, 360, 75);
            CreateKpiCard(pnlCards, L.T("🥪 TỔNG SẢN PHẨM BÁN RA"), out lblTopTotalSold, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 752, 10, 280, 75);

            // DataGridView
            var pnlGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 12, 12) };
            pnlSubBestSeller.Controls.Add(pnlGrid);
            pnlGrid.BringToFront();

            dgvBestSeller = CreateStandardGrid();
            pnlGrid.Controls.Add(dgvBestSeller);
        }

        private void LoadBestSellerReport()
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportTopProduct)) return;
            try
            {
                int branchId = 0;
                if (cboTopBranch.SelectedValue is int bId) branchId = bId;

                int catId = 0;
                if (cboTopCategory.SelectedValue is int cId) catId = cId;

                int topN = cboTopLimit.SelectedIndex == 0 ? 5 :
                           cboTopLimit.SelectedIndex == 1 ? 10 :
                           cboTopLimit.SelectedIndex == 2 ? 20 : 0;

                bool sortByRev = (cboTopSortBy.SelectedIndex == 1);

                DataTable dt = ReportService.GetBestSellerReport(dtpTopFrom.Value, dtpTopTo.Value, branchId, catId, topN, sortByRev);
                dgvBestSeller.DataSource = dt;

                // Định dạng cột
                if (dgvBestSeller.Columns["Hạng"] != null)
                {
                    dgvBestSeller.Columns["Hạng"].Width = 60;
                    dgvBestSeller.Columns["Hạng"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                }
                if (dgvBestSeller.Columns["Số Lượng Đã Bán"] != null)
                {
                    dgvBestSeller.Columns["Số Lượng Đã Bán"].DefaultCellStyle = new DataGridViewCellStyle
                    {
                        Format = "N0",
                        Alignment = DataGridViewContentAlignment.MiddleRight
                    };
                }
                if (dgvBestSeller.Columns["Doanh Thu (VNĐ)"] != null)
                {
                    dgvBestSeller.Columns["Doanh Thu (VNĐ)"].DefaultCellStyle = new DataGridViewCellStyle
                    {
                        Format = "N0",
                        Alignment = DataGridViewContentAlignment.MiddleRight
                    };
                }
                if (dgvBestSeller.Columns["Tỷ Trọng (%)"] != null)
                {
                    dgvBestSeller.Columns["Tỷ Trọng (%)"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    dgvBestSeller.Columns["Tỷ Trọng (%)"].Width = 110;
                }

                // Cập nhật KPI
                decimal totalQty = 0;
                foreach (DataRow r in dt.Rows)
                {
                    totalQty += Convert.ToDecimal(r["Số Lượng Đã Bán"]);
                }
                lblTopTotalSold.Text = totalQty.ToString("N0", _vnCulture) + L.T(" sản phẩm");

                if (dt.Rows.Count > 0)
                {
                    string top1Name = dt.Rows[0]["Tên Sản Phẩm"].ToString() ?? "";
                    string top1Qty = Convert.ToDecimal(dt.Rows[0]["Số Lượng Đã Bán"]).ToString("N0", _vnCulture) + " " + dt.Rows[0]["ĐVT"];
                    lblTop1Name.Text = $"{top1Name} ({top1Qty})";

                    // Tìm món có doanh thu cao nhất
                    DataRow[] sortedByRev = dt.Select("", "[Doanh Thu (VNĐ)] DESC");
                    if (sortedByRev.Length > 0)
                    {
                        string revName = sortedByRev[0]["Tên Sản Phẩm"].ToString() ?? "";
                        string revAmount = Convert.ToDecimal(sortedByRev[0]["Doanh Thu (VNĐ)"]).ToString("N0", _vnCulture) + " đ";
                        lblTop1RevName.Text = $"{revName} ({revAmount})";
                    }
                }
                else
                {
                    lblTop1Name.Text = L.T("Chưa có dữ liệu");
                    lblTop1RevName.Text = L.T("Chưa có dữ liệu");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải báo cáo sản phẩm bán chạy: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ExportBestSellerData(bool isPdf)
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportTopProduct)
                || !UserSession.HasPermission(PermissionCodes.ReportExport)) return;
            if (dgvBestSeller.DataSource is not DataTable dt || dt.Rows.Count == 0)
            {
                MessageBox.Show(L.T("Không có dữ liệu để xuất!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string period = $"{dtpTopFrom.Value:dd/MM/yyyy} - {dtpTopTo.Value:dd/MM/yyyy}";
            string branchName = cboTopBranch.Text;
            var kpis = new Dictionary<string, string>
            {
                { "Món Bán Chạy Nhất", lblTop1Name.Text },
                { "Doanh Thu Cao Nhất", lblTop1RevName.Text },
                { "Tổng Sản Phẩm Bán Ra", lblTopTotalSold.Text }
            };

            if (isPdf)
            {
                await ReportExportHelper.ExportToPdfAsync(
                    dt, L.T("Báo Cáo Sản Phẩm Best Seller"), period, branchName, kpis, null, null,
                    savedPath => ReportExportHelper.PromptOpenFile(savedPath));
            }
            else
            {
                await ReportExportHelper.ExportToExcelAsync(
                    dt, L.T("Báo Cáo Sản Phẩm Best Seller"), period, branchName, kpis, null, null,
                    savedPath => ReportExportHelper.PromptOpenFile(savedPath));
            }
        }

        #endregion

        #region --------------- 4.3 VIEW: TỒN KHO & TIÊU HAO NGUYÊN LIỆU ---------------

        private void InitializeInventorySubView()
        {
            pnlSubInventory = new Panel { Dock = DockStyle.Fill, BackColor = UI.AppTheme.Background };
            pnlReportSubContainer.Controls.Add(pnlSubInventory);

            // Filter Bar
            var pnlFilter = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, Padding = new Padding(12, 10, 12, 10) };
            pnlSubInventory.Controls.Add(pnlFilter);

            var lblBranch = new Label { Text = L.T("Chi nhánh:"), Location = new Point(12, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboInvBranch = new ComboBox { Location = new Point(88, 13), Size = new Size(160, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };

            var lblStatus = new Label { Text = L.T("Tình trạng tồn:"), Location = new Point(255, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboInvStatus = new ComboBox { Location = new Point(352, 13), Size = new Size(185, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
            cboInvStatus.Items.AddRange(new object[] { "-- Tất cả nguyên liệu --", "⚠️ Sắp hết hàng (Dưới định mức)", "An toàn" });
            cboInvStatus.SelectedIndex = 0;
            cboInvStatus.SelectedIndexChanged += (s, e) => LoadInventoryReport();

            var lblSearch = new Label { Text = L.T("Tìm kiếm:"), Location = new Point(545, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            txtInvSearch = new TextBox { Location = new Point(610, 13), Size = new Size(140, 26), Font = new Font("Segoe UI", 9.5F), PlaceholderText = L.T("Tên nguyên liệu...") };
            txtInvSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadInventoryReport(); };

            var lblPeriod = new Label { Text = L.T("Kỳ tiêu hao:"), Location = new Point(758, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            dtpInvFrom = new DateTimePicker { Location = new Point(838, 13), Size = new Size(105, 26), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-29), Font = new Font("Segoe UI", 9.5F) };
            dtpInvTo = new DateTimePicker { Location = new Point(948, 13), Size = new Size(105, 26), Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 9.5F) };

            var btnFilter = CreateActionButton(L.T("🔍 Tra Cứu"), Color.FromArgb(41, 128, 185), new Point(1060, 11), 90);
            btnFilter.Click += (s, e) => LoadInventoryReport();

            var btnExportCsv = CreateActionButton("📊 Excel", Color.FromArgb(39, 174, 96), new Point(1155, 11), 80);
            btnExportCsv.Click += (s, e) => ExportInventoryData(false);

            pnlFilter.Controls.AddRange(new Control[]
            {
                lblBranch, cboInvBranch, lblStatus, cboInvStatus, lblSearch, txtInvSearch,
                lblPeriod, dtpInvFrom, dtpInvTo, btnFilter, btnExportCsv
            });

            // KPI Cards Panel
            var pnlCards = new Panel { Dock = DockStyle.Top, Height = 95, BackColor = UI.AppTheme.Background, Padding = new Padding(12, 10, 12, 10) };
            pnlSubInventory.Controls.Add(pnlCards);

            CreateKpiCard(pnlCards, L.T("📦 TỔNG MẶT HÀNG NL"), out lblInvTotalItems, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 12, 10, 240, 75);
            CreateKpiCard(pnlCards, L.T("⚠️ CẢNH BÁO SẮP HẾT"), out lblInvLowStockCount, Color.FromArgb(231, 76, 60), 262, 10, 240, 75);
            CreateKpiCard(pnlCards, L.T("📉 TIÊU HAO BÁN HÀNG"), out lblInvTotalConsumed, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 512, 10, 280, 75);
            CreateKpiCard(pnlCards, L.T("📥 TỔNG ĐÃ NHẬP KHO"), out lblInvTotalImported, QuanLyCuaHangBanhMi.UI.AppTheme.Primary, 802, 10, 280, 75);

            // DataGridView
            var pnlGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 12, 12) };
            pnlSubInventory.Controls.Add(pnlGrid);
            pnlGrid.BringToFront();

            dgvInventory = CreateStandardGrid();
            dgvInventory.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 && dgvInventory.Columns[e.ColumnIndex].Name == "Trạng Thái Cảnh Báo")
                {
                    string val = e.Value?.ToString() ?? "";
                    if (val.Contains("Sắp Hết"))
                    {
                        e.CellStyle!.ForeColor = Color.Red;
                        e.CellStyle!.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                    }
                    else
                    {
                        e.CellStyle!.ForeColor = Color.FromArgb(39, 174, 96);
                    }
                }
            };
            pnlGrid.Controls.Add(dgvInventory);
        }

        private void LoadInventoryReport()
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportStock)) return;
            try
            {
                int branchId = 0;
                if (cboInvBranch.SelectedValue is int bId) branchId = bId;

                bool onlyLow = (cboInvStatus.SelectedIndex == 1);
                string search = txtInvSearch.Text;

                DataTable dt = ReportService.GetInventoryConsumptionReport(branchId, onlyLow, search, dtpInvFrom.Value, dtpInvTo.Value);
                dgvInventory.DataSource = dt;

                // Format số
                string[] numCols = { L.T("Tồn Kho Hiện Tại"), L.T("Tồn Tối Thiểu"), "Tiêu Hao Bán Hàng", "Tổng Đã Nhập" };
                foreach (var c in numCols)
                {
                    if (dgvInventory.Columns[c] != null)
                        dgvInventory.Columns[c].DefaultCellStyle = new DataGridViewCellStyle
                        {
                            Format = "N1",
                            Alignment = DataGridViewContentAlignment.MiddleRight
                        };
                }

                // Cập nhật KPI
                int lowCount = 0;
                decimal totalConsumed = 0;
                decimal totalImported = 0;
                foreach (DataRow r in dt.Rows)
                {
                    string alert = r["Trạng Thái Cảnh Báo"].ToString() ?? "";
                    if (alert.Contains("Sắp Hết")) lowCount++;
                    totalConsumed += Convert.ToDecimal(r["Tiêu Hao Bán Hàng"]);
                    totalImported += Convert.ToDecimal(r["Tổng Đã Nhập"]);
                }

                lblInvTotalItems.Text = dt.Rows.Count.ToString("N0", _vnCulture) + L.T(" mặt hàng");
                lblInvLowStockCount.Text = lowCount.ToString("N0", _vnCulture) + L.T(" mặt hàng");
                lblInvTotalConsumed.Text = totalConsumed.ToString("N0", _vnCulture) + L.T(" (đơn vị gốc)");
                lblInvTotalImported.Text = totalImported.ToString("N0", _vnCulture) + L.T(" (đơn vị gốc)");
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải báo cáo tồn kho & tiêu hao: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ExportInventoryData(bool isPdf)
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportStock)
                || !UserSession.HasPermission(PermissionCodes.ReportExport)) return;
            if (dgvInventory.DataSource is not DataTable dt || dt.Rows.Count == 0)
            {
                MessageBox.Show(L.T("Không có dữ liệu để xuất!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string period = $"{dtpInvFrom.Value:dd/MM/yyyy} - {dtpInvTo.Value:dd/MM/yyyy}";
            string branchName = cboInvBranch.Text;
            var kpis = new Dictionary<string, string>
            {
                { "Tổng Mặt Hàng NL", lblInvTotalItems.Text },
                { "Cảnh Báo Sắp Hết", lblInvLowStockCount.Text },
                { "Tổng Lượng Tiêu Hao Bán Hàng", lblInvTotalConsumed.Text },
                { "Tổng Lượng Đã Nhập Kho", lblInvTotalImported.Text }
            };

            if (isPdf)
            {
                await ReportExportHelper.ExportToPdfAsync(
                    dt, L.T("Báo Cáo Tồn Kho & Tiêu Hao Nguyên Liệu"), period, branchName, kpis, null, null,
                    savedPath => ReportExportHelper.PromptOpenFile(savedPath));
            }
            else
            {
                await ReportExportHelper.ExportToExcelAsync(
                    dt, L.T("Báo Cáo Tồn Kho & Tiêu Hao Nguyên Liệu"), period, branchName, kpis, null, null,
                    savedPath => ReportExportHelper.PromptOpenFile(savedPath));
            }
        }

        #endregion

        #region --------------- 4.4 VIEW: XUẤT BIỂU ĐỒ PHÂN TÍCH ---------------

        private void InitializeChartSubView()
        {
            pnlSubChart = new Panel { Dock = DockStyle.Fill, BackColor = UI.AppTheme.Background };
            pnlReportSubContainer.Controls.Add(pnlSubChart);

            // Filter Bar
            var pnlFilter = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, Padding = new Padding(12, 10, 12, 10) };
            pnlSubChart.Controls.Add(pnlFilter);

            var lblType = new Label { Text = L.T("Loại biểu đồ:"), Location = new Point(12, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboChartType = new ComboBox { Location = new Point(102, 13), Size = new Size(310, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
            cboChartType.Items.AddRange(new object[]
            {
                "📈 Doanh thu theo ngày (Biểu đồ cột)",
                "📉 Xu hướng doanh thu theo ngày (Biểu đồ đường)",
                "🏆 Top 10 Món bán chạy nhất (Biểu đồ ngang)",
                "🥧 Cơ cấu doanh thu theo Danh mục (Biểu đồ Donut)",
                "🏪 So sánh doanh thu theo Chi nhánh (Biểu đồ cột)"
            });
            cboChartType.SelectedIndex = 0;
            cboChartType.SelectedIndexChanged += (s, e) => LoadChartReport();

            var lblFrom = new Label { Text = L.T("Từ:"), Location = new Point(425, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            dtpChartFrom = new DateTimePicker { Location = new Point(455, 13), Size = new Size(110, 26), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-29), Font = new Font("Segoe UI", 9.5F) };

            var lblTo = new Label { Text = L.T("Đến:"), Location = new Point(575, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            dtpChartTo = new DateTimePicker { Location = new Point(615, 13), Size = new Size(110, 26), Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 9.5F) };

            var lblBranch = new Label { Text = L.T("Chi nhánh:"), Location = new Point(735, 16), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cboChartBranch = new ComboBox { Location = new Point(810, 13), Size = new Size(160, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };

            var btnDraw = CreateActionButton(L.T("📊 Vẽ Lại"), Color.FromArgb(41, 128, 185), new Point(980, 11), 85);
            btnDraw.Click += (s, e) => LoadChartReport();

            var btnSaveImage = CreateActionButton(L.T("💾 Lưu Ảnh PNG"), Color.FromArgb(39, 174, 96), new Point(1070, 11), 125);
            btnSaveImage.Click += (s, e) => SaveChartImage();

            var btnCopyClip = CreateActionButton(L.T("📋 Sao Chép Ảnh"), Color.FromArgb(52, 73, 94), new Point(1200, 11), 120);
            btnCopyClip.Click += (s, e) =>
            {
                chartAnalyticsView.CopyToClipboard();
                MessageBox.Show(L.T("Đã sao chép ảnh biểu đồ vào Clipboard! Bạn có thể dán (Ctrl+V) vào Word, Excel, Zalo..."), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            pnlFilter.Controls.AddRange(new Control[]
            {
                lblType, cboChartType, lblFrom, dtpChartFrom, lblTo, dtpChartTo,
                lblBranch, cboChartBranch, btnDraw, btnSaveImage, btnCopyClip
            });

            // Vùng hiển thị biểu đồ
            var pnlCanvas = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            pnlSubChart.Controls.Add(pnlCanvas);
            pnlCanvas.BringToFront();

            chartAnalyticsView = new ReportChartView { Dock = DockStyle.Fill };
            pnlCanvas.Controls.Add(chartAnalyticsView);
        }

        private void LoadChartReport()
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportChart)) return;
            try
            {
                int branchId = 0;
                if (cboChartBranch.SelectedValue is int bId) branchId = bId;

                DateTime from = dtpChartFrom.Value;
                DateTime to = dtpChartTo.Value;
                int chartIdx = cboChartType.SelectedIndex;

                string periodStr = L.F("Thời gian: {0:dd/MM/yyyy} - {1:dd/MM/yyyy}", from, to);

                switch (chartIdx)
                {
                    case 0: // Cột doanh thu
                        chartAnalyticsView.Title = L.T("BIỂU ĐỒ DOANH THU THEO NGÀY (CỘT)");
                        chartAnalyticsView.Subtitle = periodStr + L.F(" | Chi nhánh: {0}", cboChartBranch.Text);
                        chartAnalyticsView.ChartType = ReportChartType.Bar;
                        chartAnalyticsView.DataPoints = ReportService.GetDailyRevenueChartData(from, to, branchId);
                        break;

                    case 1: // Đường doanh thu
                        chartAnalyticsView.Title = L.T("XU HƯỚNG DOANH THU THEO NGÀY (ĐƯỜNG)");
                        chartAnalyticsView.Subtitle = periodStr + L.F(" | Chi nhánh: {0}", cboChartBranch.Text);
                        chartAnalyticsView.ChartType = ReportChartType.Line;
                        chartAnalyticsView.DataPoints = ReportService.GetDailyRevenueChartData(from, to, branchId);
                        break;

                    case 2: // Top 10 Best Seller
                        chartAnalyticsView.Title = L.T("TOP 10 SẢN PHẨM BÁN CHẠY NHẤT (SỐ LƯỢNG BÁN)");
                        chartAnalyticsView.Subtitle = periodStr + L.F(" | Chi nhánh: {0}", cboChartBranch.Text);
                        chartAnalyticsView.ChartType = ReportChartType.HorizontalBar;
                        chartAnalyticsView.DataPoints = ReportService.GetTopProductsChartData(from, to, branchId, 10);
                        break;

                    case 3: // Donut cơ cấu danh mục
                        chartAnalyticsView.Title = L.T("CƠ CẤU DOANH THU THEO DANH MỤC SẢN PHẨM");
                        chartAnalyticsView.Subtitle = periodStr + L.F(" | Chi nhánh: {0}", cboChartBranch.Text);
                        chartAnalyticsView.ChartType = ReportChartType.Pie;
                        chartAnalyticsView.DataPoints = ReportService.GetCategoryRevenueChartData(from, to, branchId);
                        break;

                    case 4: // Cột so sánh chi nhánh
                        chartAnalyticsView.Title = L.T("SO SÁNH DOANH THU GIỮA CÁC CHI NHÁNH");
                        chartAnalyticsView.Subtitle = periodStr;
                        chartAnalyticsView.ChartType = ReportChartType.Bar;
                        chartAnalyticsView.DataPoints = ReportService.GetBranchRevenueChartData(from, to);
                        break;
                }

                chartAnalyticsView.Invalidate();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi hiển thị biểu đồ: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveChartImage()
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportChart)) return;
            using var sfd = new SaveFileDialog
            {
                Filter = L.T("Hình ảnh PNG (*.png)|*.png|Tất cả tệp (*.*)|*.*"),
                FileName = $"BieuDo_{DateTime.Now:yyyyMMdd_HHmmss}.png",
                Title = L.T("Lưu Biểu Đồ Ra Hình Ảnh")
            };

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    chartAnalyticsView.SaveAsImage(sfd.FileName);
                    ReportExportHelper.PromptOpenFile(sfd.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(L.T("Lỗi khi lưu ảnh biểu đồ: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        #endregion

        #region --------------- 4.5 VIEW: XUẤT FILE BÁO CÁO ---------------

        private void InitializeExportSubView()
        {
            pnlSubExport = new Panel { Dock = DockStyle.Fill, BackColor = UI.AppTheme.Background, Padding = new Padding(15) };
            pnlReportSubContainer.Controls.Add(pnlSubExport);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 380,
                IsSplitterFixed = false
            };
            pnlSubExport.Controls.Add(split);

            // ================= BÊN TRÁI: CẤU HÌNH XUẤT =================
            var grpConfig = new GroupBox
            {
                Text = L.T("Thiết lập thông số xuất file"),
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(44, 62, 80),
                Padding = new Padding(15)
            };
            split.Panel1.Controls.Add(grpConfig);

            // 1. Chọn loại báo cáo
            var grpType = new GroupBox { Text = L.T("1. Chọn loại báo cáo"), Location = new Point(15, 25), Size = new Size(340, 115), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            rdoExpRev = new RadioButton { Text = L.T("💰 Báo cáo Doanh thu bán hàng"), Location = new Point(15, 24), Size = new Size(300, 24), Checked = true, Font = new Font("Segoe UI", 9.5F) };
            rdoExpBestSeller = new RadioButton { Text = L.T("🏆 Báo cáo Sản phẩm Best Seller"), Location = new Point(15, 52), Size = new Size(300, 24), Font = new Font("Segoe UI", 9.5F) };
            rdoExpInv = new RadioButton { Text = L.T("📦 Báo cáo Tồn kho & Tiêu hao nguyên liệu"), Location = new Point(15, 80), Size = new Size(310, 24), Font = new Font("Segoe UI", 9.5F) };
            grpType.Controls.AddRange(new Control[] { rdoExpRev, rdoExpBestSeller, rdoExpInv });

            // 2. Phạm vi dữ liệu
            var grpRange = new GroupBox { Text = L.T("2. Phạm vi dữ liệu"), Location = new Point(15, 145), Size = new Size(340, 135), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            var lblF = new Label { Text = L.T("Từ ngày:"), Location = new Point(15, 28), AutoSize = true, Font = new Font("Segoe UI", 9F) };
            dtpExpFrom = new DateTimePicker { Location = new Point(90, 25), Size = new Size(130, 24), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-29), Font = new Font("Segoe UI", 9F) };

            var lblT = new Label { Text = L.T("Đến ngày:"), Location = new Point(15, 63), AutoSize = true, Font = new Font("Segoe UI", 9F) };
            dtpExpTo = new DateTimePicker { Location = new Point(90, 60), Size = new Size(130, 24), Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 9F) };

            var lblB = new Label { Text = L.T("Chi nhánh:"), Location = new Point(15, 98), AutoSize = true, Font = new Font("Segoe UI", 9F) };
            cboExpBranch = new ComboBox { Location = new Point(90, 95), Size = new Size(235, 24), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) };
            grpRange.Controls.AddRange(new Control[] { lblF, dtpExpFrom, lblT, dtpExpTo, lblB, cboExpBranch });

            // 3. Định dạng xuất
            var grpFormat = new GroupBox { Text = L.T("3. Định dạng tệp xuất"), Location = new Point(15, 285), Size = new Size(340, 130), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            rdoExpExcel = new RadioButton { Text = L.T("📊 Tệp Microsoft Excel (*.xlsx)"), Location = new Point(15, 22), Size = new Size(310, 24), Checked = true, Font = new Font("Segoe UI", 9.5F) };
            rdoExpPdf = new RadioButton { Text = L.T("📕 Tệp Adobe PDF (*.pdf)"), Location = new Point(15, 48), Size = new Size(310, 24), Font = new Font("Segoe UI", 9.5F) };
            rdoExpCsv = new RadioButton { Text = L.T("📄 Tệp CSV chuẩn (*.csv UTF-8)"), Location = new Point(15, 74), Size = new Size(310, 24), Font = new Font("Segoe UI", 9.5F) };
            rdoExpHtml = new RadioButton { Text = L.T("🌐 Báo cáo HTML (*.html)"), Location = new Point(15, 100), Size = new Size(310, 24), Font = new Font("Segoe UI", 9.5F) };
            grpFormat.Controls.AddRange(new Control[] { rdoExpExcel, rdoExpPdf, rdoExpCsv, rdoExpHtml });

            // Buttons
            var btnPreview = new Button
            {
                Text = L.T("🔍 Xem Trước Dữ Liệu (Preview)"),
                Location = new Point(15, 425),
                Size = new Size(340, 35),
                BackColor = Color.FromArgb(52, 73, 94),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnPreview.FlatAppearance.BorderSize = 0;
            btnPreview.Click += (s, e) => LoadExportPreview();

            var btnPrintPreview = new Button
            {
                Text = L.T("🖨️ Xem Trước Bản In & In (Print Preview)"),
                Location = new Point(15, 466),
                Size = new Size(340, 35),
                BackColor = Color.FromArgb(41, 128, 185),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnPrintPreview.FlatAppearance.BorderSize = 0;
            btnPrintPreview.Click += (s, e) => ExecutePrintPreview();

            var btnExecute = new Button
            {
                Text = L.T("🚀 TIẾN HÀNH XUẤT FILE BÁO CÁO"),
                Location = new Point(15, 508),
                Size = new Size(340, 48),
                BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnExecute.FlatAppearance.BorderSize = 0;
            btnExecute.Click += (s, e) => ExecuteExportFile(btnExecute);

            prgExport = new ProgressBar
            {
                Location = new Point(15, 564),
                Size = new Size(340, 22),
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Style = ProgressBarStyle.Continuous
            };

            grpConfig.Controls.AddRange(new Control[] { grpType, grpRange, grpFormat, btnPreview, btnPrintPreview, btnExecute, prgExport });

            // ================= BÊN PHẢI: XEM TRƯỚC (PREVIEW) =================
            var grpPreview = new GroupBox
            {
                Text = L.T("Xem trước báo cáo"),
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(44, 62, 80),
                Padding = new Padding(12)
            };
            split.Panel2.Controls.Add(grpPreview);

            lblExpStatus = new Label
            {
                Text = L.T("Sẵn sàng xuất báo cáo..."),
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(41, 128, 185)
            };
            grpPreview.Controls.Add(lblExpStatus);

            dgvExpPreview = CreateStandardGrid();
            grpPreview.Controls.Add(dgvExpPreview);
            dgvExpPreview.BringToFront();

            // Event đổi radio button
            rdoExpRev.CheckedChanged += (s, e) => { if (rdoExpRev.Checked) LoadExportPreview(); };
            rdoExpBestSeller.CheckedChanged += (s, e) => { if (rdoExpBestSeller.Checked) LoadExportPreview(); };
            rdoExpInv.CheckedChanged += (s, e) => { if (rdoExpInv.Checked) LoadExportPreview(); };
        }

        private void LoadExportPreview()
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportExport) || !CanAccessSelectedExportReport()) return;
            try
            {
                int branchId = 0;
                if (cboExpBranch.SelectedValue is int bId) branchId = bId;

                DateTime from = dtpExpFrom.Value;
                DateTime to = dtpExpTo.Value;
                DataTable dt;
                string reportName;

                if (rdoExpRev.Checked)
                {
                    reportName = L.T("Báo cáo Doanh thu");
                    dt = ReportService.GetRevenueReport(from, to, branchId, false);
                }
                else if (rdoExpBestSeller.Checked)
                {
                    reportName = L.T("Báo cáo Sản phẩm Best Seller");
                    dt = ReportService.GetBestSellerReport(from, to, branchId, 0, 0, false);
                }
                else
                {
                    reportName = L.T("Báo cáo Tồn kho & Tiêu hao");
                    dt = ReportService.GetInventoryConsumptionReport(branchId, false, "", from, to);
                }

                dgvExpPreview.DataSource = dt;
                lblExpStatus.Text = L.F("Đang hiển thị xem trước {0} ({1} dòng dữ liệu).", reportName, dt.Rows.Count);
            }
            catch (Exception ex)
            {
                lblExpStatus.Text = L.T("Lỗi khi tải dữ liệu xem trước: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex);
            }
        }

        private void ExecutePrintPreview()
        {
            if (!UserSession.HasPermission(PermissionCodes.ReportExport) || !CanAccessSelectedExportReport()) return;
            try
            {
                int branchId = 0;
                if (cboExpBranch.SelectedValue is int bId) branchId = bId;

                DateTime from = dtpExpFrom.Value;
                DateTime to = dtpExpTo.Value;
                string period = $"{from:dd/MM/yyyy} - {to:dd/MM/yyyy}";
                string branchName = cboExpBranch.Text;

                DataTable dt;
                string title;
                var kpis = new Dictionary<string, string>();

                if (rdoExpRev.Checked)
                {
                    title = L.T("Báo Cáo Doanh Thu Bán Hàng");
                    dt = ReportService.GetRevenueReport(from, to, branchId, false);
                    var sum = ReportService.GetRevenueSummary(from, to, branchId);
                    kpis["Tổng Thực Thu"] = sum.TotalRevenue.ToString("N0", _vnCulture) + " đ";
                    kpis["Tổng Đơn Hàng"] = sum.TotalOrders.ToString("N0", _vnCulture) + L.T(" đơn");
                    kpis["Tổng Giảm Giá"] = sum.TotalDiscount.ToString("N0", _vnCulture) + " đ";
                    kpis["Giá Trị Đơn Trung Bình"] = sum.AverageOrderValue.ToString("N0", _vnCulture) + " đ";
                }
                else if (rdoExpBestSeller.Checked)
                {
                    title = L.T("Báo Cáo Sản Phẩm Bán Chạy (Best Seller)");
                    dt = ReportService.GetBestSellerReport(from, to, branchId, 0, 0, false);
                    decimal totalSold = 0;
                    foreach (DataRow r in dt.Rows) totalSold += Convert.ToDecimal(r["Số Lượng Đã Bán"]);
                    kpis["Tổng Sản Phẩm Bán Ra"] = totalSold.ToString("N0", _vnCulture);
                    if (dt.Rows.Count > 0)
                        kpis["Món Bán Chạy Nhất"] = dt.Rows[0]["Tên Sản Phẩm"].ToString() ?? "";
                }
                else
                {
                    title = L.T("Báo Cáo Tồn Kho & Tiêu Hao Nguyên Liệu");
                    dt = ReportService.GetInventoryConsumptionReport(branchId, false, "", from, to);
                    int lowCount = 0;
                    decimal totalConsumed = 0;
                    foreach (DataRow r in dt.Rows)
                    {
                        if (r["Trạng Thái Cảnh Báo"].ToString()!.Contains("Sắp Hết")) lowCount++;
                        totalConsumed += Convert.ToDecimal(r["Tiêu Hao Bán Hàng"]);
                    }
                    kpis["Tổng Mặt Hàng"] = dt.Rows.Count.ToString();
                    kpis["Cảnh Báo Sắp Hết"] = lowCount.ToString() + L.T(" mặt hàng");
                    kpis["Tổng Lượng Tiêu Hao"] = totalConsumed.ToString("N0", _vnCulture);
                }

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show(L.T("Không có dữ liệu trong khoảng thời gian đã chọn để in!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                ReportExportHelper.ShowPrintPreview(this, dt, title, period, branchName, kpis);
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi xem trước bản in: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ExecuteExportFile(Button? triggerButton = null)
        {
            try
            {
                int branchId = 0;
                if (cboExpBranch.SelectedValue is int bId) branchId = bId;

                DateTime from = dtpExpFrom.Value;
                DateTime to = dtpExpTo.Value;
                string period = $"{from:dd/MM/yyyy} - {to:dd/MM/yyyy}";
                string branchName = cboExpBranch.Text;

                DataTable dt;
                string title;
                var kpis = new Dictionary<string, string>();

                lblExpStatus.Text = L.T("Đang chuẩn bị dữ liệu báo cáo...");
                prgExport.Value = 10;

                if (rdoExpRev.Checked)
                {
                    title = L.T("Báo Cáo Doanh Thu Bán Hàng");
                    dt = ReportService.GetRevenueReport(from, to, branchId, false);
                    var sum = ReportService.GetRevenueSummary(from, to, branchId);
                    kpis["Tổng Thực Thu"] = sum.TotalRevenue.ToString("N0", _vnCulture) + " đ";
                    kpis["Tổng Đơn Hàng"] = sum.TotalOrders.ToString("N0", _vnCulture) + L.T(" đơn");
                    kpis["Tổng Giảm Giá"] = sum.TotalDiscount.ToString("N0", _vnCulture) + " đ";
                    kpis["Giá Trị Đơn Trung Bình"] = sum.AverageOrderValue.ToString("N0", _vnCulture) + " đ";
                }
                else if (rdoExpBestSeller.Checked)
                {
                    title = L.T("Báo Cáo Sản Phẩm Bán Chạy (Best Seller)");
                    dt = ReportService.GetBestSellerReport(from, to, branchId, 0, 0, false);
                    decimal totalSold = 0;
                    foreach (DataRow r in dt.Rows) totalSold += Convert.ToDecimal(r["Số Lượng Đã Bán"]);
                    kpis["Tổng Sản Phẩm Bán Ra"] = totalSold.ToString("N0", _vnCulture);
                    if (dt.Rows.Count > 0)
                        kpis["Món Bán Chạy Nhất"] = dt.Rows[0]["Tên Sản Phẩm"].ToString() ?? "";
                }
                else
                {
                    title = L.T("Báo Cáo Tồn Kho & Tiêu Hao Nguyên Liệu");
                    dt = ReportService.GetInventoryConsumptionReport(branchId, false, "", from, to);
                    int lowCount = 0;
                    decimal totalConsumed = 0;
                    foreach (DataRow r in dt.Rows)
                    {
                        if (r["Trạng Thái Cảnh Báo"].ToString()!.Contains("Sắp Hết")) lowCount++;
                        totalConsumed += Convert.ToDecimal(r["Tiêu Hao Bán Hàng"]);
                    }
                    kpis["Tổng Mặt Hàng"] = dt.Rows.Count.ToString();
                    kpis["Cảnh Báo Sắp Hết"] = lowCount.ToString() + L.T(" mặt hàng");
                    kpis["Tổng Lượng Tiêu Hao"] = totalConsumed.ToString("N0", _vnCulture);
                }

                if (dt.Rows.Count == 0)
                {
                    prgExport.Value = 0;
                    lblExpStatus.Text = L.T("Không có dữ liệu trong khoảng thời gian đã chọn.");
                    MessageBox.Show(L.T("Không có dữ liệu trong khoảng thời gian đã chọn để xuất file!"), L.T("Thông báo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                dgvExpPreview.DataSource = dt;

                if (triggerButton != null) triggerButton.Enabled = false;
                Cursor = Cursors.WaitCursor;

                var progress = new Progress<int>(p =>
                {
                    prgExport.Value = Math.Clamp(p, 0, 100);
                });

                var statusProgress = new Progress<string>(msg =>
                {
                    lblExpStatus.Text = msg;
                });

                if (rdoExpExcel.Checked)
                {
                    await ReportExportHelper.ExportToExcelAsync(
                        dt, title, period, branchName, kpis, progress, statusProgress,
                        savedPath => ReportExportHelper.PromptOpenFile(savedPath));
                }
                else if (rdoExpPdf.Checked)
                {
                    await ReportExportHelper.ExportToPdfAsync(
                        dt, title, period, branchName, kpis, progress, statusProgress,
                        savedPath => ReportExportHelper.PromptOpenFile(savedPath));
                }
                else if (rdoExpCsv.Checked)
                {
                    if (ReportExportHelper.ExportToCsv(dt, title, period, branchName, kpis, out string savedPath))
                    {
                        prgExport.Value = 100;
                        lblExpStatus.Text = L.T("Xuất file CSV thành công!");
                        ReportExportHelper.PromptOpenFile(savedPath);
                    }
                }
                else
                {
                    if (ReportExportHelper.ExportToHtml(dt, title, period, branchName, kpis, out string savedPath))
                    {
                        prgExport.Value = 100;
                        lblExpStatus.Text = L.T("Xuất file HTML thành công!");
                        ReportExportHelper.PromptOpenFile(savedPath);
                    }
                }
            }
            catch (Exception ex)
            {
                lblExpStatus.Text = L.T("Lỗi xuất file: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex);
                MessageBox.Show(L.T("Lỗi xuất file: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (triggerButton != null) triggerButton.Enabled = true;
                Cursor = Cursors.Default;
            }
        }

        #endregion

        #region --------------- 4.6 HELPER METHODS CHO REPORT ---------------

        private void LoadReportsTab()
        {
            try
            {
                // Nạp danh sách chi nhánh và danh mục vào các ComboBox
                DataTable dtBranches = ReportService.GetBranches();
                BindCombo(cboRptDashBranch, dtBranches.Copy(), "TenChiNhanh", "MaChiNhanh");
                BindCombo(cboRevBranch, dtBranches.Copy(), "TenChiNhanh", "MaChiNhanh");
                BindCombo(cboTopBranch, dtBranches.Copy(), "TenChiNhanh", "MaChiNhanh");
                BindCombo(cboInvBranch, dtBranches.Copy(), "TenChiNhanh", "MaChiNhanh");
                BindCombo(cboChartBranch, dtBranches.Copy(), "TenChiNhanh", "MaChiNhanh");
                BindCombo(cboExpBranch, dtBranches.Copy(), "TenChiNhanh", "MaChiNhanh");

                // Nếu MANAGER có chi nhánh cụ thể (> 0) thì mặc định chọn chi nhánh của mình
                if (!UserSession.IsAdmin && UserSession.MaChiNhanh > 0)
                {
                    cboRptDashBranch.SelectedValue = UserSession.MaChiNhanh;
                    cboRevBranch.SelectedValue = UserSession.MaChiNhanh;
                    cboTopBranch.SelectedValue = UserSession.MaChiNhanh;
                    cboInvBranch.SelectedValue = UserSession.MaChiNhanh;
                    cboChartBranch.SelectedValue = UserSession.MaChiNhanh;
                    cboExpBranch.SelectedValue = UserSession.MaChiNhanh;
                }

                DataTable dtCats = ReportService.GetCategories();
                BindCombo(cboTopCategory, dtCats, "TenDanhMuc", "MaDanhMuc");

                // Nạp view hiện tại
                SwitchReportSubTab(_currentReportSubIndex);
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi khởi tạo Báo Cáo & Thống Kê: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool CanAccessSelectedExportReport()
        {
            if (rdoExpRev.Checked) return UserSession.HasPermission(PermissionCodes.ReportRevenue);
            if (rdoExpBestSeller.Checked) return UserSession.HasPermission(PermissionCodes.ReportTopProduct);
            if (rdoExpInv.Checked) return UserSession.HasPermission(PermissionCodes.ReportStock);
            return false;
        }

        private static void BindCombo(ComboBox cbo, DataTable dt, string displayMember, string valueMember)
        {
            cbo.DataSource = dt;
            cbo.DisplayMember = displayMember;
            cbo.ValueMember = valueMember;
            if (cbo.Items.Count > 0) cbo.SelectedIndex = 0;
        }

        private static void CreateKpiCard(Panel parent, string title, out Label valLabel, Color bg, int x, int y, int w, int h)
        {
            var card = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = bg
            };

            var lblT = new Label
            {
                Text = title,
                Location = new Point(14, 10),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                AutoSize = true
            };

            valLabel = new Label
            {
                Text = "0",
                Location = new Point(14, 34),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                AutoSize = true
            };

            card.Controls.AddRange(new Control[] { lblT, valLabel });
            parent.Controls.Add(card);
        }

        private static Button CreateActionButton(string text, Color bg, Point loc, int width)
        {
            var btn = new Button
            {
                Text = text,
                Location = loc,
                Size = new Size(width, 32)
            };
            // Nút lọc/tra cứu là hành động chính; xuất file, lưu ảnh… là nút phụ.
            bool primary = bg.ToArgb() == Color.FromArgb(41, 128, 185).ToArgb();
            UI.AppTheme.StyleButton(btn, primary ? UI.AppTheme.ButtonKind.Primary : UI.AppTheme.ButtonKind.Secondary);
            btn.Font = UI.AppTheme.Caption;
            return btn;
        }

        private static DataGridView CreateStandardGrid()
        {
            var dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5F),
                RowHeadersWidth = 30,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize
            };
            UI.AppTheme.StyleGrid(dgv);
            UI.AppTheme.EmptyMessage(dgv, L.T("Không có dữ liệu trong khoảng thời gian đã chọn. Đổi bộ lọc rồi bấm \"Xem\"."));
            return dgv;
        }

        #endregion

        #endregion

        #region ======================== 6. MODULE QUẢN TRỊ ========================

        private AdministrationDashboardControl administration = null!;

        private void InitializeEmployeesTab()
        {
            tabEmployees.BackColor = UI.AppTheme.Background;
            tabEmployees.Controls.Clear();
            administration = new AdministrationDashboardControl { Dock = DockStyle.Fill };
            administration.UseExternalNavigation();
            tabEmployees.Controls.Add(administration);
        }

        private void LoadEmployeesTab()
        {
            administration.ApplyPermissionsAndLoad();
        }

        #endregion
    }
}
