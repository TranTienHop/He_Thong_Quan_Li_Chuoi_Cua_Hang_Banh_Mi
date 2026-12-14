using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Models;
using QuanLyCuaHangBanhMi.Security;

namespace QuanLyCuaHangBanhMi.Services
{
    /// <summary>Nghiệp vụ quản trị tài khoản (BLL) trên repository EF Core. Chỉ dành cho người có quyền SYS_ACCOUNT.</summary>
    public sealed class TaiKhoanService
    {
        private readonly ITaiKhoanRepository _repo;

        public TaiKhoanService(ITaiKhoanRepository repo) => _repo = repo ?? throw new ArgumentNullException(nameof(repo));

        public static TaiKhoanService TaoMacDinh() => new(new EfTaiKhoanRepository());

        public Task<List<TaiKhoanDong>> TimKiemAsync(string tuKhoa, bool? dangHoatDong)
        {
            EnsureAdmin();
            string kw = (tuKhoa ?? string.Empty).Trim();
            if (kw.Length > 100)
                throw new ArgumentException(L.T("Từ khóa tìm kiếm không được vượt quá 100 ký tự."), nameof(tuKhoa));
            return _repo.TimKiemAsync(kw, dangHoatDong);
        }

        public Task<List<LuaChon>> NhanVienChuaCoTaiKhoanAsync()
        {
            EnsureAdmin();
            return _repo.NhanVienChuaCoTaiKhoanAsync();
        }

        public Task<List<LuaChon>> VaiTroAsync()
        {
            EnsureAdmin();
            return _repo.VaiTroAsync();
        }

        public async Task<int> TaoAsync(AccountCreateModel model)
        {
            EnsureAdmin();
            ArgumentNullException.ThrowIfNull(model);

            string username = NormalizeUsername(model.Username);
            ValidatePassword(model.Password, nameof(model.Password));

            if (model.EmployeeId <= 0)
                throw new ArgumentException(L.T("Nhân viên không hợp lệ."), nameof(model.EmployeeId));
            if (model.RoleId <= 0)
                throw new ArgumentException(L.T("Vai trò không hợp lệ."), nameof(model.RoleId));
            if (model.BranchId.HasValue && model.BranchId.Value <= 0)
                throw new ArgumentException(L.T("Chi nhánh không hợp lệ."), nameof(model.BranchId));

            NhanVienCapTaiKhoan nv = await _repo.NhanVienCapTaiKhoanAsync(model.EmployeeId)
                ?? throw new InvalidOperationException(L.T("Nhân viên không tồn tại."));
            if (!nv.NhanVienDangHoatDong)
                throw new InvalidOperationException(L.T("Không thể cấp tài khoản cho nhân viên đã ngừng hoạt động."));
            if (!nv.ChiNhanhDangHoatDong)
                throw new InvalidOperationException(L.T("Không thể cấp tài khoản tại chi nhánh đã ngừng hoạt động."));
            if (nv.DaCoTaiKhoan)
                throw new InvalidOperationException(L.T("Nhân viên đã có tài khoản."));

            if (model.BranchId.HasValue)
            {
                if (!await _repo.ChiNhanhDangHoatDongAsync(model.BranchId.Value))
                    throw new InvalidOperationException(L.T("Chi nhánh không tồn tại hoặc đã ngừng hoạt động."));
                if (model.BranchId.Value != nv.MaChiNhanh)
                    throw new InvalidOperationException(L.T("Nhân viên không thuộc chi nhánh đã chọn."));
            }

            if (!await _repo.CoVaiTroAsync(model.RoleId))
                throw new InvalidOperationException(L.T("Vai trò không tồn tại."));
            if (await _repo.TrungTenDangNhapAsync(username))
                throw new InvalidOperationException(L.T("Tên đăng nhập đã tồn tại."));

            return await _repo.ThemAsync(model.EmployeeId, model.RoleId, username,
                PasswordHasher.Hash(model.Password), model.IsActive);
        }

        public async Task DatLaiMatKhauAsync(int maTaiKhoan, string matKhauMoi)
        {
            EnsureAdmin();
            if (maTaiKhoan <= 0)
                throw new ArgumentException(L.T("Tài khoản không hợp lệ."), nameof(maTaiKhoan));
            ValidatePassword(matKhauMoi, nameof(matKhauMoi));

            if (!await _repo.DatLaiMatKhauAsync(maTaiKhoan, PasswordHasher.Hash(matKhauMoi)))
                throw new InvalidOperationException(L.T("Tài khoản không tồn tại."));
        }

        public async Task<bool> DoiTrangThaiAsync(int maTaiKhoan)
        {
            EnsureAdmin();
            if (maTaiKhoan <= 0)
                throw new ArgumentException(L.T("Tài khoản không hợp lệ."), nameof(maTaiKhoan));
            if (maTaiKhoan == UserSession.UserID)
                throw new InvalidOperationException(L.T("Không thể khóa tài khoản đang đăng nhập."));

            return await _repo.DoiTrangThaiAsync(maTaiKhoan)
                ?? throw new InvalidOperationException(L.T("Tài khoản không tồn tại."));
        }

        private static void EnsureAdmin()
        {
            if (!UserSession.HasPermission("SYS_ACCOUNT"))
                throw new UnauthorizedAccessException(L.T("Bạn không có quyền quản lý tài khoản."));
        }

        private static string NormalizeUsername(string username)
        {
            string normalized = (username ?? string.Empty).Trim();
            if (normalized.Length < 3 || normalized.Length > 50)
                throw new ArgumentException(L.T("Tên đăng nhập phải có từ 3 đến 50 ký tự."), nameof(username));
            if (normalized.IndexOfAny(new[] { ' ', '\t', '\r', '\n' }) >= 0)
                throw new ArgumentException(L.T("Tên đăng nhập không được chứa khoảng trắng."), nameof(username));
            return normalized;
        }

        private static void ValidatePassword(string password, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
                throw new ArgumentException(L.T("Mật khẩu phải có ít nhất 6 ký tự."), parameterName);
            if (password.Length > 128)
                throw new ArgumentException(L.T("Mật khẩu không được vượt quá 128 ký tự."), parameterName);
        }
    }
}
