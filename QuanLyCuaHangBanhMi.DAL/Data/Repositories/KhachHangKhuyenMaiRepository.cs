using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Data.Repositories;

// ============================== KHÁCH HÀNG ==============================

public interface IKhachHangRepository
{
    Task<List<LuaChon>> HangThanhVienAsync();
    Task<List<KhachHangDong>> TimKiemAsync(string tuKhoa);
    Task<bool> TrungSoDienThoaiAsync(string soDienThoai, int boQuaMaKhachHang);
    Task LuuAsync(CustomerSaveModel khachHang);
    Task NgungHoatDongAsync(int maKhachHang);
}

public sealed class EfKhachHangRepository : IKhachHangRepository
{
    public async Task<List<LuaChon>> HangThanhVienAsync()
    {
        await using var db = AppDb.Create();
        var hang = await db.CauHinhHangThanhViens.AsNoTracking().OrderBy(h => h.DiemToiThieu).ToListAsync();
        return hang.Select(h => new LuaChon(h.MaHang, $"{h.TenHang} (−{h.PhanTramGiam:0.##}%)")).ToList();
    }

    public async Task<List<KhachHangDong>> TimKiemAsync(string tuKhoa)
    {
        await using var db = AppDb.Create();
        return await db.KhachHangs.AsNoTracking()
            .Include(kh => kh.MaHangNavigation)
            .Where(kh => tuKhoa == "" || kh.HoTen.Contains(tuKhoa) || kh.SoDienThoai.Contains(tuKhoa))
            .OrderByDescending(kh => kh.DiemHienTai).ThenBy(kh => kh.HoTen)
            .Select(kh => new KhachHangDong(kh.MaKhachHang, kh.HoTen, kh.SoDienThoai, kh.MaHangNavigation.TenHang,
                kh.DiemHienTai, kh.Email ?? "", kh.TheNhan ?? "", kh.DangHoatDong, kh.MaHang))
            .ToListAsync();
    }

    public async Task<bool> TrungSoDienThoaiAsync(string soDienThoai, int boQuaMaKhachHang)
    {
        await using var db = AppDb.Create();
        return await db.KhachHangs.AnyAsync(kh => kh.SoDienThoai == soDienThoai && kh.MaKhachHang != boQuaMaKhachHang);
    }

    public async Task LuuAsync(CustomerSaveModel m)
    {
        await using var db = AppDb.Create();
        KhachHang kh = m.CustomerId == 0
            ? db.KhachHangs.Add(new KhachHang()).Entity
            : await db.KhachHangs.FindAsync(m.CustomerId) ?? throw new InvalidOperationException(L.T("Khách hàng không còn tồn tại."));
        kh.MaHang = m.MaHang;
        kh.HoTen = m.HoTen;
        kh.SoDienThoai = m.SoDienThoai;
        kh.DiemHienTai = m.Diem;
        kh.Email = m.Email;
        kh.TheNhan = m.GhiChu;
        kh.DangHoatDong = m.DangHoatDong;
        await db.SaveChangesAsync();
    }

    public async Task NgungHoatDongAsync(int maKhachHang)
    {
        await using var db = AppDb.Create();
        await db.KhachHangs.Where(kh => kh.MaKhachHang == maKhachHang)
            .ExecuteUpdateAsync(s => s.SetProperty(kh => kh.DangHoatDong, false));
    }
}

// ============================== KHUYẾN MÃI ==============================

public interface IKhuyenMaiRepository
{
    Task<List<LuaChon>> ChiNhanhBanHangAsync();
    Task<List<KhuyenMaiDong>> TatCaAsync();
    Task<bool> TrungMaAsync(string maCode, int boQuaMaKhuyenMai);
    Task LuuAsync(PromoSaveModel khuyenMai);
    Task TatAsync(int maKhuyenMai);
}

public sealed class EfKhuyenMaiRepository : IKhuyenMaiRepository
{
    public async Task<List<LuaChon>> ChiNhanhBanHangAsync()
    {
        await using var db = AppDb.Create();
        return await db.ChiNhanhs.AsNoTracking()
            .Where(cn => cn.LoaiChiNhanh == 1 && cn.DangHoatDong)
            .OrderBy(cn => cn.TenChiNhanh)
            .Select(cn => new LuaChon(cn.MaChiNhanh, cn.TenChiNhanh))
            .ToListAsync();
    }

    public async Task<List<KhuyenMaiDong>> TatCaAsync()
    {
        await using var db = AppDb.Create();
        var khuyenMai = await db.KhuyenMais.AsNoTracking()
            .Include(km => km.MaChiNhanhNavigation)   // LEFT JOIN: khuyến mãi áp dụng mọi chi nhánh thì null
            .OrderByDescending(km => km.NgayBatDau)
            .ToListAsync();

        return khuyenMai.Select(km => new KhuyenMaiDong(
                km.MaKhuyenMai, km.MaCode, km.TenKhuyenMai, km.LoaiGiam == "PhanTram" ? "%" : L.T("Tiền"),
                km.GiaTriGiam, km.GiamToiDa, km.DonToiThieu, km.MaChiNhanhNavigation?.TenChiNhanh ?? "Tất cả",
                km.NgayBatDau, km.NgayKetThuc, km.DangHoatDong, km.LoaiGiam, km.MaChiNhanh))
            .ToList();
    }

    public async Task<bool> TrungMaAsync(string maCode, int boQuaMaKhuyenMai)
    {
        await using var db = AppDb.Create();
        return await db.KhuyenMais.AnyAsync(km => km.MaCode == maCode && km.MaKhuyenMai != boQuaMaKhuyenMai);
    }

    public async Task LuuAsync(PromoSaveModel m)
    {
        await using var db = AppDb.Create();
        KhuyenMai km = m.PromoId == 0
            ? db.KhuyenMais.Add(new KhuyenMai()).Entity
            : await db.KhuyenMais.FindAsync(m.PromoId) ?? throw new InvalidOperationException(L.T("Chương trình khuyến mãi không còn tồn tại."));
        km.MaCode = m.Code;
        km.TenKhuyenMai = m.Name;
        km.LoaiGiam = m.LoaiGiam;
        km.GiaTriGiam = m.GiaTri;
        km.GiamToiDa = m.GiamToiDa;
        km.DonToiThieu = m.DonToiThieu;
        km.MaChiNhanh = m.MaChiNhanh;
        km.NgayBatDau = m.NgayBatDau;
        km.NgayKetThuc = m.NgayKetThuc;
        km.DangHoatDong = m.DangHoatDong;
        await db.SaveChangesAsync();
    }

    public async Task TatAsync(int maKhuyenMai)
    {
        await using var db = AppDb.Create();
        await db.KhuyenMais.Where(km => km.MaKhuyenMai == maKhuyenMai)
            .ExecuteUpdateAsync(s => s.SetProperty(km => km.DangHoatDong, false));
    }
}
