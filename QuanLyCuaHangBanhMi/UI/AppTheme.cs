using System.Drawing;
using System.Windows.Forms;

namespace QuanLyCuaHangBanhMi.UI
{
    /// <summary>
    /// Bộ nhận diện chung cho toàn ứng dụng (màu thương hiệu magenta + logo hoa sen).
    /// Mọi form/control lấy màu, font và kiểu nút từ đây thay vì tự hard-code.
    /// </summary>
    public static class AppTheme
    {
        // ---- Màu thương hiệu (magenta) — định nghĩa sẵn các sắc độ ----
        public static readonly Color Primary = Color.FromArgb(194, 24, 124);       // #C2187C
        public static readonly Color PrimaryDark = Color.FromArgb(158, 16, 101);   // hover
        public static readonly Color PrimaryDarker = Color.FromArgb(122, 10, 78);  // pressed / chữ nhấn
        public static readonly Color PrimarySoft = Color.FromArgb(240, 171, 214);  // viền nhạt
        public static readonly Color PrimarySelect = Color.FromArgb(250, 214, 236);// nền dòng được chọn
        public static readonly Color PrimaryLight = Color.FromArgb(253, 240, 248); // nền nhấn rất nhạt

        // ---- Sidebar / vùng tối ----
        public static readonly Color Sidebar = Color.FromArgb(58, 16, 46);
        public static readonly Color SidebarSubmenu = Color.FromArgb(44, 11, 35);
        public static readonly Color SidebarHover = Color.FromArgb(84, 26, 68);
        public static readonly Color SidebarText = Color.FromArgb(242, 222, 235);
        public static readonly Color AccentBar = Color.FromArgb(255, 160, 214);

        // ---- Trung tính ----
        public static readonly Color Background = Color.FromArgb(248, 246, 249);
        public static readonly Color Surface = Color.White;
        public static readonly Color Border = Color.FromArgb(229, 226, 233);
        public static readonly Color Text = Color.FromArgb(30, 41, 59);
        public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);

        // ---- Màu trạng thái (chỉ dùng khi có ý nghĩa) ----
        public static readonly Color Success = Color.FromArgb(22, 163, 74);
        public static readonly Color Warning = Color.FromArgb(217, 119, 6);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color Info = Color.FromArgb(37, 99, 235);

        // ---- Thang cỡ chữ: 9 · 10 · 12 · 15 · 20 · 28 ----
        public const string FontFamily = "Segoe UI";
        public static readonly Font Caption = new(FontFamily, 9f);
        public static readonly Font Body = new(FontFamily, 10f);
        public static readonly Font BodyBold = new("Segoe UI Semibold", 10f);
        public static readonly Font Subtitle = new("Segoe UI Semibold", 12f);
        public static readonly Font Title = new("Segoe UI Semibold", 15f);
        public static readonly Font Display = new(FontFamily, 20f, FontStyle.Bold);
        public static readonly Font Hero = new(FontFamily, 28f, FontStyle.Bold);

        public const string BrandName = "BÁNH MÌ NGON";

        /// <summary>Ba cấp nút theo Refactoring UI: chính / phụ / dạng link.</summary>
        public enum ButtonKind
        {
            /// <summary>Hành động chính duy nhất của màn hình: nền magenta đặc.</summary>
            Primary,
            /// <summary>Hành động phụ: nền trắng, viền và chữ màu thương hiệu.</summary>
            Secondary,
            /// <summary>Hành động ít dùng: trông như link.</summary>
            Tertiary,
            /// <summary>Hành động phá huỷ nhưng không phải chính: nền trắng, chữ đỏ.</summary>
            Danger
        }

        /// <summary>Gắn icon hoa sen (Assets/Icons/app.ico) cho cửa sổ.</summary>
        public static void ApplyAppIcon(Form form)
        {
            try
            {
                string path = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Icons", "app.ico");
                if (System.IO.File.Exists(path)) form.Icon = new Icon(path);
            }
            catch
            {
                // Thiếu icon không được làm hỏng việc mở form.
            }
        }

        /// <summary>Nút trên thanh công cụ của các trang quản trị (cùng chiều cao, cùng khoảng cách).</summary>
        public static void ToolbarButton(Button button, string text, ButtonKind kind, int width)
        {
            StyleButton(button, kind);
            button.Text = text;
            button.Margin = new Padding(0, 2, 8, 2);
            button.Size = new Size(width, 34);
        }

        // ------------------------------------------------------------------ Lưới dữ liệu

        /// <summary>Nền tiêu đề cột: xám rất nhạt, chữ đậm màu chữ chính (nhãn là phụ, dữ liệu là chính).</summary>
        public static readonly Color GridHeader = Color.FromArgb(244, 246, 248);
        public static readonly Color GridAltRow = Color.FromArgb(250, 250, 251);

        /// <summary>
        /// Kiểu lưới DUY NHẤT của ứng dụng (thay cho các tiêu đề cột xanh đen / magenta riêng lẻ trước đây):
        /// tiêu đề nền nhạt, chỉ kẻ ngang, chọn cả dòng, dòng được chọn tô magenta nhạt.
        /// </summary>
        public static void StyleGrid(DataGridView g, bool readOnly = true)
        {
            g.EnableHeadersVisualStyles = false;
            g.BorderStyle = BorderStyle.None;
            g.BackgroundColor = Surface;
            g.GridColor = Border;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.RowHeadersVisible = false;
            g.AllowUserToAddRows = false;
            g.AllowUserToResizeRows = false;
            g.ReadOnly = readOnly;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.RowTemplate.Height = 34;

            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 38;
            DataGridViewCellStyle h = g.ColumnHeadersDefaultCellStyle;
            h.BackColor = GridHeader;
            h.ForeColor = Text;
            h.Font = BodyBold;
            h.SelectionBackColor = GridHeader;
            h.SelectionForeColor = Text;
            h.Padding = new Padding(4, 0, 4, 0);
            h.WrapMode = DataGridViewTriState.False;

            g.DefaultCellStyle.Font = Body;
            g.DefaultCellStyle.ForeColor = Text;
            g.DefaultCellStyle.BackColor = Surface;
            g.DefaultCellStyle.SelectionBackColor = PrimarySelect;
            g.DefaultCellStyle.SelectionForeColor = Text;
            g.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = GridAltRow;

            // Chống nháy khi cuộn (DoubleBuffered là thuộc tính protected).
            typeof(DataGridView).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(g, true);
        }

        /// <summary>
        /// Trạng thái rỗng: lưới không có dòng nào thì hiện một câu giải thích ở giữa
        /// (vì sao trống và nên làm gì) thay vì để một khung trắng.
        /// </summary>
        public static void EmptyMessage(DataGridView g, Func<string> message)
        {
            g.Paint += (_, e) =>
            {
                if (g.Rows.Count > 0) return;
                int top = g.ColumnHeadersVisible ? g.ColumnHeadersHeight : 0;
                var vung = new Rectangle(24, top + 16, Math.Max(0, g.ClientSize.Width - 48), Math.Max(0, g.ClientSize.Height - top - 32));
                TextRenderer.DrawText(e.Graphics, message(), Body, vung, TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            };
            g.DataSourceChanged += (_, _) => g.Invalidate();
            g.RowsRemoved += (_, _) => g.Invalidate();
            g.Resize += (_, _) => g.Invalidate();
        }

        public static void EmptyMessage(DataGridView g, string message) => EmptyMessage(g, () => message);

        public static void StyleButton(Button button, ButtonKind kind)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.Cursor = Cursors.Hand;
            button.UseVisualStyleBackColor = false;
            button.Font = BodyBold;
            button.FlatAppearance.BorderSize = 1;

            switch (kind)
            {
                case ButtonKind.Primary:
                    button.BackColor = Primary;
                    button.ForeColor = Color.White;
                    button.FlatAppearance.BorderColor = Primary;
                    button.FlatAppearance.MouseOverBackColor = PrimaryDark;
                    button.FlatAppearance.MouseDownBackColor = PrimaryDarker;
                    break;
                case ButtonKind.Secondary:
                    button.BackColor = Surface;
                    button.ForeColor = PrimaryDarker;
                    button.FlatAppearance.BorderColor = PrimarySoft;
                    button.FlatAppearance.MouseOverBackColor = PrimaryLight;
                    button.FlatAppearance.MouseDownBackColor = PrimarySelect;
                    break;
                case ButtonKind.Tertiary:
                    button.BackColor = Surface;
                    button.ForeColor = TextMuted;
                    button.Font = Body;
                    button.FlatAppearance.BorderSize = 0;
                    button.FlatAppearance.MouseOverBackColor = Background;
                    button.FlatAppearance.MouseDownBackColor = Border;
                    break;
                case ButtonKind.Danger:
                    button.BackColor = Surface;
                    button.ForeColor = Danger;
                    button.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202);
                    button.FlatAppearance.MouseOverBackColor = Color.FromArgb(254, 242, 242);
                    button.FlatAppearance.MouseDownBackColor = Color.FromArgb(254, 226, 226);
                    break;
            }
        }
    }
}
