using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Security
{
    internal static class AuthorizationGuard
    {
        public static void Demand(string permissionCode)
        {
            if (!UserSession.HasPermission(permissionCode))
                throw new UnauthorizedAccessException(L.F("Tài khoản không có quyền {0}.", permissionCode));
        }
    }
}
