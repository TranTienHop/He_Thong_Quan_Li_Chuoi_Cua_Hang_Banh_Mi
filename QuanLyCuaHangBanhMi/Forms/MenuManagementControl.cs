using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using QuanLyCuaHangBanhMi.Services;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Data;
using QuanLyCuaHangBanhMi.Domain;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class MenuManagementControl : UserControl
    {
        private readonly CultureInfo _vnCulture = new CultureInfo("vi-VN");
        private readonly Color _menuMuted = Color.FromArgb(105, 119, 132);
        private readonly Color _menuOrange = QuanLyCuaHangBanhMi.UI.AppTheme.Primary;
        private static readonly Font _menuStatusFont = new("Segoe UI", 9F, FontStyle.Bold);
        private readonly System.Windows.Forms.Timer _menuSearchTimer = new() { Interval = 280 };
        private Action? _pendingMenuSearch;

        private int _selectedMenuCategoryId;
        private bool _selectedMenuCategoryActive;

        private int _selectedMenuProductId;

        private int _selectedMenuUnitId;

        private int _selectedMenuPriceProductId;
        private int _selectedMenuPriceBranchId;
        private bool _selectedMenuPriceAvailable;
        private bool _loadingMenuBranchOptions;

        public MenuManagementControl()
        {
            InitializeComponent();
            InitializeMenuPageDesign();
            InitializeMenuPages();
        }

        private void InitializeMenuPages()
        {
            components ??= new System.ComponentModel.Container();
            components.Add(_menuSearchTimer);
            _menuSearchTimer.Tick += (s, e) =>
            {
                _menuSearchTimer.Stop();
                _pendingMenuSearch?.Invoke();
            };

            btnMenuCategories.Click += (s, e) => SelectMenuSection(0);
            btnMenuProducts.Click += (s, e) => SelectMenuSection(1);
            btnMenuUnits.Click += (s, e) => SelectMenuSection(2);
            btnMenuPrices.Click += (s, e) => SelectMenuSection(3);
            tabMenuSections.SelectedIndexChanged += (s, e) => UpdateMenuNavigationStyle();

            InitializeMenuCategoriesPage();
            InitializeMenuProductsPage();
            InitializeMenuUnitsPage();
            InitializeMenuPricesPage();
            InitializeMenuRecipesPage();
            ConfigureResponsiveSplit(splitMenuCategories);
            ConfigureResponsiveSplit(splitMenuProducts);
            ConfigureResponsiveSplit(splitMenuUnits);
            ConfigureResponsiveSplit(splitMenuPrices);
            UpdateMenuNavigationStyle();
            KhoiTaoKiemTraNhap();
        }

        // ---------- Kiểm tra ô nhập bằng ErrorProvider (lỗi hiện cạnh ô, service vẫn kiểm tra lại) ----------
        private QuanLyCuaHangBanhMi.UI.BoKiemTraNhap _ktDanhMuc = null!, _ktSanPham = null!, _ktDonVi = null!, _ktGia = null!;

        private void KhoiTaoKiemTraNhap()
        {
            _ktDanhMuc = new QuanLyCuaHangBanhMi.UI.BoKiemTraNhap()
                .Them(txtMenuCategoryName, () => KiemTraDuLieu.BatBuoc(txtMenuCategoryName.Text, L.T("tên danh mục"), 100));
            _ktSanPham = new QuanLyCuaHangBanhMi.UI.BoKiemTraNhap()
                .Them(txtMenuProductName, () => KiemTraDuLieu.BatBuoc(txtMenuProductName.Text, L.T("tên sản phẩm"), 200))
                .Them(txtMenuProductSku, () => string.IsNullOrWhiteSpace(txtMenuProductSku.Text)
                    ? null : KiemTraDuLieu.Ma(txtMenuProductSku.Text, L.T("mã SKU"), 2, 50))
                .Them(cboMenuProductCategory, () => ReadBoundComboInteger(cboMenuProductCategory, "Ma", 0) > 0 ? null : L.T("Chọn danh mục."))
                .Them(cboMenuProductUnit, () => ReadBoundComboInteger(cboMenuProductUnit, "Ma", 0) > 0 ? null : L.T("Chọn đơn vị bán."))
                .Them(cboMenuProductType, () => string.IsNullOrEmpty(ReadBoundComboText(cboMenuProductType, "Ma")) ? L.T("Chọn loại sản phẩm.") : null);
            _ktDonVi = new QuanLyCuaHangBanhMi.UI.BoKiemTraNhap()
                .Them(txtMenuUnitName, () => KiemTraDuLieu.BatBuoc(txtMenuUnitName.Text, L.T("tên đơn vị"), 50))
                .Them(cboMenuUnitType, () => cboMenuUnitType.SelectedItem == null ? L.T("Chọn loại đơn vị: khối lượng, thể tích hoặc đếm.") : null);
            _ktGia = new QuanLyCuaHangBanhMi.UI.BoKiemTraNhap()
                .Them(cboMenuPriceProduct, () => ReadBoundComboInteger(cboMenuPriceProduct, "Ma", 0) > 0 ? null : L.T("Chọn sản phẩm cần thiết lập giá."))
                .Them(cboMenuPriceBranch, () => !UserSession.IsAdmin || ReadBoundComboInteger(cboMenuPriceBranch, "Ma", -1) > 0
                    ? null : L.T("Chọn một chi nhánh cụ thể để thêm giá."));
            Disposed += (_, _) => { _ktDanhMuc.Dispose(); _ktSanPham.Dispose(); _ktDonVi.Dispose(); _ktGia.Dispose(); };
        }

        private static void ConfigureResponsiveSplit(SplitContainer split)
        {
            split.SizeChanged += (s, e) =>
            {
                int maximum = split.ClientSize.Width - split.Panel2MinSize - split.SplitterWidth;
                if (maximum < split.Panel1MinSize) return;
                int target = Math.Clamp((int)(split.ClientSize.Width * 0.61), split.Panel1MinSize, maximum);
                if (split.SplitterDistance != target)
                    split.SplitterDistance = target;
            };
        }

        /// <summary>Mở mục Danh mục / Sản phẩm / Đơn vị tính / Giá theo chi nhánh / Công thức (0…4) từ sidebar con.</summary>
        public void ShowSection(int index) => SelectMenuSection(index);

        /// <summary>Ẩn hàng nút 01–04 khi sidebar con đã đảm nhận việc chọn mục.</summary>
        public void HideSectionButtons()
        {
            tlpMenuNavigation.Visible = false;
            tlpMenuRoot.RowStyles[1].Height = 0; // không chừa khoảng trống ở chỗ hàng nút cũ
        }

        private void SelectMenuSection(int index)
        {
            string permission = index switch
            {
                0 => PermissionCodes.MenuCategory,
                1 => PermissionCodes.MenuProduct,
                2 => PermissionCodes.MenuUnit,
                3 => PermissionCodes.MenuPrice,
                4 => PermissionCodes.MenuProduct,
                _ => string.Empty
            };
            if (!UserSession.HasPermission(permission))
                return;

            tabMenuSections.SelectedIndex = index;
            if (index == 4) _trangCongThuc.MoTrang();
            UpdateMenuNavigationStyle();
        }

        private void ApplyMenuPermissions()
        {
            var sections = new (Button Button, Panel Editor, string Permission, int Index)[]
            {
                (btnMenuCategories, pnlMenuCategoryEditor, PermissionCodes.MenuCategory, 0),
                (btnMenuProducts, pnlMenuProductEditor, PermissionCodes.MenuProduct, 1),
                (btnMenuUnits, pnlMenuUnitEditor, PermissionCodes.MenuUnit, 2),
                (btnMenuPrices, pnlMenuPriceEditor, PermissionCodes.MenuPrice, 3)
            };

            foreach (var section in sections)
            {
                bool allowed = UserSession.HasPermission(section.Permission);
                section.Button.Visible = allowed;
                section.Editor.Enabled = allowed;
            }

            var firstAllowed = sections.FirstOrDefault(s => UserSession.HasPermission(s.Permission));
            if (firstAllowed.Button != null)
                SelectMenuSection(firstAllowed.Index);
        }

        private static bool DemandMenuPermission(string permission)
        {
            if (UserSession.HasPermission(permission))
                return true;

            MessageBox.Show(L.T("Tài khoản không có quyền thực hiện thao tác này."), L.T("Không đủ quyền"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void UpdateMenuNavigationStyle()
        {
            if (tabMenuSections == null) return;
            var buttons = new[] { btnMenuCategories, btnMenuProducts, btnMenuUnits, btnMenuPrices };
            for (int i = 0; i < buttons.Length; i++)
            {
                bool selected = i == tabMenuSections.SelectedIndex;
                buttons[i].BackColor = selected ? _menuOrange : Color.White;
                buttons[i].ForeColor = selected ? Color.White : _menuMuted;
                buttons[i].FlatAppearance.BorderColor = selected ? _menuOrange : Color.FromArgb(224, 231, 236);
            }
        }

        private void ConfigureMenuGrid(DataGridView grid)
        {
            grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].Name != "TrangThai" || e.Value == null) return;
                bool isInactive = Convert.ToString(e.Value, CultureInfo.CurrentCulture)?.Contains("ngừng", StringComparison.OrdinalIgnoreCase) == true
                    || Convert.ToString(e.Value, CultureInfo.CurrentCulture)?.Contains("tạm", StringComparison.OrdinalIgnoreCase) == true;
                e.CellStyle.ForeColor = isInactive ? Color.FromArgb(166, 69, 63) : Color.FromArgb(42, 125, 88);
                e.CellStyle.Font = _menuStatusFont;
            };
        }

        private static void AddMenuTextColumn(DataGridView grid, string property, string title, float fillWeight = 100)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = property,
                DataPropertyName = property,
                HeaderText = title,
                FillWeight = fillWeight,
                SortMode = DataGridViewColumnSortMode.Automatic
            });
        }

        private static void AddMenuCheckColumn(DataGridView grid, string property, string title, float fillWeight = 28)
        {
            grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = property,
                DataPropertyName = property,
                HeaderText = title,
                FillWeight = fillWeight,
                MinimumWidth = 72,
                SortMode = DataGridViewColumnSortMode.Automatic
            });
        }

        private static void AddMenuStatusColumn(DataGridView grid, float fillWeight = 32)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "TrangThai",
                DataPropertyName = "TrangThai",
                HeaderText = L.T("Trạng thái"),
                FillWeight = fillWeight,
                MinimumWidth = 90,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.Automatic
            });
        }

        private static void SetMenuGridDataSource(DataGridView grid, object data)
        {
            grid.DataSource = data;
            grid.ClearSelection();
            if (grid.Rows.Count > 0)
                grid.CurrentCell = null;
        }

        private void ScheduleMenuSearch(Action load, Action clearSelection)
        {
            clearSelection();
            _pendingMenuSearch = load;
            _menuSearchTimer.Stop();
            _menuSearchTimer.Start();
        }

        private void InitializeMenuCategoriesPage()
        {
            ConfigureMenuGrid(dgvMenuCategories);
            dgvMenuCategories.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaDanhMuc", DataPropertyName = "MaDanhMuc", Visible = false });
            dgvMenuCategories.Columns.Add(new DataGridViewTextBoxColumn { Name = "DangHoatDong", DataPropertyName = "DangHoatDong", Visible = false });
            AddMenuTextColumn(dgvMenuCategories, "TenDanhMuc", L.T("Tên danh mục"), 72);
            AddMenuTextColumn(dgvMenuCategories, "TenNhomMon", L.T("Nhóm món"), 36);
            // Nhóm món quyết định món trong danh mục là bánh mì mặn / ngọt hay đồ uống trên màn hình bán hàng.
            cboMenuCategoryGroup.DisplayMember = "Ten";
            cboMenuCategoryGroup.ValueMember = "Nhom";
            cboMenuCategoryGroup.DataSource = Enum.GetValues<NhomMon>()
                .Select(n => new { Nhom = n, Ten = SanPhamBanHangFactory.TenNhomMon(n) }).ToList();
            AddMenuStatusColumn(dgvMenuCategories, 28);

            txtMenuCategorySearch.MaxLength = 100;
            txtMenuCategorySearch.TextChanged += (s, e) => ScheduleMenuSearch(LoadMenuCategoryPage, () => ResetMenuCategoryForm(false));
            dgvMenuCategories.CellClick += (s, e) => { if (e.RowIndex >= 0) BindMenuCategory(); };
            btnMenuCategoryAdd.Click += (s, e) => SaveMenuCategory(true);
            btnMenuCategoryUpdate.Click += (s, e) => SaveMenuCategory(false);
            btnMenuCategoryToggle.Click += (s, e) => ToggleMenuCategory();
            btnMenuCategoryReset.Click += (s, e) => ResetMenuCategoryForm();
        }
        private void InitializeMenuProductsPage()
        {
            ConfigureMenuGrid(dgvMenuProducts);
            dgvMenuProducts.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaSanPham", DataPropertyName = "MaSanPham", Visible = false });
            dgvMenuProducts.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaDanhMuc", DataPropertyName = "MaDanhMuc", Visible = false });
            dgvMenuProducts.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaDonViBan", DataPropertyName = "MaDonViBan", Visible = false });
            dgvMenuProducts.Columns.Add(new DataGridViewTextBoxColumn { Name = "BatBuocCongThuc", DataPropertyName = "BatBuocCongThuc", Visible = false });
            dgvMenuProducts.Columns.Add(new DataGridViewTextBoxColumn { Name = "DangHoatDong", DataPropertyName = "DangHoatDong", Visible = false });
            dgvMenuProducts.Columns.Add(new DataGridViewTextBoxColumn { Name = "LoaiSanPham", DataPropertyName = "LoaiSanPham", Visible = false });
            AddMenuTextColumn(dgvMenuProducts, "MaSKU", "SKU", 28);
            AddMenuTextColumn(dgvMenuProducts, "TenSanPham", L.T("Tên món"), 78);
            AddMenuTextColumn(dgvMenuProducts, "TenDanhMuc", L.T("Danh mục"), 55);
            AddMenuTextColumn(dgvMenuProducts, "TenDonVi", "ĐVT", 22);
            AddMenuTextColumn(dgvMenuProducts, "LoaiHienThi", L.T("Loại"), 38);
            AddMenuTextColumn(dgvMenuProducts, "CongThucHienThi", L.T("Công thức"), 42);
            AddMenuStatusColumn(dgvMenuProducts, 48);

            txtMenuProductSearch.MaxLength = 200;
            txtMenuProductSearch.TextChanged += (s, e) => ScheduleMenuSearch(LoadMenuProductPage, () => ResetMenuProductForm(false));
            dgvMenuProducts.CellClick += (s, e) => { if (e.RowIndex >= 0) BindMenuProduct(); };
            cboMenuProductType.SelectedValueChanged += (s, e) => UpdateMenuRecipeControl();
            btnMenuProductAdd.Click += (s, e) => SaveMenuProduct(true);
            btnMenuProductUpdate.Click += (s, e) => SaveMenuProduct(false);
            btnMenuProductDeactivate.Click += (s, e) => DeactivateMenuProduct();
            btnMenuProductReset.Click += (s, e) => ResetMenuProductForm();
        }
        private void InitializeMenuUnitsPage()
        {
            ConfigureMenuGrid(dgvMenuUnits);
            dgvMenuUnits.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaDonVi", DataPropertyName = "MaDonVi", Visible = false });
            dgvMenuUnits.Columns.Add(new DataGridViewTextBoxColumn { Name = "LoaiDonVi", DataPropertyName = "LoaiDonVi", Visible = false });
            AddMenuTextColumn(dgvMenuUnits, "TenDonVi", L.T("Tên đơn vị"), 70);
            AddMenuTextColumn(dgvMenuUnits, "LoaiDonViHienThi", L.T("Nhóm đơn vị"), 45);
            AddMenuTextColumn(dgvMenuUnits, "SoSanPham", L.T("Sản phẩm dùng"), 35);
            AddMenuTextColumn(dgvMenuUnits, "SoNguyenLieu", L.T("Nguyên liệu dùng"), 40);

            txtMenuUnitSearch.MaxLength = 50;
            cboMenuUnitType.Items.AddRange(new object[] { "KhoiLuong", "TheTich", "Dem" });
            dgvMenuUnits.CellClick += (s, e) => { if (e.RowIndex >= 0) BindMenuUnit(); };
            txtMenuUnitSearch.TextChanged += (s, e) => ScheduleMenuSearch(LoadMenuUnitPage, () => ResetMenuUnitForm(false));
            btnMenuUnitAdd.Click += (s, e) => SaveMenuUnit(true);
            btnMenuUnitUpdate.Click += (s, e) => SaveMenuUnit(false);
            btnMenuUnitDelete.Click += (s, e) => DeleteMenuUnit();
            btnMenuUnitReset.Click += (s, e) => ResetMenuUnitForm();
        }
        private void InitializeMenuPricesPage()
        {
            ConfigureMenuGrid(dgvMenuPrices);
            dgvMenuPrices.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaChiNhanh", DataPropertyName = "MaChiNhanh", Visible = false });
            dgvMenuPrices.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaSanPham", DataPropertyName = "MaSanPham", Visible = false });
            dgvMenuPrices.Columns.Add(new DataGridViewCheckBoxColumn { Name = "ConBan", DataPropertyName = "ConBan", Visible = false });
            AddMenuTextColumn(dgvMenuPrices, "MaCodeChiNhanh", L.T("Mã CN"), 25);
            AddMenuTextColumn(dgvMenuPrices, "TenChiNhanh", L.T("Chi nhánh"), 48);
            AddMenuTextColumn(dgvMenuPrices, "MaSKU", "SKU", 27);
            AddMenuTextColumn(dgvMenuPrices, "TenSanPham", L.T("Tên món"), 80);
            AddMenuTextColumn(dgvMenuPrices, "TenDonVi", "ĐVT", 20);
            AddMenuTextColumn(dgvMenuPrices, "GiaBan", L.T("Giá bán"), 42);
            dgvMenuPrices.Columns["GiaBan"]!.DefaultCellStyle = new DataGridViewCellStyle
            {
                Format = L.T("#,##0 'đ'"),
                FormatProvider = _vnCulture,
                Alignment = DataGridViewContentAlignment.MiddleRight,
                Padding = new Padding(4, 0, 8, 0)
            };
            AddMenuStatusColumn(dgvMenuPrices, 29);

            cboMenuPriceBranch.SelectedValueChanged += (s, e) =>
            {
                if (!_loadingMenuBranchOptions)
                {
                    ResetMenuPriceForm();
                    LoadMenuPricePage();
                }
                UpdateMenuPriceEditorState();
            };
            txtMenuPriceSearch.TextChanged += (s, e) => ScheduleMenuSearch(LoadMenuPricePage, ResetMenuPriceForm);
            dgvMenuPrices.CellClick += (s, e) => { if (e.RowIndex >= 0) BindMenuPrice(); };
            btnMenuPriceAdd.Click += (s, e) => SaveMenuPrice(updateSelected: false);
            btnMenuPriceUpdate.Click += (s, e) => SaveMenuPrice(updateSelected: true);
            btnMenuPriceToggle.Click += (s, e) => ToggleMenuPriceAvailability();
            btnMenuPriceReset.Click += (s, e) => ResetMenuPriceForm();
        }

        // ---------- Trang Công thức: chỉ mở từ sidebar con, không có nút 01–04 tương ứng ----------
        private TrangCongThucControl _trangCongThuc = null!;

        private void InitializeMenuRecipesPage()
        {
            _trangCongThuc = new TrangCongThucControl(_menu) { Dock = DockStyle.Fill };
            var page = new TabPage("Công thức")
            {
                Name = "tabMenuRecipes", BackColor = tabMenuProducts.BackColor, Padding = tabMenuProducts.Padding
            };
            page.Controls.Add(_trangCongThuc);
            tabMenuSections.TabPages.Add(page);
        }

        public void LoadMenuData()
        {
            ApplyMenuPermissions();

            if (UserSession.HasPermission(PermissionCodes.MenuCategory))
                LoadMenuCategoryPage();
            if (UserSession.HasPermission(PermissionCodes.MenuUnit))
                LoadMenuUnitPage();
            if (UserSession.HasPermission(PermissionCodes.MenuProduct))
            {
                LoadMenuProductLookups();
                LoadMenuProductPage();
            }
            if (UserSession.HasPermission(PermissionCodes.MenuPrice))
            {
                LoadMenuBranchOptions();
                LoadMenuPriceProductLookup();
                LoadMenuPricePage();
                UpdateMenuPriceEditorState();
                UpdateMenuBranchBadge();
            }
        }

        // ======================== DỮ LIỆU: GỌI MenuService (EF Core, bất đồng bộ) ========================
        // Giao diện không còn viết SQL: mọi truy vấn / lưu đi qua MenuService → IMenuRepository → EF Core.

        private readonly MenuService _menu = MenuService.TaoMacDinh();

        private async void LoadMenuBranchOptions()
        {
            try
            {
                List<LuaChon> options = await _menu.ChiNhanhLuaChonAsync();
                _loadingMenuBranchOptions = true;
                cboMenuPriceBranch.DisplayMember = nameof(LuaChon.TenHienThi);
                cboMenuPriceBranch.ValueMember = nameof(LuaChon.Ma);
                cboMenuPriceBranch.DataSource = options;
                cboMenuPriceBranch.SelectedValue = UserSession.IsAdmin ? -1 : UserSession.MaChiNhanh;
                cboMenuPriceBranch.Enabled = UserSession.IsAdmin;
                _loadingMenuBranchOptions = false;
                LoadMenuPricePage();
            }
            catch (Exception ex)
            {
                _loadingMenuBranchOptions = false;
                MessageBox.Show(L.T("Lỗi tải danh sách chi nhánh: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateMenuBranchBadge()
        {
            if (lblMenuBranchBadge == null) return;
            if (UserSession.IsAdmin)
                lblMenuBranchBadge.Text = L.T("QUẢN TRỊ TOÀN HỆ THỐNG");
            else if (cboMenuPriceBranch.SelectedItem is LuaChon branch)
                lblMenuBranchBadge.Text = L.F("CHI NHÁNH {0}", branch.TenHienThi);
            else
                lblMenuBranchBadge.Text = L.T("CHI NHÁNH CỦA TÀI KHOẢN");
        }

        private async void LoadMenuCategoryPage()
        {
            try
            {
                SetMenuGridDataSource(dgvMenuCategories, await _menu.DanhMucAsync(txtMenuCategorySearch.Text));
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải danh mục món: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void LoadMenuUnitPage()
        {
            try
            {
                SetMenuGridDataSource(dgvMenuUnits, await _menu.DonViAsync(txtMenuUnitSearch.Text));
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải đơn vị tính: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static (string Ma, string Ten)[] LoaiSanPham => new (string Ma, string Ten)[]
        {
            ("ThanhPham", L.T("Thành phẩm")), ("KhongTruKho", L.T("Không trừ kho")), ("Combo", "Combo")
        };

        private async void LoadMenuProductLookups()
        {
            try
            {
                cboMenuProductCategory.DisplayMember = nameof(LuaChon.TenHienThi);
                cboMenuProductCategory.ValueMember = nameof(LuaChon.Ma);
                cboMenuProductCategory.DataSource = await _menu.DanhMucLuaChonAsync();

                cboMenuProductUnit.DisplayMember = nameof(LuaChon.TenHienThi);
                cboMenuProductUnit.ValueMember = nameof(LuaChon.Ma);
                cboMenuProductUnit.DataSource = await _menu.DonViLuaChonAsync();

                if (cboMenuProductType.DataSource == null)
                {
                    cboMenuProductType.DisplayMember = "Ten";
                    cboMenuProductType.ValueMember = "Ma";
                    cboMenuProductType.DataSource = LoaiSanPham.Select(l => new { l.Ma, l.Ten }).ToList();
                }
                UpdateMenuRecipeControl();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải danh mục hoặc đơn vị cho sản phẩm: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void LoadMenuProductPage()
        {
            try
            {
                SetMenuGridDataSource(dgvMenuProducts, await _menu.SanPhamAsync(txtMenuProductSearch.Text));
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải danh sách sản phẩm: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void LoadMenuPriceProductLookup()
        {
            try
            {
                cboMenuPriceProduct.DisplayMember = nameof(LuaChon.TenHienThi);
                cboMenuPriceProduct.ValueMember = nameof(LuaChon.Ma);
                cboMenuPriceProduct.DataSource = await _menu.SanPhamLuaChonAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải sản phẩm để thiết lập giá: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void LoadMenuPricePage() => await LoadMenuPricePageAsync();

        private async Task LoadMenuPricePageAsync()
        {
            try
            {
                int selectedBranchId = ReadBoundComboInteger(cboMenuPriceBranch, "Ma", int.MinValue);
                if (selectedBranchId == int.MinValue) return;
                SetMenuGridDataSource(dgvMenuPrices, await _menu.GiaChiNhanhAsync(selectedBranchId, txtMenuPriceSearch.Text));
                UpdateMenuPriceEditorState();
                UpdateMenuBranchBadge();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi tải bảng giá chi nhánh: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateMenuPriceEditorState()
        {
            if (numMenuPrice == null || cboMenuPriceBranch == null) return;
            int branchId = ReadBoundComboInteger(cboMenuPriceBranch, "Ma", int.MinValue);
            bool branchSelected = branchId != int.MinValue;
            bool canEdit = branchSelected && branchId > 0;
            cboMenuPriceProduct.Enabled = canEdit && _selectedMenuPriceProductId == 0;
            numMenuPrice.Enabled = canEdit;
            chkMenuPriceAvailable.Enabled = canEdit;
        }

        private static int ReadBoundComboInteger(ComboBox combo, string valueColumn, int fallback)
        {
            object? value = ReadBoundComboValue(combo, valueColumn);
            return int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out int result)
                ? result
                : fallback;
        }

        private static string ReadBoundComboText(ComboBox combo, string valueColumn, string fallback = "")
        {
            object? value = ReadBoundComboValue(combo, valueColumn);
            return value == null || value == DBNull.Value
                ? fallback
                : Convert.ToString(value, CultureInfo.InvariantCulture) ?? fallback;
        }

        private static object? ReadBoundComboValue(ComboBox combo, string valueColumn)
        {
            object? value = combo.SelectedValue;
            if (value is DataRowView selectedValueRow)
                value = selectedValueRow.Row.Table.Columns.Contains(valueColumn)
                    ? selectedValueRow[valueColumn]
                    : null;
            return value;
        }

        private void BindMenuCategory()
        {
            if (dgvMenuCategories.CurrentRow == null || dgvMenuCategories.CurrentRow.Index < 0) return;
            var row = dgvMenuCategories.CurrentRow;
            _selectedMenuCategoryId = Convert.ToInt32(row.Cells["MaDanhMuc"].Value);
            _selectedMenuCategoryActive = Convert.ToBoolean(row.Cells["DangHoatDong"].Value);
            txtMenuCategoryName.Text = Convert.ToString(row.Cells["TenDanhMuc"].Value) ?? string.Empty;
            if (row.DataBoundItem is DanhMucDong dm) cboMenuCategoryGroup.SelectedValue = dm.NhomMon;
            chkMenuCategoryActive.Checked = Convert.ToBoolean(row.Cells["DangHoatDong"].Value);
        }

        private void ResetMenuCategoryForm(bool focus = true)
        {
            _selectedMenuCategoryId = 0;
            _selectedMenuCategoryActive = false;
            txtMenuCategoryName.Clear();
            cboMenuCategoryGroup.SelectedValue = NhomMon.BanhMiMan;
            chkMenuCategoryActive.Checked = true;
            if (focus) txtMenuCategoryName.Focus();
        }

        private async void SaveMenuCategory(bool isNew)
        {
            if (!DemandMenuPermission(PermissionCodes.MenuCategory)) return;
            if (!isNew && _selectedMenuCategoryId == 0)
            {
                MessageBox.Show(L.T("Hãy chọn danh mục cần cập nhật trong danh sách."), L.T("Chưa chọn danh mục"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!_ktDanhMuc.HopLe()) return;
            try
            {
                await _menu.LuuDanhMucAsync(isNew ? 0 : _selectedMenuCategoryId, txtMenuCategoryName.Text,
                    (NhomMon)cboMenuCategoryGroup.SelectedValue!, chkMenuCategoryActive.Checked);
                MessageBox.Show(isNew ? L.T("Đã thêm danh mục món.") : L.T("Đã cập nhật danh mục món."), L.T("Thành công"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadMenuCategoryPage();
                LoadMenuProductLookups();
                ResetMenuCategoryForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Không lưu được danh mục món: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Chưa lưu"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtMenuCategoryName.Focus();
            }
        }

        private async void ToggleMenuCategory()
        {
            if (!DemandMenuPermission(PermissionCodes.MenuCategory)) return;
            if (_selectedMenuCategoryId == 0)
            {
                MessageBox.Show(L.T("Hãy chọn danh mục cần thay đổi trạng thái."), L.T("Chưa chọn danh mục"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                await _menu.DoiTrangThaiDanhMucAsync(_selectedMenuCategoryId, _selectedMenuCategoryActive);
                LoadMenuCategoryPage();
                LoadMenuProductLookups();
                ResetMenuCategoryForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi thay đổi trạng thái danh mục: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindMenuProduct()
        {
            if (dgvMenuProducts.CurrentRow == null || dgvMenuProducts.CurrentRow.Index < 0) return;
            var row = dgvMenuProducts.CurrentRow;
            _selectedMenuProductId = Convert.ToInt32(row.Cells["MaSanPham"].Value);
            txtMenuProductSku.Text = Convert.ToString(row.Cells["MaSKU"].Value) ?? string.Empty;
            txtMenuProductName.Text = Convert.ToString(row.Cells["TenSanPham"].Value) ?? string.Empty;
            cboMenuProductCategory.SelectedValue = Convert.ToInt32(row.Cells["MaDanhMuc"].Value);
            cboMenuProductUnit.SelectedValue = Convert.ToInt32(row.Cells["MaDonViBan"].Value);
            cboMenuProductType.SelectedValue = Convert.ToString(row.Cells["LoaiSanPham"].Value) ?? "ThanhPham";
            chkMenuProductRecipe.Checked = Convert.ToBoolean(row.Cells["BatBuocCongThuc"].Value);
            chkMenuProductActive.Checked = Convert.ToBoolean(row.Cells["DangHoatDong"].Value);
            UpdateMenuRecipeControl();
        }

        private void UpdateMenuRecipeControl()
        {
            if (chkMenuProductRecipe == null || cboMenuProductType == null) return;
            bool isCombo = string.Equals(ReadBoundComboText(cboMenuProductType, "Ma"), "Combo", StringComparison.Ordinal);
            if (isCombo) chkMenuProductRecipe.Checked = false;
            chkMenuProductRecipe.Enabled = !isCombo;
        }

        private void ResetMenuProductForm(bool focus = true)
        {
            _selectedMenuProductId = 0;
            txtMenuProductSku.Clear();
            txtMenuProductName.Clear();
            if (cboMenuProductCategory.Items.Count > 0) cboMenuProductCategory.SelectedIndex = 0;
            if (cboMenuProductUnit.Items.Count > 0) cboMenuProductUnit.SelectedIndex = 0;
            cboMenuProductType.SelectedValue = "ThanhPham";
            chkMenuProductRecipe.Checked = true;
            chkMenuProductActive.Checked = true;
            UpdateMenuRecipeControl();
            if (focus) txtMenuProductName.Focus();
        }

        private async void SaveMenuProduct(bool isNew)
        {
            if (!DemandMenuPermission(PermissionCodes.MenuProduct)) return;
            if (!isNew && _selectedMenuProductId == 0)
            {
                MessageBox.Show(L.T("Hãy chọn sản phẩm cần cập nhật trong danh sách."), L.T("Chưa chọn sản phẩm"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!_ktSanPham.HopLe()) return;
            var sanPham = new SanPhamLuu(
                isNew ? 0 : _selectedMenuProductId,
                ReadBoundComboInteger(cboMenuProductCategory, "Ma", 0),
                ReadBoundComboInteger(cboMenuProductUnit, "Ma", 0),
                txtMenuProductName.Text,
                txtMenuProductSku.Text,
                ReadBoundComboText(cboMenuProductType, "Ma"),
                chkMenuProductRecipe.Checked,
                chkMenuProductActive.Checked);
            try
            {
                await _menu.LuuSanPhamAsync(sanPham);
                string daThem = L.T("Đã thêm sản phẩm vào thực đơn.")
                    + (sanPham.LoaiSanPham == "ThanhPham" ? "\n" + L.T("Vào Thực đơn → Công thức để khai báo nguyên liệu, có công thức thì bán món này mới trừ kho.") : "");
                MessageBox.Show(isNew ? daThem : L.T("Đã cập nhật sản phẩm."), L.T("Thành công"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadMenuProductPage();
                LoadMenuPriceProductLookup();
                ResetMenuProductForm();
            }
            catch (Exception ex)
            {
                string loi = QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex);
                if (loi.Contains("SKU", StringComparison.OrdinalIgnoreCase)) _ktSanPham.BaoLoi(txtMenuProductSku, loi);
                MessageBox.Show(L.T("Không lưu được sản phẩm: ") + loi, L.T("Chưa lưu"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void DeactivateMenuProduct()
        {
            if (!DemandMenuPermission(PermissionCodes.MenuProduct)) return;
            if (_selectedMenuProductId == 0)
            {
                MessageBox.Show(L.T("Hãy chọn sản phẩm cần ngừng kinh doanh."), L.T("Chưa chọn sản phẩm"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(FindForm(), L.T("Ngừng kinh doanh sản phẩm này trên toàn hệ thống? Dữ liệu giá và hóa đơn cũ vẫn được giữ."), L.T("Ngừng kinh doanh"), destructive: true))
                return;
            try
            {
                await _menu.NgungKinhDoanhAsync(_selectedMenuProductId);
                LoadMenuProductPage();
                LoadMenuPriceProductLookup();
                ResetMenuProductForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Lỗi ngừng kinh doanh sản phẩm: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Lỗi"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindMenuUnit()
        {
            if (dgvMenuUnits.CurrentRow == null || dgvMenuUnits.CurrentRow.Index < 0) return;
            var row = dgvMenuUnits.CurrentRow;
            _selectedMenuUnitId = Convert.ToInt32(row.Cells["MaDonVi"].Value);
            txtMenuUnitName.Text = Convert.ToString(row.Cells["TenDonVi"].Value) ?? string.Empty;
            cboMenuUnitType.SelectedItem = Convert.ToString(row.Cells["LoaiDonVi"].Value);
        }

        private void ResetMenuUnitForm(bool focus = true)
        {
            _selectedMenuUnitId = 0;
            txtMenuUnitName.Clear();
            if (cboMenuUnitType.Items.Count > 0) cboMenuUnitType.SelectedIndex = 0;
            if (focus) txtMenuUnitName.Focus();
        }

        private async void SaveMenuUnit(bool isNew)
        {
            if (!DemandMenuPermission(PermissionCodes.MenuUnit)) return;
            if (!isNew && _selectedMenuUnitId == 0)
            {
                MessageBox.Show(L.T("Hãy chọn đơn vị cần cập nhật trong danh sách."), L.T("Chưa chọn đơn vị"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!_ktDonVi.HopLe()) return;
            try
            {
                await _menu.LuuDonViAsync(isNew ? 0 : _selectedMenuUnitId, txtMenuUnitName.Text, Convert.ToString(cboMenuUnitType.SelectedItem));
                MessageBox.Show(isNew ? L.T("Đã thêm đơn vị tính.") : L.T("Đã cập nhật đơn vị tính."), L.T("Thành công"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadMenuUnitPage();
                LoadMenuProductLookups();
                ResetMenuUnitForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Không lưu được đơn vị tính: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Chưa lưu"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void DeleteMenuUnit()
        {
            if (!DemandMenuPermission(PermissionCodes.MenuUnit)) return;
            if (_selectedMenuUnitId == 0)
            {
                MessageBox.Show(L.T("Hãy chọn đơn vị cần xóa."), L.T("Chưa chọn đơn vị"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(FindForm(), L.T("Xóa đơn vị đã chọn? Việc này không hoàn tác được."), L.T("Xóa đơn vị"), destructive: true))
                return;
            try
            {
                await _menu.XoaDonViAsync(_selectedMenuUnitId);
                LoadMenuUnitPage();
                LoadMenuProductLookups();
                ResetMenuUnitForm();
                MessageBox.Show(L.T("Đã xóa đơn vị tính."), L.T("Thành công"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Không thể xóa"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void BindMenuPrice()
        {
            if (dgvMenuPrices.CurrentRow == null || dgvMenuPrices.CurrentRow.Index < 0) return;
            var row = dgvMenuPrices.CurrentRow;
            int productId = Convert.ToInt32(row.Cells["MaSanPham"].Value);
            int branchId = Convert.ToInt32(row.Cells["MaChiNhanh"].Value);
            decimal price = Convert.ToDecimal(row.Cells["GiaBan"].Value);
            bool isAvailable = Convert.ToBoolean(row.Cells["ConBan"].Value);
            int currentlySelectedBranch = ReadBoundComboInteger(cboMenuPriceBranch, "Ma", -1);
            bool branchChanged = UserSession.IsAdmin && currentlySelectedBranch != branchId;
            if (branchChanged)
            {
                _loadingMenuBranchOptions = true;
                try
                {
                    cboMenuPriceBranch.SelectedValue = branchId;
                }
                finally
                {
                    _loadingMenuBranchOptions = false;
                }
            }
            _selectedMenuPriceProductId = productId;
            _selectedMenuPriceBranchId = branchId;
            _selectedMenuPriceAvailable = isAvailable;
            cboMenuPriceProduct.SelectedValue = productId;
            numMenuPrice.Value = Math.Min(price, numMenuPrice.Maximum);
            chkMenuPriceAvailable.Checked = isAvailable;
            if (branchChanged)
            {
                await LoadMenuPricePageAsync();
                SelectMenuPriceRow(branchId, productId);
            }
            UpdateMenuPriceEditorState();
        }

        private void SelectMenuPriceRow(int branchId, int productId)
        {
            foreach (DataGridViewRow row in dgvMenuPrices.Rows)
            {
                if (Convert.ToInt32(row.Cells["MaChiNhanh"].Value) != branchId
                    || Convert.ToInt32(row.Cells["MaSanPham"].Value) != productId)
                    continue;

                row.Selected = true;
                dgvMenuPrices.CurrentCell = row.Cells["TenSanPham"];
                break;
            }
        }

        private void ResetMenuPriceForm()
        {
            _selectedMenuPriceProductId = 0;
            _selectedMenuPriceBranchId = 0;
            _selectedMenuPriceAvailable = false;
            numMenuPrice.Value = 0;
            chkMenuPriceAvailable.Checked = true;
            UpdateMenuPriceEditorState();
        }

        private async void SaveMenuPrice(bool updateSelected)
        {
            if (!DemandMenuPermission(PermissionCodes.MenuPrice)) return;
            if (updateSelected && (_selectedMenuPriceProductId == 0 || _selectedMenuPriceBranchId == 0))
            {
                MessageBox.Show(L.T("Chọn một dòng giá trong danh sách trước khi cập nhật."), L.T("Chưa chọn giá"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!updateSelected && !_ktGia.HopLe()) return;
            int selectedBranchId = ReadBoundComboInteger(cboMenuPriceBranch, "Ma", int.MinValue);
            int selectedProductId = ReadBoundComboInteger(cboMenuPriceProduct, "Ma", 0);
            int branchId = updateSelected
                ? _selectedMenuPriceBranchId
                : UserSession.IsAdmin ? selectedBranchId : UserSession.MaChiNhanh;
            int productId = updateSelected ? _selectedMenuPriceProductId : selectedProductId;
            try
            {
                bool saved = await _menu.LuuGiaAsync(branchId, productId, numMenuPrice.Value, chkMenuPriceAvailable.Checked, updateSelected);
                if (!saved)
                {
                    MessageBox.Show(L.T("Dòng giá đã bị xóa hoặc thay đổi. Hãy tải lại danh sách rồi thử lại."), L.T("Không tìm thấy giá"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    LoadMenuPricePage();
                    return;
                }
                _selectedMenuPriceProductId = productId;
                _selectedMenuPriceBranchId = branchId;
                _selectedMenuPriceAvailable = chkMenuPriceAvailable.Checked;
                await LoadMenuPricePageAsync();
                SelectMenuPriceRow(branchId, productId);
                MessageBox.Show(L.T("Đã lưu giá bán cho chi nhánh."), L.T("Thành công"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Không lưu được giá bán: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Chưa lưu"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void ToggleMenuPriceAvailability()
        {
            if (!DemandMenuPermission(PermissionCodes.MenuPrice)) return;
            if (_selectedMenuPriceProductId == 0 || _selectedMenuPriceBranchId == 0)
            {
                MessageBox.Show(L.T("Hãy chọn dòng giá bán cần thay đổi trạng thái."), L.T("Chưa chọn giá"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                await _menu.DoiTrangThaiBanAsync(_selectedMenuPriceBranchId, _selectedMenuPriceProductId, _selectedMenuPriceAvailable);
                _selectedMenuPriceAvailable = !_selectedMenuPriceAvailable;
                LoadMenuPricePage();
                ResetMenuPriceForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Không đổi được trạng thái bán: ") + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), L.T("Chưa lưu"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnMenuCategories_Click(object sender, EventArgs e)
        {

        }
    }
}
