using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System.Text.RegularExpressions;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Services
{
    /// <summary>Nghiệp vụ quản lý vai trò và phân quyền menu (BLL) trên repository EF Core.</summary>
    public static partial class VaiTroService
    {
        private static readonly IVaiTroRepository Repo = new EfVaiTroRepository();

        public static Task<List<VaiTroDong>> TimKiemAsync(string keyword)
        {
            EnsureCanManageRoles();
            string normalizedKeyword = (keyword ?? string.Empty).Trim();
            if (normalizedKeyword.Length > 100)
                throw new ArgumentException(L.T("Từ khóa tìm kiếm không được vượt quá 100 ký tự."), nameof(keyword));

            return Repo.TimKiemAsync(normalizedKeyword);
        }

        public static Task<List<MenuQuyenDong>> MenuAsync()
        {
            EnsureCanManageRoles();
            return Repo.MenuAsync();
        }

        public static async Task<IReadOnlyList<int>> QuyenAsync(int roleId)
        {
            EnsureCanManageRoles();
            ValidateRoleId(roleId);
            return await Repo.QuyenCuaVaiTroAsync(roleId)
                ?? throw new InvalidOperationException(L.T("Vai trò không tồn tại."));
        }

        public static async Task<int> TaoAsync(RoleCreateModel model)
        {
            EnsureCanManageRoles();
            ArgumentNullException.ThrowIfNull(model);

            string code = NormalizeCode(model.Code);
            string name = NormalizeName(model.Name);
            string? description = NormalizeDescription(model.Description);
            int[] permissionIds = NormalizePermissionIds(model.PermissionIds);

            if (await Repo.TrungMaAsync(code))
                throw new InvalidOperationException(L.T("Mã vai trò đã tồn tại."));

            return await Repo.ThemAsync(code, name, description, permissionIds);
        }

        public static Task CapNhatAsync(RoleUpdateModel model)
        {
            EnsureCanManageRoles();
            ArgumentNullException.ThrowIfNull(model);
            ValidateRoleId(model.RoleId);

            string name = NormalizeName(model.Name);
            string? description = NormalizeDescription(model.Description);
            int[] permissionIds = NormalizePermissionIds(model.PermissionIds);
            return Repo.SuaAsync(model.RoleId, name, description, permissionIds);
        }

        private static void EnsureCanManageRoles()
        {
            if (!UserSession.HasPermission("SYS_ROLE"))
                throw new UnauthorizedAccessException(L.T("Bạn không có quyền quản lý vai trò."));
        }

        private static void ValidateRoleId(int roleId)
        {
            if (roleId <= 0)
                throw new ArgumentException(L.T("Vai trò không hợp lệ."), nameof(roleId));
        }

        private static string NormalizeCode(string code)
        {
            string normalized = (code ?? string.Empty).Trim().ToUpperInvariant();
            if (normalized.Length < 2 || normalized.Length > 30)
                throw new ArgumentException(L.T("Mã vai trò phải có từ 2 đến 30 ký tự."), nameof(code));
            if (!RoleCodePattern().IsMatch(normalized))
                throw new ArgumentException(
                    L.T("Mã vai trò chỉ được chứa chữ cái không dấu, chữ số và dấu gạch dưới."), nameof(code));
            return normalized;
        }

        private static string NormalizeName(string name)
        {
            string normalized = (name ?? string.Empty).Trim();
            if (normalized.Length == 0 || normalized.Length > 100)
                throw new ArgumentException(L.T("Tên vai trò phải có từ 1 đến 100 ký tự."), nameof(name));
            return normalized;
        }

        private static string? NormalizeDescription(string? description)
        {
            string? normalized = description?.Trim();
            if (string.IsNullOrEmpty(normalized))
                return null;
            if (normalized.Length > 255)
                throw new ArgumentException(L.T("Mô tả không được vượt quá 255 ký tự."), nameof(description));
            return normalized;
        }

        private static int[] NormalizePermissionIds(IReadOnlyCollection<int>? permissionIds)
        {
            if (permissionIds is null)
                return Array.Empty<int>();
            if (permissionIds.Any(id => id <= 0))
                throw new ArgumentException(L.T("Danh sách quyền không hợp lệ."), nameof(permissionIds));
            return permissionIds.Distinct().ToArray();
        }

        [GeneratedRegex("^[A-Z0-9_]+$", RegexOptions.CultureInvariant)]
        private static partial Regex RoleCodePattern();
    }
}
