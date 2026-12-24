using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using QuanLyCuaHangBanhMi.Domain;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Data.Repositories;

/// <summary>Truy xuất dữ liệu Thực đơn (danh mục, sản phẩm, đơn vị, giá theo chi nhánh).</summary>
public interface IMenuRepository
{
    /// <param name="chiNhanh">null = mọi chi nhánh đang hoạt động.</param>
    Task<List<ChiNhanh>> ChiNhanhDangHoatDongAsync(int? chiNhanh);

    Task<List<DanhMucDong>> DanhMucAsync(string tuKhoa);
    Task<List<LuaChon>> DanhMucLuaChonAsync();
    Task LuuDanhMucAsync(int maDanhMuc, string tenDanhMuc, NhomMon nhomMon, bool dangHoatDong);
    Task DoiTrangThaiDanhMucAsync(int maDanhMuc, bool dangHoatDong);

    Task<List<DonViDong>> DonViAsync(string tuKhoa);
    Task<List<LuaChon>> DonViLuaChonAsync();
    Task LuuDonViAsync(int maDonVi, string tenDonVi, string loaiDonVi);
    Task<DonViDong?> TimDonViAsync(int maDonVi);
    Task XoaDonViAsync(int maDonVi);

    /// <param name="chiNhanh">null = mọi sản phẩm; có giá trị = sản phẩm đang có giá tại chi nhánh đó.</param>
    Task<List<SanPhamDong>> SanPhamAsync(string tuKhoa, int? chiNhanh);
    Task<List<LuaChon>> SanPhamLuaChonAsync(int? chiNhanh);
    Task<bool> TrungSkuAsync(string sku, int boQuaMaSanPham);
    /// <returns>Mã sản phẩm vừa lưu (mã mới nếu thêm).</returns>
    Task<int> LuuSanPhamAsync(SanPhamLuu sanPham);
    Task NgungKinhDoanhAsync(int maSanPham);

    Task<List<GiaChiNhanhDong>> GiaChiNhanhAsync(int? chiNhanh, string tuKhoa);
    /// <returns>false nếu cập nhật một dòng giá không còn tồn tại.</returns>
    Task<bool> LuuGiaAsync(int maChiNhanh, int maSanPham, decimal giaBan, bool conBan, bool chiCapNhat);
    Task DoiTrangThaiBanAsync(int maChiNhanh, int maSanPham, bool conBan);
}

/// <summary>Cài đặt bằng Entity Framework Core: LINQ, Include, truy vấn và lưu bất đồng bộ.</summary>
public sealed class EfMenuRepository : IMenuRepository
{
    private static BanhMiDbContext Db() => AppDb.Create();

    public async Task<List<ChiNhanh>> ChiNhanhDangHoatDongAsync(int? chiNhanh)
    {
        await using var db = Db();
        return await db.ChiNhanhs.AsNoTracking()
            .Where(cn => cn.DangHoatDong && (chiNhanh == null || cn.MaChiNhanh == chiNhanh))
            .OrderBy(cn => cn.MaCode)
            .ToListAsync();
    }

    // ------------------------------------------------------------------ danh mục

    public async Task<List<DanhMucDong>> DanhMucAsync(string tuKhoa)
    {
        await using var db = Db();
        var ds = await db.DanhMucs.AsNoTracking()
            .Where(dm => tuKhoa == "" || dm.TenDanhMuc.Contains(tuKhoa))
            .OrderByDescending(dm => dm.DangHoatDong).ThenBy(dm => dm.TenDanhMuc)
            .Select(dm => new { dm.MaDanhMuc, dm.TenDanhMuc, dm.NhomMon, dm.DangHoatDong })
            .ToListAsync();
        return ds.Select(dm => new DanhMucDong(dm.MaDanhMuc, dm.TenDanhMuc,
            SanPhamBanHangFactory.DocNhomMon(dm.NhomMon), dm.DangHoatDong)).ToList();
    }

    public async Task<List<LuaChon>> DanhMucLuaChonAsync()
    {
        await using var db = Db();
        return await db.DanhMucs.AsNoTracking().OrderBy(dm => dm.TenDanhMuc)
            .Select(dm => new LuaChon(dm.MaDanhMuc, dm.TenDanhMuc)).ToListAsync();
    }

    public async Task LuuDanhMucAsync(int maDanhMuc, string tenDanhMuc, NhomMon nhomMon, bool dangHoatDong)
    {
        await using var db = Db();
        DanhMuc danhMuc = maDanhMuc == 0
            ? db.DanhMucs.Add(new DanhMuc()).Entity
            : await db.DanhMucs.FindAsync(maDanhMuc) ?? throw new InvalidOperationException(L.T("Danh mục không còn tồn tại."));
        danhMuc.TenDanhMuc = tenDanhMuc;
        danhMuc.NhomMon = nhomMon.ToString();
        danhMuc.DangHoatDong = dangHoatDong;
        await db.SaveChangesAsync();
    }

    public async Task DoiTrangThaiDanhMucAsync(int maDanhMuc, bool dangHoatDong)
    {
        await using var db = Db();
        await db.DanhMucs.Where(dm => dm.MaDanhMuc == maDanhMuc)
            .ExecuteUpdateAsync(s => s.SetProperty(dm => dm.DangHoatDong, dangHoatDong));
    }

    // ------------------------------------------------------------------ đơn vị

    public async Task<List<DonViDong>> DonViAsync(string tuKhoa)
    {
        await using var db = Db();
        return await db.DonVis.AsNoTracking()
            .Where(dv => tuKhoa == "" || dv.TenDonVi.Contains(tuKhoa))
            .OrderBy(dv => dv.LoaiDonVi).ThenBy(dv => dv.TenDonVi)
            .Select(dv => new DonViDong(dv.MaDonVi, dv.TenDonVi, dv.LoaiDonVi, dv.SanPhams.Count, dv.NguyenLieus.Count))
            .ToListAsync();
    }

    public async Task<List<LuaChon>> DonViLuaChonAsync()
    {
        await using var db = Db();
        return await db.DonVis.AsNoTracking().OrderBy(dv => dv.TenDonVi)
            .Select(dv => new LuaChon(dv.MaDonVi, dv.TenDonVi)).ToListAsync();
    }

    public async Task<DonViDong?> TimDonViAsync(int maDonVi)
    {
        await using var db = Db();
        return await db.DonVis.AsNoTracking().Where(dv => dv.MaDonVi == maDonVi)
            .Select(dv => new DonViDong(dv.MaDonVi, dv.TenDonVi, dv.LoaiDonVi, dv.SanPhams.Count, dv.NguyenLieus.Count))
            .SingleOrDefaultAsync();
    }

    public async Task LuuDonViAsync(int maDonVi, string tenDonVi, string loaiDonVi)
    {
        await using var db = Db();
        DonVi donVi = maDonVi == 0
            ? db.DonVis.Add(new DonVi()).Entity
            : await db.DonVis.FindAsync(maDonVi) ?? throw new InvalidOperationException(L.T("Đơn vị không còn tồn tại."));
        donVi.TenDonVi = tenDonVi;
        donVi.LoaiDonVi = loaiDonVi;
        await db.SaveChangesAsync();
    }

    public async Task XoaDonViAsync(int maDonVi)
    {
        await using var db = Db();
        await db.DonVis.Where(dv => dv.MaDonVi == maDonVi).ExecuteDeleteAsync();
    }

    // ------------------------------------------------------------------ sản phẩm

    public async Task<List<SanPhamDong>> SanPhamAsync(string tuKhoa, int? chiNhanh)
    {
        await using var db = Db();
        // Include: nạp kèm danh mục và đơn vị bán qua khóa ngoại (JOIN).
        var sanPham = await db.SanPhams.AsNoTracking()
            .Include(sp => sp.MaDanhMucNavigation)
            .Include(sp => sp.MaDonViBanNavigation)
            .Include(sp => sp.CongThucs)
            .Where(sp => chiNhanh == null || sp.SanPhamChiNhanhs.Any(g => g.MaChiNhanh == chiNhanh))
            .Where(sp => tuKhoa == "" || sp.TenSanPham.Contains(tuKhoa) || (sp.MaSku != null && sp.MaSku.Contains(tuKhoa)))
            .ToListAsync();

        // LINQ to Objects: sắp xếp và chuyển sang dữ liệu hiển thị.
        return sanPham
            .OrderByDescending(sp => sp.DangHoatDong)
            .ThenBy(sp => sp.MaDanhMucNavigation.TenDanhMuc)
            .ThenBy(sp => sp.TenSanPham)
            .Select(sp => new SanPhamDong(sp.MaSanPham, sp.MaDanhMuc, sp.MaDonViBan, sp.TenSanPham, sp.MaSku ?? "",
                sp.LoaiSanPham, sp.BatBuocCongThuc, sp.DangHoatDong,
                sp.MaDanhMucNavigation.TenDanhMuc, sp.MaDonViBanNavigation.TenDonVi, sp.CongThucs.Count))
            .ToList();
    }

    public async Task<List<LuaChon>> SanPhamLuaChonAsync(int? chiNhanh)
    {
        await using var db = Db();
        return await db.SanPhams.AsNoTracking()
            .Where(sp => chiNhanh == null || sp.SanPhamChiNhanhs.Any(g => g.MaChiNhanh == chiNhanh))
            .OrderBy(sp => sp.TenSanPham)
            .Select(sp => new LuaChon(sp.MaSanPham,
                (sp.MaSku == null || sp.MaSku == "" ? sp.TenSanPham : sp.MaSku + " · " + sp.TenSanPham)
                + (sp.DangHoatDong ? "" : L.T(" [Ngừng kinh doanh]"))))
            .ToListAsync();
    }

    public async Task<bool> TrungSkuAsync(string sku, int boQuaMaSanPham)
    {
        await using var db = Db();
        return await db.SanPhams.AnyAsync(sp => sp.MaSku == sku && sp.MaSanPham != boQuaMaSanPham);
    }

    public async Task<int> LuuSanPhamAsync(SanPhamLuu luu)
    {
        await using var db = Db();
        SanPham sp = luu.MaSanPham == 0
            ? db.SanPhams.Add(new SanPham()).Entity
            : await db.SanPhams.FindAsync(luu.MaSanPham) ?? throw new InvalidOperationException(L.T("Sản phẩm không còn tồn tại."));
        sp.MaDanhMuc = luu.MaDanhMuc;
        sp.MaDonViBan = luu.MaDonViBan;
        sp.TenSanPham = luu.TenSanPham;
        sp.MaSku = luu.MaSKU;
        sp.LoaiSanPham = luu.LoaiSanPham;
        sp.BatBuocCongThuc = luu.BatBuocCongThuc;
        sp.DangHoatDong = luu.DangHoatDong;
        await db.SaveChangesAsync();
        return sp.MaSanPham;
    }

    public async Task NgungKinhDoanhAsync(int maSanPham)
    {
        await using var db = Db();
        await db.SanPhams.Where(sp => sp.MaSanPham == maSanPham)
            .ExecuteUpdateAsync(s => s.SetProperty(sp => sp.DangHoatDong, false));
    }

    // ------------------------------------------------------------------ giá theo chi nhánh

    public async Task<List<GiaChiNhanhDong>> GiaChiNhanhAsync(int? chiNhanh, string tuKhoa)
    {
        await using var db = Db();
        var gia = await db.SanPhamChiNhanhs.AsNoTracking()
            .Include(g => g.MaChiNhanhNavigation)
            .Include(g => g.MaSanPhamNavigation).ThenInclude(sp => sp.MaDonViBanNavigation)
            .Where(g => chiNhanh == null || g.MaChiNhanh == chiNhanh)
            .Where(g => tuKhoa == ""
                        || g.MaSanPhamNavigation.TenSanPham.Contains(tuKhoa)
                        || (g.MaSanPhamNavigation.MaSku != null && g.MaSanPhamNavigation.MaSku.Contains(tuKhoa))
                        || g.MaChiNhanhNavigation.MaCode.Contains(tuKhoa))
            .ToListAsync();

        return gia
            .OrderBy(g => g.MaChiNhanhNavigation.MaCode)
            .ThenByDescending(g => g.ConBan)
            .ThenBy(g => g.MaSanPhamNavigation.TenSanPham)
            .Select(g => new GiaChiNhanhDong(g.MaChiNhanh, g.MaSanPham, g.MaChiNhanhNavigation.MaCode,
                g.MaChiNhanhNavigation.TenChiNhanh, g.MaSanPhamNavigation.MaSku ?? "", g.MaSanPhamNavigation.TenSanPham,
                g.MaSanPhamNavigation.MaDonViBanNavigation.TenDonVi, g.GiaBan, g.ConBan))
            .ToList();
    }

    public async Task<bool> LuuGiaAsync(int maChiNhanh, int maSanPham, decimal giaBan, bool conBan, bool chiCapNhat)
    {
        await using var db = Db();
        SanPhamChiNhanh? gia = await db.SanPhamChiNhanhs.FindAsync(maChiNhanh, maSanPham);
        if (gia == null)
        {
            if (chiCapNhat) return false;
            gia = db.SanPhamChiNhanhs.Add(new SanPhamChiNhanh { MaChiNhanh = maChiNhanh, MaSanPham = maSanPham }).Entity;
        }
        gia.GiaBan = giaBan;
        gia.ConBan = conBan;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task DoiTrangThaiBanAsync(int maChiNhanh, int maSanPham, bool conBan)
    {
        await using var db = Db();
        await db.SanPhamChiNhanhs.Where(g => g.MaChiNhanh == maChiNhanh && g.MaSanPham == maSanPham)
            .ExecuteUpdateAsync(s => s.SetProperty(g => g.ConBan, conBan));
    }
}
