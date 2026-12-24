using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace QuanLyCuaHangBanhMi.Domain
{
    /// <summary>Nhóm món, lưu ở cột DanhMuc.NhomMon. Quyết định món là lớp con nào.</summary>
    public enum NhomMon { BanhMiMan, BanhMiNgot, DoUong }

    /// <summary>
    /// Món bán trên POS (lớp trừu tượng). Lớp con chia theo HÀNH VI (bánh mì mặn / ngọt, đồ uống, combo),
    /// không theo từng món: "Bánh mì chà bông" là một object BanhMiMan với tên, giá, công thức lấy từ CSDL.
    /// </summary>
    public abstract class SanPhamBanHang
    {
        protected SanPhamBanHang(int maSanPham, string tenSanPham, string loaiSanPham, string tenDanhMuc,
            decimal giaBan, decimal? coTheBan)
        {
            MaSanPham = maSanPham;
            TenSanPham = tenSanPham;
            LoaiSanPham = loaiSanPham;
            TenDanhMuc = tenDanhMuc;
            GiaBan = giaBan;
            CoTheBan = coTheBan;
        }

        public int MaSanPham { get; }
        public string TenSanPham { get; }
        /// <summary>ThanhPham / KhongTruKho / Combo: cách trừ kho khi bán (cột SanPham.LoaiSanPham).</summary>
        public string LoaiSanPham { get; }
        public string TenDanhMuc { get; }
        public decimal GiaBan { get; }
        /// <summary>Số phần chi nhánh còn làm được (null = không giới hạn).</summary>
        public decimal? CoTheBan { get; }

        public abstract string IconEmoji { get; }
        /// <summary>Tên nhóm dùng trong câu báo lỗi công thức ("bánh mì", "đồ uống"…).</summary>
        public abstract string TenNhom { get; }
        /// <summary>Tiền món có được tính vào nền khuyến mãi / giảm hạng không (combo: không).</summary>
        public virtual bool TinhVaoNenKhuyenMai => true;
        /// <summary>Có mở form tùy chỉnh khi bấm món không (bánh ngọt đóng gói: không).</summary>
        public virtual bool ChoPhepTuyChinh => true;

        public bool HetHang => CoTheBan.HasValue && CoTheBan.Value <= 0;

        /// <summary>Các nhóm tùy chọn khách có thể chọn cho món này; mỗi loại món tự quyết định.</summary>
        public abstract IReadOnlyList<NhomTuyChon> TaoNhomTuyChon();

        /// <summary>Nguyên liệu loại này có được nằm trong công thức món không (null = dùng chung, luôn được).</summary>
        public bool NhanNguyenLieu(LoaiThanhPhan? loai) => loai is not LoaiThanhPhan l || ChoPhepLoai(l);

        /// <summary>Lớp con thu hẹp loại nguyên liệu hợp lệ: bánh mì không có đá viên, nước không có pate…</summary>
        protected virtual bool ChoPhepLoai(LoaiThanhPhan loai) => true;

        /// <summary>Câu báo lỗi nếu có nguyên liệu không hợp với món; null nếu công thức hợp lệ.</summary>
        public string? KiemTraCongThuc(IEnumerable<(string Ten, LoaiThanhPhan? Loai)> nguyenLieu)
        {
            List<string> sai = nguyenLieu.Where(n => !NhanNguyenLieu(n.Loai)).Select(n => n.Ten).ToList();
            return sai.Count == 0
                ? null
                : L.F("Món thuộc nhóm {0} nên không dùng được: {1}.", TenNhom, string.Join(", ", sai));
        }

        public string FormatGia(CultureInfo culture) => GiaBan.ToString("N0", culture) + "đ";

        public string FormatTonKho(CultureInfo culture)
        {
            if (!CoTheBan.HasValue) return "";
            return HetHang ? L.T("Hết hàng") : L.T("Còn ") + CoTheBan.Value.ToString("N0", culture);
        }

        protected static string BoDau(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            string normalized = input.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (char c in normalized)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }
    }

    /// <summary>Bánh mì (lớp trừu tượng): dùng chung bao bì bánh.</summary>
    public abstract class BanhMi : SanPhamBanHang
    {
        protected BanhMi(int ma, string ten, string loai, string danhMuc, decimal gia, decimal? coTheBan)
            : base(ma, ten, loai, danhMuc, gia, coTheBan) { }
    }

    /// <summary>
    /// Bánh mì mặn: GỒM các thành phần (hợp thành). Form tùy chỉnh hỏi từng thành phần nó cho bỏ / thêm gì.
    /// </summary>
    public sealed class BanhMiMan : BanhMi
    {
        private readonly IReadOnlyList<ThanhPhanMon> _thanhPhan;

        public BanhMiMan(int ma, string ten, string loai, string danhMuc, decimal gia, decimal? coTheBan,
            IReadOnlyList<ThanhPhanMon>? thanhPhan = null)
            : base(ma, ten, loai, danhMuc, gia, coTheBan)
        {
            _thanhPhan = thanhPhan ?? Array.Empty<ThanhPhanMon>();
        }

        public IReadOnlyList<ThanhPhanMon> ThanhPhan => _thanhPhan;
        public IEnumerable<ThanhPhanThit> LayThit() => _thanhPhan.OfType<ThanhPhanThit>();
        public IEnumerable<ThanhPhanRauCu> LayRau() => _thanhPhan.OfType<ThanhPhanRauCu>();
        public IEnumerable<ThanhPhanNuocSot> LayNuocSot() => _thanhPhan.OfType<ThanhPhanNuocSot>();
        public string MoTaThanhPhan() => string.Join(", ", _thanhPhan.Select(t => t.MoTa()));

        public override string IconEmoji => "🥖";
        public override string TenNhom => L.T("bánh mì");

        protected override bool ChoPhepLoai(LoaiThanhPhan loai) => loai is LoaiThanhPhan.Thit or LoaiThanhPhan.RauCu
            or LoaiThanhPhan.NuocSot or LoaiThanhPhan.Cay or LoaiThanhPhan.VoBanh or LoaiThanhPhan.BaoBi;

        public override IReadOnlyList<NhomTuyChon> TaoNhomTuyChon()
        {
            bool coCay = _thanhPhan.Any(t => t.LamMonCay);
            List<TuyChonMon> bo = _thanhPhan.Select(t => t.TuyChonBo).OfType<TuyChonMon>().Distinct().ToList();
            if (!coCay && bo.Count == 0) return new[] { DanhMucTuyChon.DoCay(), DanhMucTuyChon.YeuCauChung() };

            var nhom = new List<NhomTuyChon>();
            if (coCay) nhom.Add(DanhMucTuyChon.DoCay());
            if (bo.Count > 0) nhom.Add(new NhomTuyChon(L.T("Bỏ thành phần"), false, bo));
            var them = _thanhPhan.SelectMany(t => t.TuyChonThem).Append(new TuyChonMon(L.T("Thêm ớt"))).Distinct();
            nhom.Add(new NhomTuyChon(L.T("Thêm / khác"), false, them));
            return nhom;
        }
    }

    /// <summary>Bánh mì ngọt: hàng nhập đóng gói sẵn, bấm là vào giỏ, không tùy chỉnh.</summary>
    public sealed class BanhMiNgot : BanhMi
    {
        public BanhMiNgot(int ma, string ten, string loai, string danhMuc, decimal gia, decimal? coTheBan)
            : base(ma, ten, loai, danhMuc, gia, coTheBan) { }

        public override string IconEmoji => "🧁";
        public override string TenNhom => L.T("bánh ngọt");
        public override bool ChoPhepTuyChinh => false;
        protected override bool ChoPhepLoai(LoaiThanhPhan loai) => loai is LoaiThanhPhan.BanhNgot or LoaiThanhPhan.BaoBi;
        public override IReadOnlyList<NhomTuyChon> TaoNhomTuyChon() => Array.Empty<NhomTuyChon>();
    }

    /// <summary>Đồ uống (pha chế hoặc đóng chai): chọn mức đá, mức đường.</summary>
    public sealed class DoUong : SanPhamBanHang
    {
        public DoUong(int ma, string ten, string loai, string danhMuc, decimal gia, decimal? coTheBan)
            : base(ma, ten, loai, danhMuc, gia, coTheBan) { }

        public override string TenNhom => L.T("đồ uống");
        protected override bool ChoPhepLoai(LoaiThanhPhan loai) => loai is LoaiThanhPhan.PhaChe;
        public override IReadOnlyList<NhomTuyChon> TaoNhomTuyChon() => DanhMucTuyChon.DoUong().ToList();

        public override string IconEmoji
        {
            get
            {
                string ten = BoDau(TenSanPham);
                string dm = BoDau(TenDanhMuc);
                if (ten.Contains("ca phe")) return "☕";
                if (dm.Contains("dong chai") || ten.Contains("aquafina") || ten.Contains("coca") || ten.Contains("pepsi"))
                    return "🥤";
                if (dm.Contains("nuoc") || dm.Contains("pha che") || ten.StartsWith("tra ") || ten.Contains("sinh to"))
                    return "🧋";
                return "🧃";
            }
        }
    }

    /// <summary>Combo GỒM nhiều món (bảng Combo_ChiTiet); không có công thức riêng, không cộng nền khuyến mãi.</summary>
    public sealed class ComboItem : SanPhamBanHang
    {
        public ComboItem(int ma, string ten, string danhMuc, decimal gia, decimal? coTheBan)
            : base(ma, ten, "Combo", danhMuc, gia, coTheBan) { }

        public override string IconEmoji => "🍱";
        public override string TenNhom => L.T("combo");
        public override bool TinhVaoNenKhuyenMai => false;

        /// <summary>Phần bánh mì: yêu cầu chung; phần nước: mức đá / đường.</summary>
        public override IReadOnlyList<NhomTuyChon> TaoNhomTuyChon()
        {
            var nhom = new List<NhomTuyChon> { DanhMucTuyChon.DoCay(), DanhMucTuyChon.YeuCauChung() };
            nhom.AddRange(DanhMucTuyChon.DoUong(L.T("Mức đá (nước)"), L.T("Mức đường (nước)")));
            return nhom;
        }
    }
}
