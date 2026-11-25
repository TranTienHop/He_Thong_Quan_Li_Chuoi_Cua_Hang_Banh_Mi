using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace QuanLyCuaHangBanhMi.UI
{
    /// <summary>
    /// Vẽ logo hoa sen bằng GDI+ (vector) để dùng ở mọi kích thước:
    /// thanh tiêu đề, sidebar, màn hình đăng nhập và icon ứng dụng.
    /// </summary>
    public static class LotusArt
    {
        /// <summary>Vẽ hoa sen vừa khít trong <paramref name="bounds"/> (giữ tỉ lệ vuông).</summary>
        /// <param name="petal">Màu cánh giữa (đậm nhất).</param>
        /// <param name="petalOuter">Màu các cánh bên ngoài.</param>
        /// <param name="water">Màu nét lá/mặt nước bên dưới.</param>
        public static void Draw(Graphics g, RectangleF bounds, Color petal, Color petalOuter, Color water)
        {
            float size = Math.Min(bounds.Width, bounds.Height);
            float ox = bounds.X + (bounds.Width - size) / 2f;
            float oy = bounds.Y + (bounds.Height - size) / 2f;
            float k = size / 100f; // thiết kế trên lưới 100 x 100

            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TranslateTransform(ox, oy);
            g.ScaleTransform(k, k);

            var basePoint = new PointF(50f, 76f);

            using (var outerBrush = new SolidBrush(petalOuter))
            using (var midBrush = new SolidBrush(Blend(petalOuter, petal, 0.5f)))
            using (var centerBrush = new SolidBrush(petal))
            using (var vein = new Pen(Color.FromArgb(70, Color.White), 1.4f))
            {
                // Cánh ngoài cùng (thấp, nghiêng nhiều)
                FillPetal(g, outerBrush, basePoint, -66f, 40f, 15f);
                FillPetal(g, outerBrush, basePoint, 66f, 40f, 15f);
                // Cánh giữa hai bên
                FillPetal(g, midBrush, basePoint, -33f, 54f, 17f);
                FillPetal(g, midBrush, basePoint, 33f, 54f, 17f);
                // Cánh trung tâm
                FillPetal(g, centerBrush, basePoint, 0f, 64f, 18f);
                g.DrawLine(vein, basePoint.X, basePoint.Y - 8f, basePoint.X, basePoint.Y - 50f);
            }

            // Lá sen / mặt nước: một vầng trăng khuyết bên dưới
            using (var path = new GraphicsPath())
            {
                path.AddBezier(12f, 78f, 30f, 96f, 70f, 96f, 88f, 78f);
                path.AddBezier(88f, 78f, 70f, 88f, 30f, 88f, 12f, 78f);
                path.CloseFigure();
                using var waterBrush = new SolidBrush(water);
                g.FillPath(waterBrush, path);
            }

            g.Restore(state);
        }

        /// <summary>Logo dạng huy hiệu tròn: nền magenta, hoa sen trắng.</summary>
        public static void DrawBadge(Graphics g, RectangleF bounds, Color background)
        {
            float size = Math.Min(bounds.Width, bounds.Height);
            var circle = new RectangleF(bounds.X + (bounds.Width - size) / 2f,
                bounds.Y + (bounds.Height - size) / 2f, size, size);

            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(background))
                g.FillEllipse(brush, circle);

            float inset = size * 0.16f;
            var inner = RectangleF.Inflate(circle, -inset, -inset);
            inner.Offset(0, -size * 0.02f);
            Draw(g, inner, Color.White, Color.FromArgb(255, 222, 240), Color.FromArgb(200, 255, 255, 255));
            g.Restore(state);
        }

        /// <summary>
        /// Ghép poster đăng nhập: ảnh bánh mì, bo góc.
        /// <paramref name="showBrand"/> bật dải magenta, logo, tên tiệm và mô tả phủ lên ảnh.
        /// </summary>
        public static Bitmap ComposePoster(Image photo, string brandName, string tagline, bool showBrand = true)
        {
            int w = photo.Width, h = photo.Height;
            var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            float radius = w * 0.05f;
            using var clip = RoundedRect(new RectangleF(0, 0, w, h), radius);
            g.SetClip(clip);
            g.DrawImage(photo, 0, 0, w, h);

            if (!showBrand)
            {
                g.ResetClip();
                return bmp;
            }

            // Dải magenta: đặc ở trên, mờ dần xuống ảnh bánh mì
            float overlayHeight = h * 0.62f;
            using (var overlay = new LinearGradientBrush(new RectangleF(0, 0, w, overlayHeight + 1),
                       Color.Black, Color.Black, LinearGradientMode.Vertical))
            {
                overlay.InterpolationColors = new ColorBlend
                {
                    Positions = new[] { 0f, 0.66f, 1f },
                    Colors = new[]
                    {
                        Color.FromArgb(255, AppTheme.PrimaryDarker),
                        Color.FromArgb(255, AppTheme.Primary),
                        Color.FromArgb(0, AppTheme.Primary)
                    }
                };
                g.FillRectangle(overlay, 0, 0, w, overlayHeight);
            }

            float logoSize = w * 0.24f;
            Draw(g, new RectangleF((w - logoSize) / 2f, h * 0.05f, logoSize, logoSize),
                Color.White, Color.FromArgb(255, 205, 232), Color.FromArgb(190, 255, 255, 255));

            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };
            using (var brandFont = new Font("Segoe UI", w * 0.068f, FontStyle.Bold, GraphicsUnit.Pixel))
                g.DrawString(brandName, brandFont, Brushes.White, new RectangleF(0, h * 0.05f + logoSize + h * 0.01f, w, h * 0.1f), center);
            using (var tagFont = new Font("Segoe UI", w * 0.036f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var tagBrush = new SolidBrush(Color.FromArgb(255, 228, 242)))
                g.DrawString(tagline, tagFont, tagBrush, new RectangleF(w * 0.08f, h * 0.05f + logoSize + h * 0.085f, w * 0.84f, h * 0.1f), center);

            g.ResetClip();
            return bmp;
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void FillPetal(Graphics g, Brush brush, PointF basePoint, float angle, float length, float width)
        {
            using var path = new GraphicsPath();
            path.AddBezier(0f, 0f, width, -length * 0.35f, width * 0.55f, -length * 0.82f, 0f, -length);
            path.AddBezier(0f, -length, -width * 0.55f, -length * 0.82f, -width, -length * 0.35f, 0f, 0f);
            path.CloseFigure();

            using var m = new Matrix();
            m.Translate(basePoint.X, basePoint.Y);
            m.Rotate(angle);
            path.Transform(m);
            g.FillPath(brush, path);
        }

        private static Color Blend(Color a, Color b, float t) => Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
}
