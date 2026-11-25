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
            => $"+ {TenSanPham} " + (GiaThem <= 0 ? "0đ" : GiaThem.ToString("N0", vn) + "đ");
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

        private static readonly Dictionary<string, string> NguyenLieuBoDuoc = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Pate gan"] = "Không pate",
            ["Ngò rí"] = "Không ngò",
            ["Lá mơ"] = "Không lá mơ",
            ["Dưa leo"] = "Không dưa leo",
            ["Đồ chua (cà rốt, củ cải)"] = "Không đồ chua",
            ["Xà lách"] = "Không xà lách",
            ["Hành tây"] = "Không hành",
            ["Sốt mayonnaise"] = "Không mayo",
            ["Chà bông"] = "Không chà bông",
            ["Tương cà"] = "Không tương cà",
            ["Mỡ hành"] = "Không mỡ hành",
            ["Phô mai Mozzarella"] = "Không phô mai",
            ["Bơ sáp (quả bơ)"] = "Không bơ"
        };

        private static NhomTuyChon DoCay() => new("Độ cay", true, new[]
        {
            new TuyChonMon("Cay vừa", macDinh: true), new TuyChonMon("Không cay"),
            new TuyChonMon("Ít cay"), new TuyChonMon("Nhiều cay")
        });

        /// <summary>Mức đá + mức đường cho đồ uống.</summary>
        public static IEnumerable<NhomTuyChon> DoUong(string tieuDeDa = "Mức đá", string tieuDeDuong = "Mức đường")
        {
            yield return new NhomTuyChon(tieuDeDa, true, new[]
            {
                new TuyChonMon("Nhiều đá"), new TuyChonMon("Không đá"), new TuyChonMon("Đá riêng")
            });
            yield return new NhomTuyChon(tieuDeDuong, true, new[]
            {
                new TuyChonMon("Ít đường"), new TuyChonMon("Nhiều đường"), new TuyChonMon("Không đường")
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
            if (boDuoc.Count > 0) yield return new NhomTuyChon("Bỏ thành phần", false, boDuoc);

            if (!coCay && boDuoc.Count == 0)
            {
                yield return DoCay();
                yield return new NhomTuyChon("Yêu cầu", false, new[]
                {
                    new TuyChonMon("Không rau"), new TuyChonMon("Không hành"), new TuyChonMon("Nướng giòn")
                });
                yield break;
            }

            var them = new List<TuyChonMon>();
            if (congThuc.Any(x => x.TenNguyenLieu.Equals("Pate gan", StringComparison.OrdinalIgnoreCase)))
                them.Add(new TuyChonMon("Thêm pate", 5000));
            them.Add(new TuyChonMon("Nướng giòn"));
            them.Add(new TuyChonMon("Thêm ớt"));
            yield return new NhomTuyChon("Thêm / khác", false, them);
        }
    }
}
