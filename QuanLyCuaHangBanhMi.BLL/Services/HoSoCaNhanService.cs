using System;
using System.Threading.Tasks;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Services
{
    /// <summary>
    /// UC-24: người dùng (mọi vai trò) xem và tự cập nhật thông tin cá nhân của chính mình.
    /// Chỉ thao tác trên tài khoản đang đăng nhập — không nhận mã tài khoản từ giao diện.
    /// </summary>
    public sealed class HoSoCaNhanService
    {
        private readonly IHoSoCaNhanRepository _repo;

        public HoSoCaNhanService(IHoSoCaNhanRepository repo) => _repo = repo ?? throw new ArgumentNullException(nameof(repo));

        public static HoSoCaNhanService TaoMacDinh() => new(new EfHoSoCaNhanRepository());

        public async Task<HoSoCaNhan> LayAsync()
        {
            int maTaiKhoan = TaiKhoanDangDangNhap();
            return await _repo.LayAsync(maTaiKhoan)
                ?? throw new InvalidOperationException(L.T("Không tìm thấy tài khoản đang đăng nhập."));
        }

        public async Task LuuAsync(string hoTen, string? soDienThoai, string? email)
        {
            int maTaiKhoan = TaiKhoanDangDangNhap();
            string? loi = KiemTraDuLieu.HoTen(hoTen)
                       ?? KiemTraDuLieu.SoDienThoai(soDienThoai, batBuoc: false)
                       ?? KiemTraDuLieu.Email(email);
            if (loi != null) throw new ArgumentException(loi);

            string ten = hoTen.Trim();
            string? sdt = string.IsNullOrWhiteSpace(soDienThoai) ? null : KiemTraDuLieu.ChuanHoaSoDienThoai(soDienThoai);
            string? mail = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
            if (!await _repo.LuuAsync(maTaiKhoan, ten, sdt, mail))
                throw new InvalidOperationException(L.T("Không tìm thấy tài khoản đang đăng nhập."));

            UserSession.FullName = ten; // tiêu đề màn hình chính hiển thị tên mới ngay
        }

        private static int TaiKhoanDangDangNhap() => UserSession.UserID > 0
            ? UserSession.UserID
            : throw new UnauthorizedAccessException(L.T("Bạn cần đăng nhập để xem hồ sơ cá nhân."));
    }
}
