using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace QuanLyCuaHangBanhMi.UI
{
    /// <summary>
    /// Kiểm tra dữ liệu nhập bằng ErrorProvider (Chương 4): mỗi ô gắn một luật trả về thông báo lỗi
    /// hoặc null. Lỗi hiện ngay khi rời ô (sự kiện Validating), tự xóa khi người dùng sửa,
    /// và <see cref="HopLe"/> kiểm tra tất cả trước khi lưu rồi đưa con trỏ về ô sai đầu tiên.
    /// Đây là lớp kiểm tra ở giao diện; service vẫn kiểm tra lại trước khi ghi CSDL.
    /// </summary>
    public sealed class BoKiemTraNhap : IDisposable
    {
        private readonly ErrorProvider _loi = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
        private readonly List<(Control O, Func<string?> Luat)> _luat = new();

        public BoKiemTraNhap(ContainerControl? noiChua = null)
        {
            if (noiChua != null) _loi.ContainerControl = noiChua;
        }

        /// <summary>Gắn luật cho một ô nhập. Có thể gọi nhiều lần cho cùng một ô (kiểm tra theo thứ tự).</summary>
        public BoKiemTraNhap Them(Control o, Func<string?> luat)
        {
            if (_luat.All(x => x.O != o))
            {
                o.Validating += (_, _) => KiemTra(o);
                EventHandler xoa = (_, _) => _loi.SetError(o, "");
                o.TextChanged += xoa;
                if (o is CheckBox cb) cb.CheckedChanged += xoa;
                if (o is NumericUpDown nud) nud.ValueChanged += xoa;
                if (o is DateTimePicker dtp) dtp.ValueChanged += xoa;
                if (o is ComboBox cbo) cbo.SelectedIndexChanged += xoa;
            }
            _luat.Add((o, luat));
            return this;
        }

        /// <summary>Kiểm tra một ô; trả về true nếu hợp lệ.</summary>
        public bool KiemTra(Control o)
        {
            string? loi = _luat.Where(x => x.O == o).Select(x => x.Luat()).FirstOrDefault(x => !string.IsNullOrEmpty(x));
            _loi.SetError(o, loi ?? "");
            return loi == null;
        }

        /// <summary>Kiểm tra mọi ô; nếu có lỗi thì đưa con trỏ về ô sai đầu tiên.</summary>
        public bool HopLe()
        {
            Control? dauTien = null;
            foreach (Control o in _luat.Select(x => x.O).Distinct())
                if (!KiemTra(o) && dauTien == null) dauTien = o;
            dauTien?.Focus();
            return dauTien == null;
        }

        /// <summary>
        /// Gắn vào hộp thoại: bấm nút OK mà còn ô sai thì không đóng (giữ nguyên dữ liệu đã nhập),
        /// hiện lỗi cạnh ô; hộp thoại đóng thì tự giải phóng.
        /// </summary>
        public BoKiemTraNhap ChanDongKhiSai(Form hopThoai)
        {
            if (_loi.ContainerControl == null) _loi.ContainerControl = hopThoai;
            hopThoai.FormClosing += (_, e) =>
            {
                if (hopThoai.DialogResult == DialogResult.OK && !HopLe()) e.Cancel = true;
            };
            hopThoai.FormClosed += (_, _) => Dispose();
            return this;
        }

        /// <summary>Hiện lỗi do service trả về lên đúng ô (khi biết lỗi thuộc ô nào).</summary>
        public void BaoLoi(Control o, string thongBao) => _loi.SetError(o, thongBao);

        public void XoaHet() => _loi.Clear();

        public void Dispose() => _loi.Dispose();
    }
}
