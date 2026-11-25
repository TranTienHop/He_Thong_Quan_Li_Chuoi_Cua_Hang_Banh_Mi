using System;

namespace QuanLyCuaHangBanhMi.Domain
{
    /// <summary>
    /// Quy định bán hàng (BR-07, BR-08, BR-10 trong docs/YEU_CAU_PHAN_MEM.md).
    /// Lưu ở bảng CauHinh_BanHang để quản lý đổi được mà không phải sửa code.
    /// </summary>
    public sealed record QuyDinhBanHang(decimal TienTichMotDiem, decimal TienMotDiemDoi, decimal PhiShipNoiBoMacDinh)
    {
        /// <summary>Giá trị gốc của quán: 10.000đ tích 1 điểm, 1 điểm đổi 1.000đ, ship nội bộ 15.000đ.</summary>
        public static QuyDinhBanHang MacDinh { get; } = new(10_000m, 1_000m, 15_000m);
    }

    /// <summary>Chương trình khuyến mãi áp cho một đơn (value object, bất biến).</summary>
    public sealed record KhuyenMaiDonHang(
        int MaKhuyenMai, string TenKhuyenMai, string LoaiGiam, decimal GiaTriGiam, decimal? GiamToiDa, decimal DonToiThieu)
    {
        public const string PhanTram = "PhanTram";

        public bool DuDonToiThieu(decimal nen) => nen > 0 && nen >= DonToiThieu;

        /// <summary>
        /// BR-04: giảm theo phần trăm thì làm tròn xuống nghìn và không vượt trần; giảm số tiền thì lấy đúng số đó.
        /// Không bao giờ giảm quá phần tiền được tính khuyến mãi; chưa đủ đơn tối thiểu thì không giảm.
        /// </summary>
        public decimal TinhTienGiam(decimal nen)
        {
            if (!DuDonToiThieu(nen)) return 0;
            decimal tien = GiaTriGiam;
            if (LoaiGiam == PhanTram)
            {
                tien = TinhTienDonHang.LamTronXuongNghin(nen * GiaTriGiam / 100m);
                if (GiamToiDa is decimal tran) tien = Math.Min(tien, tran);
            }
            return Math.Min(tien, nen);
        }
    }

    public enum TrangThaiKhuyenMai
    {
        KhongChon,
        ApDung,
        ChiApDungTaiQuay,
        ChuaDuDonToiThieu
    }

    /// <summary>Kết quả tính tiền một đơn — mọi con số hiển thị và lưu đều lấy từ đây.</summary>
    public sealed record KetQuaTinhTien(
        decimal TienHang,
        decimal NenKhuyenMai,
        TrangThaiKhuyenMai TrangThaiKhuyenMai,
        decimal TienGiamKhuyenMai,
        decimal TienGiamHang,
        int DiemDoiToiDa,
        int DiemTru,
        decimal TienDoiDiem,
        decimal PhiShip,
        decimal TongThanhToan,
        int DiemCong)
    {
        public decimal TongGiam => TienGiamKhuyenMai + TienGiamHang + TienDoiDiem;
    }

    /// <summary>
    /// Domain service tính tiền đơn bán hàng. Màn hình POS dùng để hiển thị, còn OrderServiceImpl
    /// dùng lại đúng hàm này để tính lại phía nghiệp vụ trước khi lưu — hai nơi không thể lệch luật.
    /// </summary>
    public static class TinhTienDonHang
    {
        public const string NguonTaiQuay = "POS";
        public const string LoaiGiaoHang = "GiaoHang";

        public static decimal LamTronXuongNghin(decimal tien) => Math.Floor(tien / 1000m) * 1000m;

        /// <param name="diemMuonDoi">Số điểm thu ngân nhập; bị giới hạn về [0, số điểm tối đa được đổi].</param>
        public static KetQuaTinhTien Tinh(DonHang don, KhuyenMaiDonHang? khuyenMai, string nguonDon, string loaiDon,
            decimal phiShipNhap, int diemMuonDoi, QuyDinhBanHang quyDinh)
        {
            ArgumentNullException.ThrowIfNull(don);
            ArgumentNullException.ThrowIfNull(quyDinh);
            bool taiQuay = nguonDon == NguonTaiQuay;

            decimal tienHang = don.TienHang;
            decimal nen = don.NenKhuyenMai;

            // BR-03: mỗi đơn tối đa một chương trình, chỉ áp cho đơn tại quầy.
            var trangThai = TrangThaiKhuyenMai.KhongChon;
            decimal giamKm = 0;
            if (khuyenMai != null)
            {
                if (!taiQuay) trangThai = TrangThaiKhuyenMai.ChiApDungTaiQuay;
                else if (!khuyenMai.DuDonToiThieu(nen)) trangThai = TrangThaiKhuyenMai.ChuaDuDonToiThieu;
                else
                {
                    trangThai = TrangThaiKhuyenMai.ApDung;
                    giamKm = khuyenMai.TinhTienGiam(nen);
                }
            }

            // BR-05: giảm theo hạng tính trên phần còn lại sau khuyến mãi.
            KhachHangThanhVien? khach = don.KhachHang;
            decimal giamHang = khach?.TinhGiamTheoHang(nen - giamKm) ?? 0;

            // BR-08: đổi điểm không vượt điểm đang có và không vượt số tiền còn phải trả.
            decimal truocDiem = tienHang - giamKm - giamHang;
            int diemToiDa = khach?.DiemDoiToiDa(truocDiem, quyDinh.TienMotDiemDoi) ?? 0;
            int diemTru = Math.Clamp(diemMuonDoi, 0, diemToiDa);
            decimal tienDoiDiem = diemTru * quyDinh.TienMotDiemDoi;

            // BR-10: phí ship chỉ thu với đơn giao hàng tại quầy (đơn Grab/Shopee do sàn thu).
            decimal phiShip = loaiDon == LoaiGiaoHang && taiQuay ? Math.Max(0, phiShipNhap) : 0;
            decimal tong = Math.Max(0, tienHang - giamKm - giamHang - tienDoiDiem + phiShip);

            // BR-07: tích điểm trên tiền khách thực trả, không tính phí ship.
            int diemCong = khach != null ? (int)Math.Floor((tong - phiShip) / quyDinh.TienTichMotDiem) : 0;

            return new KetQuaTinhTien(tienHang, nen, trangThai, giamKm, giamHang, diemToiDa, diemTru, tienDoiDiem,
                phiShip, tong, diemCong);
        }
    }
}
