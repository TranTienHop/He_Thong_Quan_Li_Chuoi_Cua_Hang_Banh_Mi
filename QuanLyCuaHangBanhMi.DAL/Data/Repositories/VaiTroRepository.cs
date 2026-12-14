using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Data.Repositories
{
    /// <summary>Một dòng danh sách vai trò (tên thuộc tính trùng tên cột lưới).</summary>
    public sealed record VaiTroDong(int MaVaiTro, string MaCode, string TenVaiTro, string MoTa, int SoQuyen, int SoTaiKhoan);

    /// <summary>Một chức năng menu để tick phân quyền.</summary>
    public sealed record MenuQuyenDong(int MaMenu, string MaCode, string TenHienThi, string TenNhom);

    internal interface IVaiTroRepository
    {
        Task<List<VaiTroDong>> TimKiemAsync(string tuKhoa);
        Task<List<MenuQuyenDong>> MenuAsync();
        Task<List<int>?> QuyenCuaVaiTroAsync(int maVaiTro);
        Task<bool> TrungMaAsync(string maCode);
        Task<int> ThemAsync(string maCode, string ten, string? moTa, IReadOnlyCollection<int> maMenus);
        Task SuaAsync(int maVaiTro, string ten, string? moTa, IReadOnlyCollection<int> maMenus);
    }

    /// <summary>
    /// Vai trò ↔ Menu là quan hệ nhiều-nhiều (bảng nối VaiTro_Menu). EF Core ánh xạ bằng skip navigation
    /// <c>VaiTro.MaMenus</c>, nên gán quyền chỉ là thêm/bớt phần tử trong collection rồi SaveChanges.
    /// </summary>
    internal sealed class EfVaiTroRepository : IVaiTroRepository
    {
        public async Task<List<VaiTroDong>> TimKiemAsync(string tuKhoa)
        {
            await using var db = AppDb.Create();
            IQueryable<VaiTro> q = db.VaiTros.AsNoTracking();
            if (tuKhoa.Length > 0)
                q = q.Where(v => v.MaCode.Contains(tuKhoa) || v.TenVaiTro.Contains(tuKhoa) || (v.MoTa ?? "").Contains(tuKhoa));
            return await q.OrderBy(v => v.MaVaiTro)
                .Select(v => new VaiTroDong(v.MaVaiTro, v.MaCode, v.TenVaiTro, v.MoTa ?? "", v.MaMenus.Count(), v.TaiKhoans.Count()))
                .ToListAsync();
        }

        public async Task<List<MenuQuyenDong>> MenuAsync()
        {
            await using var db = AppDb.Create();
            // Menu con xếp ngay sau menu cha: sắp theo thứ tự của nhóm cha, rồi cha trước con.
            return await db.MenuChucNangs.AsNoTracking()
                .OrderBy(m => m.MaMenuChaNavigation != null ? m.MaMenuChaNavigation.ThuTu : m.ThuTu)
                .ThenBy(m => m.MaMenuCha == null ? 0 : 1)
                .ThenBy(m => m.ThuTu).ThenBy(m => m.TenHienThi)
                .Select(m => new MenuQuyenDong(m.MaMenu, m.MaCode, m.TenHienThi,
                    m.MaMenuChaNavigation != null ? m.MaMenuChaNavigation.TenHienThi : m.TenHienThi))
                .ToListAsync();
        }

        public async Task<List<int>?> QuyenCuaVaiTroAsync(int maVaiTro)
        {
            await using var db = AppDb.Create();
            var vaiTro = await db.VaiTros.AsNoTracking()
                .Where(v => v.MaVaiTro == maVaiTro)
                .Select(v => new { Menus = v.MaMenus.OrderBy(m => m.MaMenu).Select(m => m.MaMenu).ToList() })
                .FirstOrDefaultAsync();
            return vaiTro?.Menus;
        }

        public async Task<bool> TrungMaAsync(string maCode)
        {
            await using var db = AppDb.Create();
            return await db.VaiTros.AnyAsync(v => v.MaCode == maCode);
        }

        public async Task<int> ThemAsync(string maCode, string ten, string? moTa, IReadOnlyCollection<int> maMenus)
        {
            await using var db = AppDb.Create();
            var vaiTro = new VaiTro { MaCode = maCode, TenVaiTro = ten, MoTa = moTa };
            foreach (MenuChucNang menu in await LayMenuAsync(db, maMenus))
                vaiTro.MaMenus.Add(menu);
            db.VaiTros.Add(vaiTro);
            try { await db.SaveChangesAsync(); } // một lệnh SaveChanges = một transaction cho cả VaiTro lẫn VaiTro_Menu
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new InvalidOperationException(L.T("Mã vai trò đã tồn tại."), ex);
            }
            return vaiTro.MaVaiTro;
        }

        public async Task SuaAsync(int maVaiTro, string ten, string? moTa, IReadOnlyCollection<int> maMenus)
        {
            await using var db = AppDb.Create();
            VaiTro vaiTro = await db.VaiTros.Include(v => v.MaMenus).SingleOrDefaultAsync(v => v.MaVaiTro == maVaiTro)
                ?? throw new InvalidOperationException(L.T("Vai trò không tồn tại."));
            List<MenuChucNang> moi = await LayMenuAsync(db, maMenus);

            vaiTro.TenVaiTro = ten;
            vaiTro.MoTa = moTa;
            // Chỉ thêm/bớt phần chênh lệch; EF sinh INSERT/DELETE tương ứng trên VaiTro_Menu.
            foreach (MenuChucNang bo in vaiTro.MaMenus.Where(m => !maMenus.Contains(m.MaMenu)).ToList())
                vaiTro.MaMenus.Remove(bo);
            foreach (MenuChucNang them in moi.Where(m => vaiTro.MaMenus.All(x => x.MaMenu != m.MaMenu)))
                vaiTro.MaMenus.Add(them);
            await db.SaveChangesAsync();
        }

        private static async Task<List<MenuChucNang>> LayMenuAsync(BanhMiDbContext db, IReadOnlyCollection<int> maMenus)
        {
            if (maMenus.Count == 0) return new List<MenuChucNang>();
            List<MenuChucNang> menus = await db.MenuChucNangs.Where(m => maMenus.Contains(m.MaMenu)).ToListAsync();
            if (menus.Count != maMenus.Count)
                throw new InvalidOperationException(L.T("Danh sách quyền chứa menu không tồn tại."));
            return menus;
        }
    }
}
