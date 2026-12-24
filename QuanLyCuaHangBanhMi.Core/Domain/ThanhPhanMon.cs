using System;
using System.Collections.Generic;

namespace QuanLyCuaHangBanhMi.Domain
{
    /// <summary>Loại nguyên liệu, lưu ở cột NguyenLieu.LoaiThanhPhan. Null = dùng chung (đường, khăn giấy…).</summary>
    public enum LoaiThanhPhan { Thit, RauCu, NuocSot, Cay, VoBanh, BaoBi, BanhNgot, PhaChe }

    /// <summary>
    /// Một thành phần trong công thức món (lớp trừu tượng). Mỗi loại tự quyết định khách được bỏ / thêm gì,
    /// nên form tùy chỉnh không còn bảng so tên nguyên liệu.
    /// </summary>
    public abstract class ThanhPhanMon
    {
        protected ThanhPhanMon(string ten, decimal soLuong, decimal? giaThem)
        {
            Ten = ten ?? "";
            SoLuong = soLuong;
            GiaThem = giaThem;
        }

        public string Ten { get; }
        /// <summary>Định lượng cho một phần (đơn vị gốc của nguyên liệu).</summary>
        public decimal SoLuong { get; }
        /// <summary>Giá khi khách gọi thêm; null = không bán thêm.</summary>
        public decimal? GiaThem { get; }

        /// <summary>Lựa chọn "Không …" cho thành phần này, null nếu không bỏ được.</summary>
        public virtual TuyChonMon? TuyChonBo => null;

        /// <summary>Các lựa chọn thêm (có thể tính tiền) cho thành phần này.</summary>
        public virtual IEnumerable<TuyChonMon> TuyChonThem => Array.Empty<TuyChonMon>();

        /// <summary>Thành phần cay: món có nó thì hiện nhóm "Độ cay".</summary>
        public virtual bool LamMonCay => false;

        public string MoTa() => $"{SoLuong:0.##} {Ten}";

        /// <summary>Tên gọn để ghép vào câu: "Đồ chua (cà rốt, củ cải)" → "đồ chua".</summary>
        protected string TenGon
        {
            get
            {
                int ngoac = Ten.IndexOf('(');
                string ten = (ngoac > 0 ? Ten[..ngoac] : Ten).Trim();
                return ten.Length == 0 ? ten : char.ToLowerInvariant(ten[0]) + ten[1..];
            }
        }

        protected TuyChonMon Khong() => new(L.F("Không {0}", TenGon), ThanhPhan: Ten);

        /// <summary>Đọc giá trị cột LoaiThanhPhan (chuỗi trong CSDL) thành enum; chuỗi rỗng / lạ = dùng chung.</summary>
        public static LoaiThanhPhan? DocLoai(string? giaTri)
            => Enum.TryParse(giaTri, ignoreCase: false, out LoaiThanhPhan loai) && Enum.IsDefined(loai) ? loai : null;

        /// <summary>Tên hiển thị của loại trên màn hình quản lý.</summary>
        public static string TenLoai(LoaiThanhPhan? loai) => loai switch
        {
            LoaiThanhPhan.Thit => L.T("Thịt / nhân"),
            LoaiThanhPhan.RauCu => L.T("Rau củ"),
            LoaiThanhPhan.NuocSot => L.T("Nước sốt"),
            LoaiThanhPhan.Cay => L.T("Gia vị cay"),
            LoaiThanhPhan.VoBanh => L.T("Vỏ bánh"),
            LoaiThanhPhan.BaoBi => L.T("Bao bì"),
            LoaiThanhPhan.BanhNgot => L.T("Bánh ngọt nhập"),
            LoaiThanhPhan.PhaChe => L.T("Pha chế"),
            _ => L.T("Dùng chung")
        };

        /// <summary>Factory: tạo đúng lớp con theo loại lưu trong CSDL.</summary>
        public static ThanhPhanMon Tao(string ten, decimal soLuong, LoaiThanhPhan? loai, decimal? giaThem) => loai switch
        {
            LoaiThanhPhan.Thit => new ThanhPhanThit(ten, soLuong, giaThem),
            LoaiThanhPhan.RauCu => new ThanhPhanRauCu(ten, soLuong, giaThem),
            LoaiThanhPhan.NuocSot => new ThanhPhanNuocSot(ten, soLuong, giaThem),
            LoaiThanhPhan.Cay => new ThanhPhanCay(ten, soLuong, giaThem),
            LoaiThanhPhan.VoBanh => new ThanhPhanVoBanh(ten, soLuong, giaThem),
            _ => new ThanhPhanKhac(ten, soLuong, giaThem)
        };
    }

    /// <summary>
    /// Thịt / nhân. Topping phụ (có giá thêm, như pate, chà bông) thì bỏ được và gọi thêm được;
    /// nhân chính (chả lụa, heo quay…) giữ nguyên.
    /// </summary>
    public sealed class ThanhPhanThit : ThanhPhanMon
    {
        public ThanhPhanThit(string ten, decimal soLuong, decimal? giaThem) : base(ten, soLuong, giaThem) { }

        public override TuyChonMon? TuyChonBo => GiaThem.HasValue ? Khong() : null;

        public override IEnumerable<TuyChonMon> TuyChonThem
        {
            get
            {
                if (GiaThem is decimal gia) yield return new TuyChonMon(L.F("Thêm {0}", TenGon), gia, ThanhPhan: Ten);
            }
        }
    }

    /// <summary>Rau củ: khách bỏ được.</summary>
    public sealed class ThanhPhanRauCu : ThanhPhanMon
    {
        public ThanhPhanRauCu(string ten, decimal soLuong, decimal? giaThem) : base(ten, soLuong, giaThem) { }
        public override TuyChonMon? TuyChonBo => Khong();
    }

    /// <summary>Nước sốt: khách bỏ được.</summary>
    public sealed class ThanhPhanNuocSot : ThanhPhanMon
    {
        public ThanhPhanNuocSot(string ten, decimal soLuong, decimal? giaThem) : base(ten, soLuong, giaThem) { }
        public override TuyChonMon? TuyChonBo => Khong();
    }

    /// <summary>Ớt, tương ớt, wasabi: không bỏ riêng mà chỉnh bằng nhóm "Độ cay".</summary>
    public sealed class ThanhPhanCay : ThanhPhanMon
    {
        public ThanhPhanCay(string ten, decimal soLuong, decimal? giaThem) : base(ten, soLuong, giaThem) { }
        public override bool LamMonCay => true;
    }

    /// <summary>Vỏ bánh: không bỏ được, chỉ yêu cầu nướng giòn.</summary>
    public sealed class ThanhPhanVoBanh : ThanhPhanMon
    {
        public ThanhPhanVoBanh(string ten, decimal soLuong, decimal? giaThem) : base(ten, soLuong, giaThem) { }
        public override IEnumerable<TuyChonMon> TuyChonThem { get { yield return new TuyChonMon(L.T("Nướng giòn")); } }
    }

    /// <summary>Bao bì, nguyên liệu pha chế, bánh nhập sẵn, đồ dùng chung: khách không chỉnh.</summary>
    public sealed class ThanhPhanKhac : ThanhPhanMon
    {
        public ThanhPhanKhac(string ten, decimal soLuong, decimal? giaThem) : base(ten, soLuong, giaThem) { }
    }
}
