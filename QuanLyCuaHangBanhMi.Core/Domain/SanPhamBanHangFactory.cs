using System;
using System.Collections.Generic;
using System.Data;

namespace QuanLyCuaHangBanhMi.Domain
{
    /// <summary>Factory: chọn lớp con theo dữ liệu (SanPham.LoaiSanPham + DanhMuc.NhomMon), không đoán theo tên.</summary>
    public static class SanPhamBanHangFactory
    {
        /// <summary>Từ một dòng menu POS (OrderRepository.GetPosMenu).</summary>
        public static SanPhamBanHang FromPosMenuRow(DataRow row, IReadOnlyList<ThanhPhanMon>? thanhPhan = null)
        {
            ArgumentNullException.ThrowIfNull(row);
            decimal? coTheBan = row.IsNull("CoTheBan") ? null : Convert.ToDecimal(row["CoTheBan"]);
            return Create(row.Field<int>("MaSanPham"), row.Field<string>("TenSanPham") ?? "",
                row.Field<string>("LoaiSanPham") ?? "ThanhPham", DocNhomMon(row.Field<string>("NhomMon")),
                row.Field<string>("TenDanhMuc") ?? "", row.Field<decimal>("GiaBan"), coTheBan, thanhPhan);
        }

        public static SanPhamBanHang Create(int maSanPham, string tenSanPham, string loaiSanPham, NhomMon nhomMon,
            string tenDanhMuc, decimal giaBan, decimal? coTheBan, IReadOnlyList<ThanhPhanMon>? thanhPhan = null)
        {
            if (loaiSanPham == "Combo") return new ComboItem(maSanPham, tenSanPham, tenDanhMuc, giaBan, coTheBan);
            return nhomMon switch
            {
                NhomMon.BanhMiNgot => new BanhMiNgot(maSanPham, tenSanPham, loaiSanPham, tenDanhMuc, giaBan, coTheBan),
                NhomMon.DoUong => new DoUong(maSanPham, tenSanPham, loaiSanPham, tenDanhMuc, giaBan, coTheBan),
                _ => new BanhMiMan(maSanPham, tenSanPham, loaiSanPham, tenDanhMuc, giaBan, coTheBan, thanhPhan)
            };
        }

        public static string TenNhomMon(NhomMon nhom) => nhom switch
        {
            NhomMon.BanhMiNgot => L.T("Bánh mì ngọt"),
            NhomMon.DoUong => L.T("Đồ uống"),
            _ => L.T("Bánh mì mặn")
        };

        /// <summary>Đọc cột DanhMuc.NhomMon; CHECK trong CSDL bảo đảm chỉ có ba giá trị.</summary>
        public static NhomMon DocNhomMon(string? giaTri)
            => Enum.TryParse(giaTri, ignoreCase: false, out NhomMon nhom) && Enum.IsDefined(nhom)
                ? nhom
                : throw new InvalidOperationException($"Nhóm món không hợp lệ: \"{giaTri}\".");
    }
}
