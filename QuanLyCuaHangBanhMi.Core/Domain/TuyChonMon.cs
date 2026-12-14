using System;
using System.Collections.Generic;
using System.Linq;

namespace QuanLyCuaHangBanhMi.Domain
{
    /// <summary>
    /// Tùy chọn thêm vào món (topping / yêu cầu): "Thêm pate +5.000đ", "Không hành", "Ít đá"…
    /// Kế thừa SanPhamBanHang giống DrinkTopping kế thừa Product: có tên và giá, được gắn vào một món chính.
    /// </summary>
    public sealed class TuyChonMon : SanPhamBanHang
    {
        public TuyChonMon(string ten, decimal giaThem = 0, bool macDinh = false)
            : base(0, ten, "TuyChon", "", giaThem, null)
        {
            MacDinh = macDinh;
        }

        /// <summary>Lựa chọn mặc định (ví dụ "Cay vừa"): được chọn sẵn và không ghi vào đơn.</summary>
        public bool MacDinh { get; }

        public decimal GiaThem => GiaBan;

        public override string IconEmoji => "➕";
        public override bool TinhVaoNenKhuyenMai => true;   // tiền topping cộng vào giá món
        public override bool ChoPhepTuyChinh => false;

        /// <summary>Bản thân một tùy chọn không có tùy chọn con.</summary>
        public override IReadOnlyList<NhomTuyChon> TaoNhomTuyChon(
            IReadOnlyList<(string TenNguyenLieu, decimal SoLuong)> congThuc) => Array.Empty<NhomTuyChon>();

        /// <summary>Dòng ghi vào ghi chú đơn hàng, ví dụ "+ Thêm pate 5.000đ".</summary>
        public string DongGhiChu(System.Globalization.CultureInfo vn)
            => $"+ {TenSanPham} " + (GiaThem <= 0 ? L.T("0đ") : GiaThem.ToString("N0", vn) + "đ");
    }

    /// <summary>Một nhóm tùy chọn trên form tùy chỉnh món (Độ cay, Bỏ thành phần, Mức đá…).</summary>
    public sealed class NhomTuyChon
    {
        public NhomTuyChon(string ten, bool chiChonMot, IEnumerable<TuyChonMon> tuyChon)
        {
            Ten = ten;
            ChiChonMot = chiChonMot;
            TuyChon = tuyChon.ToList();
        }

        public string Ten { get; }
        /// <summary>true: chỉ chọn được một (như nút radio); false: chọn nhiều.</summary>
        public bool ChiChonMot { get; }
        public IReadOnlyList<TuyChonMon> TuyChon { get; }
    }

    /// <summary>Danh mục tùy chọn dùng chung cho các loại món (dữ liệu, không phụ thuộc giao diện).</summary>
    public static class DanhMucTuyChon
    {
        private static readonly HashSet<string> NguyenLieuCay = new(StringComparer.OrdinalIgnoreCase)
        {
            "Ớt tươi", "Tương ớt", "Wasabi"
        };

        private static Dictionary<string, string> NguyenLieuBoDuoc => new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Pate gan"] = L.T("Không pate"),
            ["Ngò rí"] = L.T("Không ngò"),
            ["Lá mơ"] = L.T("Không lá mơ"),
            ["Dưa leo"] = L.T("Không dưa leo"),
            ["Đồ chua (cà rốt, củ cải)"] = L.T("Không đồ chua"),
            ["Xà lách"] = L.T("Không xà lách"),
            ["Hành tây"] = L.T("Không hành"),
            ["Sốt mayonnaise"] = L.T("Không mayo"),
            ["Chà bông"] = L.T("Không chà bông"),
            ["Tương cà"] = L.T("Không tương cà"),
            ["Mỡ hành"] = L.T("Không mỡ hành"),
            ["Phô mai Mozzarella"] = L.T("Không phô mai"),
            ["Bơ sáp (quả bơ)"] = L.T("Không bơ")
        };

        private static NhomTuyChon DoCay() => new(L.T("Độ cay"), true, new[]
        {
            new TuyChonMon(L.T("Cay vừa"), macDinh: true), new TuyChonMon(L.T("Không cay")),
            new TuyChonMon(L.T("Ít cay")), new TuyChonMon(L.T("Nhiều cay"))
        });

        /// <summary>Mức đá + mức đường cho đồ uống.</summary>
        public static IEnumerable<NhomTuyChon> DoUong(string tieuDeDa = "Mức đá", string tieuDeDuong = "Mức đường")
        {
            yield return new NhomTuyChon(tieuDeDa, true, new[]
            {
                new TuyChonMon(L.T("Nhiều đá")), new TuyChonMon(L.T("Không đá")), new TuyChonMon(L.T("Đá riêng"))
            });
            yield return new NhomTuyChon(tieuDeDuong, true, new[]
            {
                new TuyChonMon(L.T("Ít đường")), new TuyChonMon(L.T("Nhiều đường")), new TuyChonMon(L.T("Không đường"))
            });
        }

        /// <summary>Tùy chọn cho bánh mì, dựa trên công thức (nguyên liệu nào bỏ được, có cay không…).</summary>
        public static IEnumerable<NhomTuyChon> BanhMi(IReadOnlyList<(string TenNguyenLieu, decimal SoLuong)> congThuc)
        {
            bool coCay = congThuc.Any(x => NguyenLieuCay.Contains(x.TenNguyenLieu));
            if (coCay) yield return DoCay();

            var boDuoc = congThuc
                .Select(x => x.TenNguyenLieu)
                .Where(NguyenLieuBoDuoc.ContainsKey)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(n => new TuyChonMon(NguyenLieuBoDuoc[n]))
                .ToList();
            if (boDuoc.Count > 0) yield return new NhomTuyChon(L.T("Bỏ thành phần"), false, boDuoc);

            if (!coCay && boDuoc.Count == 0)
            {
                yield return DoCay();
                yield return new NhomTuyChon(L.T("Yêu cầu"), false, new[]
                {
                    new TuyChonMon(L.T("Không rau")), new TuyChonMon(L.T("Không hành")), new TuyChonMon(L.T("Nướng giòn"))
                });
                yield break;
            }

            var them = new List<TuyChonMon>();
            if (congThuc.Any(x => x.TenNguyenLieu.Equals("Pate gan", StringComparison.OrdinalIgnoreCase)))
                them.Add(new TuyChonMon(L.T("Thêm pate"), 5000));
            them.Add(new TuyChonMon(L.T("Nướng giòn")));
            them.Add(new TuyChonMon(L.T("Thêm ớt")));
            yield return new NhomTuyChon(L.T("Thêm / khác"), false, them);
        }
    }
}
