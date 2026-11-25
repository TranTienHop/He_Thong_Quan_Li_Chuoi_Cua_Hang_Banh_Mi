using System.Drawing;
using System.Windows.Forms;

namespace QuanLyCuaHangBanhMi.UI
{
    /// <summary>
    /// Hộp xác nhận có nút ghi rõ hành động ("Ngừng kinh doanh" / "Hủy") thay cho Yes/No.
    /// Hành động phá huỷ: nút xác nhận màu đỏ và mặc định chọn nút Hủy (lựa chọn an toàn).
    /// </summary>
    public static class ConfirmDialog
    {
        public static bool Ask(IWin32Window? owner, string message, string confirmText,
            string title = "Xác nhận", bool destructive = false, string cancelText = "Hủy")
        {
            using var form = new Form
            {
                Text = title,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                BackColor = AppTheme.Surface,
                Font = AppTheme.Body,
                AutoScaleMode = AutoScaleMode.Dpi,
                AutoScaleDimensions = new SizeF(96F, 96F),
                ClientSize = new Size(440, 10)
            };

            var lblMessage = new Label
            {
                Text = message,
                ForeColor = AppTheme.Text,
                Font = AppTheme.Body,
                Location = new Point(24, 24),
                MaximumSize = new Size(392, 0),
                AutoSize = true
            };
            form.Controls.Add(lblMessage);

            var btnConfirm = new Button { Text = confirmText, DialogResult = DialogResult.OK, Height = 36 };
            var btnCancel = new Button { Text = cancelText, DialogResult = DialogResult.Cancel, Height = 36 };
            AppTheme.StyleButton(btnCancel, AppTheme.ButtonKind.Secondary);
            AppTheme.StyleButton(btnConfirm, AppTheme.ButtonKind.Primary);
            if (destructive)
            {
                btnConfirm.BackColor = AppTheme.Danger;
                btnConfirm.FlatAppearance.BorderColor = AppTheme.Danger;
                btnConfirm.FlatAppearance.MouseOverBackColor = Color.FromArgb(185, 28, 28);
                btnConfirm.FlatAppearance.MouseDownBackColor = Color.FromArgb(153, 27, 27);
            }

            btnConfirm.Width = Math.Max(110, TextRenderer.MeasureText(confirmText, btnConfirm.Font).Width + 32);
            btnCancel.Width = Math.Max(90, TextRenderer.MeasureText(cancelText, btnCancel.Font).Width + 32);

            int buttonsTop = lblMessage.Bottom + 24;
            btnConfirm.Location = new Point(form.ClientSize.Width - 24 - btnConfirm.Width, buttonsTop);
            btnCancel.Location = new Point(btnConfirm.Left - 8 - btnCancel.Width, buttonsTop);
            form.Controls.Add(btnCancel);
            form.Controls.Add(btnConfirm);
            form.ClientSize = new Size(form.ClientSize.Width, btnConfirm.Bottom + 20);

            form.AcceptButton = btnConfirm;
            form.CancelButton = btnCancel;
            form.ActiveControl = destructive ? btnCancel : btnConfirm;

            return form.ShowDialog(owner) == DialogResult.OK;
        }
    }
}
