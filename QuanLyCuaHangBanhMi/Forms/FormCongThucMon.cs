using System.Drawing;
using System.Windows.Forms;
using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.UI_QLKho;

namespace QuanLyCuaHangBanhMi.Forms
{
    /// <summary>Cửa sổ công thức của một món, mở từ Thực đơn → Sản phẩm. Nội dung nằm ở <see cref="CongThucMonEditor"/>.</summary>
    public sealed class FormCongThucMon : Form
    {
        /// <summary>Đã lưu ít nhất một lần (màn hình Thực đơn cần nạp lại).</summary>
        public bool DaLuu { get; private set; }

        public FormCongThucMon(MenuService menu, int maSanPham, string tenMon)
        {
            Text = $"Công thức món: {tenMon}";
            Size = new Size(1000, 660);
            MinimumSize = new Size(860, 480);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            Font = Theme.Base;
            BackColor = Theme.Background;

            var btnDong = new Button { Text = "Đóng", Width = 90 };
            btnDong.StyleSecondary();
            btnDong.Click += (_, _) => Close();
            var editor = new CongThucMonEditor(menu, hienTonKho: true, btnDong) { Dock = DockStyle.Fill };
            editor.DaLuu += (_, _) => DaLuu = true;
            Controls.Add(editor);

            Load += async (_, _) => { if (!await editor.MoMonAsync(maSanPham, tenMon) && !IsDisposed) Close(); };
            FormClosing += (_, e) => { if (!editor.XacNhanBo()) e.Cancel = true; };
        }
    }
}
