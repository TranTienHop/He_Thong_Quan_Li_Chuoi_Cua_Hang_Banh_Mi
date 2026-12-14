using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using QuanLyCuaHangBanhMi.Data.Repositories;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Services
{
    /// <summary>Nghiệp vụ lịch phân công nhân viên vào danh mục ca làm (BLL) trên repository EF Core.</summary>
    public static class LichPhanCaService
    {
        private static readonly ILichPhanCaRepository Repo = new EfLichPhanCaRepository();

        public static Task<List<LuaChon>> ChiNhanhAsync()
        {
            EnsureCanManage();
            return Repo.ChiNhanhAsync(UserSession.IsAdmin ? null : RequireCurrentBranch());
        }

        public static Task<List<LuaChon>> NhanVienAsync(int branchId)
        {
            EnsureCanManage();
            ValidateBranchAccess(branchId);
            return Repo.NhanVienAsync(branchId);
        }

        public static Task<List<DanhMucCaDong>> DanhMucCaAsync()
        {
            EnsureCanManage();
            return Repo.DanhMucCaAsync();
        }

        public static Task<int> ThemCaAsync(string code, string name, TimeSpan start, TimeSpan end)
        {
            EnsureCanManage();
            string normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();
            string normalizedName = (name ?? string.Empty).Trim();
            if (normalizedCode.Length is < 1 or > 30)
                throw new ArgumentException(L.T("Mã ca phải có từ 1 đến 30 ký tự."), nameof(code));
            if (normalizedName.Length is < 1 or > 100)
                throw new ArgumentException(L.T("Tên ca phải có từ 1 đến 100 ký tự."), nameof(name));
            if (start == end)
                throw new ArgumentException(L.T("Giờ bắt đầu và kết thúc không được trùng nhau."));
            return Repo.ThemCaAsync(normalizedCode, normalizedName, TimeOnly.FromTimeSpan(start), TimeOnly.FromTimeSpan(end));
        }

        public static Task SuaCaAsync(int shiftId, string code, string name, TimeSpan start, TimeSpan end)
        {
            EnsureCanManage();
            if (shiftId <= 0)
                throw new ArgumentException(L.T("Ca làm không hợp lệ."), nameof(shiftId));
            string normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();
            string normalizedName = (name ?? string.Empty).Trim();
            if (normalizedCode.Length is < 1 or > 30)
                throw new ArgumentException(L.T("Mã ca phải có từ 1 đến 30 ký tự."), nameof(code));
            if (normalizedName.Length is < 1 or > 100)
                throw new ArgumentException(L.T("Tên ca phải có từ 1 đến 100 ký tự."), nameof(name));
            if (start == end)
                throw new ArgumentException(L.T("Giờ bắt đầu và kết thúc không được trùng nhau."));
            return Repo.SuaCaAsync(shiftId, normalizedCode, normalizedName, TimeOnly.FromTimeSpan(start), TimeOnly.FromTimeSpan(end));
        }

        public static Task<bool> DoiTrangThaiCaAsync(int shiftId)
        {
            EnsureCanManage();
            if (shiftId <= 0)
                throw new ArgumentException(L.T("Ca làm không hợp lệ."), nameof(shiftId));
            return Repo.DoiTrangThaiCaAsync(shiftId);
        }

        public static Task<List<LichPhanCaDong>> LichAsync(DateTime fromDate, DateTime toDate, int? branchId)
        {
            EnsureCanManage();
            if (fromDate.Date > toDate.Date)
                throw new ArgumentException(L.T("Ngày bắt đầu không được sau ngày kết thúc."));
            if ((toDate.Date - fromDate.Date).TotalDays > 30)
                throw new ArgumentException(L.T("Khoảng tra cứu lịch phân ca không được vượt quá 31 ngày."));

            int? effectiveBranch = branchId;
            if (!UserSession.IsAdmin)
            {
                int currentBranch = RequireCurrentBranch();
                if (branchId.HasValue && branchId.Value != currentBranch)
                    throw new UnauthorizedAccessException(L.T("Bạn chỉ được xem lịch tại chi nhánh hiện tại."));
                effectiveBranch = currentBranch;
            }

            return Repo.LichAsync(DateOnly.FromDateTime(fromDate), DateOnly.FromDateTime(toDate), effectiveBranch);
        }

        public static Task<int> XepCaAsync(int employeeId, int shiftId, int branchId, DateTime workDate, string? note)
        {
            EnsureCanManage();
            ValidateBranchAccess(branchId);
            if (employeeId <= 0 || shiftId <= 0)
                throw new ArgumentException(L.T("Nhân viên hoặc ca làm không hợp lệ."));
            string? normalizedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            if (normalizedNote?.Length > 255)
                throw new ArgumentException(L.T("Ghi chú không được vượt quá 255 ký tự."), nameof(note));

            return Repo.XepCaAsync(employeeId, shiftId, branchId, DateOnly.FromDateTime(workDate), normalizedNote);
        }

        public static async Task HuyLichAsync(int assignmentId)
        {
            EnsureCanManage();
            if (assignmentId <= 0)
                throw new ArgumentException(L.T("Lịch phân ca không hợp lệ."), nameof(assignmentId));
            if (!await Repo.HuyLichAsync(assignmentId, UserSession.IsAdmin ? null : RequireCurrentBranch()))
                throw new InvalidOperationException(L.T("Lịch không tồn tại, đã xử lý hoặc nằm ngoài chi nhánh được phép."));
        }

        private static void EnsureCanManage()
        {
            if (!UserSession.HasPermission("SYS_SHIFT"))
                throw new UnauthorizedAccessException(L.T("Bạn không có quyền quản lý lịch phân ca."));
        }

        private static void ValidateBranchAccess(int branchId)
        {
            if (branchId <= 0)
                throw new ArgumentException(L.T("Chi nhánh không hợp lệ."), nameof(branchId));
            if (!UserSession.IsAdmin && branchId != RequireCurrentBranch())
                throw new UnauthorizedAccessException(L.T("Bạn chỉ được quản lý lịch tại chi nhánh hiện tại."));
        }

        private static int RequireCurrentBranch()
        {
            if (UserSession.MaChiNhanh <= 0)
                throw new UnauthorizedAccessException(L.T("Phiên đăng nhập chưa có chi nhánh hợp lệ."));
            return UserSession.MaChiNhanh;
        }
    }
}
