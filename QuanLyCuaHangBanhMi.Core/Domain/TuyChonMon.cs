using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace QuanLyCuaHangBanhMi.Domain
{
    /// <summary>
    /// Tùy chọn khách chọn cho một dòng món: "Thêm pate gan +5.000đ", "Không ngò rí", "Ít đá"…
    /// Value object bất biến; không phải món bán riêng nên không kế thừa SanPhamBanHang.
    /// </summary>
    /// <param name="MacDinh">Lựa chọn mặc định (ví dụ "Cay vừa"): được chọn sẵn và không ghi vào đơn.</param>
    /// <param name="ThanhPhan">Nguyên liệu mà lựa chọn tác động; "Không X" và "Thêm X" cùng X thì loại trừ nhau.</param>
    public sealed record TuyChonMon(string Ten, decimal GiaThem = 0, bool MacDinh = false, string? ThanhPhan = null)
    {
        /// <summary>Dòng ghi vào ghi chú đơn hàng, ví dụ "+ Thêm pate gan 5.000đ".</summary>
        public string DongGhiChu(CultureInfo vn)
            => $"+ {Ten} " + (GiaThem <= 0 ? L.T("0đ") : GiaThem.ToString("N0", vn) + "đ");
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

    /// <summary>Các nhóm tùy chọn cố định, không phụ thuộc công thức món.</summary>
    public static class DanhMucTuyChon
    {
        public static NhomTuyChon DoCay() => new(L.T("Độ cay"), true, new[]
        {
            new TuyChonMon(L.T("Cay vừa"), MacDinh: true), new TuyChonMon(L.T("Không cay")),
            new TuyChonMon(L.T("Ít cay")), new TuyChonMon(L.T("Nhiều cay"))
        });

        /// <summary>Yêu cầu chung khi món chưa có thành phần nào để chọn (combo, món chưa khai báo công thức).</summary>
        public static NhomTuyChon YeuCauChung() => new(L.T("Yêu cầu"), false, new[]
        {
            new TuyChonMon(L.T("Không rau")), new TuyChonMon(L.T("Không hành")), new TuyChonMon(L.T("Nướng giòn"))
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
    }
}
