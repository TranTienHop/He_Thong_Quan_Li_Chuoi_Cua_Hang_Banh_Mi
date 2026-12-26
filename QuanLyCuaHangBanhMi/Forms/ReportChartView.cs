using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Controls;
using QuanLyCuaHangBanhMi.Data;
using QuanLyCuaHangBanhMi.UI;

namespace QuanLyCuaHangBanhMi.Forms
{
    public enum ReportChartType
    {
        Bar,
        Line,
        HorizontalBar,
        Pie
    }

    /// <summary>
    /// Custom UserControl vẽ biểu đồ hiện đại bằng GDI+ (Anti-alias, High DPI, không phụ thuộc thư viện ngoài).
    /// Hỗ trợ hover tooltip tương tác và xuất ảnh PNG/JPEG chất lượng cao.
    /// </summary>
    public partial class ReportChartView : UserControl
    {
        private sealed record HitTarget(
            int Index,
            RectangleF Bounds,
            PointF TooltipAnchor,
            ReportService.ChartPoint Point,
            double Percent = 0,
            bool IsPie = false,
            PointF PieCenter = default,
            float InnerRadius = 0,
            float OuterRadius = 0,
            float StartAngle = 0,
            float SweepAngle = 0);

        private readonly List<HitTarget> _hitTargets = new();
        private int _hoverIndex = -1;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Title { get; set; } = L.T("Biểu Đồ Thống Kê");

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Subtitle { get; set; } = "";

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ReportChartType ChartType { get; set; } = ReportChartType.Bar;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public List<ReportService.ChartPoint> DataPoints { get; set; } = new List<ReportService.ChartPoint>();

        public ReportChartView()
        {
            InitializeComponent();
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            DrawChart(e.Graphics, ClientRectangle, interactive: true);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitTest(e.Location);
            if (hit != _hoverIndex)
            {
                _hoverIndex = hit;
                Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            else if (hit >= 0)
            {
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        private int HitTest(Point pt)
        {
            foreach (HitTarget target in _hitTargets)
            {
                if (target.IsPie)
                {
                    float dx = pt.X - target.PieCenter.X;
                    float dy = pt.Y - target.PieCenter.Y;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist < target.InnerRadius || dist > target.OuterRadius) continue;

                    double angle = Math.Atan2(dy, dx) * 180.0 / Math.PI; // -180..180, 0 at 3 o'clock
                    if (angle < -90) angle += 360.0; // align with startAngle = -90..270
                    if (angle >= target.StartAngle && angle <= target.StartAngle + target.SweepAngle)
                        return target.Index;
                }
                else if (target.Bounds.Contains(pt))
                {
                    return target.Index;
                }
            }
            return -1;
        }

        public void DrawChart(Graphics g, Rectangle bounds) => DrawChart(g, bounds, interactive: false);

        private void DrawChart(Graphics g, Rectangle bounds, bool interactive)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            if (interactive)
                _hitTargets.Clear();

            using (var bgBrush = new SolidBrush(BackColor))
                g.FillRectangle(bgBrush, bounds);

            int topOffset = bounds.Y;
            bool hasTitle = !string.IsNullOrWhiteSpace(Title);
            bool hasSub = !string.IsNullOrWhiteSpace(Subtitle);

            if (hasTitle || hasSub)
            {
                topOffset += 14;
                if (hasTitle)
                {
                    using var titleFont = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
                    using var titleBrush = new SolidBrush(AppTheme.Text);
                    SizeF titleSize = g.MeasureString(Title, titleFont);
                    g.DrawString(Title, titleFont, titleBrush, bounds.X + 18, topOffset);
                    topOffset += (int)Math.Ceiling(titleSize.Height) + 2;
                }
                if (hasSub)
                {
                    using var subFont = new Font("Segoe UI", 8.75F, FontStyle.Regular);
                    using var subBrush = new SolidBrush(AppTheme.TextMuted);
                    g.DrawString(Subtitle, subFont, subBrush, bounds.X + 18, topOffset);
                    topOffset += 20;
                }
                else
                {
                    topOffset += 6;
                }
            }
            else
            {
                topOffset += 8;
            }

            if (DataPoints == null || DataPoints.Count == 0)
            {
                using var noDataFont = new Font("Segoe UI", 10.5F, FontStyle.Italic);
                using var noDataBrush = new SolidBrush(AppTheme.TextMuted);
                string noDataText = L.T("Không có dữ liệu trong khoảng thời gian đã chọn");
                var textBounds = new Rectangle(bounds.X + 24, topOffset, Math.Max(40, bounds.Width - 48), Math.Max(40, bounds.Bottom - topOffset - 16));
                TextRenderer.DrawText(g, noDataText, noDataFont, textBounds, AppTheme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }

            int leftMargin = ChartType is ReportChartType.Bar or ReportChartType.Line ? 54 : 18;
            int rightMargin = ChartType is ReportChartType.Bar or ReportChartType.Line ? 20 : 18;
            int bottomMargin = ChartType is ReportChartType.Bar or ReportChartType.Line ? 34 : 14;
            int topPad = ChartType is ReportChartType.Bar or ReportChartType.Line ? 16 : 8;

            Rectangle plotArea = new Rectangle(
                bounds.X + leftMargin,
                topOffset + topPad,
                bounds.Width - leftMargin - rightMargin,
                bounds.Height - (topOffset - bounds.Y) - topPad - bottomMargin
            );

            if (plotArea.Width <= 50 || plotArea.Height <= 50) return;

            int activeHover = interactive ? _hoverIndex : -1;

            switch (ChartType)
            {
                case ReportChartType.Bar:
                    DrawBarChart(g, plotArea, activeHover, interactive);
                    break;
                case ReportChartType.Line:
                    DrawLineChart(g, plotArea, activeHover, interactive);
                    break;
                case ReportChartType.HorizontalBar:
                    DrawHorizontalBarChart(g, plotArea, activeHover, interactive);
                    break;
                case ReportChartType.Pie:
                    DrawPieChart(g, plotArea, activeHover, interactive);
                    break;
            }

            if (interactive && activeHover >= 0 && activeHover < _hitTargets.Count)
            {
                HitTarget? hovered = _hitTargets.Find(h => h.Index == activeHover);
                if (hovered != null)
                    DrawHoverTooltip(g, bounds, hovered);
            }
        }

        #region ====================== 1. BIỂU ĐỒ CỘT (BAR CHART) ======================

        private void DrawBarChart(Graphics g, Rectangle plotArea, int activeHover, bool recordHits)
        {
            decimal maxValue = 0;
            foreach (var pt in DataPoints)
            {
                if (pt.Value > maxValue) maxValue = pt.Value;
            }
            if (maxValue <= 0) maxValue = 1;

            decimal yMax = GetNiceMax(maxValue);

            int gridSteps = 4;
            using var gridPen = new Pen(Color.FromArgb(236, 239, 244), 1f) { DashStyle = DashStyle.Dash };
            using var axisPen = new Pen(AppTheme.Border, 1.2f);
            using var labelFont = new Font("Segoe UI", 8.25F);
            using var labelBrush = new SolidBrush(AppTheme.TextMuted);
            using var valFont = new Font("Segoe UI Semibold", 8F);

            for (int i = 0; i <= gridSteps; i++)
            {
                decimal v = (yMax / gridSteps) * i;
                float y = plotArea.Bottom - (float)((double)v / (double)yMax * plotArea.Height);
                g.DrawLine(gridPen, plotArea.Left, y, plotArea.Right, y);

                string yText = FormatCompact(v);
                SizeF sz = g.MeasureString(yText, labelFont);
                g.DrawString(yText, labelFont, labelBrush, plotArea.Left - sz.Width - 6, y - sz.Height / 2);
            }

            g.DrawLine(axisPen, plotArea.Left, plotArea.Bottom, plotArea.Right, plotArea.Bottom);

            int count = DataPoints.Count;
            float totalGap = plotArea.Width / (float)count;
            float barWidth = Math.Max(8f, Math.Min(totalGap * 0.62f, 44f));

            // Tính bước nhảy nhãn X dựa trên bề rộng chữ thực tế
            float sampleLabelW = 42f;
            foreach (var pt in DataPoints)
                sampleLabelW = Math.Max(sampleLabelW, g.MeasureString(pt.Label, labelFont).Width + 10f);
            int labelStep = Math.Max(1, (int)Math.Ceiling((count * sampleLabelW) / Math.Max(1, plotArea.Width)));

            for (int i = 0; i < count; i++)
            {
                var pt = DataPoints[i];
                float barH = (float)((double)pt.Value / (double)yMax * plotArea.Height);
                float cx = plotArea.Left + (i + 0.5f) * totalGap;
                float x = cx - barWidth / 2f;
                float y = plotArea.Bottom - barH;
                bool isHovered = i == activeHover;

                Color baseColor = pt.Color.IsEmpty ? AppTheme.Primary : pt.Color;
                Color topColor = isHovered ? ControlPaint.Dark(baseColor, 0.08f) : baseColor;
                Color bottomColor = isHovered ? baseColor : Blend(baseColor, Color.White, 0.24f);

                if (barH > 1.5f)
                {
                    RectangleF barRect = new RectangleF(x, y, barWidth, barH);
                    float radius = Math.Min(5.5f, Math.Min(barWidth / 2f, barH));
                    using var barPath = CreateTopRoundedRect(barRect, radius);
                    using var barBrush = new LinearGradientBrush(
                        new PointF(x, y),
                        new PointF(x, plotArea.Bottom + 1),
                        topColor,
                        bottomColor);
                    g.FillPath(barBrush, barPath);
                }

                if (recordHits)
                {
                    RectangleF hitRect = new RectangleF(plotArea.Left + i * totalGap, plotArea.Top, totalGap, plotArea.Height);
                    _hitTargets.Add(new HitTarget(i, hitRect, new PointF(cx, Math.Max(plotArea.Top + 10, y)), pt));
                }

                if ((count <= 12 && barWidth >= 18f) || isHovered)
                {
                    string vText = FormatCompact(pt.Value);
                    SizeF vSz = g.MeasureString(vText, valFont);
                    using var valBrush = new SolidBrush(isHovered ? AppTheme.PrimaryDarker : AppTheme.Text);
                    g.DrawString(vText, valFont, valBrush, cx - vSz.Width / 2f, Math.Max(plotArea.Top - 14, y - vSz.Height - 2));
                }

                if (i % labelStep == 0 || i == count - 1)
                {
                    // Tránh nhãn cuối đụng nhãn ngay trước nó
                    if (i == count - 1 && count > 1 && (count - 1) % labelStep != 0 && ((count - 1) % labelStep) < labelStep * 0.6f)
                        continue;

                    SizeF xSz = g.MeasureString(pt.Label, labelFont);
                    float lx = Math.Clamp(cx - xSz.Width / 2f, plotArea.Left - 8, plotArea.Right - xSz.Width + 8);
                    g.DrawString(pt.Label, labelFont, labelBrush, lx, plotArea.Bottom + 6);
                }
            }
        }

        #endregion

        #region ====================== 2. BIỂU ĐỒ ĐƯỜNG (LINE CHART) ======================

        private void DrawLineChart(Graphics g, Rectangle plotArea, int activeHover, bool recordHits)
        {
            decimal maxValue = 0;
            foreach (var pt in DataPoints)
            {
                if (pt.Value > maxValue) maxValue = pt.Value;
            }
            if (maxValue <= 0) maxValue = 1;

            decimal yMax = GetNiceMax(maxValue);
            int gridSteps = 4;
            using var gridPen = new Pen(Color.FromArgb(236, 239, 244), 1f) { DashStyle = DashStyle.Dash };
            using var axisPen = new Pen(AppTheme.Border, 1.2f);
            using var labelFont = new Font("Segoe UI", 8.25F);
            using var labelBrush = new SolidBrush(AppTheme.TextMuted);
            using var valFont = new Font("Segoe UI Semibold", 8F);

            for (int i = 0; i <= gridSteps; i++)
            {
                decimal v = (yMax / gridSteps) * i;
                float y = plotArea.Bottom - (float)((double)v / (double)yMax * plotArea.Height);
                g.DrawLine(gridPen, plotArea.Left, y, plotArea.Right, y);

                string yText = FormatCompact(v);
                SizeF sz = g.MeasureString(yText, labelFont);
                g.DrawString(yText, labelFont, labelBrush, plotArea.Left - sz.Width - 6, y - sz.Height / 2);
            }

            g.DrawLine(axisPen, plotArea.Left, plotArea.Bottom, plotArea.Right, plotArea.Bottom);

            int count = DataPoints.Count;
            PointF[] points = new PointF[count];

            if (count == 1)
            {
                float x = plotArea.Left + plotArea.Width / 2f;
                float y = plotArea.Bottom - (float)((double)DataPoints[0].Value / (double)yMax * plotArea.Height);
                points[0] = new PointF(x, y);

                using (var guidePen = new Pen(Color.FromArgb(70, AppTheme.Primary), 1.5f) { DashStyle = DashStyle.Dot })
                    g.DrawLine(guidePen, x, y, x, plotArea.Bottom);

                using (var halo = new SolidBrush(Color.FromArgb(40, AppTheme.Primary)))
                    g.FillEllipse(halo, x - 11f, y - 11f, 22f, 22f);
                using (var fill = new SolidBrush(Color.White))
                    g.FillEllipse(fill, x - 5f, y - 5f, 10f, 10f);
                using (var ring = new Pen(AppTheme.Primary, 2.5f))
                    g.DrawEllipse(ring, x - 5f, y - 5f, 10f, 10f);

                string vText = FormatCompact(DataPoints[0].Value);
                SizeF vSz = g.MeasureString(vText, valFont);
                using var valBrush = new SolidBrush(AppTheme.Text);
                g.DrawString(vText, valFont, valBrush, x - vSz.Width / 2f, y - vSz.Height - 8);

                SizeF xSz = g.MeasureString(DataPoints[0].Label, labelFont);
                g.DrawString(DataPoints[0].Label, labelFont, labelBrush, x - xSz.Width / 2f, plotArea.Bottom + 6);

                if (recordHits)
                    _hitTargets.Add(new HitTarget(0, new RectangleF(plotArea.Left, plotArea.Top, plotArea.Width, plotArea.Height), points[0], DataPoints[0]));
                return;
            }

            float totalGap = plotArea.Width / (float)(count - 1);
            float sampleLabelW = 42f;
            foreach (var pt in DataPoints)
                sampleLabelW = Math.Max(sampleLabelW, g.MeasureString(pt.Label, labelFont).Width + 10f);
            int labelStep = Math.Max(1, (int)Math.Ceiling((count * sampleLabelW) / Math.Max(1, plotArea.Width)));

            for (int i = 0; i < count; i++)
            {
                float x = plotArea.Left + i * totalGap;
                float y = plotArea.Bottom - (float)((double)DataPoints[i].Value / (double)yMax * plotArea.Height);
                points[i] = new PointF(x, y);

                if (recordHits)
                {
                    float sliceW = totalGap;
                    float sliceX = Math.Max(plotArea.Left, x - sliceW / 2f);
                    float sliceRight = Math.Min(plotArea.Right, x + sliceW / 2f);
                    _hitTargets.Add(new HitTarget(i, new RectangleF(sliceX, plotArea.Top, Math.Max(6f, sliceRight - sliceX), plotArea.Height), points[i], DataPoints[i]));
                }

                if (i % labelStep == 0 || i == count - 1)
                {
                    if (i == count - 1 && (count - 1) % labelStep != 0 && ((count - 1) % labelStep) < labelStep * 0.6f)
                        continue;

                    SizeF xSz = g.MeasureString(DataPoints[i].Label, labelFont);
                    float lx = Math.Clamp(x - xSz.Width / 2f, plotArea.Left - 8, plotArea.Right - xSz.Width + 8);
                    g.DrawString(DataPoints[i].Label, labelFont, labelBrush, lx, plotArea.Bottom + 6);
                }
            }

            // Vùng gradient dưới đường biểu đồ
            using (var areaPath = new GraphicsPath())
            {
                areaPath.AddLines(points);
                areaPath.AddLine(points[^1].X, points[^1].Y, points[^1].X, plotArea.Bottom);
                areaPath.AddLine(points[^1].X, plotArea.Bottom, points[0].X, plotArea.Bottom);
                areaPath.CloseFigure();

                using var areaBrush = new LinearGradientBrush(
                    new PointF(0, plotArea.Top),
                    new PointF(0, plotArea.Bottom + 1),
                    Color.FromArgb(56, AppTheme.Primary),
                    Color.FromArgb(4, AppTheme.Primary));
                g.FillPath(areaBrush, areaPath);
            }

            // Crosshair dọc khi hover
            if (activeHover >= 0 && activeHover < count)
            {
                PointF hp = points[activeHover];
                using var crossPen = new Pen(Color.FromArgb(110, AppTheme.PrimarySoft), 1.2f) { DashStyle = DashStyle.Dash };
                g.DrawLine(crossPen, hp.X, plotArea.Top, hp.X, plotArea.Bottom);
            }

            using (var linePen = new Pen(AppTheme.Primary, 2.5f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLines(linePen, points);

            // Điểm mốc
            bool showAllDots = count <= 18;
            using var pointBrush = new SolidBrush(Color.White);
            using var pointPen = new Pen(AppTheme.Primary, 2.2f);
            for (int i = 0; i < count; i++)
            {
                bool isHovered = i == activeHover;
                if (!showAllDots && !isHovered && i != 0 && i != count - 1) continue;

                float r = isHovered ? 5f : (showAllDots ? 3.5f : 3f);
                if (isHovered)
                {
                    using var halo = new SolidBrush(Color.FromArgb(45, AppTheme.Primary));
                    g.FillEllipse(halo, points[i].X - 9f, points[i].Y - 9f, 18f, 18f);
                }

                g.FillEllipse(pointBrush, points[i].X - r, points[i].Y - r, r * 2f, r * 2f);
                g.DrawEllipse(pointPen, points[i].X - r, points[i].Y - r, r * 2f, r * 2f);

                if (count <= 12)
                {
                    string vText = FormatCompact(DataPoints[i].Value);
                    SizeF vSz = g.MeasureString(vText, valFont);
                    using var valBrush = new SolidBrush(AppTheme.Text);
                    g.DrawString(vText, valFont, valBrush, points[i].X - vSz.Width / 2f, Math.Max(plotArea.Top - 14, points[i].Y - vSz.Height - 5));
                }
            }
        }

        #endregion

        #region ====================== 3. BIỂU ĐỒ CỘT NGANG (HORIZONTAL BAR) ======================

        private void DrawHorizontalBarChart(Graphics g, Rectangle plotArea, int activeHover, bool recordHits)
        {
            decimal maxValue = 0;
            foreach (var pt in DataPoints)
            {
                if (pt.Value > maxValue) maxValue = pt.Value;
            }
            if (maxValue <= 0) maxValue = 1;

            int count = Math.Min(DataPoints.Count, 10);
            float rowHeight = plotArea.Height / (float)count;
            float barHeight = Math.Max(12f, Math.Min(rowHeight * 0.56f, 24f));

            float nameWidth = Math.Clamp(plotArea.Width * 0.36f, 100f, 210f);
            float valWidth = 82f;
            float barAreaX = plotArea.Left + nameWidth + 10f;
            float barAreaWidth = Math.Max(40f, plotArea.Right - barAreaX - valWidth);

            using var nameFont = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            using var nameBoldFont = new Font("Segoe UI Semibold", 8.75F);
            using var nameBrush = new SolidBrush(AppTheme.Text);
            using var valFont = new Font("Segoe UI Semibold", 8.5F);
            using var valBrush = new SolidBrush(AppTheme.Text);
            using var rankFont = new Font("Segoe UI", 7.75F, FontStyle.Bold);
            using var trackBrush = new SolidBrush(Color.FromArgb(243, 244, 246));

            for (int i = 0; i < count; i++)
            {
                var pt = DataPoints[i];
                float yCenter = plotArea.Top + (i + 0.5f) * rowHeight;
                float yBar = yCenter - barHeight / 2f;
                bool isHovered = i == activeHover;

                if (isHovered)
                {
                    RectangleF rowBg = new RectangleF(plotArea.Left - 4, plotArea.Top + i * rowHeight + 1, plotArea.Width + 8, rowHeight - 2);
                    using var rowPath = DashboardVectorIcons.CreateRoundedRect(rowBg, 6f);
                    using var rowFill = new SolidBrush(AppTheme.PrimaryLight);
                    g.FillPath(rowFill, rowPath);
                }

                // Huy hiệu thứ hạng bo góc
                Color badgeColor = i == 0 ? Color.FromArgb(245, 158, 11) :
                                   i == 1 ? Color.FromArgb(148, 163, 184) :
                                   i == 2 ? Color.FromArgb(217, 119, 6) : Color.FromArgb(238, 242, 246);
                Color badgeTextColor = i < 3 ? Color.White : AppTheme.TextMuted;

                RectangleF badgeRect = new RectangleF(plotArea.Left, yCenter - 10f, 24f, 20f);
                using (var badgePath = DashboardVectorIcons.CreateRoundedRect(badgeRect, 6f))
                using (var badgeBrush = new SolidBrush(badgeColor))
                    g.FillPath(badgeBrush, badgePath);

                TextRenderer.DrawText(g, $"#{i + 1}", rankFont, Rectangle.Round(badgeRect), badgeTextColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                // Tên món
                Rectangle nameRect = new Rectangle((int)(plotArea.Left + 30), (int)(yCenter - 10), (int)(nameWidth - 34), 20);
                TextRenderer.DrawText(g, pt.Label, isHovered ? nameBoldFont : nameFont, nameRect, AppTheme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

                // Đường nền (track)
                RectangleF trackRect = new RectangleF(barAreaX, yBar, barAreaWidth, barHeight);
                using (var trackPath = DashboardVectorIcons.CreateRoundedRect(trackRect, barHeight / 2f))
                    g.FillPath(trackBrush, trackPath);

                // Thanh giá trị
                float barW = Math.Max((float)((double)pt.Value / (double)maxValue * barAreaWidth), Math.Min(barHeight, 10f));
                Color barCol = pt.Color.IsEmpty ? AppTheme.Primary : pt.Color;
                if (isHovered) barCol = ControlPaint.Dark(barCol, 0.08f);
                RectangleF barRect = new RectangleF(barAreaX, yBar, barW, barHeight);
                using (var barPath = DashboardVectorIcons.CreateRoundedRect(barRect, barHeight / 2f))
                using (var barBrush = new SolidBrush(barCol))
                    g.FillPath(barBrush, barPath);

                // Giá trị bên phải
                Rectangle valRect = new Rectangle((int)(barAreaX + barAreaWidth + 8), (int)(yCenter - 10), (int)(valWidth - 8), 20);
                TextRenderer.DrawText(g, pt.FormattedValue, valFont, valRect, isHovered ? AppTheme.PrimaryDarker : AppTheme.Text,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

                if (recordHits)
                {
                    RectangleF hitRect = new RectangleF(plotArea.Left, plotArea.Top + i * rowHeight, plotArea.Width, rowHeight);
                    _hitTargets.Add(new HitTarget(i, hitRect, new PointF(barAreaX + barW, yCenter), pt));
                }
            }
        }

        #endregion

        #region ====================== 4. BIỂU ĐỒ TRÒN / DONUT (PIE CHART) ======================

        private void DrawPieChart(Graphics g, Rectangle plotArea, int activeHover, bool recordHits)
        {
            decimal total = 0;
            foreach (var pt in DataPoints) total += pt.Value;
            if (total <= 0) return;

            bool stackVertical = plotArea.Width < 360 && plotArea.Height >= 220;

            Rectangle pieRect;
            Rectangle legendRect;

            if (stackVertical)
            {
                int pieAreaH = (int)(plotArea.Height * 0.54f);
                int pieDiameter = Math.Max(90, Math.Min(plotArea.Width - 24, pieAreaH - 8));
                pieRect = new Rectangle(
                    plotArea.Left + (plotArea.Width - pieDiameter) / 2,
                    plotArea.Top + Math.Max(2, (pieAreaH - pieDiameter) / 2),
                    pieDiameter,
                    pieDiameter);
                legendRect = new Rectangle(
                    plotArea.Left + 4,
                    pieRect.Bottom + 10,
                    plotArea.Width - 8,
                    Math.Max(30, plotArea.Bottom - (pieRect.Bottom + 10)));
            }
            else
            {
                int legendWidth = Math.Clamp((int)(plotArea.Width * 0.48f), 140, 260);
                int pieDiameter = Math.Max(90, Math.Min(plotArea.Height - 14, plotArea.Width - legendWidth - 26));
                pieRect = new Rectangle(
                    plotArea.Left + 8,
                    plotArea.Top + (plotArea.Height - pieDiameter) / 2,
                    pieDiameter,
                    pieDiameter);
                legendRect = new Rectangle(
                    pieRect.Right + 22,
                    plotArea.Top + 6,
                    Math.Max(60, plotArea.Right - pieRect.Right - 24),
                    plotArea.Height - 12);
            }

            float centerX = pieRect.X + pieRect.Width / 2f;
            float centerY = pieRect.Y + pieRect.Height / 2f;
            float outerRadius = pieRect.Width / 2f;
            int holeDiameter = (int)(pieRect.Width * 0.58f);
            float innerRadius = holeDiameter / 2f;

            float startAngle = -90f;
            using var borderPen = new Pen(BackColor, 2.2f);

            for (int i = 0; i < DataPoints.Count; i++)
            {
                var pt = DataPoints[i];
                float sweepAngle = (float)((double)pt.Value / (double)total * 360.0);
                if (sweepAngle <= 0) continue;

                bool isHovered = i == activeHover;
                RectangleF sliceRect = isHovered ? RectangleF.Inflate(pieRect, 4f, 4f) : pieRect;
                Color sliceColor = isHovered ? ControlPaint.Light(pt.Color, 0.08f) : pt.Color;

                using (var brush = new SolidBrush(sliceColor))
                {
                    g.FillPie(brush, sliceRect.X, sliceRect.Y, sliceRect.Width, sliceRect.Height, startAngle, sweepAngle);
                    g.DrawPie(borderPen, sliceRect.X, sliceRect.Y, sliceRect.Width, sliceRect.Height, startAngle, sweepAngle);
                }

                if (recordHits)
                {
                    double midRad = (startAngle + sweepAngle / 2f) * Math.PI / 180.0;
                    float midR = (innerRadius + outerRadius) / 2f;
                    PointF anchor = new PointF(centerX + (float)(Math.Cos(midRad) * midR), centerY + (float)(Math.Sin(midRad) * midR));
                    double pct = (double)pt.Value / (double)total * 100.0;
                    _hitTargets.Add(new HitTarget(i, sliceRect, anchor, pt, pct, IsPie: true,
                        PieCenter: new PointF(centerX, centerY),
                        InnerRadius: innerRadius,
                        OuterRadius: outerRadius + 5f,
                        StartAngle: startAngle,
                        SweepAngle: sweepAngle));
                }

                startAngle += sweepAngle;
            }

            // Lỗ giữa Donut
            Rectangle holeRect = new Rectangle(
                pieRect.X + (pieRect.Width - holeDiameter) / 2,
                pieRect.Y + (pieRect.Height - holeDiameter) / 2,
                holeDiameter,
                holeDiameter);
            using (var holeBrush = new SolidBrush(BackColor))
                g.FillEllipse(holeBrush, holeRect);

            // Chữ tổng cộng căn giữa hoàn hảo trong lỗ Donut
            float coChu = holeDiameter < 90 ? 7.2F : 8.2F;
            using (var midFont = new Font("Segoe UI Semibold", coChu))
            using (var midValFont = new Font("Segoe UI", coChu + 2.5F, FontStyle.Bold))
            {
                string topL = holeDiameter < 90 ? L.T("TỔNG") : L.T("TỔNG CỘNG");
                Rectangle topR = new Rectangle(holeRect.X + 4, holeRect.Y + holeDiameter / 2 - 20, holeDiameter - 8, 16);
                TextRenderer.DrawText(g, topL, midFont, topR, AppTheme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.NoPadding);

                string vL = FormatCompact(total) + " đ";
                Rectangle valR = new Rectangle(holeRect.X + 4, holeRect.Y + holeDiameter / 2 - 2, holeDiameter - 8, 22);
                TextRenderer.DrawText(g, vL, midValFont, valR, AppTheme.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPadding);
            }

            // Chú thích (Legend)
            using var legFont = new Font("Segoe UI Semibold", 8.75F);
            using var legSubFont = new Font("Segoe UI", 8.25F);

            bool twoCols = stackVertical && legendRect.Width >= 220 && DataPoints.Count > 2;
            const int itemH = 34;
            int colCount = twoCols ? 2 : 1;
            int colW = legendRect.Width / colCount;
            int rowsPerCol = Math.Max(1, legendRect.Height / itemH);
            int maxItems = Math.Min(DataPoints.Count, rowsPerCol * colCount);
            bool hasOverflow = DataPoints.Count > maxItems;
            if (hasOverflow) maxItems = Math.Max(1, maxItems - 1);

            for (int i = 0; i < maxItems; i++)
            {
                var pt = DataPoints[i];
                int col = twoCols ? i % 2 : 0;
                int row = twoCols ? i / 2 : i;
                int x = legendRect.Left + col * colW + (col > 0 ? 6 : 0);
                int y = legendRect.Top + row * itemH;
                int textW = Math.Max(30, colW - 22);
                double pct = (double)pt.Value / (double)total * 100.0;
                bool isHovered = i == activeHover;

                using (var dotBrush = new SolidBrush(pt.Color))
                    g.FillEllipse(dotBrush, x, y + 4, 10, 10);

                TextRenderer.DrawText(g, pt.Label, legFont, new Rectangle(x + 16, y, textW, 16),
                    isHovered ? AppTheme.PrimaryDarker : AppTheme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

                string subText = L.F("{0:0.0}% · {1} đ", pct, FormatCompact(pt.Value));
                TextRenderer.DrawText(g, subText, legSubFont, new Rectangle(x + 16, y + 16, textW, 15),
                    AppTheme.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }

            if (hasOverflow)
            {
                int idx = maxItems;
                int col = twoCols ? idx % 2 : 0;
                int row = twoCols ? idx / 2 : idx;
                int x = legendRect.Left + col * colW + (col > 0 ? 6 : 0);
                int y = legendRect.Top + row * itemH;
                TextRenderer.DrawText(g, L.F("+ {0} mục khác", DataPoints.Count - maxItems), legSubFont,
                    new Rectangle(x + 16, y, Math.Max(30, colW - 22), 18), AppTheme.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }

        #endregion

        #region ====================== 5. TOOLTIP & TIỆN ÍCH XUẤT ẢNH ======================

        private void DrawHoverTooltip(Graphics g, Rectangle bounds, HitTarget target)
        {
            string line1 = target.Point.Label;
            string line2 = target.IsPie
                ? $"{target.Point.FormattedValue} ({target.Percent:0.0}%)"
                : target.Point.FormattedValue;

            using var f1 = new Font("Segoe UI Semibold", 8.5F);
            using var f2 = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            Size s1 = TextRenderer.MeasureText(line1, f1);
            Size s2 = TextRenderer.MeasureText(line2, f2);

            int padX = 10;
            int padY = 7;
            int tipW = Math.Max(s1.Width, s2.Width) + padX * 2;
            int tipH = s1.Height + s2.Height + padY * 2 + 2;

            int x = (int)target.TooltipAnchor.X - tipW / 2;
            int y = (int)target.TooltipAnchor.Y - tipH - 10;
            if (y < bounds.Top + 6)
                y = (int)target.TooltipAnchor.Y + 14;
            x = Math.Clamp(x, bounds.Left + 8, Math.Max(bounds.Left + 8, bounds.Right - tipW - 8));
            y = Math.Clamp(y, bounds.Top + 6, Math.Max(bounds.Top + 6, bounds.Bottom - tipH - 6));

            Rectangle tipRect = new Rectangle(x, y, tipW, tipH);
            using var path = DashboardVectorIcons.CreateRoundedRect(tipRect, 8f);
            using (var bg = new SolidBrush(Color.FromArgb(236, 30, 41, 59)))
                g.FillPath(bg, path);

            TextRenderer.DrawText(g, line1, f1, new Rectangle(x + padX, y + padY, tipW - padX * 2, s1.Height),
                Color.FromArgb(203, 213, 225), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, line2, f2, new Rectangle(x + padX, y + padY + s1.Height + 2, tipW - padX * 2, s2.Height),
                Color.White, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding);
        }

        public void SaveAsImage(string filePath)
        {
            int w = Math.Max(Width, 900);
            int h = Math.Max(Height, 600);

            using var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                DrawChart(g, new Rectangle(0, 0, w, h), interactive: false);
            }
            bmp.Save(filePath, System.Drawing.Imaging.ImageFormat.Png);
        }

        public void CopyToClipboard()
        {
            int w = Math.Max(Width, 900);
            int h = Math.Max(Height, 600);

            using var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                DrawChart(g, new Rectangle(0, 0, w, h), interactive: false);
            }
            Clipboard.SetImage(bmp);
        }

        private static GraphicsPath CreateTopRoundedRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }

            float d = radius * 2f;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            path.CloseFigure();
            return path;
        }

        private static Color Blend(Color a, Color b, float t) => Color.FromArgb(
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));

        private static string FormatCompact(decimal val)
        {
            if (val >= 1_000_000_000)
                return (val / 1_000_000_000m).ToString("0.#") + L.T(" tỷ");
            if (val >= 1_000_000)
                return (val / 1_000_000m).ToString("0.#") + L.T(" tr");
            if (val >= 1_000)
                return (val / 1_000m).ToString("0.#") + "k";
            return val.ToString("N0");
        }

        private static decimal GetNiceMax(decimal val)
        {
            if (val <= 0) return 10;
            double v = (double)val;
            double exponent = Math.Floor(Math.Log10(v));
            double fraction = v / Math.Pow(10, exponent);
            double niceFraction;

            if (fraction <= 1) niceFraction = 1;
            else if (fraction <= 2) niceFraction = 2;
            else if (fraction <= 5) niceFraction = 5;
            else niceFraction = 10;

            return (decimal)(niceFraction * Math.Pow(10, exponent));
        }

        #endregion
    }
}
