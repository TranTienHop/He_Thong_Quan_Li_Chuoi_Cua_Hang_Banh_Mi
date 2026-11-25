using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.UI;

namespace QuanLyCuaHangBanhMi.Controls
{
    /// <summary>Hàm vẽ dùng chung cho thanh module và sidebar con.</summary>
    internal static class NavPaint
    {
        public static Font CreateIconFont(float size)
        {
            using var installed = new InstalledFontCollection();
            string family = installed.Families.Any(f => f.Name == "Segoe Fluent Icons")
                ? "Segoe Fluent Icons"
                : "Segoe MDL2 Assets";
            return new Font(family, size);
        }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>
    /// Thanh module cha (tầng 1): luôn hiện bên trái, mỗi module là icon + nhãn bên dưới.
    /// Chọn một module thì sidebar con (<see cref="SubNavPanel"/>) hiện các chức năng của module đó.
    /// </summary>
    public class ModuleRail : Control
    {
        public const int RailWidth = 88;

        private static readonly Color LabelColor = Color.FromArgb(214, 184, 202);
        private static readonly Color IconColor = Color.FromArgb(185, 138, 169);
        private static readonly Color HoverBack = Color.FromArgb(72, 22, 58);

        private readonly List<(NavItem Item, Rectangle Bounds)> _rows = new();
        private IReadOnlyList<NavItem> _modules = Array.Empty<NavItem>();
        private string? _activeKey;
        private int _hoverIndex = -1;
        private Font _iconFont;
        private readonly Font _labelFont = new("Segoe UI", 8.25f);
        private readonly Font _labelBoldFont = new("Segoe UI Semibold", 8.25f);

        public event EventHandler<NavItem>? ModuleSelected;

        public ModuleRail()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = AppTheme.Sidebar;
            _iconFont = NavPaint.CreateIconFont(17f);
        }

        public int PreferredPanelWidth => S(RailWidth);

        /// <summary>Key của module đang chọn.</summary>
        public string? ActiveKey
        {
            get => _activeKey;
            set { _activeKey = value; Invalidate(); }
        }

        public void SetModules(IReadOnlyList<NavItem> modules)
        {
            _modules = modules;
            Layout();
        }

        private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

        private new void Layout()
        {
            _rows.Clear();
            int y = S(8);
            foreach (NavItem module in _modules)
            {
                if (module.IsPrimary)
                {
                    // Nút "Mở bán hàng": ô magenta bo góc, cách các module bên dưới một khoảng.
                    _rows.Add((module, new Rectangle(S(8), y + S(4), ClientSize.Width - S(16), S(68))));
                    y += S(84);
                    continue;
                }
                _rows.Add((module, new Rectangle(0, y, ClientSize.Width, S(72))));
                y += S(72);
            }
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Layout();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            _iconFont.Dispose();
            _iconFont = NavPaint.CreateIconFont(17f);
            Layout();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            for (int i = 0; i < _rows.Count; i++)
            {
                (NavItem item, Rectangle b) = _rows[i];
                if (item.IsPrimary)
                {
                    using (GraphicsPath path = NavPaint.RoundedRect(b, S(10)))
                    using (var fill = new SolidBrush(i == _hoverIndex ? AppTheme.PrimaryDark : AppTheme.Primary))
                        g.FillPath(fill, path);
                    TextRenderer.DrawText(g, item.Glyph, _iconFont, new Rectangle(b.X, b.Y + S(6), b.Width, S(28)),
                        Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    TextRenderer.DrawText(g, item.Text, _labelBoldFont, new Rectangle(b.X + S(2), b.Y + S(36), b.Width - S(4), S(30)),
                        Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                    continue;
                }

                bool active = item.Key == _activeKey;

                if (active)
                {
                    using var back = new SolidBrush(AppTheme.SidebarHover);
                    g.FillRectangle(back, b);
                    using var bar = new SolidBrush(AppTheme.AccentBar);
                    g.FillRectangle(bar, b.X, b.Y, S(4), b.Height);
                }
                else if (i == _hoverIndex)
                {
                    using var back = new SolidBrush(HoverBack);
                    g.FillRectangle(back, b);
                }

                TextRenderer.DrawText(g, item.Glyph, _iconFont, new Rectangle(b.X, b.Y + S(10), b.Width, S(28)),
                    active ? AppTheme.AccentBar : IconColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, item.Text, active ? _labelBoldFont : _labelFont,
                    new Rectangle(b.X + S(4), b.Y + S(40), b.Width - S(8), S(30)),
                    active ? Color.White : LabelColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = _rows.FindIndex(r => r.Bounds.Contains(e.Location));
            if (hit != _hoverIndex)
            {
                _hoverIndex = hit;
                Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int hit = _rows.FindIndex(r => r.Bounds.Contains(e.Location));
            if (hit >= 0) ModuleSelected?.Invoke(this, _rows[hit].Item);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _iconFont.Dispose();
                _labelFont.Dispose();
                _labelBoldFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
