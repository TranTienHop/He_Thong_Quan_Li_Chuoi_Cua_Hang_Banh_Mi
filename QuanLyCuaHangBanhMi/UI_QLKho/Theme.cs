using QuanLyCuaHangBanhMi.UI;

namespace QuanLyCuaHangBanhMi.UI_QLKho
{
    /// <summary>
    /// Giữ tên cũ cho các form Kho, nhưng mọi giá trị lấy từ <see cref="AppTheme"/>
    /// để toàn ứng dụng chỉ có một bộ nhận diện (magenta + hoa sen).
    /// </summary>
    public static class Theme
    {
        public static readonly Color Primary = AppTheme.Primary;
        public static readonly Color PrimaryDark = AppTheme.PrimaryDark;
        public static readonly Color Sidebar = AppTheme.Sidebar;
        public static readonly Color Background = AppTheme.Background;
        public static readonly Color Surface = AppTheme.Surface;
        public static readonly Color Border = AppTheme.Border;
        public static readonly Color Text = AppTheme.Text;
        public static readonly Color Muted = AppTheme.TextMuted;
        public static readonly Color Success = AppTheme.Success;
        public static readonly Color Warning = AppTheme.Warning;
        public static readonly Color Danger = AppTheme.Danger;
        public static readonly Color Info = AppTheme.Info;

        public static readonly Font Base = AppTheme.Body;
        public static readonly Font Bold = AppTheme.BodyBold;
        public static readonly Font Title = AppTheme.Title;
    }
}
