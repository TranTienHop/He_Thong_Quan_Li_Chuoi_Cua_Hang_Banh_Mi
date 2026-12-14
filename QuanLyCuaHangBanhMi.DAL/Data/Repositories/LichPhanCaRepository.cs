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
    /// <summary>Một ca trong danh mục ca làm (ô chọn ca).</summary>
    public sealed record DanhMucCaDong(int MaCaLam, string MaCode, string TenCa, TimeSpan GioBatDau, TimeSpan GioKetThuc, bool DangHoatDong)
    {
        public string HienThi => $"{MaCode} · {TenCa}{(DangHoatDong ? "" : L.T(" (Ngừng)"))}";
    }

    /// <summary>Một dòng lịch phân ca (tên thuộc tính trùng tên cột lưới cũ).</summary>
    public sealed record LichPhanCaDong(
        int MaLich, DateTime NgayLam, string TenChiNhanh, string MaNhanVien, string HoTen,
        string MaCa, string TenCa, TimeSpan GioBatDau, TimeSpan GioKetThuc, string TrangThai, string GhiChu);

    internal interface ILichPhanCaRepository
    {
        Task<List<LuaChon>> ChiNhanhAsync(int? chiGioiHan);
        Task<List<LuaChon>> NhanVienAsync(int maChiNhanh);
        Task<List<DanhMucCaDong>> DanhMucCaAsync();
        Task<int> ThemCaAsync(string maCode, string ten, TimeOnly batDau, TimeOnly ketThuc);
        Task SuaCaAsync(int maCaLam, string maCode, string ten, TimeOnly batDau, TimeOnly ketThuc);
        Task<bool> DoiTrangThaiCaAsync(int maCaLam);
        Task<List<LichPhanCaDong>> LichAsync(DateOnly tuNgay, DateOnly denNgay, int? maChiNhanh);
        Task<int> XepCaAsync(int maNhanVien, int maCaLam, int maChiNhanh, DateOnly ngayLam, string? ghiChu);
        Task<bool> HuyLichAsync(int maLich, int? chiGioiHan);
    }

    /// <summary>
    /// Danh mục ca + lịch phân ca qua EF Core. Hai bảng này do migration
    /// <c>TichHopPhanCaVaKhoaDangNhap</c> tạo ra (Code First), nên không còn phải dò schema lúc chạy.
    /// </summary>
    internal sealed class EfLichPhanCaRepository : ILichPhanCaRepository
    {
        public async Task<List<LuaChon>> ChiNhanhAsync(int? chiGioiHan)
        {
            await using var db = AppDb.Create();
            return await db.ChiNhanhs.AsNoTracking()
                .Where(c => c.DangHoatDong && (chiGioiHan == null || c.MaChiNhanh == chiGioiHan))
                .OrderBy(c => c.TenChiNhanh).ThenBy(c => c.MaCode)
                .Select(c => new LuaChon(c.MaChiNhanh, c.MaCode + " · " + c.TenChiNhanh))
                .ToListAsync();
        }

        public async Task<List<LuaChon>> NhanVienAsync(int maChiNhanh)
        {
            await using var db = AppDb.Create();
            return await db.NhanViens.AsNoTracking()
                .Where(n => n.MaChiNhanh == maChiNhanh && n.DangHoatDong)
                .OrderBy(n => n.HoTen).ThenBy(n => n.MaCode)
                .Select(n => new LuaChon(n.MaNhanVien, n.MaCode + " · " + n.HoTen))
                .ToListAsync();
        }

        public async Task<List<DanhMucCaDong>> DanhMucCaAsync()
        {
            await using var db = AppDb.Create();
            var ca = await db.DanhMucCaLams.AsNoTracking()
                .OrderBy(c => c.GioBatDau).ThenBy(c => c.TenCa)
                .ToListAsync();
            return ca.Select(c => new DanhMucCaDong(c.MaCaLam, c.MaCode, c.TenCa,
                c.GioBatDau.ToTimeSpan(), c.GioKetThuc.ToTimeSpan(), c.DangHoatDong)).ToList();
        }

        public async Task<int> ThemCaAsync(string maCode, string ten, TimeOnly batDau, TimeOnly ketThuc)
        {
            await using var db = AppDb.Create();
            var ca = new DanhMucCaLam { MaCode = maCode, TenCa = ten, GioBatDau = batDau, GioKetThuc = ketThuc };
            db.DanhMucCaLams.Add(ca);
            await LuuAsync(db, L.T("Mã ca làm đã tồn tại."));
            return ca.MaCaLam;
        }

        public async Task SuaCaAsync(int maCaLam, string maCode, string ten, TimeOnly batDau, TimeOnly ketThuc)
        {
            await using var db = AppDb.Create();
            DanhMucCaLam ca = await db.DanhMucCaLams.FindAsync(maCaLam)
                ?? throw new InvalidOperationException(L.T("Ca làm không tồn tại."));
            ca.MaCode = maCode;
            ca.TenCa = ten;
            ca.GioBatDau = batDau;
            ca.GioKetThuc = ketThuc;
            await LuuAsync(db, L.T("Mã ca làm đã được một ca khác sử dụng."));
        }

        public async Task<bool> DoiTrangThaiCaAsync(int maCaLam)
        {
            await using var db = AppDb.Create();
            DanhMucCaLam? ca = await db.DanhMucCaLams.FindAsync(maCaLam);
            if (ca == null) return false;
            ca.DangHoatDong = !ca.DangHoatDong;
            await db.SaveChangesAsync();
            return ca.DangHoatDong;
        }

        public async Task<List<LichPhanCaDong>> LichAsync(DateOnly tuNgay, DateOnly denNgay, int? maChiNhanh)
        {
            await using var db = AppDb.Create();
            var dong = await db.LichPhanCas.AsNoTracking()
                .Where(l => l.NgayLam >= tuNgay && l.NgayLam <= denNgay
                         && (maChiNhanh == null || l.MaChiNhanh == maChiNhanh))
                .OrderBy(l => l.NgayLam).ThenBy(l => l.MaCaLamNavigation.GioBatDau).ThenBy(l => l.MaNhanVienNavigation.HoTen)
                .Select(l => new
                {
                    l.MaLich, l.NgayLam, l.MaChiNhanhNavigation.TenChiNhanh,
                    MaNV = l.MaNhanVienNavigation.MaCode, l.MaNhanVienNavigation.HoTen,
                    MaCa = l.MaCaLamNavigation.MaCode, l.MaCaLamNavigation.TenCa,
                    l.MaCaLamNavigation.GioBatDau, l.MaCaLamNavigation.GioKetThuc,
                    l.TrangThai, l.GhiChu
                })
                .ToListAsync();
            // DateOnly/TimeOnly đổi sang DateTime/TimeSpan phía client để DataGridView định dạng quen thuộc.
            return dong.Select(l => new LichPhanCaDong(l.MaLich, l.NgayLam.ToDateTime(TimeOnly.MinValue),
                l.TenChiNhanh, l.MaNV, l.HoTen, l.MaCa, l.TenCa,
                l.GioBatDau.ToTimeSpan(), l.GioKetThuc.ToTimeSpan(), l.TrangThai, l.GhiChu ?? "")).ToList();
        }

        public async Task<int> XepCaAsync(int maNhanVien, int maCaLam, int maChiNhanh, DateOnly ngayLam, string? ghiChu)
        {
            await using var db = AppDb.Create();
            bool nhanVienHopLe = await db.NhanViens.AnyAsync(n => n.MaNhanVien == maNhanVien && n.DangHoatDong
                && n.MaChiNhanh == maChiNhanh && n.MaChiNhanhNavigation.DangHoatDong);
            if (!nhanVienHopLe)
                throw new InvalidOperationException(L.T("Nhân viên không hoạt động hoặc không thuộc chi nhánh đã chọn."));
            if (!await db.DanhMucCaLams.AnyAsync(c => c.MaCaLam == maCaLam && c.DangHoatDong))
                throw new InvalidOperationException(L.T("Ca làm không tồn tại hoặc đã ngừng sử dụng."));

            var lich = new LichPhanCa
            {
                MaCaLam = maCaLam, MaNhanVien = maNhanVien, MaChiNhanh = maChiNhanh, NgayLam = ngayLam, GhiChu = ghiChu
            };
            db.LichPhanCas.Add(lich);
            // Ràng buộc UNIQUE (nhân viên, ca, ngày) trong CSDL chặn xếp trùng kể cả khi hai máy bấm cùng lúc.
            await LuuAsync(db, L.T("Nhân viên đã được xếp ca này trong ngày đã chọn."));
            return lich.MaLich;
        }

        public async Task<bool> HuyLichAsync(int maLich, int? chiGioiHan)
        {
            await using var db = AppDb.Create();
            int soDong = await db.LichPhanCas
                .Where(l => l.MaLich == maLich && l.TrangThai == "DaXep" && (chiGioiHan == null || l.MaChiNhanh == chiGioiHan))
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.TrangThai, "Huy"));
            return soDong > 0;
        }

        private static async Task LuuAsync(BanhMiDbContext db, string thongBaoTrung)
        {
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new InvalidOperationException(thongBaoTrung, ex);
            }
        }
    }
}
