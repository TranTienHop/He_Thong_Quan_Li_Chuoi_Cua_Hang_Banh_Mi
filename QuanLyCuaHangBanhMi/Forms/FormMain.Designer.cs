namespace QuanLyCuaHangBanhMi.Forms
{
    partial class FormMain
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel panelTop;
        private System.Windows.Forms.Panel panelSidebar;
        private System.Windows.Forms.Panel panelContent;
        private System.Windows.Forms.Button btnHamburger;
        private System.Windows.Forms.Label lblHeaderTitle;
        private System.Windows.Forms.Label lblUserInfo;
        private System.Windows.Forms.Button btnLogout;
        private System.Windows.Forms.Button btnNavPOS;
        private System.Windows.Forms.Button btnNavDashboard;
        private System.Windows.Forms.Button btnNavProducts;
        private System.Windows.Forms.Button btnNavCustomers;
        private System.Windows.Forms.Button btnNavPromos;
        private System.Windows.Forms.Button btnNavIngredients;
        private System.Windows.Forms.Button btnNavReports;
        private System.Windows.Forms.Button btnNavEmployees;
        private System.Windows.Forms.TabControl tabMain;
        private System.Windows.Forms.TabPage tabDashboard;
        private System.Windows.Forms.TabPage tabProducts;
        private System.Windows.Forms.TabPage tabCustomers;
        private System.Windows.Forms.TabPage tabPromos;
        private System.Windows.Forms.TabPage tabIngredients;
        private System.Windows.Forms.TabPage tabReports;
        private System.Windows.Forms.TabPage tabEmployees;
        private System.Windows.Forms.Panel panelSubmenuIngredients;
        private System.Windows.Forms.Button btnSubIngFormula;
        private System.Windows.Forms.Button btnSubIngImportExport;
        private System.Windows.Forms.Button btnSubIngTransfer;
        private System.Windows.Forms.Button btnSubIngStockTake;
        private System.Windows.Forms.Button btnSubIngLowStock;
        private System.Windows.Forms.Button btnSubIngSuppliers;
        private System.Windows.Forms.Button btnSubIngDevices;


        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.panelTop = new System.Windows.Forms.Panel();
            this.btnHamburger = new System.Windows.Forms.Button();
            this.lblHeaderTitle = new System.Windows.Forms.Label();
            this.lblUserInfo = new System.Windows.Forms.Label();
            this.btnLogout = new System.Windows.Forms.Button();
            this.panelSidebar = new System.Windows.Forms.Panel();
            this.btnNavPOS = new System.Windows.Forms.Button();
            this.btnNavDashboard = new System.Windows.Forms.Button();
            this.btnNavProducts = new System.Windows.Forms.Button();
            this.btnNavCustomers = new System.Windows.Forms.Button();
            this.btnNavPromos = new System.Windows.Forms.Button();
            this.btnNavIngredients = new System.Windows.Forms.Button();
            this.btnNavReports = new System.Windows.Forms.Button();
            this.btnNavEmployees = new System.Windows.Forms.Button();
            this.panelContent = new System.Windows.Forms.Panel();
            this.tabMain = new System.Windows.Forms.TabControl();
            this.tabDashboard = new System.Windows.Forms.TabPage();
            this.tabProducts = new System.Windows.Forms.TabPage();
            this.tabCustomers = new System.Windows.Forms.TabPage();
            this.tabPromos = new System.Windows.Forms.TabPage();
            this.tabIngredients = new System.Windows.Forms.TabPage();
            this.tabReports = new System.Windows.Forms.TabPage();
            this.tabEmployees = new System.Windows.Forms.TabPage();
            this.panelSubmenuIngredients = new System.Windows.Forms.Panel();
            this.btnSubIngFormula = new System.Windows.Forms.Button();
            this.btnSubIngImportExport = new System.Windows.Forms.Button();
            this.btnSubIngTransfer = new System.Windows.Forms.Button();
            this.btnSubIngStockTake = new System.Windows.Forms.Button();
            this.btnSubIngLowStock = new System.Windows.Forms.Button();
            this.btnSubIngSuppliers = new System.Windows.Forms.Button();
            this.btnSubIngDevices = new System.Windows.Forms.Button();



            // FormMain
            this.ClientSize = new System.Drawing.Size(1280, 760);
            this.MinimumSize = new System.Drawing.Size(1100, 700);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Hệ Thống Quản Lý & Bán Hàng Quán Bánh Mì";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.Controls.Add(this.panelContent);
            this.Controls.Add(this.panelSidebar);
            this.Controls.Add(this.panelTop);
            this.Load += new System.EventHandler(this.FormMain_Load);

            // panelTop
            this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Height = 65;
            this.panelTop.BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.Primary;
            this.panelTop.Controls.Add(this.lblHeaderTitle);
            this.panelTop.Controls.Add(this.lblUserInfo);
            this.panelTop.Controls.Add(this.btnLogout);
            this.panelTop.Controls.Add(this.btnHamburger);

            // btnHamburger
            this.btnHamburger.Text = "☰";
            this.btnHamburger.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            this.btnHamburger.ForeColor = System.Drawing.Color.White;
            this.btnHamburger.BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.PrimaryDark;
            this.btnHamburger.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnHamburger.FlatAppearance.BorderSize = 0;
            this.btnHamburger.FlatAppearance.MouseOverBackColor = QuanLyCuaHangBanhMi.UI.AppTheme.PrimaryDarker;
            this.btnHamburger.Location = new System.Drawing.Point(12, 14);
            this.btnHamburger.Size = new System.Drawing.Size(42, 38);
            this.btnHamburger.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnHamburger.TabStop = false;
            this.btnHamburger.Click += new System.EventHandler(this.btnHamburger_Click);

            // lblHeaderTitle — không icon trước tên tiệm
            this.lblHeaderTitle.Text = "TIỆM BÁNH MÌ NGON - QUẢN LÝ BÁN HÀNG";
            this.lblHeaderTitle.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Bold);
            this.lblHeaderTitle.ForeColor = System.Drawing.Color.White;
            this.lblHeaderTitle.Location = new System.Drawing.Point(66, 16);
            this.lblHeaderTitle.AutoSize = true;

            // lblUserInfo
            this.lblUserInfo.Text = "Xin chào: Admin (Quản lý)";
            this.lblUserInfo.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.lblUserInfo.ForeColor = QuanLyCuaHangBanhMi.UI.AppTheme.SidebarText;
            this.lblUserInfo.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblUserInfo.Location = new System.Drawing.Point(900, 22);
            this.lblUserInfo.AutoSize = true;

            // btnLogout
            this.btnLogout.Text = "Đăng xuất";
            this.btnLogout.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnLogout.BackColor = System.Drawing.Color.FromArgb(192, 57, 43);
            this.btnLogout.ForeColor = System.Drawing.Color.White;
            this.btnLogout.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLogout.FlatAppearance.BorderSize = 0;
            this.btnLogout.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnLogout.Location = new System.Drawing.Point(1170, 16);
            this.btnLogout.Size = new System.Drawing.Size(95, 34);
            this.btnLogout.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnLogout.Click += new System.EventHandler(this.btnLogout_Click);

            // panelSidebar — ẩn mặc định, mở bằng hamburger
            this.panelSidebar.Dock = System.Windows.Forms.DockStyle.Left;
            this.panelSidebar.Width = 220;
            this.panelSidebar.Visible = false;
            this.panelSidebar.BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar;
            this.panelSidebar.Controls.Add(this.btnNavEmployees);
            this.panelSidebar.Controls.Add(this.btnNavReports);
            this.panelSidebar.Controls.Add(this.btnNavIngredients);
            this.panelSidebar.Controls.Add(this.btnNavPromos);
            this.panelSidebar.Controls.Add(this.btnNavCustomers);
            this.panelSidebar.Controls.Add(this.btnNavProducts);
            this.panelSidebar.Controls.Add(this.btnNavDashboard);
            this.panelSidebar.Controls.Add(this.btnNavPOS);

            StyleNavButton(this.btnNavPOS, "🛒  BÁN HÀNG");
            StyleNavButton(this.btnNavDashboard, "🏠  Tổng Quan");
            StyleNavButton(this.btnNavProducts, "🥪  Thực Đơn (Món)");
            StyleNavButton(this.btnNavCustomers, "👤  Khách Hàng");
            StyleNavButton(this.btnNavPromos, "🎁  Chương Trình KM");
            StyleNavButton(this.btnNavIngredients, "🥬  Kho Nguyên Liệu");
            StyleNavButton(this.btnNavReports, "📊  Báo Cáo Doanh Thu");
            StyleNavButton(this.btnNavEmployees, "⚙  Quản Trị");

            // panelSubmenuIngredients - 7 lựa chọn kho
            this.panelSubmenuIngredients.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelSubmenuIngredients.Height = 294; // 7 mục x 42px
            this.panelSubmenuIngredients.Visible = false;
            this.panelSubmenuIngredients.BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.SidebarSubmenu;
            this.panelSubmenuIngredients.Controls.Add(this.btnSubIngDevices);
            this.panelSubmenuIngredients.Controls.Add(this.btnSubIngSuppliers);
            this.panelSubmenuIngredients.Controls.Add(this.btnSubIngLowStock);
            this.panelSubmenuIngredients.Controls.Add(this.btnSubIngStockTake);
            this.panelSubmenuIngredients.Controls.Add(this.btnSubIngTransfer);
            this.panelSubmenuIngredients.Controls.Add(this.btnSubIngImportExport);
            this.panelSubmenuIngredients.Controls.Add(this.btnSubIngFormula);

            StyleSubNavButton(this.btnSubIngFormula, "  🥣  Nguyên liệu - công thức");
            StyleSubNavButton(this.btnSubIngImportExport, "  📥  Nhập/xuất kho");
            StyleSubNavButton(this.btnSubIngTransfer, "  🔄  Điều chuyển kho");
            StyleSubNavButton(this.btnSubIngStockTake, "  📋  Kiểm kho");
            StyleSubNavButton(this.btnSubIngLowStock, "  ⚠️  Cảnh báo tồn thấp");
            StyleSubNavButton(this.btnSubIngSuppliers, "  🏢  Nhà cung cấp");
            StyleSubNavButton(this.btnSubIngDevices, "  ⚙️  Thiết bị");

            StyleNavButton(this.btnNavPOS, "🛒  BÁN HÀNG");
            StyleNavButton(this.btnNavDashboard, "🏠  Tổng Quan");
            StyleNavButton(this.btnNavProducts, "🥪  Thực Đơn (Món)");
            StyleNavButton(this.btnNavCustomers, "👤  Khách Hàng");
            StyleNavButton(this.btnNavPromos, "🎁  Chương Trình KM");
            StyleNavButton(this.btnNavIngredients, "🥬  Kho Nguyên Liệu  ▾");
            StyleNavButton(this.btnNavReports, "📊  Báo Cáo Doanh Thu");
            StyleNavButton(this.btnNavEmployees, "👥  Nhân Viên");

            // panelContent
            this.panelContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelContent.Controls.Add(this.tabMain);

            // tabMain
            this.tabMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabMain.Appearance = System.Windows.Forms.TabAppearance.FlatButtons;
            this.tabMain.ItemSize = new System.Drawing.Size(0, 1);
            this.tabMain.SizeMode = System.Windows.Forms.TabSizeMode.Fixed;
            this.tabMain.Controls.Add(this.tabDashboard);
            this.tabMain.Controls.Add(this.tabProducts);
            this.tabMain.Controls.Add(this.tabCustomers);
            this.tabMain.Controls.Add(this.tabPromos);
            this.tabMain.Controls.Add(this.tabIngredients);
            this.tabMain.Controls.Add(this.tabReports);
            this.tabMain.Controls.Add(this.tabEmployees);

            // Build individual tab contents
            this.InitializeDashboardTab();
            this.InitializeProductsTab();
            this.InitializeCustomersTab();
            this.InitializePromosTab();
            this.InitializeIngredientsTab();
            this.InitializeReportsTab();
            this.InitializeEmployeesTab();
        }

        private void StyleNavButton(System.Windows.Forms.Button btn, string text)
        {
            btn.Dock = System.Windows.Forms.DockStyle.Top;
            btn.Height = 55;
            btn.Text = text;
            btn.Font = new System.Drawing.Font("Segoe UI", 11F);
            btn.ForeColor = QuanLyCuaHangBanhMi.UI.AppTheme.SidebarText;
            btn.BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.Sidebar;
            btn.FlatAppearance.MouseOverBackColor = QuanLyCuaHangBanhMi.UI.AppTheme.SidebarHover;
            btn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            btn.Padding = new System.Windows.Forms.Padding(15, 0, 0, 0);
            btn.Cursor = System.Windows.Forms.Cursors.Hand;
            btn.Click += this.btnNav_Click;
        }

        private void StyleSubNavButton(System.Windows.Forms.Button btn, string text)
        {
            btn.Dock = System.Windows.Forms.DockStyle.Top;
            btn.Height = 42;
            btn.Text = text;
            btn.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            btn.ForeColor = QuanLyCuaHangBanhMi.UI.AppTheme.SidebarText;
            btn.BackColor = QuanLyCuaHangBanhMi.UI.AppTheme.SidebarSubmenu;
            btn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = QuanLyCuaHangBanhMi.UI.AppTheme.SidebarHover;
            btn.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            btn.Padding = new System.Windows.Forms.Padding(25, 0, 0, 0);
            btn.Cursor = System.Windows.Forms.Cursors.Hand;
            btn.Click += this.btnSubIng_Click;
        }
    }
}
