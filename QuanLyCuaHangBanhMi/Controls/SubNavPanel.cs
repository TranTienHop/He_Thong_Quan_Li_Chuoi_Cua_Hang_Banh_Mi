using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.UI;

namespace QuanLyCuaHangBanhMi.Controls
{
    /// <summary>
    /// Sidebar con (tầng 2): tên module ở trên, bên dưới là các chức năng của module đó.
    /// Chức năng đang mở có thanh nhấn magenta bên trái và nền hồng nhạt.
    /// </summary>
    public class SubNavPanel : Control
    {
        public const int PanelWidth = 216;

        private readonly List<(NavItem Item, Rectangle Bounds)> _rows = new();
        private NavItem? _module;
        private string? _activeKey;
        private int _hoverIndex = -1;
        private Font _iconFont;
        private readonly Font _titleFont = AppTheme.Subtitle;
        private readonly Font _itemFont = AppTheme.Body;
        private readonly Font _itemBoldFont = AppTheme.BodyBold;
        private readonly Font _hintFont = AppTheme.Caption;

        public event EventHandler<NavItem>? ItemSelected;

        public SubNavPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = AppTheme.Surface;
            _iconFont = NavPaint.CreateIconFont(12f);
        }

        public int PreferredPanelWidth => S(PanelWidth);

        /// <summary>Module đang hiển thị (null = không có chức năng con, panel nên ẩn).</summary>
        public NavItem? Module
        {
            get => _module;
            set { _module = value; Layout(); }
        }

        public string? ActiveKey
        {
            get => _activeKey;
            set { _activeKey = value; Invalidate(); }
        }

        private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

        private new void Layout()
        {
            _rows.Clear();
            if (_module == null) { Invalidate(); return; }

            int y = S(60);
            foreach (NavItem item in _module.Children)
            {
                if (item.IsPrimary)
                {
                    _rows.Add((item, new Rectangle(S(12), y, ClientSize.Width - S(24), S(40))));
                    y += S(52);
                }
                else
                {
                    _rows.Add((item, new Rectangle(0, y, ClientSize.Width - 1, S(38))));
                    y += S(38);
                }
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
            _iconFont = NavPaint.CreateIconFont(12f);
            Layout();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            using (var border = new Pen(AppTheme.Border))
                g.DrawLine(border, ClientSize.Width - 1, 0, ClientSize.Width - 1, ClientSize.Height);

            if (_module == null) return;

            TextRenderer.DrawText(g, _module.Text, _titleFont, new Rectangle(S(20), S(18), ClientSize.Width - S(28), S(28)),
                AppTheme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            for (int i = 0; i < _rows.Count; i++)
            {
                (NavItem item, Rectangle b) = _rows[i];
                bool hover = i == _hoverIndex;

                if (item.IsPrimary)
                {
                    using (GraphicsPath path = NavPaint.RoundedRect(b, S(8)))
                    using (var brush = new SolidBrush(hover ? AppTheme.PrimaryDark : AppTheme.Primary))
                        g.FillPath(brush, path);
                    TextRenderer.DrawText(g, item.Glyph, _iconFont, new Rectangle(b.X + S(12), b.Y, S(20), b.Height),
                        Color.White, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
                    TextRenderer.DrawText(g, item.Text, _itemBoldFont, new Rectangle(b.X + S(38), b.Y, b.Width - S(72), b.Height),
                        Color.White, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                    if (!string.IsNullOrEmpty(item.Shortcut))
                        TextRenderer.DrawText(g, item.Shortcut, _hintFont, new Rectangle(b.Right - S(34), b.Y, S(26), b.Height),
                            AppTheme.PrimarySelect, TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
                    continue;
                }

                bool active = item.Key == _activeKey;
                if (active)
                {
                    using var back = new SolidBrush(AppTheme.PrimaryLight);
                    g.FillRectangle(back, b);
                    using var bar = new SolidBrush(AppTheme.Primary);
                    g.FillRectangle(bar, b.X, b.Y, S(3), b.Height);
                }
                else if (hover)
                {
                    using var back = new SolidBrush(AppTheme.Background);
                    g.FillRectangle(back, b);
                }

                TextRenderer.DrawText(g, item.Text, active ? _itemBoldFont : _itemFont,
                    new Rectangle(S(20), b.Y, b.Width - S(28), b.Height),
                    active ? AppTheme.PrimaryDarker : AppTheme.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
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
            if (hit >= 0) ItemSelected?.Invoke(this, _rows[hit].Item);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _iconFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
