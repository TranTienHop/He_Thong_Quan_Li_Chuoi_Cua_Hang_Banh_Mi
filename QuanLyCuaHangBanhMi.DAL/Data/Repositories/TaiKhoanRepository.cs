using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Data.Repositories
{
    /// <summary>Truy cập dữ liệu tài khoản đăng nhập.</summary>
    public interface ITaiKhoanRepository
    {
        Task<List<TaiKhoanDong>> TimKiemAsync(string tuKhoa, bool? dangHoatDong);
        Task<List<LuaChon>> NhanVienChuaCoTaiKhoanAsync();
        Task<List<LuaChon>> VaiTroAsync();
        Task<NhanVienCapTaiKhoan?> NhanVienCapTaiKhoanAsync(int maNhanVien);
        Task<bool> CoVaiTroAsync(int maVaiTro);
        Task<bool> ChiNhanhDangHoatDongAsync(int maChiNhanh);
        Task<bool> TrungTenDangNhapAsync(string tenDangNhap);
        Task<int> ThemAsync(int maNhanVien, int maVaiTro, string tenDangNhap, string matKhauBam, bool dangHoatDong);
        Task<bool> DatLaiMatKhauAsync(int maTaiKhoan, string matKhauBam);
        Task<bool?> DoiTrangThaiAsync(int maTaiKhoan);
    }

    /// <summary>
    /// Cài đặt bằng EF Core: LINQ + Include/chiếu (Select) thay cho câu SQL viết tay.
    /// Mỗi lời gọi mở một DbContext ngắn hạn (unit of work) rồi giải phóng.
    /// </summary>
    public sealed class EfTaiKhoanRepository : ITaiKhoanRepository
    {
        public async Task<List<TaiKhoanDong>> TimKiemAsync(string tuKhoa, bool? dangHoatDong)
        {
            await using var db = AppDb.Create();
            IQueryable<TaiKhoan> q = db.TaiKhoans.AsNoTracking();

            if (dangHoatDong.HasValue)
                q = q.Where(t => t.DangHoatDong == dangHoatDong.Value);

            if (tuKhoa.Length > 0)
                q = q.Where(t => t.TenDangNhap.Contains(tuKhoa)
                              || t.MaNhanVienNavigation.HoTen.Contains(tuKhoa)
                              || t.MaNhanVienNavigation.MaCode.Contains(tuKhoa)
                              || t.MaVaiTroNavigation.TenVaiTro.Contains(tuKhoa)
                              || t.MaVaiTroNavigation.MaCode.Contains(tuKhoa)
                              || t.MaNhanVienNavigation.MaChiNhanhNavigation.TenChiNhanh.Contains(tuKhoa));

            return await q
                .OrderBy(t => t.TenDangNhap)
                .Select(t => new TaiKhoanDong(
                    t.MaTaiKhoan,
                    t.TenDangNhap,
                    t.MaNhanVienNavigation.HoTen,
                    t.MaNhanVienNavigation.MaCode,
                    t.MaVaiTroNavigation.TenVaiTro,
                    t.MaNhanVienNavigation.MaChiNhanhNavigation.TenChiNhanh,
                    t.DangHoatDong,
                    t.LanDangNhapCuoi))
                .ToListAsync();
        }

        public async Task<List<LuaChon>> NhanVienChuaCoTaiKhoanAsync()
        {
            await using var db = AppDb.Create();
            return await db.NhanViens.AsNoTracking()
                .Where(n => n.TaiKhoan == null && n.DangHoatDong && n.MaChiNhanhNavigation.DangHoatDong)
                .OrderBy(n => n.HoTen).ThenBy(n => n.MaCode)
                .Select(n => new LuaChon(n.MaNhanVien, n.MaCode + " - " + n.HoTen + " (" + n.MaChiNhanhNavigation.TenChiNhanh + ")"))
                .ToListAsync();
        }

        public async Task<List<LuaChon>> VaiTroAsync()
        {
            await using var db = AppDb.Create();
            return await db.VaiTros.AsNoTracking()
                .OrderBy(v => v.MaVaiTro)
                .Select(v => new LuaChon(v.MaVaiTro, v.MaCode + " - " + v.TenVaiTro))
                .ToListAsync();
        }

        public async Task<NhanVienCapTaiKhoan?> NhanVienCapTaiKhoanAsync(int maNhanVien)
        {
            await using var db = AppDb.Create();
            return await db.NhanViens.AsNoTracking()
                .Where(n => n.MaNhanVien == maNhanVien)
                .Select(n => new NhanVienCapTaiKhoan(
                    n.MaNhanVien,
                    n.MaChiNhanh,
                    n.DangHoatDong,
                    n.MaChiNhanhNavigation.DangHoatDong,
                    n.TaiKhoan != null))
                .FirstOrDefaultAsync();
        }

        public async Task<bool> CoVaiTroAsync(int maVaiTro)
        {
            await using var db = AppDb.Create();
            return await db.VaiTros.AnyAsync(v => v.MaVaiTro == maVaiTro);
        }

        public async Task<bool> ChiNhanhDangHoatDongAsync(int maChiNhanh)
        {
            await using var db = AppDb.Create();
            return await db.ChiNhanhs.AnyAsync(c => c.MaChiNhanh == maChiNhanh && c.DangHoatDong);
        }

        public async Task<bool> TrungTenDangNhapAsync(string tenDangNhap)
        {
            await using var db = AppDb.Create();
            return await db.TaiKhoans.AnyAsync(t => t.TenDangNhap == tenDangNhap);
        }

        public async Task<int> ThemAsync(int maNhanVien, int maVaiTro, string tenDangNhap, string matKhauBam, bool dangHoatDong)
        {
            await using var db = AppDb.Create();
            var taiKhoan = new TaiKhoan
            {
                MaNhanVien = maNhanVien,
                MaVaiTro = maVaiTro,
                TenDangNhap = tenDangNhap,
                MatKhauBam = matKhauBam,
                DangHoatDong = dangHoatDong
            };
            db.TaiKhoans.Add(taiKhoan);
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new InvalidOperationException(L.T("Tên đăng nhập hoặc nhân viên đã được gắn với một tài khoản khác."), ex);
            }
            return taiKhoan.MaTaiKhoan; // EF tự gán khóa IDENTITY sau khi lưu.
        }

        public async Task<bool> DatLaiMatKhauAsync(int maTaiKhoan, string matKhauBam)
        {
            await using var db = AppDb.Create();
            // Cập nhật hàng loạt không cần nạp entity; đồng thời gỡ khóa do đăng nhập sai.
            int soDong = await db.TaiKhoans
                .Where(t => t.MaTaiKhoan == maTaiKhoan)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.MatKhauBam, matKhauBam)
                    .SetProperty(t => t.SoLanDangNhapThatBai, (byte)0)
                    .SetProperty(t => t.KhoaDen, (DateTime?)null));
            return soDong > 0;
        }

        public async Task<bool?> DoiTrangThaiAsync(int maTaiKhoan)
        {
            await using var db = AppDb.Create();
            TaiKhoan? taiKhoan = await db.TaiKhoans.FindAsync(maTaiKhoan);
            if (taiKhoan == null) return null;
            taiKhoan.DangHoatDong = !taiKhoan.DangHoatDong; // change tracking phát hiện thay đổi
            await db.SaveChangesAsync();
            return taiKhoan.DangHoatDong;
        }
    }
}
