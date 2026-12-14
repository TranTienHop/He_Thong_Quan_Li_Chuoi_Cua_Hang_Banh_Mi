using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Security;

namespace QuanLyCuaHangBanhMi.Services
{
    /// <summary>Nghiệp vụ Khách hàng thành viên (BLL) trên repository EF Core.</summary>
    public sealed class KhachHangService
    {
        private readonly IKhachHangRepository _repo;

        public KhachHangService(IKhachHangRepository repo) => _repo = repo ?? throw new ArgumentNullException(nameof(repo));

        public static KhachHangService TaoMacDinh() => new(new EfKhachHangRepository());

        public Task<List<LuaChon>> HangThanhVienAsync() => _repo.HangThanhVienAsync();

        public Task<List<KhachHangDong>> TimKiemAsync(string tuKhoa) => _repo.TimKiemAsync((tuKhoa ?? "").Trim());

        /// <summary>Kiểm tra dữ liệu rồi thêm (CustomerId = 0) hoặc cập nhật khách hàng.</summary>
        public async Task LuuAsync(CustomerSaveModel model)
        {
            AuthorizationGuard.Demand(PermissionCodes.PosCustomer);

            string hoTen = (model.HoTen ?? "").Trim();
            string? loi = KiemTraDuLieu.HoTen(hoTen) ?? KiemTraDuLieu.SoDienThoai(model.SoDienThoai, batBuoc: true);
            if (loi != null) throw new InvalidOperationException(loi);
            string soDienThoai = KiemTraDuLieu.ChuanHoaSoDienThoai(model.SoDienThoai);
            if (model.MaHang <= 0) throw new InvalidOperationException(L.T("Chọn hạng thành viên."));
            if (model.Diem < 0) throw new InvalidOperationException(L.T("Điểm không được âm."));
            string? email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
            if (KiemTraDuLieu.Email(email) is string loiEmail)
                throw new InvalidOperationException(loiEmail);
            if (await _repo.TrungSoDienThoaiAsync(soDienThoai, model.CustomerId))
                throw new InvalidOperationException(L.F("Số điện thoại {0} đã thuộc về khách hàng khác.", soDienThoai));

            await _repo.LuuAsync(new CustomerSaveModel
            {
                CustomerId = model.CustomerId,
                MaHang = model.MaHang,
                HoTen = hoTen,
                SoDienThoai = soDienThoai,
                Diem = model.Diem,
                Email = email,
                GhiChu = string.IsNullOrWhiteSpace(model.GhiChu) ? null : model.GhiChu.Trim(),
                DangHoatDong = model.DangHoatDong
            });
        }

        public Task NgungHoatDongAsync(int maKhachHang)
        {
            AuthorizationGuard.Demand(PermissionCodes.PosCustomer);
            return _repo.NgungHoatDongAsync(maKhachHang);
        }
    }
}
