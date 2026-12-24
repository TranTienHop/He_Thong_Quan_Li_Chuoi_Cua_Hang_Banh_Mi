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
        private string _selectedMenuProductName = "";
        private string _selectedMenuProductType = "";   // loại đang lưu trong CSDL, không phải loại đang chọn dở ở ô nhập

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
                .Them(txtMenuCategoryName, () => KiemTraDuLieu.BatBuoc(txtMenuCategoryName.Text, "tên danh mục", 100));
            _ktSanPham = new QuanLyCuaHangBanhMi.UI.BoKiemTraNhap()
                .Them(txtMenuProductName, () => KiemTraDuLieu.BatBuoc(txtMenuProductName.Text, "tên sản phẩm", 200))
                .Them(txtMenuProductSku, () => string.IsNullOrWhiteSpace(txtMenuProductSku.Text)
                    ? null : KiemTraDuLieu.Ma(txtMenuProductSku.Text, "mã SKU", 2, 50))
                .Them(cboMenuProductCategory, () => ReadBoundComboInteger(cboMenuProductCategory, "Ma", 0) > 0 ? null : "Chọn danh mục.")
                .Them(cboMenuProductUnit, () => ReadBoundComboInteger(cboMenuProductUnit, "Ma", 0) > 0 ? null : "Chọn đơn vị bán.")
                .Them(cboMenuProductType, () => string.IsNullOrEmpty(ReadBoundComboText(cboMenuProductType, "Ma")) ? "Chọn loại sản phẩm." : null);
            _ktDonVi = new QuanLyCuaHangBanhMi.UI.BoKiemTraNhap()
                .Them(txtMenuUnitName, () => KiemTraDuLieu.BatBuoc(txtMenuUnitName.Text, "tên đơn vị", 50))
                .Them(cboMenuUnitType, () => cboMenuUnitType.SelectedItem == null ? "Chọn loại đơn vị: khối lượng, thể tích hoặc đếm." : null);
            _ktGia = new QuanLyCuaHangBanhMi.UI.BoKiemTraNhap()
                .Them(cboMenuPriceProduct, () => ReadBoundComboInteger(cboMenuPriceProduct, "Ma", 0) > 0 ? null : "Chọn sản phẩm cần thiết lập giá.")
                .Them(cboMenuPriceBranch, () => !UserSession.IsAdmin || ReadBoundComboInteger(cboMenuPriceBranch, "Ma", -1) > 0
                    ? null : "Chọn một chi nhánh cụ thể để thêm giá.");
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

        /// <summary>Mở mục Danh mục / Sản phẩm / Đơn vị tính / Giá theo chi nhánh (0…3) từ sidebar con.</summary>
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
                _ => string.Empty
            };
            if (!UserSession.HasPermission(permission))
                return;

            tabMenuSections.SelectedIndex = index;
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

            MessageBox.Show("Tài khoản không có quyền thực hiện thao tác này.", "Không đủ quyền",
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
                HeaderText = "Trạng thái",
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
            AddMenuTextColumn(dgvMenuCategories, "TenDanhMuc", "Tên danh mục", 72);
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
            AddMenuTextColumn(dgvMenuProducts, "TenSanPham", "Tên món", 78);
            AddMenuTextColumn(dgvMenuProducts, "TenDanhMuc", "Danh mục", 55);
            AddMenuTextColumn(dgvMenuProducts, "TenDonVi", "ĐVT", 22);
            AddMenuTextColumn(dgvMenuProducts, "LoaiHienThi", "Loại", 38);
            AddMenuTextColumn(dgvMenuProducts, "CongThucHienThi", "Công thức", 42);
            AddMenuStatusColumn(dgvMenuProducts, 48);

            txtMenuProductSearch.MaxLength = 200;
            txtMenuProductSearch.TextChanged += (s, e) => ScheduleMenuSearch(LoadMenuProductPage, () => ResetMenuProductForm(false));
            dgvMenuProducts.CellClick += (s, e) => { if (e.RowIndex >= 0) BindMenuProduct(); };
            cboMenuProductType.SelectedValueChanged += (s, e) => UpdateMenuRecipeControl();
            btnMenuProductAdd.Click += (s, e) => SaveMenuProduct(true);
            btnMenuProductUpdate.Click += (s, e) => SaveMenuProduct(false);
            btnMenuProductDeactivate.Click += (s, e) => DeactivateMenuProduct();
            btnMenuProductReset.Click += (s, e) => ResetMenuProductForm();
            btnMenuProductRecipe.Click += (s, e) => OpenMenuRecipe();
        }
        private void InitializeMenuUnitsPage()
        {
            ConfigureMenuGrid(dgvMenuUnits);
            dgvMenuUnits.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaDonVi", DataPropertyName = "MaDonVi", Visible = false });
            dgvMenuUnits.Columns.Add(new DataGridViewTextBoxColumn { Name = "LoaiDonVi", DataPropertyName = "LoaiDonVi", Visible = false });
            AddMenuTextColumn(dgvMenuUnits, "TenDonVi", "Tên đơn vị", 70);
            AddMenuTextColumn(dgvMenuUnits, "LoaiDonViHienThi", "Nhóm đơn vị", 45);
            AddMenuTextColumn(dgvMenuUnits, "SoSanPham", "Sản phẩm dùng", 35);
            AddMenuTextColumn(dgvMenuUnits, "SoNguyenLieu", "Nguyên liệu dùng", 40);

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
            AddMenuTextColumn(dgvMenuPrices, "MaCodeChiNhanh", "Mã CN", 25);
            AddMenuTextColumn(dgvMenuPrices, "TenChiNhanh", "Chi nhánh", 48);
            AddMenuTextColumn(dgvMenuPrices, "MaSKU", "SKU", 27);
            AddMenuTextColumn(dgvMenuPrices, "TenSanPham", "Tên món", 80);
            AddMenuTextColumn(dgvMenuPrices, "TenDonVi", "ĐVT", 20);
            AddMenuTextColumn(dgvMenuPrices, "GiaBan", "Giá bán", 42);
            dgvMenuPrices.Columns["GiaBan"]!.DefaultCellStyle = new DataGridViewCellStyle
            {
                Format = "#,##0 'đ'",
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
                MessageBox.Show("Lỗi tải danh sách chi nhánh: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateMenuBranchBadge()
        {
            if (lblMenuBranchBadge == null) return;
            if (UserSession.IsAdmin)
                lblMenuBranchBadge.Text = "QUẢN TRỊ TOÀN HỆ THỐNG";
            else if (cboMenuPriceBranch.SelectedItem is LuaChon branch)
                lblMenuBranchBadge.Text = $"CHI NHÁNH {branch.TenHienThi}";
            else
                lblMenuBranchBadge.Text = "CHI NHÁNH CỦA TÀI KHOẢN";
        }

        private async void LoadMenuCategoryPage()
        {
            try
            {
                SetMenuGridDataSource(dgvMenuCategories, await _menu.DanhMucAsync(txtMenuCategorySearch.Text));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh mục món: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show("Lỗi tải đơn vị tính: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static readonly (string Ma, string Ten)[] LoaiSanPham =
        {
            ("ThanhPham", "Thành phẩm"), ("KhongTruKho", "Không trừ kho"), ("Combo", "Combo")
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
                MessageBox.Show("Lỗi tải danh mục hoặc đơn vị cho sản phẩm: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show("Lỗi tải danh sách sản phẩm: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show("Lỗi tải sản phẩm để thiết lập giá: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show("Lỗi tải bảng giá chi nhánh: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            chkMenuCategoryActive.Checked = Convert.ToBoolean(row.Cells["DangHoatDong"].Value);
        }

        private void ResetMenuCategoryForm(bool focus = true)
        {
            _selectedMenuCategoryId = 0;
            _selectedMenuCategoryActive = false;
            txtMenuCategoryName.Clear();
            chkMenuCategoryActive.Checked = true;
            if (focus) txtMenuCategoryName.Focus();
        }

        private async void SaveMenuCategory(bool isNew)
        {
            if (!DemandMenuPermission(PermissionCodes.MenuCategory)) return;
            if (!isNew && _selectedMenuCategoryId == 0)
            {
                MessageBox.Show("Hãy chọn danh mục cần cập nhật trong danh sách.", "Chưa chọn danh mục", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!_ktDanhMuc.HopLe()) return;
            try
            {
                await _menu.LuuDanhMucAsync(isNew ? 0 : _selectedMenuCategoryId, txtMenuCategoryName.Text, chkMenuCategoryActive.Checked);
                MessageBox.Show(isNew ? "Đã thêm danh mục món." : "Đã cập nhật danh mục món.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadMenuCategoryPage();
                LoadMenuProductLookups();
                ResetMenuCategoryForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không lưu được danh mục món: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Chưa lưu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtMenuCategoryName.Focus();
            }
        }

        private async void ToggleMenuCategory()
        {
            if (!DemandMenuPermission(PermissionCodes.MenuCategory)) return;
            if (_selectedMenuCategoryId == 0)
            {
                MessageBox.Show("Hãy chọn danh mục cần thay đổi trạng thái.", "Chưa chọn danh mục", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                MessageBox.Show("Lỗi thay đổi trạng thái danh mục: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindMenuProduct()
        {
            if (dgvMenuProducts.CurrentRow == null || dgvMenuProducts.CurrentRow.Index < 0) return;
            var row = dgvMenuProducts.CurrentRow;
            _selectedMenuProductId = Convert.ToInt32(row.Cells["MaSanPham"].Value);
            _selectedMenuProductName = Convert.ToString(row.Cells["TenSanPham"].Value) ?? string.Empty;
            _selectedMenuProductType = Convert.ToString(row.Cells["LoaiSanPham"].Value) ?? string.Empty;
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

        /// <summary>Mở công thức của món đang chọn: nguyên liệu cho một phần, dùng để trừ tồn kho khi bán.</summary>
        private void OpenMenuRecipe()
        {
            if (!DemandMenuPermission(PermissionCodes.MenuProduct)) return;
            if (_selectedMenuProductId == 0)
            {
                MessageBox.Show("Hãy chọn món cần khai báo công thức trong danh sách. Món mới thì bấm \"Thêm món\" trước.", "Chưa chọn món", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (_selectedMenuProductType != "ThanhPham")
            {
                MessageBox.Show(_selectedMenuProductType == "Combo"
                        ? "Combo không có công thức riêng: khi bán, kho được trừ theo công thức của từng món trong combo."
                        : "Món này thuộc loại \"Không trừ kho\". Hãy đổi loại sang \"Thành phẩm\" và lưu cập nhật trước khi khai báo công thức.",
                    "Món không có công thức", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            ShowMenuRecipeDialog(_selectedMenuProductId, _selectedMenuProductName);
        }

        private void ShowMenuRecipeDialog(int maSanPham, string tenMon)
        {
            using var dlg = new FormCongThucMon(_menu, maSanPham, tenMon);
            dlg.ShowDialog(FindForm());
            if (!dlg.DaLuu) return;
            LoadMenuProductPage();   // cột "Công thức" đổi theo
            ResetMenuProductForm(false);
        }

        private void ResetMenuProductForm(bool focus = true)
        {
            _selectedMenuProductId = 0;
            _selectedMenuProductName = _selectedMenuProductType = string.Empty;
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
                MessageBox.Show("Hãy chọn sản phẩm cần cập nhật trong danh sách.", "Chưa chọn sản phẩm", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                int maSanPham = await _menu.LuuSanPhamAsync(sanPham);
                MessageBox.Show(isNew ? "Đã thêm sản phẩm vào thực đơn." : "Đã cập nhật sản phẩm.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadMenuProductPage();
                LoadMenuPriceProductLookup();
                ResetMenuProductForm();
                if (isNew && sanPham.LoaiSanPham == "ThanhPham" && QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(FindForm(),
                        $"Khai báo công thức cho \"{sanPham.TenSanPham.Trim()}\" ngay bây giờ? Chưa có công thức thì bán món này sẽ không trừ được tồn kho.",
                        "Khai báo công thức", cancelText: "Để sau"))
                    ShowMenuRecipeDialog(maSanPham, sanPham.TenSanPham.Trim());
            }
            catch (Exception ex)
            {
                string loi = QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex);
                if (loi.Contains("SKU", StringComparison.OrdinalIgnoreCase)) _ktSanPham.BaoLoi(txtMenuProductSku, loi);
                MessageBox.Show("Không lưu được sản phẩm: " + loi, "Chưa lưu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void DeactivateMenuProduct()
        {
            if (!DemandMenuPermission(PermissionCodes.MenuProduct)) return;
            if (_selectedMenuProductId == 0)
            {
                MessageBox.Show("Hãy chọn sản phẩm cần ngừng kinh doanh.", "Chưa chọn sản phẩm", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(FindForm(), "Ngừng kinh doanh sản phẩm này trên toàn hệ thống? Dữ liệu giá và hóa đơn cũ vẫn được giữ.", "Ngừng kinh doanh", destructive: true))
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
                MessageBox.Show("Lỗi ngừng kinh doanh sản phẩm: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show("Hãy chọn đơn vị cần cập nhật trong danh sách.", "Chưa chọn đơn vị", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!_ktDonVi.HopLe()) return;
            try
            {
                await _menu.LuuDonViAsync(isNew ? 0 : _selectedMenuUnitId, txtMenuUnitName.Text, Convert.ToString(cboMenuUnitType.SelectedItem));
                MessageBox.Show(isNew ? "Đã thêm đơn vị tính." : "Đã cập nhật đơn vị tính.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadMenuUnitPage();
                LoadMenuProductLookups();
                ResetMenuUnitForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không lưu được đơn vị tính: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Chưa lưu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void DeleteMenuUnit()
        {
            if (!DemandMenuPermission(PermissionCodes.MenuUnit)) return;
            if (_selectedMenuUnitId == 0)
            {
                MessageBox.Show("Hãy chọn đơn vị cần xóa.", "Chưa chọn đơn vị", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!QuanLyCuaHangBanhMi.UI.ConfirmDialog.Ask(FindForm(), "Xóa đơn vị đã chọn? Việc này không hoàn tác được.", "Xóa đơn vị", destructive: true))
                return;
            try
            {
                await _menu.XoaDonViAsync(_selectedMenuUnitId);
                LoadMenuUnitPage();
                LoadMenuProductLookups();
                ResetMenuUnitForm();
                MessageBox.Show("Đã xóa đơn vị tính.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Không thể xóa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                MessageBox.Show("Chọn một dòng giá trong danh sách trước khi cập nhật.", "Chưa chọn giá", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                    MessageBox.Show("Dòng giá đã bị xóa hoặc thay đổi. Hãy tải lại danh sách rồi thử lại.", "Không tìm thấy giá", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    LoadMenuPricePage();
                    return;
                }
                _selectedMenuPriceProductId = productId;
                _selectedMenuPriceBranchId = branchId;
                _selectedMenuPriceAvailable = chkMenuPriceAvailable.Checked;
                await LoadMenuPricePageAsync();
                SelectMenuPriceRow(branchId, productId);
                MessageBox.Show("Đã lưu giá bán cho chi nhánh.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không lưu được giá bán: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Chưa lưu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void ToggleMenuPriceAvailability()
        {
            if (!DemandMenuPermission(PermissionCodes.MenuPrice)) return;
            if (_selectedMenuPriceProductId == 0 || _selectedMenuPriceBranchId == 0)
            {
                MessageBox.Show("Hãy chọn dòng giá bán cần thay đổi trạng thái.", "Chưa chọn giá", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                MessageBox.Show("Không đổi được trạng thái bán: " + QuanLyCuaHangBanhMi.UI.ErrorMessages.Friendly(ex), "Chưa lưu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnMenuCategories_Click(object sender, EventArgs e)
        {

        }
    }
}
