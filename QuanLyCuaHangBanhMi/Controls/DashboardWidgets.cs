using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.UI;

namespace QuanLyCuaHangBanhMi.Controls
{
    public enum DashboardIconKind
    {
        None,
        Revenue,
        Orders,
        Discount,
        Average,
        LowStock,
        CheckShield,
        Pos,
        Menu,
        Customers,
        Inventory,
        Reports,
        Promo,
        Accounts,
        Roles,
        Branches,
        Shifts,
        Schedule,
        Refresh
    }

    /// <summary>Vẽ icon vector 24x24 sắc nét bằng GDI+ (không phụ thuộc font hệ thống hay emoji).</summary>
    internal static class DashboardVectorIcons
    {
        public static void Draw(Graphics g, RectangleF bounds, DashboardIconKind kind, Color color, float strokeWidth = 1.9f)
        {
            if (kind == DashboardIconKind.None) return;

            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TranslateTransform(bounds.X, bounds.Y);
            g.ScaleTransform(bounds.Width / 24f, bounds.Height / 24f);

            using var pen = new Pen(color, strokeWidth)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            using var brush = new SolidBrush(color);

            switch (kind)
            {
                case DashboardIconKind.Revenue:
                    // Ví / tờ tiền với đồng xu
                    DrawRoundedRect(g, pen, 2.5f, 6f, 19f, 13f, 2.8f);
                    g.DrawLine(pen, 2.5f, 10f, 21.5f, 10f);
                    g.FillEllipse(brush, 15.5f, 13.5f, 2.8f, 2.8f);
                    break;

                case DashboardIconKind.Orders:
                    // Hóa đơn gọn
                    using (var path = new GraphicsPath())
                    {
                        path.AddLine(6f, 3.5f, 18f, 3.5f);
                        path.AddLine(18f, 3.5f, 18f, 20.5f);
                        path.AddLine(18f, 20.5f, 15f, 18.5f);
                        path.AddLine(15f, 18.5f, 12f, 20.5f);
                        path.AddLine(12f, 20.5f, 9f, 18.5f);
                        path.AddLine(9f, 18.5f, 6f, 20.5f);
                        path.CloseFigure();
                        g.DrawPath(pen, path);
                    }
                    g.DrawLine(pen, 9.2f, 8.5f, 14.8f, 8.5f);
                    g.DrawLine(pen, 9.2f, 12.2f, 14.8f, 12.2f);
                    g.DrawLine(pen, 9.2f, 15.6f, 12.5f, 15.6f);
                    break;

                case DashboardIconKind.Discount:
                    // Thẻ giảm giá
                    using (var tag = new GraphicsPath())
                    {
                        tag.AddLine(4f, 4f, 12.2f, 4f);
                        tag.AddLine(12.2f, 4f, 20.2f, 12f);
                        tag.AddLine(20.2f, 12f, 12.2f, 20f);
                        tag.AddLine(12.2f, 20f, 4f, 11.8f);
                        tag.CloseFigure();
                        g.DrawPath(pen, tag);
                    }
                    g.FillEllipse(brush, 7.2f, 7.2f, 2.4f, 2.4f);
                    break;

                case DashboardIconKind.Average:
                    // Mũi tên xu hướng tăng
                    g.DrawLines(pen, new[]
                    {
                        new PointF(3.5f, 16.5f),
                        new PointF(9.5f, 10.5f),
                        new PointF(13.5f, 14.2f),
                        new PointF(20.5f, 7.2f)
                    });
                    g.DrawLines(pen, new[]
                    {
                        new PointF(15.5f, 7.2f),
                        new PointF(20.5f, 7.2f),
                        new PointF(20.5f, 12.2f)
                    });
                    break;

                case DashboardIconKind.LowStock:
                    // Tam giác cảnh báo
                    using (var tri = new GraphicsPath())
                    {
                        tri.AddLine(12f, 3.6f, 21f, 19.2f);
                        tri.AddLine(21f, 19.2f, 3f, 19.2f);
                        tri.CloseFigure();
                        g.DrawPath(pen, tri);
                    }
                    g.DrawLine(pen, 12f, 9.5f, 12f, 14f);
                    g.FillEllipse(brush, 10.9f, 16f, 2.2f, 2.2f);
                    break;

                case DashboardIconKind.CheckShield:
                    g.DrawEllipse(pen, 3.5f, 3.5f, 17f, 17f);
                    g.DrawLines(pen, new[]
                    {
                        new PointF(8.2f, 12.2f),
                        new PointF(10.8f, 14.8f),
                        new PointF(15.8f, 9.5f)
                    });
                    break;

                case DashboardIconKind.Pos:
                    // Giỏ hàng POS
                    g.DrawLines(pen, new[]
                    {
                        new PointF(3f, 5f),
                        new PointF(6f, 5f),
                        new PointF(8.5f, 15.2f),
                        new PointF(19f, 15.2f),
                        new PointF(21f, 8.2f),
                        new PointF(7f, 8.2f)
                    });
                    g.FillEllipse(brush, 8.5f, 17.6f, 2.6f, 2.6f);
                    g.FillEllipse(brush, 16.5f, 17.6f, 2.6f, 2.6f);
                    break;

                case DashboardIconKind.Menu:
                    // Khay phục vụ / thực đơn
                    g.DrawArc(pen, 4.5f, 7f, 15f, 13f, 180, 180);
                    g.DrawLine(pen, 3f, 14.5f, 21f, 14.5f);
                    g.DrawLine(pen, 12f, 4.5f, 12f, 7f);
                    g.DrawLine(pen, 6f, 18.2f, 18f, 18.2f);
                    break;

                case DashboardIconKind.Customers:
                    g.DrawEllipse(pen, 7f, 4.5f, 6.5f, 6.5f);
                    g.DrawArc(pen, 3.5f, 13f, 13.5f, 9f, 180, 180);
                    g.DrawArc(pen, 14f, 5.5f, 5.2f, 5.2f, -65, 135);
                    g.DrawArc(pen, 15.5f, 13.8f, 6f, 7.5f, 240, 80);
                    break;

                case DashboardIconKind.Inventory:
                    // Thùng hàng isometric
                    g.DrawPolygon(pen, new[]
                    {
                        new PointF(12f, 3.2f),
                        new PointF(20.2f, 7.6f),
                        new PointF(20.2f, 16.4f),
                        new PointF(12f, 20.8f),
                        new PointF(3.8f, 16.4f),
                        new PointF(3.8f, 7.6f)
                    });
                    g.DrawLine(pen, 3.8f, 7.6f, 12f, 12f);
                    g.DrawLine(pen, 20.2f, 7.6f, 12f, 12f);
                    g.DrawLine(pen, 12f, 12f, 12f, 20.8f);
                    break;

                case DashboardIconKind.Reports:
                    g.DrawLine(pen, 4f, 19.5f, 20f, 19.5f);
                    g.DrawLine(pen, 6.5f, 19.5f, 6.5f, 13f);
                    g.DrawLine(pen, 12f, 19.5f, 12f, 6.5f);
                    g.DrawLine(pen, 17.5f, 19.5f, 17.5f, 10f);
                    break;

                case DashboardIconKind.Promo:
                    DrawRoundedRect(g, pen, 4f, 9.5f, 16f, 10.5f, 1.5f);
                    g.DrawLine(pen, 3f, 9.5f, 21f, 9.5f);
                    g.DrawLine(pen, 12f, 5.5f, 12f, 20f);
                    g.DrawEllipse(pen, 7.2f, 4.2f, 4.8f, 4.8f);
                    g.DrawEllipse(pen, 12f, 4.2f, 4.8f, 4.8f);
                    break;

                case DashboardIconKind.Accounts:
                    g.DrawEllipse(pen, 8.5f, 4.5f, 7f, 7f);
                    g.DrawArc(pen, 4.5f, 13.5f, 15f, 10f, 180, 180);
                    break;

                case DashboardIconKind.Roles:
                    using (var shield = new GraphicsPath())
                    {
                        shield.AddLine(12f, 3.5f, 19f, 6.2f);
                        shield.AddLine(19f, 6.2f, 19f, 12.2f);
                        shield.AddBezier(19f, 12.2f, 19f, 16.5f, 15.5f, 19.2f, 12f, 20.6f);
                        shield.AddBezier(12f, 20.6f, 8.5f, 19.2f, 5f, 16.5f, 5f, 12.2f);
                        shield.AddLine(5f, 12.2f, 5f, 6.2f);
                        shield.CloseFigure();
                        g.DrawPath(pen, shield);
                    }
                    g.DrawLines(pen, new[]
                    {
                        new PointF(9.2f, 12.2f),
                        new PointF(11.3f, 14.3f),
                        new PointF(15.2f, 10f)
                    });
                    break;

                case DashboardIconKind.Branches:
                    DrawRoundedRect(g, pen, 4.5f, 9f, 15f, 11f, 1.5f);
                    g.DrawLine(pen, 3f, 9f, 5.2f, 4.2f);
                    g.DrawLine(pen, 5.2f, 4.2f, 18.8f, 4.2f);
                    g.DrawLine(pen, 18.8f, 4.2f, 21f, 9f);
                    g.DrawRectangle(pen, 9.5f, 13.5f, 5f, 6.5f);
                    break;

                case DashboardIconKind.Shifts:
                    g.DrawEllipse(pen, 3.5f, 3.5f, 17f, 17f);
                    g.DrawLine(pen, 12f, 7.2f, 12f, 12f);
                    g.DrawLine(pen, 12f, 12f, 15.6f, 14.2f);
                    break;

                case DashboardIconKind.Schedule:
                    DrawRoundedRect(g, pen, 4f, 5.5f, 16f, 14.5f, 2f);
                    g.DrawLine(pen, 4f, 10f, 20f, 10f);
                    g.DrawLine(pen, 8.2f, 3.5f, 8.2f, 7f);
                    g.DrawLine(pen, 15.8f, 3.5f, 15.8f, 7f);
                    g.DrawLine(pen, 8.2f, 14.2f, 15.8f, 14.2f);
                    break;

                case DashboardIconKind.Refresh:
                    g.DrawArc(pen, 4.5f, 4.5f, 15f, 15f, 25, 290);
                    g.DrawLines(pen, new[]
                    {
                        new PointF(16.2f, 4.2f),
                        new PointF(19.5f, 6.8f),
                        new PointF(16.2f, 9.5f)
                    });
                    break;
            }

            g.Restore(state);
        }

        private static void DrawRoundedRect(Graphics g, Pen pen, float x, float y, float w, float h, float r)
        {
            using var path = CreateRoundedRect(new RectangleF(x, y, w, h), r);
            g.DrawPath(pen, path);
        }

        public static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0.5f)
            {
                path.AddRectangle(bounds);
                return path;
            }

            float d = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
            var arc = new RectangleF(bounds.X, bounds.Y, d, d);
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - d;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - d;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>
    /// Thẻ trắng bo góc hiện đại, viền mảnh và bóng đổ nhẹ (an toàn với child control nhờ Padding).
    /// </summary>
    public class RoundedCardPanel : Panel
    {
        private int _borderRadius = 14;
        private Color _cardColor = Color.White;
        private Color _borderColor = AppTheme.Border;
        private bool _drawSoftShadow = true;

        public RoundedCardPanel()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Padding = new Padding(16, 14, 16, 16);
        }

        [Category("Appearance"), DefaultValue(14)]
        public int BorderRadius
        {
            get => _borderRadius;
            set { _borderRadius = Math.Max(0, value); Invalidate(); }
        }

        [Category("Appearance")]
        public Color CardColor
        {
            get => _cardColor;
            set { _cardColor = value; Invalidate(); }
        }

        [Category("Appearance")]
        public Color BorderColor
        {
            get => _borderColor;
            set { _borderColor = value; Invalidate(); }
        }

        [Category("Appearance"), DefaultValue(true)]
        public bool DrawSoftShadow
        {
            get => _drawSoftShadow;
            set { _drawSoftShadow = value; Invalidate(); }
        }

        private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = Parent?.BackColor ?? AppTheme.Background;
            if (parentBg == Color.Transparent) parentBg = AppTheme.Background;
            e.Graphics.Clear(parentBg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int shadowOffset = _drawSoftShadow ? S(2) : 0;
            float radius = S(_borderRadius);

            RectangleF cardRect = new RectangleF(
                0.5f,
                0.5f,
                Math.Max(10, Width - 1.5f - shadowOffset),
                Math.Max(10, Height - 1.5f - shadowOffset));

            if (_drawSoftShadow && shadowOffset > 0)
            {
                RectangleF shadowRect = cardRect;
                shadowRect.Offset(0, shadowOffset);
                using var shadowPath = DashboardVectorIcons.CreateRoundedRect(shadowRect, radius);
                using var shadowBrush = new SolidBrush(Color.FromArgb(14, 30, 41, 59));
                g.FillPath(shadowBrush, shadowPath);
            }

            using var cardPath = DashboardVectorIcons.CreateRoundedRect(cardRect, radius);
            using (var fill = new SolidBrush(_cardColor))
                g.FillPath(fill, cardPath);

            using (var border = new Pen(_borderColor, 1f))
                g.DrawPath(border, cardPath);
        }
    }

    /// <summary>
    /// Thẻ chỉ số KPI hiện đại cho Dashboard: góc bo, icon vector nền dịu, số liệu lớn, phụ đề trạng thái, hỗ trợ hover & click.
    /// </summary>
    public class DashboardKpiCard : Control
    {
        private string _title = string.Empty;
        private string _value = "0";
        private string _subtitle = string.Empty;
        private Color _accentColor = AppTheme.Primary;
        private Color? _valueColor;
        private DashboardIconKind _iconKind = DashboardIconKind.Revenue;
        private bool _clickable;
        private bool _hovered;
        private bool _pressed;

        private readonly Font _titleFont = new("Segoe UI Semibold", 8.25F);
        private readonly Font _subFont = new("Segoe UI", 8.5F);

        public DashboardKpiCard()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            TabStop = false;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Title
        {
            get => _title;
            set { _title = value ?? string.Empty; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Value
        {
            get => _value;
            set { _value = value ?? string.Empty; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Subtitle
        {
            get => _subtitle;
            set { _subtitle = value ?? string.Empty; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color AccentColor
        {
            get => _accentColor;
            set { _accentColor = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color? ValueColor
        {
            get => _valueColor;
            set { _valueColor = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DashboardIconKind IconKind
        {
            get => _iconKind;
            set { _iconKind = value; Invalidate(); }
        }

        [DefaultValue(false)]
        public bool Clickable
        {
            get => _clickable;
            set
            {
                _clickable = value;
                Cursor = value ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_clickable && e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = Parent?.BackColor ?? AppTheme.Background;
            if (parentBg == Color.Transparent) parentBg = AppTheme.Background;
            e.Graphics.Clear(parentBg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            int shadowOffset = S(2);
            float radius = S(14);

            RectangleF cardRect = new RectangleF(
                0.5f,
                0.5f,
                Math.Max(10, Width - 1.5f),
                Math.Max(10, Height - 1.5f - shadowOffset));

            // Soft bottom shadow
            RectangleF shadowRect = cardRect;
            shadowRect.Offset(0, shadowOffset);
            using (var shadowPath = DashboardVectorIcons.CreateRoundedRect(shadowRect, radius))
            using (var shadowBrush = new SolidBrush(Color.FromArgb(_hovered && _clickable ? 22 : 13, 30, 41, 59)))
                g.FillPath(shadowBrush, shadowPath);

            Color cardBg = _pressed
                ? BlendColor(Color.White, _accentColor, 0.08f)
                : (_hovered && _clickable ? BlendColor(Color.White, _accentColor, 0.035f) : Color.White);
            Color borderColor = (_hovered && _clickable)
                ? BlendColor(AppTheme.Border, _accentColor, 0.55f)
                : AppTheme.Border;

            using var cardPath = DashboardVectorIcons.CreateRoundedRect(cardRect, radius);
            using (var bgBrush = new SolidBrush(cardBg))
                g.FillPath(bgBrush, cardPath);
            using (var borderPen = new Pen(borderColor, 1f))
                g.DrawPath(borderPen, cardPath);

            // Top row: icon badge on top-right, uppercase title on left
            int padX = S(14);
            int padY = S(12);
            int badgeSize = S(32);

            // Subtle accent bar at left edge
            RectangleF accentStrip = new RectangleF(cardRect.X + S(1), cardRect.Y + S(14), S(3), cardRect.Height - S(28));
            using (var stripPath = DashboardVectorIcons.CreateRoundedRect(accentStrip, S(2)))
            using (var stripBrush = new SolidBrush(_accentColor))
                g.FillPath(stripBrush, stripPath);

            RectangleF badgeRect = new RectangleF(cardRect.Right - padX - badgeSize, padY - S(1), badgeSize, badgeSize);
            using (var badgePath = DashboardVectorIcons.CreateRoundedRect(badgeRect, S(9)))
            using (var badgeBrush = new SolidBrush(Color.FromArgb(24, _accentColor)))
                g.FillPath(badgeBrush, badgePath);

            float iconPad = badgeSize * 0.24f;
            DashboardVectorIcons.Draw(g, RectangleF.Inflate(badgeRect, -iconPad, -iconPad), _iconKind, _accentColor, 1.85f);

            int textX = padX + S(4);
            int titleW = Math.Max(40, (int)badgeRect.Left - textX - S(8));
            Rectangle titleRect = new Rectangle(textX, padY + S(4), titleW, S(20));
            TextRenderer.DrawText(g, _title, _titleFont, titleRect, AppTheme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            // Hero value spanning full card inner width
            int valW = Math.Max(40, Width - textX - padX);
            string displayValue = string.IsNullOrEmpty(_value) ? "—" : _value;
            float fontSize = 16.5f;
            Font valFont = new Font(AppTheme.FontFamily, fontSize, FontStyle.Bold);
            try
            {
                while (fontSize > 11.5f && TextRenderer.MeasureText(displayValue, valFont).Width > valW)
                {
                    valFont.Dispose();
                    fontSize -= 1f;
                    valFont = new Font(AppTheme.FontFamily, fontSize, FontStyle.Bold);
                }

                Rectangle valRect = new Rectangle(textX, padY + S(26), valW, S(30));
                Color valCol = _valueColor ?? AppTheme.Text;
                TextRenderer.DrawText(g, displayValue, valFont, valRect, valCol,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
            finally
            {
                valFont.Dispose();
            }

            // Bottom subtitle + clickable chevron
            if (!string.IsNullOrEmpty(_subtitle))
            {
                int subY = Height - shadowOffset - S(25);
                int arrowW = _clickable ? S(18) : 0;
                Rectangle subRect = new Rectangle(textX, subY, Math.Max(40, Width - textX - padX - arrowW), S(18));
                Color subColor = (_hovered && _clickable) ? _accentColor : AppTheme.TextMuted;
                TextRenderer.DrawText(g, _subtitle, _subFont, subRect, subColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

                if (_clickable)
                {
                    Rectangle arrowRect = new Rectangle(Width - padX - S(16), subY, S(16), S(18));
                    TextRenderer.DrawText(g, "→", _subFont, arrowRect, _hovered ? _accentColor : AppTheme.TextMuted,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
        }

        private static Color BlendColor(Color a, Color b, float t) => Color.FromArgb(
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _subFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Ô truy cập nhanh hiện đại (icon vector, tiêu đề, mô tả ngắn, huy hiệu phím tắt).
    /// </summary>
    public class DashboardActionTile : Control
    {
        private string _title = string.Empty;
        private string _subtitle = string.Empty;
        private string _shortcutHint = string.Empty;
        private DashboardIconKind _iconKind = DashboardIconKind.Pos;
        private bool _isPrimary;
        private bool _hovered;
        private bool _pressed;

        private readonly Font _titleFont = new("Segoe UI Semibold", 10.5F);
        private readonly Font _subFont = new("Segoe UI", 8.5F);
        private readonly Font _badgeFont = new("Segoe UI Semibold", 7.75F);

        public DashboardActionTile()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Title
        {
            get => _title;
            set { _title = value ?? string.Empty; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Subtitle
        {
            get => _subtitle;
            set { _subtitle = value ?? string.Empty; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ShortcutHint
        {
            get => _shortcutHint;
            set { _shortcutHint = value ?? string.Empty; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DashboardIconKind IconKind
        {
            get => _iconKind;
            set { _iconKind = value; Invalidate(); }
        }

        [DefaultValue(false)]
        public bool IsPrimary
        {
            get => _isPrimary;
            set { _isPrimary = value; Invalidate(); }
        }

        private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = Parent?.BackColor ?? AppTheme.Background;
            if (parentBg == Color.Transparent) parentBg = AppTheme.Background;
            e.Graphics.Clear(parentBg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            int shadowOffset = S(2);
            float radius = S(12);
            RectangleF rect = new RectangleF(0.5f, 0.5f, Math.Max(10, Width - 1.5f), Math.Max(10, Height - 1.5f - shadowOffset));

            RectangleF shadowRect = rect;
            shadowRect.Offset(0, shadowOffset);
            using (var sp = DashboardVectorIcons.CreateRoundedRect(shadowRect, radius))
            using (var sb = new SolidBrush(Color.FromArgb(_hovered ? 24 : 12, 30, 41, 59)))
                g.FillPath(sb, sp);

            using var path = DashboardVectorIcons.CreateRoundedRect(rect, radius);

            if (_isPrimary)
            {
                Color c1 = _pressed ? AppTheme.PrimaryDarker : (_hovered ? AppTheme.PrimaryDark : AppTheme.Primary);
                Color c2 = _pressed ? AppTheme.PrimaryDarker : (_hovered ? AppTheme.PrimaryDarker : AppTheme.PrimaryDark);
                using var fill = new LinearGradientBrush(rect, c1, c2, 20f);
                g.FillPath(fill, path);
            }
            else
            {
                Color bg = _pressed ? AppTheme.PrimarySelect : (_hovered ? AppTheme.PrimaryLight : Color.White);
                Color bdr = _hovered ? AppTheme.PrimarySoft : AppTheme.Border;
                using (var fill = new SolidBrush(bg))
                    g.FillPath(fill, path);
                using (var border = new Pen(bdr, 1f))
                    g.DrawPath(border, path);
            }

            // Left icon container
            int iconBox = S(40);
            int pad = S(14);
            RectangleF iconRect = new RectangleF(pad, rect.Y + (rect.Height - iconBox) / 2f, iconBox, iconBox);
            using (var iconPath = DashboardVectorIcons.CreateRoundedRect(iconRect, S(10)))
            {
                Color iconBg = _isPrimary
                    ? Color.FromArgb(42, Color.White)
                    : (_hovered ? Color.FromArgb(26, AppTheme.Primary) : AppTheme.PrimaryLight);
                using var iconBrush = new SolidBrush(iconBg);
                g.FillPath(iconBrush, iconPath);
            }

            float inset = iconBox * 0.25f;
            DashboardVectorIcons.Draw(g, RectangleF.Inflate(iconRect, -inset, -inset), _iconKind,
                _isPrimary ? Color.White : AppTheme.Primary, 1.9f);

            // Right shortcut pill or chevron
            int rightReserve = S(18);
            if (!string.IsNullOrEmpty(_shortcutHint))
            {
                Size hintSz = TextRenderer.MeasureText(_shortcutHint, _badgeFont);
                int pillW = Math.Max(S(28), hintSz.Width + S(12));
                int pillH = S(22);
                RectangleF pill = new RectangleF(rect.Right - S(12) - pillW, rect.Y + S(12), pillW, pillH);
                using var pillPath = DashboardVectorIcons.CreateRoundedRect(pill, S(6));
                Color pillBg = _isPrimary ? Color.FromArgb(45, Color.White) : AppTheme.Background;
                Color pillFg = _isPrimary ? Color.White : AppTheme.TextMuted;
                using (var pb = new SolidBrush(pillBg))
                    g.FillPath(pb, pillPath);
                TextRenderer.DrawText(g, _shortcutHint, _badgeFont, Rectangle.Round(pill), pillFg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                rightReserve = pillW + S(16);
            }

            int textX = (int)iconRect.Right + S(12);
            int textW = Math.Max(40, Width - textX - rightReserve - S(4));
            int textTop = (int)rect.Y + (int)((rect.Height - S(38)) / 2f);

            TextRenderer.DrawText(g, _title, _titleFont, new Rectangle(textX, textTop, textW, S(20)),
                _isPrimary ? Color.White : AppTheme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            if (!string.IsNullOrEmpty(_subtitle))
            {
                Color subCol = _isPrimary ? Color.FromArgb(245, 220, 236) : AppTheme.TextMuted;
                TextRenderer.DrawText(g, _subtitle, _subFont, new Rectangle(textX, textTop + S(20), textW, S(18)),
                    subCol,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _subFont.Dispose();
                _badgeFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>Thanh chọn nhanh dạng viên nang (segmented control) cho bộ lọc kỳ báo cáo hoặc loại biểu đồ.</summary>
    public class SegmentedPillBar : Control
    {
        private readonly List<(string Key, string Label, Rectangle Bounds)> _items = new();
        private string _selectedKey = string.Empty;
        private int _hoverIndex = -1;
        private readonly Font _font = new("Segoe UI", 9F);
        private readonly Font _boldFont = new("Segoe UI Semibold", 9F);

        public event EventHandler<string>? SelectedKeyChanged;

        public SegmentedPillBar()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            TabStop = false;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SelectedKey
        {
            get => _selectedKey;
            set
            {
                if (_selectedKey == value) return;
                _selectedKey = value ?? string.Empty;
                Invalidate();
            }
        }

        public void SetItems(IEnumerable<(string Key, string Label)> items, string? selectedKey = null)
        {
            _items.Clear();
            foreach (var (key, label) in items)
                _items.Add((key, label, Rectangle.Empty));

            if (selectedKey != null)
                _selectedKey = selectedKey;
            else if (_items.Count > 0 && !_items.Any(i => i.Key == _selectedKey))
                _selectedKey = _items[0].Key;

            RecalculateLayout();
        }

        private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

        private void RecalculateLayout()
        {
            int pad = S(3);
            int h = Math.Max(S(26), Height - pad * 2);
            int x = pad;

            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                int textW = TextRenderer.MeasureText(item.Label, _boldFont).Width;
                int w = textW + S(18);
                _items[i] = (item.Key, item.Label, new Rectangle(x, pad, w, h));
                x += w + S(2);
            }

            int desiredWidth = Math.Max(S(80), x + pad - S(2));
            if (Width != desiredWidth)
                Width = desiredWidth;

            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RecalculateLayout();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = Parent?.BackColor ?? AppTheme.Background;
            if (parentBg == Color.Transparent) parentBg = AppTheme.Background;
            e.Graphics.Clear(parentBg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF track = new RectangleF(0.5f, 0.5f, Math.Max(10, Width - 1.5f), Math.Max(10, Height - 1.5f));
            using (var trackPath = DashboardVectorIcons.CreateRoundedRect(track, S(10)))
            using (var trackBrush = new SolidBrush(Color.FromArgb(238, 234, 241)))
            using (var trackBorder = new Pen(AppTheme.Border, 1f))
            {
                g.FillPath(trackBrush, trackPath);
                g.DrawPath(trackBorder, trackPath);
            }

            for (int i = 0; i < _items.Count; i++)
            {
                var (key, label, bounds) = _items[i];
                bool active = key == _selectedKey;
                bool hovered = i == _hoverIndex;

                if (active)
                {
                    using var pillPath = DashboardVectorIcons.CreateRoundedRect(bounds, S(8));
                    using var fill = new SolidBrush(Color.White);
                    using var border = new Pen(AppTheme.PrimarySoft, 1f);
                    g.FillPath(fill, pillPath);
                    g.DrawPath(border, pillPath);
                }
                else if (hovered)
                {
                    using var pillPath = DashboardVectorIcons.CreateRoundedRect(bounds, S(8));
                    using var fill = new SolidBrush(Color.FromArgb(140, Color.White));
                    g.FillPath(fill, pillPath);
                }

                TextRenderer.DrawText(g, label, active ? _boldFont : _font, bounds,
                    active ? AppTheme.PrimaryDarker : (hovered ? AppTheme.Text : AppTheme.TextMuted),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = _items.FindIndex(i => i.Bounds.Contains(e.Location));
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
            int hit = _items.FindIndex(i => i.Bounds.Contains(e.Location));
            if (hit >= 0)
            {
                string key = _items[hit].Key;
                if (key != _selectedKey)
                {
                    _selectedKey = key;
                    Invalidate();
                    SelectedKeyChanged?.Invoke(this, key);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _font.Dispose();
                _boldFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
