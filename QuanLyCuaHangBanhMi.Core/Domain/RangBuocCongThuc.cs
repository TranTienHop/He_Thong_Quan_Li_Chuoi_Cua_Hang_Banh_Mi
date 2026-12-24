using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace QuanLyCuaHangBanhMi.Domain
{
    /// <summary>Loại món dùng để xét nguyên liệu nào được phép có trong công thức.</summary>
    public enum LoaiMonCongThuc { KhongXacDinh, BanhMi, BanhNgot, DoUong }

    /// <summary>Nhóm nguyên liệu. DungChung = món nào cũng dùng được (đường, khăn giấy, nguyên liệu chưa nhận ra).</summary>
    public enum NhomNguyenLieu { DungChung, NhanBanhMi, BaoBiBanh, BanhNgotNhapSan, DoUong }

    /// <summary>
    /// Ràng buộc nguyên liệu theo loại món: bánh mì không có đá viên / đào ngâm, nước không có pate / thịt…
    /// Phân nhóm theo tên (giống DanhMucTuyChon) nên không phải đổi cấu trúc CSDL.
    /// Nguyên liệu có tên lạ được coi là dùng chung, tức là không bị chặn.
    /// </summary>
    public static class RangBuocCongThuc
    {
        // So theo nguyên từ và GIỮ dấu: "đá" khác "da", "cá" khác "cà", "trà" khác "tra".
        // Xét từ trên xuống, nhóm khớp đầu tiên được chọn ("Nước sốt bánh mì" là nhân bánh, không phải nước).
        private static readonly (NhomNguyenLieu Nhom, string[] TuKhoa)[] QuyTac =
        {
            (NhomNguyenLieu.DungChung, new[] { "khăn giấy" }),
            (NhomNguyenLieu.BanhNgotNhapSan, new[] { "nhập nhật", "bánh ngọt" }),
            (NhomNguyenLieu.BaoBiBanh, new[] { "túi giấy", "hộp giấy", "giấy gói" }),
            (NhomNguyenLieu.DoUong, new[] { "ly nhựa", "ly giấy", "nắp ly", "ống hút" }),
            (NhomNguyenLieu.NhanBanhMi, new[]
            {
                "vỏ bánh", "pate", "chà bông", "jambon", "thịt", "chả", "xíu mại", "xá xíu", "heo", "gà", "bò",
                "cá hồi", "trứng cá", "xúc xích", "phô mai", "lá mơ", "ngò", "ngò rí", "dưa leo", "đồ chua", "ớt", "xà lách",
                "hành", "hành tây", "tương", "sốt", "mayonnaise", "wasabi"
            }),
            (NhomNguyenLieu.DoUong, new[]
            {
                "đá", "đào", "trà", "siro", "tắc", "quất", "bí đao", "đường phèn", "lá dứa", "thạch", "trân châu", "cà phê",
                "coca", "coca cola", "pepsi", "sting", "red bull", "aquafina", "nước suối", "nước ngọt", "soda"
            })
        };

        private static readonly string[] TuKhoaDoUong =
            { "nước", "pha chế", "đóng chai", "đồ uống", "thức uống", "trà", "cà phê", "sinh tố", "soda" };

        public static NhomNguyenLieu NhomCua(string tenNguyenLieu)
        {
            string ten = TachTu(tenNguyenLieu);
            foreach (var (nhom, tuKhoa) in QuyTac)
                if (tuKhoa.Any(t => CoTu(ten, t))) return nhom;
            return NhomNguyenLieu.DungChung;
        }

        /// <summary>Tên món bắt đầu bằng "Bánh" luôn là bánh; còn lại xét danh mục rồi tới tên món.</summary>
        public static LoaiMonCongThuc LoaiMonCua(string tenSanPham, string tenDanhMuc)
        {
            string ten = TachTu(tenSanPham), danhMuc = TachTu(tenDanhMuc);
            bool laBanh = ten.StartsWith(" bánh ", StringComparison.Ordinal);
            if (!laBanh && (TuKhoaDoUong.Any(t => CoTu(danhMuc, t))
                            || TuKhoaDoUong.Any(t => ten.StartsWith(" " + t + " ", StringComparison.Ordinal))))
                return LoaiMonCongThuc.DoUong;
            if (CoTu(danhMuc, "ngọt")) return LoaiMonCongThuc.BanhNgot;
            if (CoTu(ten, "bánh mì") || CoTu(danhMuc, "bánh mì")) return LoaiMonCongThuc.BanhMi;
            return LoaiMonCongThuc.KhongXacDinh;
        }

        public static bool HopLe(LoaiMonCongThuc loaiMon, string tenNguyenLieu)
        {
            NhomNguyenLieu nhom = NhomCua(tenNguyenLieu);
            if (nhom == NhomNguyenLieu.DungChung) return true;
            return loaiMon switch
            {
                LoaiMonCongThuc.BanhMi => nhom is NhomNguyenLieu.NhanBanhMi or NhomNguyenLieu.BaoBiBanh,
                LoaiMonCongThuc.BanhNgot => nhom is NhomNguyenLieu.BanhNgotNhapSan or NhomNguyenLieu.BaoBiBanh,
                LoaiMonCongThuc.DoUong => nhom is NhomNguyenLieu.DoUong,
                _ => true
            };
        }

        /// <summary>Câu báo lỗi nếu có nguyên liệu không hợp với món; null nếu công thức hợp lệ.</summary>
        public static string? KiemTra(LoaiMonCongThuc loaiMon, IEnumerable<string> tenNguyenLieu)
        {
            List<string> sai = tenNguyenLieu.Where(t => !HopLe(loaiMon, t)).ToList();
            return sai.Count == 0
                ? null
                : $"Món thuộc nhóm {TenLoai(loaiMon)} nên không dùng được: {string.Join(", ", sai)}.";
        }

        public static string TenLoai(LoaiMonCongThuc loaiMon) => loaiMon switch
        {
            LoaiMonCongThuc.BanhMi => "bánh mì",
            LoaiMonCongThuc.BanhNgot => "bánh ngọt",
            LoaiMonCongThuc.DoUong => "đồ uống",
            _ => "khác"
        };

        private static bool CoTu(string daTach, string tu) => daTach.Contains(" " + tu + " ", StringComparison.Ordinal);

        /// <summary>" từ từ từ " chữ thường, bỏ dấu câu, chuẩn Unicode dựng sẵn để so nguyên từ.</summary>
        private static string TachTu(string? s)
        {
            var sb = new StringBuilder(" ");
            foreach (char c in (s ?? "").Normalize(NormalizationForm.FormC).ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
                else if (sb[^1] != ' ') sb.Append(' ');
            }
            if (sb[^1] != ' ') sb.Append(' ');
            return sb.ToString();
        }
    }
}
