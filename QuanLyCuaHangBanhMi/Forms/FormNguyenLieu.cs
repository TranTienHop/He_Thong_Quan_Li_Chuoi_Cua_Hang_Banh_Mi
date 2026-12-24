using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Domain;
using QuanLyCuaHangBanhMi.Services;
using QuanLyCuaHangBanhMi.UI_QLKho;
using QuanLyCuaHangBanhMi.Models;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using static System.Collections.Specialized.BitVector32;

namespace QuanLyCuaHangBanhMi.Forms
{
    public partial class FormNguyenLieu : FrmBase
    {
        // ----- tab Danh mục -----
        private int? _ma;                          // null = đang thêm mới
        private bool _daLuuHoatDong = true;        // trạng thái đang lưu trong DB của dòng được chọn
        private bool _dangNap;                     // chặn sự kiện khi đang nạp dữ liệu (dùng chung 2 tab)

        // ----- tab Công thức -----
        private int? _maSP;                        // món đang mở công thức
        private string _tenMon = "";
        private SanPhamBanHang? _mon;              // lớp con của món quyết định nguyên liệu nào hợp lệ
        private BindingList<CongThucDong> _ct = new();   // lưới công thức đang sửa
        private int _lanNL, _lanMon, _lanCT;             // chỉ hiển thị kết quả của lần nạp mới nhất
        private bool _daSua;                       // có thay đổi chưa lưu
        private string _timCu = "";                // nội dung ô tìm món trước đó (để hoàn lại khi người dùng từ chối)

        private sealed record LoaiTPLuaChon(LoaiThanhPhan? Loai)
        {
            public string Ten => ThanhPhanMon.TenLoai(Loai);
        }

        public FormNguyenLieu()
        {
            InitializeComponent();

            // ----- giao diện chung -----
            foreach (var g in new[] { dgvNL, dgvMon, dgvCT }) g.ApplyTheme();
            dgvCT.ReadOnly = false;                // cho sửa ô định lượng; các cột khác khóa riêng trong MoCongThuc
            foreach (var tp in new[] { tpDanhMuc, tpCongThuc })
            {
                tp.UseVisualStyleBackColor = false;
                tp.BackColor = Theme.Background;
            }
            btnLuu.StylePrimary();
            btnMoi.StyleSecondary();
            btnDungTrong.StyleSecondary();
            btnThemCT.StylePrimary();
            btnLuuCT.StylePrimary();
            btnHoanTac.StyleSecondary();
            btnXoaCT.StyleSecondary();
            TrangThaiUi.Hook(dgvNL, "TrangThai");          // chỉ nối một lần ở constructor
            lblTongKet.ForeColor = Theme.Muted;
            lblMonTong.ForeColor = Theme.Muted;
            lblThongKe.ForeColor = Theme.Muted;
            lblTenMon.ForeColor = Theme.Text;
            KeyPreview = true;

            // ----- tab Danh mục: cấu hình ô -----
            txtMa.ReadOnly = true;
            txtTen.MaxLength = 200;
            cboLoc.DropDownStyle = ComboBoxStyle.DropDownList;
            cboLoc.Items.AddRange(new object[] { "Đang dùng", "Ngừng dùng", "Tất cả" });
            cboLoc.SelectedIndex = 0;
            // Loại thành phần quyết định món nào được dùng nguyên liệu này và khách được bỏ / thêm gì.
            cboLoaiTP.DisplayMember = nameof(LoaiTPLuaChon.Ten);
            cboLoaiTP.DataSource = new[] { new LoaiTPLuaChon(null) }
                .Concat(Enum.GetValues<LoaiThanhPhan>().Select(l => new LoaiTPLuaChon(l))).ToList();
            new ToolTip().SetToolTip(numGiaThem, L.T("Giá khi khách gọi thêm (chỉ áp dụng cho thịt / nhân). 0 = không bán thêm."));

            // ----- phân quyền (menu đã chặn STAFF, đây là lớp bảo vệ thứ hai) -----
            bool choSua = Session.LaQuanLy;
            grpNL.Enabled = choSua;
            flowThem.Enabled = choSua;
            btnXoaCT.Enabled = choSua;

            // ----- sự kiện tab Danh mục -----
            txtTim.TextChanged += (_, _) => _ = NapDanhMuc(null);
            cboLoc.SelectedIndexChanged += (_, _) => _ = NapDanhMuc(null);
            dgvNL.SelectionChanged += (_, _) => HienNL();
            btnMoi.Click += (_, _) => ThemMoiNL();
            btnLuu.Click += (_, _) => LuuNL();
            btnDungTrong.Click += (_, _) => XemMonDung();
            txtTen.TextChanged += (_, _) => Err.SetError(txtTen, "");
            cboDonVi.SelectedIndexChanged += (_, _) => Err.SetError(cboDonVi, "");

            // ----- sự kiện tab Công thức -----
            txtTimMon.TextChanged += (_, _) => TimMonThayDoi();
            dgvMon.SelectionChanged += DgvMon_SelectionChanged;
            cboNLCT.SelectedIndexChanged += (_, _) => HienDonViCT();
            btnThemCT.Click += (_, _) => ThemDongCT();
            btnXoaCT.Click += (_, _) => XoaDongCT();
            btnHoanTac.Click += (_, _) => HoanTacCT();
            btnLuuCT.Click += (_, _) => LuuCT();
            dgvCT.CellValidating += DgvCT_CellValidating;
            dgvCT.CellEndEdit += DgvCT_CellEndEdit;
            dgvCT.DataError += (_, e) => e.ThrowException = false;
            tabMain.SelectedIndexChanged += (_, _) =>
            {
                if (tabMain.SelectedTab == tpCongThuc) NapComboNL();   // nguyên liệu vừa thêm ở tab 1 phải xuất hiện ở đây
            };

            // ----- chung -----
            KeyDown += Form_KeyDown;
            FormClosing += (_, e) =>
            {
                if (_daSua && !Msg.Hoi(L.T("Công thức đang sửa chưa được lưu.\nĐóng form và bỏ các thay đổi?")))
                    e.Cancel = true;
            };
        }

        /// <summary>FrmBase tự gọi khi form mở (sự kiện Load).</summary>
        public override async void RefreshData()
        {
            try
            {
                var donVi = await NguyenLieuService.DonViAsync();
                _dangNap = true;
                cboDonVi.BindList(donVi, nameof(LuaChon.TenHienThi), nameof(LuaChon.Ma));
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

            NapComboNL();
            await NapDanhMuc(_ma);
            await NapMon(_maSP);
        }

        // ==================================================================
        //  TAB 1: DANH MỤC NGUYÊN LIỆU
        // ==================================================================

        private async Task NapDanhMuc(int? chonMa)
        {
            bool? hd = cboLoc.SelectedIndex switch { 0 => true, 1 => false, _ => null };
            int lan = ++_lanNL;

            try
            {
                var dt = await NguyenLieuService.TimKiemAsync(txtTim.Text.Trim(), hd, Session.MaChiNhanh);
                if (lan != _lanNL) return;            // người dùng đã gõ tiếp, bỏ kết quả cũ
                _dangNap = true;
                dgvNL.DataSource = dt;

                dgvNL.HideCols("MaNguyenLieu", "MaDonViGoc", "TongTon", "DangHoatDong", "CoPhatSinh", "LoaiThanhPhan", "GiaThem");
                dgvNL.Columns["MaHienThi"]!.DisplayIndex = 0;
                dgvNL.Heads(
                    ("MaHienThi", "Mã"),
                    ("TenNguyenLieu", L.T("Nguyên liệu")),
                    ("TenDonVi", L.T("Đơn vị")),
                    ("TenLoai", L.T("Loại")),
                    ("TonToiThieuCanhBao", L.T("Tồn tối thiểu")),
                    ("TonTaiCN", L.T("Tồn (CN của bạn)")),
                    ("SoMon", L.T("Số món dùng")),
                    ("TrangThai", L.T("Trạng thái")));
                dgvNL.Columns["MaHienThi"]!.FillWeight = 60;
                dgvNL.Columns["TenNguyenLieu"]!.FillWeight = 220;
                dgvNL.Columns["TenDonVi"]!.FillWeight = 70;
                dgvNL.Columns["TenLoai"]!.FillWeight = 100;
                dgvNL.Columns["TenLoai"]!.DisplayIndex = dgvNL.Columns["TenDonVi"]!.DisplayIndex + 1;
                dgvNL.Columns["TonToiThieuCanhBao"]!.FillWeight = 100;
                dgvNL.Columns["TonTaiCN"]!.FillWeight = 110;
                dgvNL.Columns["SoMon"]!.FillWeight = 80;
                dgvNL.Columns["TrangThai"]!.FillWeight = 110;
                dgvNL.Columns["TonToiThieuCanhBao"]!.AsNumber("#,##0.###");
                dgvNL.Columns["TonTaiCN"]!.AsNumber("#,##0.###");
                dgvNL.Columns["SoMon"]!.AsNumber("N0");

                lblTongKet.ForeColor = Theme.Muted;
                lblTongKet.Text = L.F("{0} nguyên liệu", dt.Count);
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

            if (chonMa != null)
            {
                foreach (DataGridViewRow r in dgvNL.Rows)
                {
                    if (Convert.ToInt32(r.Cells["MaNguyenLieu"].Value) == chonMa)
                    {
                        dgvNL.CurrentCell = r.Cells["TenNguyenLieu"];
                        break;
                    }
                }
            }
            else if (dgvNL.CurrentRow == null && dgvNL.Rows.Count > 0)
                dgvNL.CurrentCell = dgvNL.Rows[0].Cells["TenNguyenLieu"];   // Nạp xong sau await thì lưới đã hiển thị nên không tự đặt dòng hiện tại: chọn dòng đầu cho khớp vệt chọn.
            HienNL();
        }

        private void HienNL()
        {
            if (_dangNap) return;
            if (dgvNL.CurrentRow == null) { XoaTrangNL(); return; }

            var c = dgvNL.CurrentRow.Cells;
            _ma = Convert.ToInt32(c["MaNguyenLieu"].Value);
            _daLuuHoatDong = Convert.ToBoolean(c["DangHoatDong"].Value);

            Err.Clear();
            txtMa.Text = Convert.ToString(c["MaHienThi"].Value);
            txtTen.Text = Convert.ToString(c["TenNguyenLieu"].Value) ?? "";
            cboDonVi.SelectedValue = Convert.ToInt32(c["MaDonViGoc"].Value);
            numTonMin.Value = Math.Min(numTonMin.Maximum, Convert.ToDecimal(c["TonToiThieuCanhBao"].Value));
            chkHoatDong.Checked = _daLuuHoatDong;
            var nlDong = (NguyenLieuDong)dgvNL.CurrentRow.DataBoundItem!;
            ChonLoaiTP(nlDong.LoaiThanhPhan);
            numGiaThem.Value = Math.Min(numGiaThem.Maximum, nlDong.GiaThem ?? 0);

            string dv = Convert.ToString(c["TenDonVi"].Value) ?? "";
            decimal tonCN = Convert.ToDecimal(c["TonTaiCN"].Value);
            decimal tong = Convert.ToDecimal(c["TongTon"].Value);
            int soMon = Convert.ToInt32(c["SoMon"].Value);

            bool khoa = Convert.ToBoolean(c["CoPhatSinh"].Value);
            cboDonVi.Enabled = !khoa;
            btnDungTrong.Enabled = soMon > 0;

            lblThongKe.Text =
                L.F("Tồn tại chi nhánh của bạn: {0:#,##0.###} {1}\n", tonCN, dv) +
                L.F("Tổng tồn mọi chi nhánh: {0:#,##0.###} {1}\n", tong, dv) +
                L.F("Dùng trong {0} món", soMon) +
                (khoa ? L.T("\nĐơn vị gốc đã khóa (đã có dữ liệu phát sinh).") : "");
        }

        private void ChonLoaiTP(LoaiThanhPhan? loai)
            => cboLoaiTP.SelectedItem = ((List<LoaiTPLuaChon>)cboLoaiTP.DataSource!).First(x => x.Loai == loai);

        private void XoaTrangNL()
        {
            _ma = null;
            _daLuuHoatDong = true;
            Err.Clear();
            txtMa.Text = L.T("(Tự động)");
            txtTen.Clear();
            cboDonVi.Enabled = true;
            cboDonVi.SelectedIndex = -1;              // bắt buộc người dùng chọn đơn vị
            numTonMin.Value = 0;
            ChonLoaiTP(null);
            numGiaThem.Value = 0;
            chkHoatDong.Checked = true;
            lblThongKe.Text = "—";
            btnDungTrong.Enabled = false;
        }

        private void ThemMoiNL()
        {
            _dangNap = true;                          // bỏ chọn dòng mà không kích hoạt HienNL
            dgvNL.ClearSelection();
            dgvNL.CurrentCell = null;
            _dangNap = false;

            XoaTrangNL();
            txtTen.Focus();
        }

        private async void LuuNL()
        {
            Err.Clear();

            string ten = txtTen.Text.Trim();
            if (ten.Length == 0)
            {
                Err.SetError(txtTen, L.T("Nhập tên nguyên liệu"));
                txtTen.Focus();
                return;
            }
            if (cboDonVi.SelectedValue is not int maDonVi)
            {
                Err.SetError(cboDonVi, L.T("Chọn đơn vị gốc"));
                cboDonVi.Focus();
                return;
            }

            if (_ma != null && _daLuuHoatDong && !chkHoatDong.Checked && !await XacNhanNgungAsync())
                return;

            try
            {
                int ma = await NguyenLieuService.LuuAsync(_ma, ten, maDonVi, numTonMin.Value, chkHoatDong.Checked,
                    ((LoaiTPLuaChon)cboLoaiTP.SelectedItem!).Loai, numGiaThem.Value > 0 ? numGiaThem.Value : null);
                await NapDanhMuc(ma);
                lblTongKet.ForeColor = Theme.Success;
                lblTongKet.Text = L.F("Đã lưu \"{0}\" lúc {1:HH:mm:ss}.", ten, DateTime.Now);
            }
            catch (Exception ex)
            {
                Msg.Loi(ex);
            }
        }

        private async Task<bool> XacNhanNgungAsync()
        {
            decimal ton = Convert.ToDecimal(dgvNL.CurrentRow!.Cells["TongTon"].Value);
            int soMon = await NguyenLieuService.DemMonDangBanAsync(_ma!.Value);

            var sb = new StringBuilder(L.T("Ngừng sử dụng nguyên liệu này?\n"));
            if (ton > 0)
                sb.AppendLine(L.F("\n• Đang còn tồn tổng {0:#,##0.###} ở các chi nhánh (nên xử lý hết tồn trước).", ton));
            if (soMon > 0)
                sb.AppendLine(L.F("• Đang nằm trong công thức của {0} món đang bán (công thức giữ nguyên).", soMon));
            sb.AppendLine(L.T("\nNguyên liệu sẽ không còn xuất hiện khi lập phiếu mới hoặc thêm vào công thức."));
            return Msg.Hoi(sb.ToString());
        }

        private async void XemMonDung()
        {
            if (_ma == null) return;
            try
            {
                string dv = dgvNL.CurrentRow == null ? "" : Convert.ToString(dgvNL.CurrentRow.Cells["TenDonVi"].Value) ?? "";
                var dt = await NguyenLieuService.MonDungAsync(_ma.Value);

                if (dt.Count == 0)
                {
                    Msg.Bao(L.F("\"{0}\" chưa được dùng trong công thức món nào.", txtTen.Text));
                    return;
                }

                var dong = dt.Take(15).Select(r =>
                    $"• {r.MaSKU}  {r.TenSanPham}: {r.SoLuongTrenMotPhan:0.######} {dv}");
                string them = dt.Count > 15 ? L.F("\n… và {0} món khác", dt.Count - 15) : "";
                Msg.Bao(L.F("\"{0}\" được dùng trong {1} món:\n\n{2}{3}", txtTen.Text, dt.Count, string.Join("\n", dong), them));
            }
            catch (Exception ex)
            {
                Msg.Loi(ex);
            }
        }

        // ==================================================================
        //  TAB 2: CÔNG THỨC MÓN
        // ==================================================================

        private async void NapComboNL()
        {
            List<NguyenLieuLuaChon> ds;
            try { ds = await NguyenLieuService.NguyenLieuDangDungAsync(); }
            catch (Exception ex) { Msg.Loi(ex); return; }
            cboNLCT.BindList(ds, nameof(NguyenLieuLuaChon.TenNguyenLieu), nameof(NguyenLieuLuaChon.MaNguyenLieu));
            cboNLCT.SelectedIndex = -1;
            cboNLCT.Text = "";
            HienDonViCT();
        }

        private void HienDonViCT()
        {
            lblDV.Text = cboNLCT.SelectedItem is NguyenLieuLuaChon r ? r.TenDonVi : "—";
        }

        // ---------- Danh sách món bên trái ----------
        private async Task NapMon(int? chonMaSP)
        {
            int lan = ++_lanMon;
            try
            {
                var dt = await NguyenLieuService.MonThanhPhamAsync(txtTimMon.Text.Trim());
                if (lan != _lanMon) return;
                _dangNap = true;
                dgvMon.DataSource = dt;

                dgvMon.HideCols("MaSanPham");
                dgvMon.Heads(
                    ("MaSKU", "Mã"),
                    ("TenSanPham", L.T("Món")),
                    ("TenDanhMuc", L.T("Danh mục")),
                    ("SoNguyenLieu", L.T("Số NL")));
                dgvMon.Columns["MaSKU"]!.FillWeight = 60;
                dgvMon.Columns["TenSanPham"]!.FillWeight = 200;
                dgvMon.Columns["TenDanhMuc"]!.FillWeight = 110;
                dgvMon.Columns["SoNguyenLieu"]!.FillWeight = 55;
                dgvMon.Columns["SoNguyenLieu"]!.AsNumber("N0");

                lblMonTong.Text = L.F("{0} món", dt.Count);
                ChonDongMon(chonMaSP);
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

            await MoDongHienTai();
        }

        private bool ChonDongMon(int? ma)
        {
            if (ma == null) return false;
            foreach (DataGridViewRow r in dgvMon.Rows)
            {
                if (Convert.ToInt32(r.Cells["MaSanPham"].Value) == ma)
                {
                    dgvMon.CurrentCell = r.Cells["TenSanPham"];
                    return true;
                }
            }
            return false;
        }

        private Task MoDongHienTai()
        {
            if (dgvMon.CurrentRow == null) { DongCongThuc(); return Task.CompletedTask; }
            var c = dgvMon.CurrentRow.Cells;
            return MoCongThuc(Convert.ToInt32(c["MaSanPham"].Value), Convert.ToString(c["TenSanPham"].Value) ?? "");
        }

        /// <summary>Nếu đang có thay đổi chưa lưu thì hỏi; trả về true nếu được phép rời đi (và bỏ thay đổi).</summary>
        private bool ChoPhepBoThayDoi()
        {
            if (!_daSua) return true;
            if (Msg.Hoi(L.F("Công thức món \"{0}\" đang sửa chưa lưu.\nBỏ các thay đổi này?", _tenMon)))
            {
                _daSua = false;
                return true;
            }
            return false;
        }

        private void TimMonThayDoi()
        {
            if (_dangNap) return;
            if (!ChoPhepBoThayDoi())
            {
                _dangNap = true;                      // hoàn lại nội dung ô tìm, không nạp lại
                txtTimMon.Text = _timCu;
                txtTimMon.SelectionStart = txtTimMon.Text.Length;
                _dangNap = false;
                return;
            }
            _timCu = txtTimMon.Text;
            _ = NapMon(_maSP);
        }

        private void DgvMon_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dangNap || dgvMon.CurrentRow == null) return;

            int maMoi = Convert.ToInt32(dgvMon.CurrentRow.Cells["MaSanPham"].Value);
            if (maMoi == _maSP) return;

            if (!ChoPhepBoThayDoi())
            {
                // Quay lại món cũ. Dùng BeginInvoke để tránh đổi ô hiện tại ngay trong sự kiện chọn dòng.
                BeginInvoke(() =>
                {
                    _dangNap = true;
                    ChonDongMon(_maSP);
                    _dangNap = false;
                });
                return;
            }
            _ = MoDongHienTai();
        }

        // ---------- Công thức bên phải ----------
        private async Task MoCongThuc(int maSP, string tenMon)
        {
            int lan = ++_lanCT;
            _maSP = maSP;                             // đặt ngay để sự kiện chọn dòng không mở lại cùng món
            try
            {
                var ct = await NguyenLieuService.CongThucAsync(maSP);
                var mon = await NguyenLieuService.MonAsync(maSP);
                if (lan != _lanCT) return;            // đã chuyển sang món khác trong lúc chờ
                _tenMon = tenMon;
                _mon = mon;
                _ct = new BindingList<CongThucDong>(ct);
                _daSua = false;

                dgvCT.DataSource = _ct;
                dgvCT.HideCols("MaNguyenLieu", "Loai");
                dgvCT.Heads(
                    ("TenNguyenLieu", L.T("Nguyên liệu")),
                    ("TenDonVi", L.T("Đơn vị")),
                    ("SoLuongTrenMotPhan", L.T("Định lượng / 1 phần")));
                dgvCT.Columns["TenNguyenLieu"]!.FillWeight = 220;
                dgvCT.Columns["TenDonVi"]!.FillWeight = 70;
                dgvCT.Columns["SoLuongTrenMotPhan"]!.FillWeight = 120;
                // Định dạng không có dấu phân cách hàng nghìn để ô sửa hiện đúng số (vd: 60 hoặc 0,5)
                dgvCT.Columns["SoLuongTrenMotPhan"]!.AsNumber("0.######");

                foreach (DataGridViewColumn col in dgvCT.Columns)   // chỉ ô Định lượng được sửa
                    col.ReadOnly = !(Session.LaQuanLy && col.Name == "SoLuongTrenMotPhan");

                lblTenMon.Text = L.F("Công thức: {0}", tenMon);
                CapNhatTrangThaiCT();
            }
            catch (Exception ex)
            {
                Msg.Loi(ex);
            }
        }

        private void DongCongThuc()
        {
            _maSP = null;
            _tenMon = "";
            _mon = null;
            ++_lanCT;                                 // bỏ kết quả công thức đang nạp dở (nếu có)
            _ct = new BindingList<CongThucDong>();
            _daSua = false;
            dgvCT.DataSource = null;
            lblTenMon.Text = L.T("Chưa chọn món");
            CapNhatTrangThaiCT();
        }

        private void DanhDauSua()
        {
            _daSua = true;
            CapNhatTrangThaiCT();
        }

        private void CapNhatTrangThaiCT()
        {
            if (_maSP == null)
            {
                lblCTTong.ForeColor = Theme.Muted;
                lblCTTong.Text = L.T("Hãy chọn một món ở danh sách bên trái.");
                btnLuuCT.Enabled = btnHoanTac.Enabled = false;
                return;
            }

            lblCTTong.ForeColor = _daSua ? Theme.Warning : Theme.Muted;
            lblCTTong.Text = _daSua
                ? L.F("● Có thay đổi chưa lưu ({0} nguyên liệu)", _ct.Count)
                : L.F("{0} nguyên liệu  •  nhấp đúp ô \"Định lượng\" để sửa", _ct.Count);
            btnLuuCT.Enabled = btnHoanTac.Enabled = _daSua && Session.LaQuanLy;
        }

        private void ThemDongCT()
        {
            Err.Clear();
            if (_maSP == null)
            {
                Msg.Bao(L.T("Hãy chọn một món ở danh sách bên trái."));
                return;
            }
            if (cboNLCT.SelectedValue is not int maNL)
            {
                Err.SetError(cboNLCT, L.T("Chọn nguyên liệu trong danh sách"));
                cboNLCT.Focus();
                return;
            }
            if (numDL.Value <= 0)
            {
                Err.SetError(numDL, L.T("Định lượng phải lớn hơn 0"));
                numDL.Focus();
                return;
            }
            if (_ct.Any(r => r.MaNguyenLieu == maNL))
            {
                Err.SetError(cboNLCT, L.T("Nguyên liệu đã có trong công thức, hãy sửa định lượng ở bảng bên dưới"));
                return;
            }

            var nl = (NguyenLieuLuaChon)cboNLCT.SelectedItem!;
            string? loi = _mon?.KiemTraCongThuc(new[] { (nl.TenNguyenLieu, nl.Loai) });
            if (loi != null)
            {
                Err.SetError(cboNLCT, loi);
                Msg.Bao(loi);
                return;
            }
            _ct.Add(new CongThucDong
            {
                MaNguyenLieu = maNL,
                TenNguyenLieu = nl.TenNguyenLieu,
                TenDonVi = nl.TenDonVi,
                Loai = nl.Loai,
                SoLuongTrenMotPhan = numDL.Value
            });

            numDL.Value = 0;
            cboNLCT.SelectedIndex = -1;
            cboNLCT.Text = "";
            HienDonViCT();
            cboNLCT.Focus();
            DanhDauSua();
        }

        private void XoaDongCT()
        {
            if (dgvCT.CurrentRow?.DataBoundItem is not CongThucDong v) return;
            _ct.Remove(v);
            DanhDauSua();
        }

        private void HoanTacCT()
        {
            if (_maSP == null) return;
            if (!Msg.Hoi(L.T("Bỏ mọi thay đổi chưa lưu và nạp lại công thức từ cơ sở dữ liệu?"))) return;
            _ = MoCongThuc(_maSP.Value, _tenMon);
        }

        private async void LuuCT()
        {
            if (_maSP == null) return;
            if (!dgvCT.EndEdit()) return;             // ô đang sửa chưa hợp lệ thì dừng

            try
            {
                var dong = _ct.Select(r => (r.MaNguyenLieu, r.SoLuongTrenMotPhan)).ToList();

                await NguyenLieuService.LuuCongThucAsync(_maSP.Value, dong);
                _daSua = false;

                await NapMon(_maSP);                  // nạp lại cột "Số NL" bên trái và công thức bên phải
                await NapDanhMuc(_ma);                // cột "Số món dùng" ở tab 1 cũng đổi
                lblCTTong.ForeColor = Theme.Success;
                lblCTTong.Text = L.F("Đã lưu công thức \"{0}\" lúc {1:HH:mm:ss}.", _tenMon, DateTime.Now);
            }
            catch (Exception ex)
            {
                Msg.Loi(ex);
            }
        }

        // ---------- Sửa định lượng ngay trong lưới ----------
        private void DgvCT_CellValidating(object? sender, DataGridViewCellValidatingEventArgs e)
        {
            if (dgvCT.Columns[e.ColumnIndex].Name != "SoLuongTrenMotPhan") return;

            // Chỉ nhận dấu thập phân theo máy (vi-VN là dấu phẩy); "0.5" bị từ chối để khỏi hiểu nhầm thành 5
            bool ok = decimal.TryParse(Convert.ToString(e.FormattedValue), NumberStyles.AllowDecimalPoint,
                                       CultureInfo.CurrentCulture, out decimal v) && v > 0;
            if (!ok)
            {
                e.Cancel = true;
                dgvCT.Rows[e.RowIndex].ErrorText = L.T("Định lượng phải là số lớn hơn 0 (dùng dấu phẩy cho phần thập phân, ví dụ 0,5). Nhấn Esc để hoàn lại.");
            }
        }

        private void DgvCT_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
        {
            dgvCT.Rows[e.RowIndex].ErrorText = "";
            if (dgvCT.Columns[e.ColumnIndex].Name == "SoLuongTrenMotPhan") DanhDauSua();
        }

        // ==================================================================
        //  Phím tắt
        // ==================================================================
        private void Form_KeyDown(object? sender, KeyEventArgs e)
        {
            bool tab1 = tabMain.SelectedTab == tpDanhMuc;

            if (e.Control && e.KeyCode == Keys.S)
            {
                if (tab1) LuuNL(); else LuuCT();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F2 && tab1)
            {
                ThemMoiNL();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F5)
            {
                if (tab1) _ = NapDanhMuc(_ma);
                else if (ChoPhepBoThayDoi()) _ = NapMon(_maSP);
            }
        }
    }
}