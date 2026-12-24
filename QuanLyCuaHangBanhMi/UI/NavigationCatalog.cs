using System;
using System.Collections.Generic;
using System.Linq;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.UI
{
    /// <summary>Một mục điều hướng: module cha (có Children) hoặc chức năng con.</summary>
    public sealed class NavItem
    {
        public NavItem(string key, string text, string glyph = "", int? tab = null,
            IReadOnlyList<NavItem>? children = null, string? shortcut = null, bool isPrimary = false, bool isNested = false)
        {
            Key = key;
            Text = text;
            Glyph = glyph;
            Tab = tab;
            Children = children ?? Array.Empty<NavItem>();
            Shortcut = shortcut;
            IsPrimary = isPrimary;
            IsNested = isNested;
        }

        public string Key { get; }
        public string Text { get; }
        /// <summary>Ký tự icon trong font Segoe Fluent Icons / Segoe MDL2 Assets.</summary>
        public string Glyph { get; }
        /// <summary>Tab tương ứng trong FormMain (nếu chức năng nằm trong một tab).</summary>
        public int? Tab { get; }
        public IReadOnlyList<NavItem> Children { get; }
        public string? Shortcut { get; }
        /// <summary>Hành động chính của module (vẽ thành nút magenta ở đầu sidebar con).</summary>
        public bool IsPrimary { get; }
        /// <summary>Mục con của chức năng đứng ngay trên nó: chỉ hiện ra (thụt vào) khi đang mở chức năng đó.</summary>
        public bool IsNested { get; }
        public NavItem? Parent { get; internal set; }
    }

    /// <summary>
    /// Danh sách điều hướng duy nhất của ứng dụng, chia 2 tầng:
    /// 5 module cha (thanh bên trái) → các chức năng con (sidebar con của module đang chọn).
    /// FormMain và menu trong màn hình bán hàng cùng đọc từ đây.
    /// </summary>
    public static class NavigationCatalog
    {
        public const string Dashboard = "dashboard";
        public const string Sales = "sales";
        public const string Admin = "admin";
        public const string Inventory = "inventory";
        public const string Reports = "reports";
        public const string Menu = "menu";
        public const string Pos = "pos";

        /// <summary>Quyền xem từng tab của FormMain (0=Tổng quan … 6=Quản trị).</summary>
        public static bool CanAccessTab(int tabIndex) => tabIndex switch
        {
            0 => true,
            1 => HasAny(PermissionCodes.MenuCategory, PermissionCodes.MenuProduct, PermissionCodes.MenuUnit, PermissionCodes.MenuPrice),
            2 => UserSession.HasPermission(PermissionCodes.PosCustomer),
            3 => UserSession.HasPermission(PermissionCodes.MenuPromotion),
            4 => HasAny(PermissionCodes.InventoryMaterial, PermissionCodes.InventoryWarning),
            5 => HasAny(PermissionCodes.ReportRevenue, PermissionCodes.ReportTopProduct, PermissionCodes.ReportStock,
                PermissionCodes.ReportChart, PermissionCodes.ReportExport),
            6 => HasAny("SYS_ACCOUNT", "SYS_ROLE", "SYS_BRANCH", "SYS_SHIFT"),
            _ => false
        };

        /// <summary>Quyền của từng trang con trong Báo cáo (theo thứ tự rpt.0 … rpt.5).</summary>
        public static string ReportPermission(int index) => index switch
        {
            0 or 1 => PermissionCodes.ReportRevenue,
            2 => PermissionCodes.ReportTopProduct,
            3 => PermissionCodes.ReportStock,
            4 => PermissionCodes.ReportChart,
            5 => PermissionCodes.ReportExport,
            _ => string.Empty
        };

        /// <summary>Các module (và chức năng con) người dùng hiện tại được phép thấy.</summary>
        public static IReadOnlyList<NavItem> BuildForCurrentUser()
        {
            var modules = new List<NavItem>();

            // Nút "Mở bán hàng" nằm ngay trên thanh module cha (nút magenta trên cùng).
            if (UserSession.HasPermission(PermissionCodes.PosOrder))
                modules.Add(new NavItem(Pos, L.T("Mở bán hàng"), "\uE7BF", shortcut: "F2", isPrimary: true));

            modules.Add(new NavItem(Dashboard, L.T("Tổng quan"), "\uE80F", tab: 0));

            // ---- Bán hàng ----
            var sales = new List<NavItem>();
            if (UserSession.HasPermission(PermissionCodes.PosSearch))
                sales.Add(new NavItem("sales.orders", L.T("Tra cứu đơn hàng")));
            if (CanAccessTab(2)) sales.Add(new NavItem("customers", L.T("Khách hàng"), tab: 2));
            if (CanAccessTab(3)) sales.Add(new NavItem("promos", L.T("Khuyến mãi"), tab: 3));
            if (sales.Count > 0) modules.Add(new NavItem(Sales, L.T("Bán hàng"), "\uEC59", children: sales));

            // ---- Thực đơn ----
            var menu = new List<NavItem>();
            if (UserSession.HasPermission(PermissionCodes.MenuCategory)) menu.Add(new NavItem("menu.0", L.T("Danh mục"), tab: 1));
            if (UserSession.HasPermission(PermissionCodes.MenuProduct)) menu.Add(new NavItem("menu.1", L.T("Sản phẩm"), tab: 1));
            if (UserSession.HasPermission(PermissionCodes.MenuProduct)) menu.Add(new NavItem("menu.4", L.T("Công thức"), tab: 1, isNested: true));
            if (UserSession.HasPermission(PermissionCodes.MenuUnit)) menu.Add(new NavItem("menu.2", L.T("Đơn vị tính"), tab: 1));
            if (UserSession.HasPermission(PermissionCodes.MenuPrice)) menu.Add(new NavItem("menu.3", L.T("Giá theo chi nhánh"), tab: 1));
            if (menu.Count > 0) modules.Add(new NavItem(Menu, L.T("Thực đơn"), "\uED56", children: menu));

            // ---- Quản trị ----
            var admin = new List<NavItem>();
            if (UserSession.HasPermission("SYS_ACCOUNT")) admin.Add(new NavItem("admin.accounts", L.T("Tài khoản"), tab: 6));
            if (UserSession.HasPermission("SYS_ROLE")) admin.Add(new NavItem("admin.roles", L.T("Vai trò và quyền"), tab: 6));
            if (UserSession.HasPermission("SYS_BRANCH")) admin.Add(new NavItem("admin.branches", L.T("Chi nhánh"), tab: 6));
            if (UserSession.HasPermission("SYS_SHIFT"))
            {
                admin.Add(new NavItem("admin.shifts", L.T("Ca làm"), tab: 6));
                admin.Add(new NavItem("admin.schedule", L.T("Lịch phân ca"), tab: 6));
            }
            if (admin.Count > 0) modules.Add(new NavItem(Admin, L.T("Quản trị"), "\uE713", children: admin));

            // ---- Quản lý kho ----
            if (CanAccessTab(4))
            {
                modules.Add(new NavItem(Inventory, L.T("Quản lý kho"), "\uE7B8", children: new[]
                {
                    new NavItem("inv.1", L.T("Nguyên liệu – công thức")),
                    new NavItem("inv.2", L.T("Nhập / xuất kho")),
                    new NavItem("inv.3", L.T("Điều chuyển kho")),
                    new NavItem("inv.4", L.T("Kiểm kho")),
                    new NavItem("inv.5", L.T("Cảnh báo tồn thấp")),
                    new NavItem("inv.6", L.T("Nhà cung cấp")),
                    new NavItem("inv.7", L.T("Thiết bị"))
                }));
            }

            // ---- Báo cáo thống kê ----
            string[] reportNames =
            {
                L.T("Tổng quan báo cáo"), L.T("Doanh thu"), L.T("Sản phẩm bán chạy"),
                L.T("Tồn kho và tiêu hao"), L.T("Biểu đồ phân tích"), L.T("Xuất file báo cáo")
            };
            var reports = new List<NavItem>();
            for (int i = 0; i < reportNames.Length; i++)
            {
                bool allowed = i == 0 ? CanAccessTab(5) : UserSession.HasPermission(ReportPermission(i));
                if (allowed) reports.Add(new NavItem($"rpt.{i}", reportNames[i], tab: 5));
            }
            if (reports.Count > 0) modules.Add(new NavItem(Reports, L.T("Báo cáo thống kê"), "\uE9F9", children: reports));

            foreach (NavItem module in modules)
                foreach (NavItem child in module.Children)
                    child.Parent = module;
            return modules;
        }

        /// <summary>Tìm mục (module hoặc chức năng con) theo key.</summary>
        public static NavItem? Find(IEnumerable<NavItem> modules, string? key)
        {
            if (key == null) return null;
            foreach (NavItem module in modules)
            {
                if (module.Key == key) return module;
                foreach (NavItem child in module.Children)
                    if (child.Key == key) return child;
            }
            return null;
        }

        /// <summary>Chức năng mặc định khi mở một module: mục đầu tiên không phải nút hành động.</summary>
        public static NavItem? DefaultChild(NavItem module) =>
            module.Children.FirstOrDefault(c => !c.IsPrimary) ?? module.Children.FirstOrDefault();

        /// <summary>Key tương ứng với một tab (khi tab được mở bằng đường khác, ví dụ ô truy cập nhanh).</summary>
        public static string KeyForTab(int tabIndex) => tabIndex switch
        {
            1 => Menu,
            2 => "customers",
            3 => "promos",
            4 => Inventory,
            5 => "rpt.0",
            6 => Admin,
            _ => Dashboard
        };

        private static bool HasAny(params string[] codes) => codes.Any(UserSession.HasPermission);
    }
}
