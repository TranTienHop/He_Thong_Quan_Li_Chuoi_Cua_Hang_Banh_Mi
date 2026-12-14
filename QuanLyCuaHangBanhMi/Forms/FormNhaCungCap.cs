using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.UI_QLKho;
using System.Runtime.Intrinsics.Arm;
using static System.Collections.Specialized.BitVector32;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class FormNhaCungCap : FrmBase
    {
        private int? _ma;                        // null = đang thêm mới
        private bool _daLuuHoatDong = true;      // trạng thái hợp tác đang lưu trong DB của dòng đang chọn
        private bool _dangNap;                   // chặn SelectionChanged chạy khi đang nạp lưới / xóa chọn

        public FormNhaCungCap()
        {
            InitializeComponent();

            // ----- giao diện -----
            dgv.ApplyTheme();
            btnLuu.StylePrimary();
            btnMoi.StyleSecondary();
            TrangThaiUi.Hook(dgv, "TrangThai");      // nối một lần ở constructor
            lblTongKet.ForeColor = Theme.Muted;
            KeyPreview = true;

            txtMa.ReadOnly = true;
            txtTen.MaxLength = 200;
            txtSDT.MaxLength = 20;
            txtDiaChi.MaxLength = 255;

            cboLoc.DropDownStyle = ComboBoxStyle.DropDownList;
            cboLoc.Items.AddRange(new object[] { "Đang hợp tác", "Ngừng hợp tác", "Tất cả" });
            cboLoc.SelectedIndex = 0;

            grpChiTiet.Enabled = Session.LaQuanLy;   // chỉ quản lý được sửa (menu đã chặn STAFF)

            // ----- sự kiện -----
            txtTim.TextChanged += (_, _) => NapDanhSach(null);
            cboLoc.SelectedIndexChanged += (_, _) => NapDanhSach(null);
            dgv.SelectionChanged += (_, _) => HienChiTiet();
            btnMoi.Click += (_, _) => ThemMoi();
            btnLuu.Click += (_, _) => Luu();
            txtTen.TextChanged += (_, _) => Err.SetError(txtTen, "");
            txtSDT.TextChanged += (_, _) => Err.SetError(txtSDT, "");
            KeyDown += Form_KeyDown;
        }

        public override void RefreshData() => NapDanhSach(null);

        // ================= Danh sách =================
        private int _lanNap;                          // chỉ hiển thị kết quả của lần nạp mới nhất

        private async void NapDanhSach(int? chonMa)
        {
            bool? hd = cboLoc.SelectedIndex switch { 0 => true, 1 => false, _ => null };
            int lan = ++_lanNap;

            try
            {
                var dt = await NccService.TimKiemAsync(txtTim.Text.Trim(), hd);
                if (lan != _lanNap) return;           // người dùng đã gõ tiếp, bỏ kết quả cũ
                _dangNap = true;
                dgv.DataSource = dt;

                dgv.HideCols("MaNCC", "DangHoatDong");
                dgv.Heads(
                    ("TenNCC", L.T("Nhà cung cấp")),
                    ("SoDienThoai", L.T("Điện thoại")),
                    ("DiaChi", "Địa chỉ"),
                    ("SoPhieu", L.T("Số phiếu nhập")),
                    ("ConNo", L.T("Còn nợ (đ)")),
                    ("TrangThai", L.T("Trạng thái")));
                dgv.Columns["TenNCC"]!.FillWeight = 200;
                dgv.Columns["SoDienThoai"]!.FillWeight = 100;
                dgv.Columns["DiaChi"]!.FillWeight = 170;
                dgv.Columns["SoPhieu"]!.FillWeight = 70;
                dgv.Columns["ConNo"]!.FillWeight = 90;
                dgv.Columns["TrangThai"]!.FillWeight = 110;
                dgv.Columns["SoPhieu"]!.AsNumber("N0");
                dgv.Columns["ConNo"]!.AsNumber("N0");

                lblTongKet.ForeColor = Theme.Muted;
                lblTongKet.Text = L.F("{0} nhà cung cấp", dt.Count);
            }
            catch (Exception ex)
            {
                Msg.Loi(ex);
                return;
            }
            finally
            {
                _dangNap = false;
            }

            if (chonMa != null)                       // chọn lại dòng vừa lưu
            {
                foreach (DataGridViewRow r in dgv.Rows)
                {
                    if (Convert.ToInt32(r.Cells["MaNCC"].Value) == chonMa)
                    {
                        dgv.CurrentCell = r.Cells["TenNCC"];
                        break;
                    }
                }
            }
            else if (dgv.CurrentRow == null && dgv.Rows.Count > 0)
                dgv.CurrentCell = dgv.Rows[0].Cells["TenNCC"];      // Nạp xong sau await thì lưới đã hiển thị nên không tự đặt dòng hiện tại: chọn dòng đầu cho khớp vệt chọn.
            HienChiTiet();
        }

        // ================= Panel bên phải =================
        private void HienChiTiet()
        {
            if (_dangNap) return;
            if (dgv.CurrentRow == null) { XoaTrang(); return; }

            var c = dgv.CurrentRow.Cells;
            _ma = Convert.ToInt32(c["MaNCC"].Value);
            _daLuuHoatDong = Convert.ToBoolean(c["DangHoatDong"].Value);

            Err.Clear();
            txtMa.Text = "NCC" + _ma.Value.ToString("D3");        // mã hiển thị, DB không có cột mã riêng
            txtTen.Text = c["TenNCC"].Value?.ToString() ?? "";
            txtSDT.Text = c["SoDienThoai"].Value?.ToString() ?? "";
            txtDiaChi.Text = c["DiaChi"].Value?.ToString() ?? "";
            chkHoatDong.Checked = _daLuuHoatDong;
            lblThongKe.Text =
                L.F("{0:N0} phiếu nhập\nCòn nợ: {1:N0} đ", Convert.ToInt32(c["SoPhieu"].Value), Convert.ToDecimal(c["ConNo"].Value));
        }

        private void XoaTrang()
        {
            _ma = null;
            _daLuuHoatDong = true;
            Err.Clear();
            txtMa.Text = L.T("(Tự động)");
            txtTen.Clear();
            txtSDT.Clear();
            txtDiaChi.Clear();
            chkHoatDong.Checked = true;
            lblThongKe.Text = "—";
        }

        private void ThemMoi()
        {
            _dangNap = true;                 // bỏ chọn dòng mà không kích hoạt HienChiTiet
            dgv.ClearSelection();
            dgv.CurrentCell = null;
            _dangNap = false;

            XoaTrang();
            txtTen.Focus();
        }

        // ================= Lưu =================
        private async void Luu()
        {
            Err.Clear();

            string ten = txtTen.Text.Trim();
            if (ten.Length == 0)
            {
                Err.SetError(txtTen, L.T("Nhập tên nhà cung cấp"));
                txtTen.Focus();
                return;
            }

            NccService.ChuanHoaSdt(txtSDT.Text, out string? loiSdt);
            if (loiSdt != null)
            {
                Err.SetError(txtSDT, loiSdt);
                txtSDT.Focus();
                return;
            }

            // Đang chuyển từ "hợp tác" sang "ngừng": hỏi lại vì đây là thao tác ảnh hưởng đến việc lập phiếu
            if (_ma != null && _daLuuHoatDong && !chkHoatDong.Checked &&
                !Msg.Hoi(L.T("Ngừng hợp tác với nhà cung cấp này?\n\n") +
                         L.T("Các phiếu nhập cũ vẫn được giữ nguyên, nhưng nhà cung cấp sẽ không còn ") +
                         L.T("xuất hiện khi lập phiếu nhập mới.")))
                return;

            try
            {
                int ma = await NccService.LuuAsync(_ma, ten, txtSDT.Text, txtDiaChi.Text, chkHoatDong.Checked);
                NapDanhSach(ma);
                lblTongKet.ForeColor = Theme.Success;
                lblTongKet.Text = L.F("Đã lưu \"{0}\" lúc {1:HH:mm:ss}.", ten, DateTime.Now);
            }
            catch (Exception ex)
            {
                Msg.Loi(ex);
            }
        }

        // ================= Phím tắt =================
        private void Form_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.S) { Luu(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.F2) { ThemMoi(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.F5) { NapDanhSach(_ma); }
        }
    }
}