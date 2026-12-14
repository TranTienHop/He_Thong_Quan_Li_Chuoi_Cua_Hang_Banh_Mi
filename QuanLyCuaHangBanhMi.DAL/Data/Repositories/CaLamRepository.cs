using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Data.Repositories
{
    /// <summary>Một dòng nhật ký ca làm (tên thuộc tính trùng tên cột lưới).</summary>
    public sealed record CaLamDong(
        int MaCa, int MaChiNhanh, string TenChiNhanh, int MaNhanVien, string MaCodeNhanVien, string HoTen,
        DateTime GioMo, DateTime? GioDong, decimal TienDauCa, decimal? TienCuoiCa,
        decimal? TienHeThong, decimal? TienThucDem, decimal? ChenhLech, string TrangThai, string GhiChu);

    internal interface ICaLamRepository
    {
        Task<List<CaLamDong>> TimKiemAsync(DateTime tuNgay, DateTime denNgayKhongGom, int? maChiNhanh, string? trangThai);
        Task<List<LuaChon>> ChiNhanhAsync(int? chiGioiHan);
        Task<List<LuaChon>> NhanVienAsync(int maChiNhanh);
        Task<int> MoCaAsync(int maChiNhanh, int maNhanVien, decimal tienDauCa, string? ghiChu);
        Task DongCaAsync(int maCa, decimal tienThucDem, string? ghiChu, int? chiGioiHan);
        Task DuyetCaAsync(int maCa, int? chiGioiHan);
    }

    /// <summary>
    /// Nhật ký ca làm qua EF Core. Mở/đóng/duyệt ca chạy trong transaction Serializable (bọc bằng
    /// execution strategy vì DbContext bật EnableRetryOnFailure) để hai máy không mở trùng ca.
    /// </summary>
    internal sealed class EfCaLamRepository : ICaLamRepository
    {
        public async Task<List<CaLamDong>> TimKiemAsync(DateTime tuNgay, DateTime denNgayKhongGom, int? maChiNhanh, string? trangThai)
        {
            await using var db = AppDb.Create();
            IQueryable<NhatKyCaLam> q = db.NhatKyCaLams.AsNoTracking()
                .Where(ca => ca.GioMo >= tuNgay && ca.GioMo < denNgayKhongGom);
            if (maChiNhanh.HasValue) q = q.Where(ca => ca.MaChiNhanh == maChiNhanh.Value);
            if (trangThai != null) q = q.Where(ca => ca.TrangThai == trangThai);

            return await q.OrderByDescending(ca => ca.GioMo).ThenByDescending(ca => ca.MaCa)
                .Select(ca => new CaLamDong(
                    ca.MaCa, ca.MaChiNhanh, ca.MaChiNhanhNavigation.TenChiNhanh,
                    ca.MaNhanVien, ca.MaNhanVienNavigation.MaCode, ca.MaNhanVienNavigation.HoTen,
                    ca.GioMo, ca.GioDong, ca.TienDauCa, ca.TienCuoiCa, ca.TienHeThong, ca.TienThucDem,
                    ca.TienThucDem - ca.TienHeThong, // null nếu một trong hai null (giống SQL)
                    ca.TrangThai, ca.GhiChu ?? ""))
                .ToListAsync();
        }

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
                .Where(n => n.MaChiNhanh == maChiNhanh && n.DangHoatDong && n.MaChiNhanhNavigation.DangHoatDong)
                .OrderBy(n => n.HoTen).ThenBy(n => n.MaCode)
                .Select(n => new LuaChon(n.MaNhanVien, n.MaCode + " · " + n.HoTen))
                .ToListAsync();
        }

        public Task<int> MoCaAsync(int maChiNhanh, int maNhanVien, decimal tienDauCa, string? ghiChu) =>
            TrongTransactionAsync(async db =>
            {
                ChiNhanh cn = await db.ChiNhanhs.FindAsync(maChiNhanh)
                    ?? throw new InvalidOperationException(L.T("Chi nhánh không tồn tại."));
                if (!cn.DangHoatDong)
                    throw new InvalidOperationException(L.T("Không thể mở ca tại chi nhánh đã ngừng hoạt động."));

                NhanVien nv = await db.NhanViens.FindAsync(maNhanVien)
                    ?? throw new InvalidOperationException(L.T("Nhân viên không tồn tại."));
                if (!nv.DangHoatDong)
                    throw new InvalidOperationException(L.T("Không thể mở ca cho nhân viên đã ngừng hoạt động."));
                if (nv.MaChiNhanh != maChiNhanh)
                    throw new InvalidOperationException(L.T("Nhân viên không thuộc chi nhánh đã chọn."));

                if (await db.NhatKyCaLams.AnyAsync(ca => ca.MaChiNhanh == maChiNhanh && ca.TrangThai == "DangMo"))
                    throw new InvalidOperationException(L.T("Chi nhánh đã có một ca đang mở."));

                var ca = new NhatKyCaLam
                {
                    MaChiNhanh = maChiNhanh, MaNhanVien = maNhanVien, GioMo = DateTime.Now,
                    TienDauCa = tienDauCa, TrangThai = "DangMo", GhiChu = ghiChu
                };
                db.NhatKyCaLams.Add(ca);
                await db.SaveChangesAsync();
                return ca.MaCa;
            });

        public Task DongCaAsync(int maCa, decimal tienThucDem, string? ghiChu, int? chiGioiHan) =>
            TrongTransactionAsync(async db =>
            {
                NhatKyCaLam ca = await LayCaAsync(db, maCa, chiGioiHan);
                if (ca.TrangThai != "DangMo")
                    throw new InvalidOperationException(L.T("Chỉ ca đang mở mới có thể đóng."));

                // Tiền mặt hệ thống = tiền đầu ca + các khoản thanh toán tiền mặt của hóa đơn thuộc ca.
                decimal tienMat = await db.ThanhToanHoaDons
                    .Where(tt => tt.HinhThuc == "TienMat" && tt.MaHoaDonNavigation.MaCa == maCa)
                    .SumAsync(tt => (decimal?)tt.SoTien) ?? 0m;

                ca.GioDong = DateTime.Now;
                ca.TienHeThong = ca.TienDauCa + tienMat;
                ca.TienCuoiCa = tienThucDem;
                ca.TienThucDem = tienThucDem;
                ca.TrangThai = "DaDong";
                ca.GhiChu = ghiChu ?? ca.GhiChu;
                await db.SaveChangesAsync();
                return 0;
            });

        public Task DuyetCaAsync(int maCa, int? chiGioiHan) =>
            TrongTransactionAsync(async db =>
            {
                NhatKyCaLam ca = await LayCaAsync(db, maCa, chiGioiHan);
                if (ca.TrangThai != "DaDong")
                    throw new InvalidOperationException(L.T("Chỉ ca đã đóng mới có thể duyệt."));
                ca.TrangThai = "DaDuyet";
                await db.SaveChangesAsync();
                return 0;
            });

        private static async Task<NhatKyCaLam> LayCaAsync(BanhMiDbContext db, int maCa, int? chiGioiHan)
        {
            NhatKyCaLam ca = await db.NhatKyCaLams.FindAsync(maCa)
                ?? throw new InvalidOperationException(L.T("Ca làm không tồn tại."));
            if (chiGioiHan.HasValue && ca.MaChiNhanh != chiGioiHan.Value)
                throw new UnauthorizedAccessException(L.T("Bạn chỉ được quản lý ca tại chi nhánh hiện tại."));
            return ca;
        }

        private static async Task<T> TrongTransactionAsync<T>(Func<BanhMiDbContext, Task<T>> viec)
        {
            await using var db = AppDb.Create();
            return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                db.ChangeTracker.Clear(); // lần thử lại bắt đầu sạch
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                T ketQua = await viec(db);
                await tx.CommitAsync();
                return ketQua;
            });
        }
    }
}
