using System;
using System.Globalization;

namespace QuanLyCuaHangBanhMi.Domain
{
    /// <summary>
    /// Thanh toán của một đơn hàng (lớp trừu tượng). Mỗi hình thức là một lớp con và tự quyết định:
    /// mã lưu DB, có cần nhập tiền khách đưa không, tiền thối, cách kiểm tra hợp lệ, mã tham chiếu lưu kèm.
    /// Nhờ vậy màn hình bán hàng không còn các câu switch theo chuỗi "TienMat" / "Vi"…
    /// </summary>
    public abstract class ThanhToan
    {
        protected static readonly CultureInfo Vn = new("vi-VN");

        protected ThanhToan(string maHinhThuc, decimal soTien, string? maThamChieu)
        {
            MaHinhThuc = maHinhThuc;
            SoTien = soTien;
            MaThamChieu = (maThamChieu ?? "").Trim();
        }

        /// <summary>Mã hình thức trên giao diện (TienMat, ChuyenKhoan, The, Momo, Grab…).</summary>
        public string MaHinhThuc { get; }

        /// <summary>Số tiền khách phải trả cho đơn.</summary>
        public decimal SoTien { get; }

        /// <summary>Mã giao dịch / mã đơn app người dùng nhập.</summary>
        public string MaThamChieu { get; }

        /// <summary>Mã lưu vào cột ThanhToan_HoaDon.HinhThuc.</summary>
        public abstract string MaLuuDb { get; }

        public virtual string TenHienThi => TenHinhThuc(MaHinhThuc);

        /// <summary>Có hiện ô "Khách đưa" và tính tiền thối không.</summary>
        public virtual bool CanNhapTienKhachDua => false;

        public virtual decimal TienThoi => 0;

        /// <summary>Mã tham chiếu thực sự lưu vào DB.</summary>
        public virtual string MaThamChieuLuu => MaThamChieu;

        /// <summary>Trả về thông báo lỗi nếu chưa thể thanh toán, null nếu hợp lệ.</summary>
        public virtual string? KiemTra() => null;

        protected static string Tien(decimal value) => value.ToString("N0", Vn) + " đ";

        // ---------------------------------------------------------------- factory

        /// <summary>Tạo đúng lớp con theo hình thức người dùng chọn.</summary>
        public static ThanhToan Tao(string maHinhThuc, decimal soTien, decimal? tienKhachDua = null, string? maThamChieu = null)
            => maHinhThuc switch
            {
                "TienMat" => new TienMat(soTien, tienKhachDua ?? soTien),
                "ChuyenKhoan" => new ChuyenKhoan(soTien, maThamChieu),
                "The" => new TheNganHang(soTien, maThamChieu),
                _ => new ViDienTu(maHinhThuc, soTien, maThamChieu)
            };

        /// <summary>Tên hiển thị của mọi mã hình thức (kể cả mã cũ trong hóa đơn đã lưu).</summary>
        public static string TenHinhThuc(string code) => code switch
        {
            "TienMat" => L.T("Tiền mặt"),
            "ChuyenKhoan" => L.T("Chuyển khoản"),
            "The" => L.T("Thẻ"),
            "Vi" => L.T("Ví điện tử"),
            "MomoQR" => "Momo-QR",
            "NowFoody" => "Now/Foody",
            "TikTokShop" => "TikTokShop",
            _ => code
        };
    }

    /// <summary>Tiền mặt: nhập tiền khách đưa, tự tính tiền thối, không cho thiếu tiền.</summary>
    public sealed class TienMat : ThanhToan
    {
        public TienMat(decimal soTien, decimal tienKhachDua) : base("TienMat", soTien, null)
        {
            TienKhachDua = tienKhachDua;
        }

        public decimal TienKhachDua { get; }
        public override string MaLuuDb => "TienMat";
        public override bool CanNhapTienKhachDua => true;
        public override decimal TienThoi => Math.Max(0, TienKhachDua - SoTien);

        public override string? KiemTra() => TienKhachDua < SoTien
            ? L.F("Khách đưa chưa đủ tiền. Còn thiếu {0}.", Tien(SoTien - TienKhachDua))
            : null;
    }

    /// <summary>Chuyển khoản ngân hàng.</summary>
    public sealed class ChuyenKhoan : ThanhToan
    {
        public ChuyenKhoan(decimal soTien, string? maGiaoDich) : base("ChuyenKhoan", soTien, maGiaoDich) { }
        public override string MaLuuDb => "ChuyenKhoan";
    }

    /// <summary>Quẹt thẻ ngân hàng.</summary>
    public sealed class TheNganHang : ThanhToan
    {
        public TheNganHang(decimal soTien, string? bonSoCuoi) : base("The", soTien, bonSoCuoi) { }
        public override string MaLuuDb => "The";
    }

    /// <summary>Ví điện tử / app giao đồ ăn (Momo, ZaloPay, Grab…): lưu chung mã "Vi" kèm tên ví.</summary>
    public sealed class ViDienTu : ThanhToan
    {
        public ViDienTu(string tenVi, decimal soTien, string? maThamChieu) : base(tenVi, soTien, maThamChieu) { }

        public override string MaLuuDb => "Vi";

        /// <summary>Luôn ghi tên ví vào mã tham chiếu để tra cứu biết khách trả qua ví nào.</summary>
        public override string MaThamChieuLuu
        {
            get
            {
                if (MaThamChieu.Length == 0) return TenHienThi;
                return MaThamChieu.Contains(TenHienThi, StringComparison.OrdinalIgnoreCase)
                    ? MaThamChieu
                    : TenHienThi + " · " + MaThamChieu;
            }
        }
    }
}
