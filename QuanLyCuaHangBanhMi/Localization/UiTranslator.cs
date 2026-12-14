using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace QuanLyCuaHangBanhMi.Localization
{
    /// <summary>
    /// Dịch giao diện WinForms lúc chạy theo ngôn ngữ đang chọn (<see cref="L"/>).
    /// <para>
    /// File *.Designer.cs vẫn giữ chữ tiếng Việt (ngôn ngữ gốc) để Visual Studio Designer mở bình thường.
    /// Khi form hiện lên, lớp này duyệt cây control và thay chữ hiển thị bằng bản dịch trong Strings.en.resx:
    /// Text, PlaceholderText, ToolTip, menu, tiêu đề cột và ô của DataGridView, mục của ComboBox/ListBox.
    /// </para>
    /// Chỉ thay phần HIỂN THỊ: tên cột, giá trị ô, mục ComboBox trong code không đổi, nên các đoạn code
    /// đang so sánh với chuỗi tiếng Việt (ví dụ tên cột "Doanh Thu (VNĐ)") vẫn chạy đúng.
    /// </summary>
    public static class UiTranslator
    {
        private static readonly ConditionalWeakTable<object, object> Hooked = new();
        private static readonly HashSet<string> SkipProperties = new(StringComparer.Ordinal)
        {
            "Name", "InputText", "Value", "Password", "PasswordChar", "AccessibleName", "AccessibleDescription",
            "DisplayMember", "ValueMember", "DataMember", "Tag", "ImageKey", "SelectedText"
        };
        private static bool _idleInstalled;
        private static bool _busy;

        /// <summary>
        /// Bật dịch tự động cho mọi form đang mở (kể cả hộp thoại tạo bằng code).
        /// Gọi một lần trong Program.Main sau <see cref="L.Initialize"/>.
        /// </summary>
        public static void Install()
        {
            if (_idleInstalled) return;
            _idleInstalled = true;
            Application.Idle += (_, _) =>
            {
                if (L.IsVietnamese) return;
                foreach (Form f in Application.OpenForms.Cast<Form>().ToList())
                    if (!Hooked.TryGetValue(f, out _)) Apply(f);
            };
        }

        /// <summary>Dịch một form / user control và theo dõi các control được thêm sau đó.</summary>
        public static void Apply(Control root)
        {
            if (root == null || L.IsVietnamese) return;
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || root.Site?.DesignMode == true) return;
            Walk(root);
            if (root is Form form) TranslateToolTips(form);
        }

        private static void Walk(Control c)
        {
            Translate(c);
            foreach (Control child in c.Controls) Walk(child);
        }

        private static void Translate(Control c)
        {
            bool first = !Hooked.TryGetValue(c, out _);
            if (first) Hooked.Add(c, true);

            if (IsTextDisplay(c)) c.Text = L.T(c.Text);
            if (c is TextBox tb && !string.IsNullOrEmpty(tb.PlaceholderText)) tb.PlaceholderText = L.T(tb.PlaceholderText);
            TranslateCustomProperties(c);

            if (c.ContextMenuStrip != null) TranslateItems(c.ContextMenuStrip.Items);
            switch (c)
            {
                case ToolStrip ts:
                    TranslateItems(ts.Items);
                    if (first) ts.ItemAdded += (_, e) => { if (e.Item != null) TranslateItem(e.Item); };
                    break;
                case DataGridView grid:
                    if (first) HookGrid(grid);
                    break;
                case ListControl list:
                    if (first) HookList(list);
                    break;
                case ListView lv:
                    foreach (ColumnHeader h in lv.Columns) h.Text = L.T(h.Text);
                    foreach (ListViewGroup g in lv.Groups) g.Header = L.T(g.Header);
                    break;
            }

            if (!first) return;
            // Control thêm sau (UserControl nạp động, dòng tạo bằng code...) cũng được dịch.
            c.ControlAdded += (_, e) => { if (!L.IsVietnamese && e.Control != null) Walk(e.Control); };
            if (IsTextDisplay(c))
            {
                // Code gán lại Text bằng chuỗi tiếng Việt chưa bọc L.T(...) → dịch ngay khi hiển thị.
                c.TextChanged += (_, _) =>
                {
                    if (_busy || L.IsVietnamese || !L.Has(c.Text)) return;
                    _busy = true;
                    try { c.Text = L.T(c.Text); } finally { _busy = false; }
                };
            }
        }

        /// <summary>Control có Text là nhãn hiển thị (không phải ô nhập liệu của người dùng).</summary>
        private static bool IsTextDisplay(Control c) => c is not (TextBoxBase or ComboBox or ListControl or UpDownBase
            or DateTimePicker or DataGridView or WebBrowser or DataGridViewTextBoxEditingControl);

        /// <summary>Các thuộc tính chuỗi tự định nghĩa của control trong project (ví dụ Title, RoleName, Text ẩn bằng "new").</summary>
        private static void TranslateCustomProperties(Control c)
        {
            Type t = c.GetType();
            if (t.Assembly != typeof(UiTranslator).Assembly) return;
            foreach (PropertyInfo p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.PropertyType != typeof(string) || !p.CanRead || !p.CanWrite || p.GetIndexParameters().Length > 0) continue;
                if (p.DeclaringType?.Assembly != t.Assembly || SkipProperties.Contains(p.Name) || p.Name.StartsWith("Input", StringComparison.Ordinal)) continue;
                try
                {
                    if (p.GetValue(c) is string s && L.Has(s)) p.SetValue(c, L.T(s));
                }
                catch (TargetInvocationException) { }
            }
        }

        private static void TranslateItems(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items) TranslateItem(item);
        }

        private static void TranslateItem(ToolStripItem item)
        {
            item.Text = L.T(item.Text);
            if (!string.IsNullOrEmpty(item.ToolTipText)) item.ToolTipText = L.T(item.ToolTipText);
            if (item is ToolStripDropDownItem dd)
            {
                TranslateItems(dd.DropDownItems);
                if (!Hooked.TryGetValue(dd, out _))
                {
                    Hooked.Add(dd, true);
                    dd.DropDown.ItemAdded += (_, e) => { if (e.Item != null) TranslateItem(e.Item); };
                }
            }
        }

        // ------------------------------------------------------------------ DataGridView
        // Ô dữ liệu: dịch lúc định dạng (CellFormatting) nên giá trị gốc trong DataTable không đổi.
        // Tiêu đề cột: dịch HeaderText SAU khi code của form chạy xong (BeginInvoke), vì một số chỗ
        // đọc HeaderText tiếng Việt ngay sau khi gán DataSource để định dạng cột. Tên cột (Name) không đổi.

        private static void HookGrid(DataGridView grid)
        {
            grid.CellFormatting += GridCellFormatting;
            grid.DataBindingComplete += (_, _) =>
            {
                // Handler của form có thể gắn sau handler này và gán lại e.Value bằng tiếng Việt;
                // gắn lại để handler dịch luôn chạy cuối cùng.
                grid.CellFormatting -= GridCellFormatting;
                grid.CellFormatting += GridCellFormatting;
                DeferHeaders(grid);
            };
            grid.VisibleChanged += (_, _) =>
            {
                grid.CellFormatting -= GridCellFormatting;
                grid.CellFormatting += GridCellFormatting;
                DeferHeaders(grid);
            };
            grid.ColumnAdded += (_, e) => { TranslateColumn(e.Column); DeferHeaders(grid); };
            // Code gán lại HeaderText bằng tiếng Việt (chưa bọc L.T) → dịch ở lần vẽ kế tiếp.
            grid.Paint += (_, _) => { if (HeadersNeedTranslation(grid)) DeferHeaders(grid); };
            foreach (DataGridViewColumn col in grid.Columns) TranslateColumn(col);
            DeferHeaders(grid);
        }

        private static void DeferHeaders(DataGridView grid)
        {
            if (L.IsVietnamese || grid.IsDisposed) return;
            if (grid.IsHandleCreated) grid.BeginInvoke(() => TranslateHeaders(grid));
            else TranslateHeaders(grid);
        }

        private static bool HeadersNeedTranslation(DataGridView grid)
        {
            if (L.IsVietnamese) return false;
            foreach (DataGridViewColumn col in grid.Columns)
                if (L.Has(col.HeaderText)) return true;
            return false;
        }

        private static void TranslateHeaders(DataGridView grid)
        {
            if (L.IsVietnamese || grid.IsDisposed) return;
            foreach (DataGridViewColumn col in grid.Columns)
                if (L.Has(col.HeaderText)) col.HeaderText = L.T(col.HeaderText);
        }

        private static void TranslateColumn(DataGridViewColumn col)
        {
            if (L.IsVietnamese) return;
            if (!string.IsNullOrEmpty(col.ToolTipText)) col.ToolTipText = L.T(col.ToolTipText);
            if (col is DataGridViewButtonColumn btn && btn.Text != null) btn.Text = L.T(btn.Text);
        }

        private static void GridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (L.IsVietnamese || e.RowIndex < 0) return;
            if (e.Value is string s && L.Has(s))
            {
                e.Value = L.T(s);
                e.FormattingApplied = true;
            }
        }

        // ------------------------------------------------------------------ ComboBox / ListBox

        private static void HookList(ListControl list)
        {
            list.FormattingEnabled = true;
            list.Format += (_, e) =>
            {
                if (!L.IsVietnamese && e.Value is string s && L.Has(s)) e.Value = L.T(s);
            };
        }

        // ------------------------------------------------------------------ ToolTip

        private static void TranslateToolTips(Form form)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            foreach (FieldInfo f in form.GetType().GetFields(flags))
            {
                if (f.GetValue(form) is not ToolTip tip) continue;
                foreach (Control c in AllControls(form))
                {
                    string? text = tip.GetToolTip(c);
                    if (text != null && L.Has(text)) tip.SetToolTip(c, L.T(text));
                }
            }
        }

        private static IEnumerable<Control> AllControls(Control root)
        {
            foreach (Control c in root.Controls)
            {
                yield return c;
                foreach (Control d in AllControls(c)) yield return d;
            }
        }
    }
}
