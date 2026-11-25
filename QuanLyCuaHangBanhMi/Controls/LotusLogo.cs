using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.UI;

namespace QuanLyCuaHangBanhMi.Controls
{
    /// <summary>Control hiển thị logo hoa sen (vector, nét ở mọi DPI).</summary>
    public class LotusLogo : Control
    {
        private bool _onDark;

        public LotusLogo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Size = new Size(40, 40);
            TabStop = false;
        }

        /// <summary>true khi đặt trên nền tối/magenta: vẽ hoa sen trắng.</summary>
        [Category("Appearance"), DefaultValue(false)]
        public bool OnDark
        {
            get => _onDark;
            set { _onDark = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_onDark)
                LotusArt.Draw(e.Graphics, ClientRectangle, Color.White,
                    Color.FromArgb(255, 205, 232), Color.FromArgb(190, 255, 255, 255));
            else
                LotusArt.Draw(e.Graphics, ClientRectangle, AppTheme.Primary,
                    AppTheme.PrimarySoft, AppTheme.PrimaryDark);
        }
    }
}
