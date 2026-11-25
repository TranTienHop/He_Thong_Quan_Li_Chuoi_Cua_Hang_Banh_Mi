using System.Data;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace QuanLyCuaHangBanhMi.UI_QLKho
{
    public static class UiExtensions
    {
        // ---------- Nút: ủy quyền cho AppTheme để cả ứng dụng chỉ có một bộ kiểu nút ----------
        public static void StylePrimary(this Button b)
        {
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleButton(b, QuanLyCuaHangBanhMi.UI.AppTheme.ButtonKind.Primary);
            b.Height = 36;
        }

        public static void StyleSecondary(this Button b)    // nút viền: Làm mới, Đóng...
        {
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleButton(b, QuanLyCuaHangBanhMi.UI.AppTheme.ButtonKind.Secondary);
            b.Height = 36;
        }

        /// <summary>Hành động phá hủy không phải hành động chính: nút viền chữ đỏ (màu đỏ đặc chỉ dùng trong hộp xác nhận).</summary>
        public static void StyleDanger(this Button b)
        {
            QuanLyCuaHangBanhMi.UI.AppTheme.StyleButton(b, QuanLyCuaHangBanhMi.UI.AppTheme.ButtonKind.Danger);
            b.Height = 36;
        }

        // ---------- DataGridView ----------
        public static void ApplyTheme(this DataGridView g) => QuanLyCuaHangBanhMi.UI.AppTheme.StyleGrid(g);

        public static void Heads(this DataGridView g, params (string Col, string Text)[] hs)
        {
            foreach (var (c, t) in hs)
                if (g.Columns.Contains(c)) g.Columns[c]!.HeaderText = t;
        }

        public static void HideCols(this DataGridView g, params string[] cols)
        {
            foreach (var c in cols)
                if (g.Columns.Contains(c)) g.Columns[c]!.Visible = false;
        }

        /// <summary>Cột số: canh phải + định dạng. Gọi SAU khi gán DataSource.</summary>
        public static void AsNumber(this DataGridViewColumn c, string format = "N0")
        {
            c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            c.DefaultCellStyle.Format = format;
            c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        public static void AsDate(this DataGridViewColumn c, string fmt = "dd/MM/yyyy")
            => c.DefaultCellStyle.Format = fmt;

        /// <summary>Các cột lưu giờ UTC (SYSUTCDATETIME) → hiển thị giờ máy.</summary>
        public static void UtcColumns(this DataGridView g, params string[] cols)
        {
            if (cols.Length == 0) return;
            g.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0 || e.Value is not DateTime d) return;
                if (!cols.Contains(g.Columns[e.ColumnIndex].Name)) return;
                e.Value = d.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
                e.FormattingApplied = true;
            };
        }

        public static void ExportCsv(this DataGridView g, string path)
        {
            string sep = CultureInfo.CurrentCulture.TextInfo.ListSeparator;   // vi-VN dùng ';'
            static string Esc(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
            var cols = g.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).ToList();
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(sep, cols.Select(c => Esc(c.HeaderText))));
            foreach (DataGridViewRow r in g.Rows)
                sb.AppendLine(string.Join(sep, cols.Select(c => Esc(r.Cells[c.Index].FormattedValue?.ToString()))));
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));  // BOM để Excel đọc đúng tiếng Việt
        }

        // ---------- ComboBox / DataTable ----------
        public static void BindList(this ComboBox c, DataTable dt, string display, string value)
        {
            c.DisplayMember = display; c.ValueMember = value; c.DataSource = dt;   // đặt Member trước DataSource
        }

        /// <summary>Bind danh sách đối tượng (kết quả EF Core) vào ComboBox.</summary>
        public static void BindList<T>(this ComboBox c, IList<T> list, string display, string value)
        {
            c.DisplayMember = display; c.ValueMember = value; c.DataSource = list;
        }

        public static DataTable ThemTatCa(this DataTable dt, string textCol, string valueCol,
                                          object allValue, string text = "(Tất cả)")
        {
            var r = dt.NewRow(); r[valueCol] = allValue; r[textCol] = text;
            dt.Rows.InsertAt(r, 0);
            return dt;
        }
    }
}