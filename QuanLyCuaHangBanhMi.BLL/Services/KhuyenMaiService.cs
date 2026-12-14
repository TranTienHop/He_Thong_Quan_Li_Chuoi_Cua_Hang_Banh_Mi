using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Security;

namespace QuanLyCuaHangBanhMi.Services
{
    /// <summary>Nghiệp vụ Chương trình khuyến mãi (BLL) trên repository EF Core.</summary>
    public sealed class KhuyenMaiService
    {
        private readonly IKhuyenMaiRepository _repo;

        public KhuyenMaiService(IKhuyenMaiRepository repo) => _repo = repo ?? throw new ArgumentNullException(nameof(repo));

        public static KhuyenMaiService TaoMacDinh() => new(new EfKhuyenMaiRepository());

        /// <summary>Chi nhánh bán hàng, thêm dòng "Tất cả chi nhánh" (mã 0 = áp dụng mọi nơi).</summary>
        public async Task<List<LuaChon>> ChiNhanhLuaChonAsync()
        {
            var chiNhanh = await _repo.ChiNhanhBanHangAsync();
            chiNhanh.Insert(0, new LuaChon(0, L.T("Tất cả chi nhánh")));
            return chiNhanh;
        }

        public Task<List<KhuyenMaiDong>> TatCaAsync() => _repo.TatCaAsync();

        public async Task LuuAsync(PromoSaveModel model)
        {
            AuthorizationGuard.Demand(PermissionCodes.MenuPromotion);

            string ma = (model.Code ?? "").Trim().ToUpperInvariant();
            string ten = (model.Name ?? "").Trim();
            if (ma.Length == 0 || ten.Length == 0) throw new InvalidOperationException(L.T("Nhập mã và tên chương trình."));
            if (ma.Length > 30) throw new InvalidOperationException(L.T("Mã khuyến mãi tối đa 30 ký tự."));
            if (model.LoaiGiam is not ("PhanTram" or "SoTien")) throw new InvalidOperationException(L.T("Loại giảm không hợp lệ."));
            if (model.GiaTri <= 0) throw new InvalidOperationException(L.T("Giá trị giảm phải lớn hơn 0."));
            if (model.LoaiGiam == "PhanTram" && model.GiaTri > 100) throw new InvalidOperationException(L.T("Giảm theo phần trăm tối đa 100%."));
            if (model.DonToiThieu < 0) throw new InvalidOperationException(L.T("Đơn tối thiểu không được âm."));
            if (model.NgayKetThuc <= model.NgayBatDau) throw new InvalidOperationException(L.T("Ngày kết thúc phải sau ngày bắt đầu."));
            if (await _repo.TrungMaAsync(ma, model.PromoId))
                throw new InvalidOperationException(L.F("Mã khuyến mãi \"{0}\" đã tồn tại.", ma));

            await _repo.LuuAsync(new PromoSaveModel
            {
                PromoId = model.PromoId,
                Code = ma,
                Name = ten,
                LoaiGiam = model.LoaiGiam,
                GiaTri = model.GiaTri,
                // Trần giảm chỉ có nghĩa với giảm theo phần trăm.
                GiamToiDa = model.LoaiGiam == "PhanTram" ? model.GiamToiDa : null,
                DonToiThieu = model.DonToiThieu,
                MaChiNhanh = model.MaChiNhanh is > 0 ? model.MaChiNhanh : null,
                NgayBatDau = model.NgayBatDau,
                NgayKetThuc = model.NgayKetThuc,
                DangHoatDong = model.DangHoatDong
            });
        }

        public Task TatAsync(int maKhuyenMai)
        {
            AuthorizationGuard.Demand(PermissionCodes.MenuPromotion);
            return _repo.TatAsync(maKhuyenMai);
        }
    }
}
