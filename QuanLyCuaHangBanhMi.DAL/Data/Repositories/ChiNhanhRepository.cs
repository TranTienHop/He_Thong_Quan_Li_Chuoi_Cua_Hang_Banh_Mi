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
    internal enum BranchToggleOutcome
    {
        Success,
        NotFound,
        CurrentBranch,
        OpenShift
    }

    internal readonly record struct BranchToggleResult(BranchToggleOutcome Outcome, bool NewStatus);

    /// <summary>Một dòng danh sách chi nhánh (tên thuộc tính trùng tên cột lưới).</summary>
    public sealed record ChiNhanhDong(
        int MaChiNhanh, string MaCode, string TenChiNhanh, byte LoaiChiNhanh,
        string DiaChi, string SoDienThoai, bool DangHoatDong, int SoNhanVien, int SoCaDangMo)
    {
        public string TenLoai => LoaiChiNhanh == 2 ? L.T("Lò/Kho tổng") : "Cửa hàng";
    }

    internal interface IChiNhanhRepository
    {
        Task<List<ChiNhanhDong>> TimKiemAsync(string tuKhoa, bool? dangHoatDong, byte? loai);
        Task<bool> TrungMaAsync(string maCode);
        Task<int> ThemAsync(string maCode, string ten, byte loai, string? diaChi, string? soDienThoai, bool dangHoatDong);
        Task<bool> SuaAsync(int maChiNhanh, string ten, byte loai, string? diaChi, string? soDienThoai);
        Task<BranchToggleResult> DoiTrangThaiAsync(int maChiNhanh, int chiNhanhHienTai);
    }

    /// <summary>Chi nhánh qua EF Core: đếm nhân viên / ca đang mở bằng navigation collection.</summary>
    internal sealed class EfChiNhanhRepository : IChiNhanhRepository
    {
        public async Task<List<ChiNhanhDong>> TimKiemAsync(string tuKhoa, bool? dangHoatDong, byte? loai)
        {
            await using var db = AppDb.Create();
            IQueryable<ChiNhanh> q = db.ChiNhanhs.AsNoTracking();
            if (dangHoatDong.HasValue) q = q.Where(c => c.DangHoatDong == dangHoatDong.Value);
            if (loai.HasValue) q = q.Where(c => c.LoaiChiNhanh == loai.Value);
            if (tuKhoa.Length > 0)
                q = q.Where(c => c.MaCode.Contains(tuKhoa) || c.TenChiNhanh.Contains(tuKhoa)
                              || (c.DiaChi ?? "").Contains(tuKhoa) || (c.SoDienThoai ?? "").Contains(tuKhoa));

            return await q.OrderBy(c => c.MaChiNhanh)
                .Select(c => new ChiNhanhDong(
                    c.MaChiNhanh, c.MaCode, c.TenChiNhanh, c.LoaiChiNhanh,
                    c.DiaChi ?? "", c.SoDienThoai ?? "", c.DangHoatDong,
                    c.NhanViens.Count(),
                    c.NhatKyCaLams.Count(ca => ca.TrangThai == "DangMo")))
                .ToListAsync();
        }

        public async Task<bool> TrungMaAsync(string maCode)
        {
            await using var db = AppDb.Create();
            return await db.ChiNhanhs.AnyAsync(c => c.MaCode == maCode);
        }

        public async Task<int> ThemAsync(string maCode, string ten, byte loai, string? diaChi, string? soDienThoai, bool dangHoatDong)
        {
            await using var db = AppDb.Create();
            var cn = new ChiNhanh
            {
                MaCode = maCode, TenChiNhanh = ten, LoaiChiNhanh = loai,
                DiaChi = diaChi, SoDienThoai = soDienThoai, DangHoatDong = dangHoatDong
            };
            db.ChiNhanhs.Add(cn);
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new InvalidOperationException(L.T("Mã chi nhánh đã tồn tại."), ex);
            }
            return cn.MaChiNhanh;
        }

        public async Task<bool> SuaAsync(int maChiNhanh, string ten, byte loai, string? diaChi, string? soDienThoai)
        {
            await using var db = AppDb.Create();
            ChiNhanh? cn = await db.ChiNhanhs.FindAsync(maChiNhanh);
            if (cn == null) return false;
            cn.TenChiNhanh = ten;
            cn.LoaiChiNhanh = loai;
            cn.DiaChi = diaChi;
            cn.SoDienThoai = soDienThoai;
            await db.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Khóa/mở chi nhánh trong transaction Serializable để không có ca nào được mở chen vào giữa
        /// lúc kiểm tra và lúc cập nhật. Có EnableRetryOnFailure nên phải bọc trong execution strategy.
        /// </summary>
        public async Task<BranchToggleResult> DoiTrangThaiAsync(int maChiNhanh, int chiNhanhHienTai)
        {
            await using var db = AppDb.Create();
            return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                ChiNhanh? cn = await db.ChiNhanhs.SingleOrDefaultAsync(c => c.MaChiNhanh == maChiNhanh);
                if (cn == null) return new BranchToggleResult(BranchToggleOutcome.NotFound, false);

                if (cn.DangHoatDong)
                {
                    if (maChiNhanh == chiNhanhHienTai)
                        return new BranchToggleResult(BranchToggleOutcome.CurrentBranch, true);
                    if (await db.NhatKyCaLams.AnyAsync(ca => ca.MaChiNhanh == maChiNhanh && ca.TrangThai == "DangMo"))
                        return new BranchToggleResult(BranchToggleOutcome.OpenShift, true);
                }

                cn.DangHoatDong = !cn.DangHoatDong;
                await db.SaveChangesAsync();
                await tx.CommitAsync();
                return new BranchToggleResult(BranchToggleOutcome.Success, cn.DangHoatDong);
            });
        }
    }
}
