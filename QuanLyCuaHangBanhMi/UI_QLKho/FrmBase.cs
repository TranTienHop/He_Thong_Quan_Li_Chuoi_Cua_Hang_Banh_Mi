namespace QuanLyCuaHangBanhMi.UI_QLKho
{
    public class FrmBase : Form, IRefreshable
    {
        protected readonly ErrorProvider Err = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

        public FrmBase()
        {
            Load += (_, _) => Localization.UiTranslator.Apply(this); // dịch giao diện theo ngôn ngữ đang chọn
            Font = Theme.Base;
            BackColor = Theme.Background;
            QuanLyCuaHangBanhMi.UI.AppTheme.ApplyAppIcon(this);
            Load += (_, _) => RefreshData();    // chỉ chạy lúc form mở thật, không chạy trong Designer
        }

        public virtual void RefreshData() { }
    }
}