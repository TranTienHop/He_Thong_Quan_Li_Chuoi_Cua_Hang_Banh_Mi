using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace QuanLyCuaHangBanhMi.Data.Repositories
{
    /// <summary>Hồ sơ của người đang đăng nhập (TaiKhoan → NhanVien → VaiTro, ChiNhanh).</summary>
    public sealed record HoSoCaNhan(
        int MaNhanVien, string MaCodeNhanVien, string TenDangNhap, string HoTen,
        string? SoDienThoai, string? Email, string? ChucVu, string TenVaiTro, string TenChiNhanh);

    public interface IHoSoCaNhanRepository
    {
        Task<HoSoCaNhan?> LayAsync(int maTaiKhoan);
        Task<bool> LuuAsync(int maTaiKhoan, string hoTen, string? soDienThoai, string? email);
    }

    /// <summary>EF Core: đọc bằng chiếu qua navigation, ghi chỉ các cột người dùng được tự sửa.</summary>
    public sealed class EfHoSoCaNhanRepository : IHoSoCaNhanRepository
    {
        public async Task<HoSoCaNhan?> LayAsync(int maTaiKhoan)
        {
            await using var db = AppDb.Create();
            return await db.TaiKhoans.AsNoTracking()
                .Where(t => t.MaTaiKhoan == maTaiKhoan)
                .Select(t => new HoSoCaNhan(
                    t.MaNhanVien, t.MaNhanVienNavigation.MaCode, t.TenDangNhap, t.MaNhanVienNavigation.HoTen,
                    t.MaNhanVienNavigation.SoDienThoai, t.MaNhanVienNavigation.Email, t.MaNhanVienNavigation.ChucVu,
                    t.MaVaiTroNavigation.TenVaiTro, t.MaNhanVienNavigation.MaChiNhanhNavigation.TenChiNhanh))
                .FirstOrDefaultAsync();
        }

        public async Task<bool> LuuAsync(int maTaiKhoan, string hoTen, string? soDienThoai, string? email)
        {
            await using var db = AppDb.Create();
            var nv = await db.TaiKhoans.Where(t => t.MaTaiKhoan == maTaiKhoan)
                .Select(t => t.MaNhanVienNavigation).FirstOrDefaultAsync();
            if (nv == null) return false;
            // Chỉ đổi thông tin liên hệ; mã nhân viên, chức vụ, chi nhánh, vai trò do quản trị viên quản lý.
            nv.HoTen = hoTen;
            nv.SoDienThoai = soDienThoai;
            nv.Email = email;
            await db.SaveChangesAsync();
            return true;
        }
    }
}
