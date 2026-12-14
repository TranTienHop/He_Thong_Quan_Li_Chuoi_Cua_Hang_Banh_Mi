using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace QuanLyCuaHangBanhMi.Domain
{
    /// <summary>
    /// Một dòng trong đơn hàng. Dòng giữ tham chiếu tới món (SanPhamBanHang) — quan hệ gộp (◇):
    /// xóa dòng thì món vẫn còn trong thực đơn.
    /// </summary>
    public sealed class ChiTietDonHang : INotifyPropertyChanged
    {
        private int _soLuong;
        private decimal _giamDong;
        private string _ghiChu;
        private decimal? _coTheBan;

        internal ChiTietDonHang(SanPhamBanHang mon, int soLuong, decimal donGia, decimal giaGoc,
            string? ghiChu, IReadOnlyList<TuyChonMon>? tuyChon, decimal? coTheBan)
        {
            Mon = mon;
            _soLuong = soLuong;
            DonGia = donGia;
            GiaGoc = giaGoc;
            _ghiChu = (ghiChu ?? "").Trim();
            TuyChon = tuyChon ?? Array.Empty<TuyChonMon>();
            _coTheBan = coTheBan;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public SanPhamBanHang Mon { get; }
        /// <summary>Các tùy chọn (topping) khách chọn cho dòng này.</summary>
        public IReadOnlyList<TuyChonMon> TuyChon { get; }

        // Các thuộc tính dưới được lưới giỏ hàng bind theo tên cột.
        public int MaSanPham => Mon.MaSanPham;
        public string TenSanPham => Mon.TenSanPham;
        public string LoaiSanPham => Mon.LoaiSanPham;
        /// <summary>Giá đã gồm topping.</summary>
        public decimal DonGia { get; }
        /// <summary>Giá niêm yết + topping, trước khuyến mãi theo dòng.</summary>
        public decimal GiaGoc { get; }

        public int SoLuong
        {
            get => _soLuong;
            set
            {
                if (value < 1 || value > 999)
                    throw new ArgumentOutOfRangeException(nameof(value), L.T("Số lượng phải từ 1 đến 999."));
                if (_soLuong == value) return;
                _soLuong = value;
                Notify();
                Notify(nameof(TienTruocGiam));
                Notify(nameof(ThanhTien));
            }
        }

        public decimal GiamDong
        {
            get => _giamDong;
            internal set
            {
                if (_giamDong == value) return;
                _giamDong = value;
                Notify();
                Notify(nameof(ThanhTien));
            }
        }

        public string GhiChu
        {
            get => _ghiChu;
            set
            {
                string v = (value ?? "").Trim();
                if (_ghiChu == v) return;
                _ghiChu = v;
                Notify();
            }
        }

        /// <summary>Số phần chi nhánh còn làm được (null = không giới hạn).</summary>
        public decimal? CoTheBan
        {
            get => _coTheBan;
            internal set => _coTheBan = value;
        }

        public decimal TienTruocGiam => DonGia * SoLuong;
        public decimal ThanhTien => TienTruocGiam - GiamDong;

        internal bool GopDuocVoi(int maSanPham, decimal donGia, string ghiChu)
            => MaSanPham == maSanPham && DonGia == donGia && string.Equals(GhiChu, ghiChu.Trim(), StringComparison.Ordinal);

        internal ChiTietDonHang SaoChep()
            => new(Mon, SoLuong, DonGia, GiaGoc, GhiChu, TuyChon, CoTheBan) { _giamDong = GiamDong };

        private void Notify([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>
    /// Đơn hàng đang bán trên POS. Đơn gồm các dòng chi tiết — quan hệ hợp thành (◆):
    /// xóa đơn thì các dòng cũng mất. Đơn biết khách hàng (có thể là khách lẻ) và tự tính tiền.
    /// </summary>
    public sealed class DonHang
    {
        /// <summary>Danh sách dòng; BindingList để lưới giỏ hàng tự cập nhật.</summary>
        // BindingList để lưới giỏ hàng tự cập nhật, nhưng bên ngoài chỉ được đọc:
        // mọi thay đổi phải đi qua ThemMon / DoiSoLuong / XoaMon để giữ luật của đơn.
        private readonly BindingList<ChiTietDonHang> _chiTiet = new();

        public IReadOnlyList<ChiTietDonHang> ChiTiet => _chiTiet;

        /// <summary>Khách thành viên của đơn, null = khách lẻ.</summary>
        public KhachHangThanhVien? KhachHang { get; private set; }

        /// <summary>Gắn khách thành viên vào đơn (null = khách lẻ).</summary>
        public void GanKhachHang(KhachHangThanhVien? khachHang) => KhachHang = khachHang;

        public bool Trong => ChiTiet.Count == 0;
        public int TongSoMon => ChiTiet.Sum(d => d.SoLuong);
        public decimal TienHang => ChiTiet.Sum(d => d.TienTruocGiam);

        /// <summary>
        /// Phần tiền được tính khuyến mãi và giảm hạng. Mỗi loại món tự trả lời có được tính hay không
        /// (đa hình: ComboItem.TinhVaoNenKhuyenMai = false).
        /// </summary>
        public decimal NenKhuyenMai => ChiTiet.Where(d => d.Mon.TinhVaoNenKhuyenMai).Sum(d => d.TienTruocGiam);

        public int SoLuongCua(int maSanPham) => ChiTiet.Where(d => d.MaSanPham == maSanPham).Sum(d => d.SoLuong);

        /// <summary>Thông báo lỗi nếu thêm số lượng này sẽ vượt số phần chi nhánh còn làm được.</summary>
        public string? KiemTraTonKho(SanPhamBanHang mon, int soLuongThem, decimal? coTheBan)
        {
            if (!coTheBan.HasValue || SoLuongCua(mon.MaSanPham) + soLuongThem <= coTheBan.Value) return null;
            return coTheBan.Value <= 0
                ? L.F("\"{0}\" đã hết nguyên liệu tại chi nhánh.", mon.TenSanPham)
                : L.F("Chi nhánh chỉ còn đủ nguyên liệu cho {0:N0} phần \"{1}\".", coTheBan.Value, mon.TenSanPham);
        }

        /// <summary>Thêm món: gộp vào dòng cùng món + cùng giá + cùng ghi chú, nếu không thì tạo dòng mới.</summary>
        public ChiTietDonHang ThemMon(SanPhamBanHang mon, int soLuong, decimal? donGia = null, decimal? giaGoc = null,
            string? ghiChu = null, IReadOnlyList<TuyChonMon>? tuyChon = null)
        {
            if (soLuong < 1) throw new ArgumentOutOfRangeException(nameof(soLuong));
            decimal gia = donGia ?? mon.GiaBan;
            string note = (ghiChu ?? "").Trim();

            ChiTietDonHang? dong = ChiTiet.FirstOrDefault(d => d.GopDuocVoi(mon.MaSanPham, gia, note));
            if (dong != null)
            {
                dong.SoLuong += soLuong;
                return dong;
            }

            dong = new ChiTietDonHang(mon, soLuong, gia, giaGoc ?? gia, note, tuyChon, mon.CoTheBan);
            _chiTiet.Add(dong);
            return dong;
        }

        /// <summary>Đổi số lượng một dòng; về 0 thì xóa dòng.</summary>
        public void DoiSoLuong(ChiTietDonHang dong, int soLuongMoi)
        {
            if (soLuongMoi <= 0) _chiTiet.Remove(dong);
            else dong.SoLuong = soLuongMoi;
        }

        public void XoaMon(ChiTietDonHang dong) => _chiTiet.Remove(dong);

        /// <summary>Bỏ hết món, giữ nguyên khách.</summary>
        public void XoaTatCaMon() => _chiTiet.Clear();

        public void XoaHet()
        {
            _chiTiet.Clear();
            KhachHang = null;
        }

        /// <summary>Cập nhật "còn làm được" của các dòng sau khi tải lại thực đơn.</summary>
        public void CapNhatTonKho(Func<int, decimal?> coTheBanTheoMa)
        {
            foreach (ChiTietDonHang dong in ChiTiet)
                dong.CoTheBan = coTheBanTheoMa(dong.MaSanPham);
        }

        /// <summary>
        /// Chia tổng tiền giảm (khuyến mãi + hạng + điểm) xuống từng dòng theo tỉ lệ tiền dòng,
        /// làm tròn xuống nghìn; dòng cuối nhận phần dư.
        /// </summary>
        public void PhanBoGiam(decimal tongGiam)
        {
            decimal tienHang = TienHang;
            if (tongGiam <= 0 || tienHang <= 0)
            {
                foreach (ChiTietDonHang dong in ChiTiet) dong.GiamDong = 0;
                return;
            }

            decimal daChia = 0;
            for (int i = 0; i < ChiTiet.Count; i++)
            {
                ChiTietDonHang dong = ChiTiet[i];
                decimal tienDong = dong.TienTruocGiam;
                decimal giam = i == ChiTiet.Count - 1
                    ? Math.Max(0, tongGiam - daChia)
                    : Math.Floor(tongGiam * tienDong / tienHang / 1000m) * 1000m;
                if (giam > tienDong) giam = tienDong;
                daChia += giam;
                dong.GiamDong = giam;
            }
        }

        /// <summary>Bản sao độc lập (dùng khi cất đơn chờ).</summary>
        public DonHang SaoChep()
        {
            var copy = new DonHang { KhachHang = KhachHang };
            foreach (ChiTietDonHang dong in ChiTiet) copy._chiTiet.Add(dong.SaoChep());
            return copy;
        }

        /// <summary>Nạp lại các dòng từ một đơn khác (dùng khi mở đơn chờ).</summary>
        public void NapDongTu(DonHang khac)
        {
            foreach (ChiTietDonHang dong in khac.ChiTiet) _chiTiet.Add(dong.SaoChep());
        }
    }
}
