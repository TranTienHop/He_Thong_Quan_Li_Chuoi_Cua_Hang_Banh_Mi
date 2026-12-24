using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QuanLyCuaHangBanhMi.Domain;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Data.Repositories
{
    // =====================================================================
    //  Dòng hiển thị — tên thuộc tính trùng tên cột lưới cũ, nên các form Kho
    //  vẫn đọc dgv.CurrentRow.Cells["..."] như trước.
    // =====================================================================

    public sealed record NccDong(int MaNCC, string TenNCC, string? SoDienThoai, string? DiaChi,
        int SoPhieu, decimal ConNo, bool DangHoatDong)
    {
        public string TrangThai => DangHoatDong ? "Đang hợp tác" : "Ngừng hợp tác";
    }

    public sealed record ThietBiDong(int MaThietBi, string MaCode, string TenChiNhanh, int MaChiNhanh,
        string TenThietBi, string LoaiThietBi, int SoLuong, DateTime? NgayMua, decimal? DonGiaMua,
        decimal? GiaTri, string TinhTrang, string? GhiChu);

    public sealed record NguyenLieuDong(int MaNguyenLieu, string TenNguyenLieu, string TenDonVi, int MaDonViGoc,
        decimal TonToiThieuCanhBao, decimal TonTaiCN, decimal TongTon, int SoMon, bool DangHoatDong, bool CoPhatSinh,
        LoaiThanhPhan? LoaiThanhPhan, decimal? GiaThem)
    {
        public string MaHienThi => MaNguyenLieu < 1000 ? $"NL{MaNguyenLieu:D3}" : $"NL{MaNguyenLieu}";
        public string TrangThai => DangHoatDong ? "Đang dùng" : "Ngừng dùng";
        public string TenLoai => ThanhPhanMon.TenLoai(LoaiThanhPhan);
    }

    public sealed record NguyenLieuLuaChon(int MaNguyenLieu, string TenNguyenLieu, string TenDonVi, LoaiThanhPhan? Loai);

    public sealed record MonDungDong(string MaSKU, string TenSanPham, decimal SoLuongTrenMotPhan);

    public sealed record MonCongThucDong(int MaSanPham, string MaSKU, string TenSanPham, string TenDanhMuc, int SoNguyenLieu);

    /// <summary>Một dòng công thức đang sửa trên lưới (lớp có setter để DataGridView ghi định lượng).</summary>
    public sealed class CongThucDong
    {
        public int MaNguyenLieu { get; set; }
        public string TenNguyenLieu { get; set; } = "";
        public string TenDonVi { get; set; } = "";
        public decimal SoLuongTrenMotPhan { get; set; }
        public LoaiThanhPhan? Loai { get; set; }
    }

    // =====================================================================
    //  NHÀ CUNG CẤP
    // =====================================================================

    internal sealed class EfNccRepository
    {
        public async Task<List<NccDong>> TimKiemAsync(string tuKhoa, bool? dangHoatDong)
        {
            await using var db = AppDb.Create();
            IQueryable<NhaCungCap> q = db.NhaCungCaps.AsNoTracking();
            if (dangHoatDong.HasValue) q = q.Where(n => n.DangHoatDong == dangHoatDong.Value);
            if (tuKhoa.Length > 0)
                q = q.Where(n => n.TenNcc.Contains(tuKhoa) || (n.SoDienThoai ?? "").Contains(tuKhoa) || (n.DiaChi ?? "").Contains(tuKhoa));

            return await q.OrderBy(n => n.TenNcc)
                .Select(n => new NccDong(n.MaNcc, n.TenNcc, n.SoDienThoai, n.DiaChi,
                    n.PhieuNhapHangs.Count(),
                    // Công nợ chỉ tính phiếu đã nhập hàng.
                    n.PhieuNhapHangs.Where(p => p.TrangThai == "DaNhap").Sum(p => (decimal?)(p.TongTien - p.DaThanhToan)) ?? 0m,
                    n.DangHoatDong))
                .ToListAsync();
        }

        public async Task<bool> TrungTenAsync(string ten, int boQuaMa)
        {
            await using var db = AppDb.Create();
            return await db.NhaCungCaps.AnyAsync(n => n.TenNcc == ten && n.MaNcc != boQuaMa);
        }

        public async Task<int> LuuAsync(int? ma, string ten, string? sdt, string? diaChi, bool dangHoatDong)
        {
            await using var db = AppDb.Create();
            NhaCungCap ncc;
            if (ma == null)
            {
                ncc = new NhaCungCap();
                db.NhaCungCaps.Add(ncc);
            }
            else
            {
                ncc = await db.NhaCungCaps.FindAsync(ma.Value)
                    ?? throw new InvalidOperationException(L.T("Không tìm thấy nhà cung cấp (có thể đã bị xóa)."));
            }
            ncc.TenNcc = ten;
            ncc.SoDienThoai = sdt;
            ncc.DiaChi = diaChi;
            ncc.DangHoatDong = dangHoatDong;
            await db.SaveChangesAsync();
            return ncc.MaNcc;
        }
    }

    // =====================================================================
    //  THIẾT BỊ
    // =====================================================================

    internal sealed class EfThietBiRepository
    {
        public async Task<List<ThietBiDong>> TimKiemAsync(int? maCN, string loai, string tinhTrang, string tuKhoa)
        {
            await using var db = AppDb.Create();
            IQueryable<ThietBi> q = db.ThietBis.AsNoTracking();
            if (maCN.HasValue) q = q.Where(t => t.MaChiNhanh == maCN.Value);
            if (loai.Length > 0) q = q.Where(t => t.LoaiThietBi == loai);
            if (tinhTrang.Length > 0) q = q.Where(t => t.TinhTrang == tinhTrang);
            if (tuKhoa.Length > 0) q = q.Where(t => t.TenThietBi.Contains(tuKhoa) || t.MaCode.Contains(tuKhoa));

            var dong = await q.OrderBy(t => t.MaChiNhanhNavigation.MaCode).ThenBy(t => t.MaCode)
                .Select(t => new
                {
                    t.MaThietBi, t.MaCode, t.MaChiNhanhNavigation.TenChiNhanh, t.MaChiNhanh, t.TenThietBi,
                    t.LoaiThietBi, t.SoLuong, t.NgayMua, t.DonGiaMua, t.TinhTrang, t.GhiChu
                })
                .ToListAsync();
            return dong.Select(t => new ThietBiDong(t.MaThietBi, t.MaCode, t.TenChiNhanh, t.MaChiNhanh, t.TenThietBi,
                t.LoaiThietBi, t.SoLuong, t.NgayMua?.ToDateTime(TimeOnly.MinValue), t.DonGiaMua, t.DonGiaMua * t.SoLuong,
                t.TinhTrang, t.GhiChu)).ToList();
        }

        public async Task<(string? MaChiNhanh, List<string> MaThietBi)> MaDangCoAsync(int maCN)
        {
            await using var db = AppDb.Create();
            string? maCode = await db.ChiNhanhs.Where(c => c.MaChiNhanh == maCN).Select(c => c.MaCode).FirstOrDefaultAsync();
            List<string> ma = await db.ThietBis.Where(t => t.MaChiNhanh == maCN).Select(t => t.MaCode).ToListAsync();
            return (maCode, ma);
        }

        public async Task<int?> ChiNhanhCuaAsync(int maThietBi)
        {
            await using var db = AppDb.Create();
            return await db.ThietBis.Where(t => t.MaThietBi == maThietBi).Select(t => (int?)t.MaChiNhanh).FirstOrDefaultAsync();
        }

        public async Task<int> LuuAsync(int? ma, string maCode, int maCN, string ten, string loai, int soLuong,
            DateOnly? ngayMua, decimal? donGia, string tinhTrang, string? ghiChu)
        {
            await using var db = AppDb.Create();
            ThietBi tb;
            if (ma == null)
            {
                tb = new ThietBi { MaCode = maCode, MaChiNhanh = maCN }; // mã và chi nhánh chỉ đặt khi tạo
                db.ThietBis.Add(tb);
            }
            else
            {
                tb = await db.ThietBis.FindAsync(ma.Value)
                    ?? throw new InvalidOperationException(L.T("Không tìm thấy thiết bị (có thể đã bị xóa)."));
            }
            tb.TenThietBi = ten;
            tb.LoaiThietBi = loai;
            tb.SoLuong = soLuong;
            tb.NgayMua = ngayMua;
            tb.DonGiaMua = donGia;
            tb.TinhTrang = tinhTrang;
            tb.GhiChu = ghiChu;
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new InvalidOperationException(L.T("Mã thiết bị đã tồn tại, hãy dùng mã khác (bấm 'Gợi ý')."), ex);
            }
            return tb.MaThietBi;
        }
    }

    // =====================================================================
    //  NGUYÊN LIỆU + CÔNG THỨC MÓN
    // =====================================================================

    internal sealed class EfNguyenLieuRepository
    {
        public async Task<List<NguyenLieuDong>> TimKiemAsync(string tuKhoa, bool? dangHoatDong, int maChiNhanh)
        {
            await using var db = AppDb.Create();
            IQueryable<NguyenLieu> q = db.NguyenLieus.AsNoTracking();
            if (dangHoatDong.HasValue) q = q.Where(n => n.DangHoatDong == dangHoatDong.Value);
            if (tuKhoa.Length > 0) q = q.Where(n => n.TenNguyenLieu.Contains(tuKhoa));

            return await q.OrderBy(n => n.TenNguyenLieu)
                .Select(n => new NguyenLieuDong(
                    n.MaNguyenLieu, n.TenNguyenLieu, n.MaDonViGocNavigation.TenDonVi, n.MaDonViGoc, n.TonToiThieuCanhBao,
                    n.TonKhoChiNhanhs.Where(t => t.MaChiNhanh == maChiNhanh).Sum(t => (decimal?)t.SoLuongTon) ?? 0m,
                    n.TonKhoChiNhanhs.Sum(t => (decimal?)t.SoLuongTon) ?? 0m,
                    n.CongThucs.Count(),
                    n.DangHoatDong,
                    // Đã có dữ liệu gắn với nguyên liệu thì không cho đổi đơn vị gốc.
                    n.CongThucs.Any() || n.TonKhoChiNhanhs.Any() || n.NhatKyKhos.Any() || n.ChiTietNhapHangs.Any(),
                    ThanhPhanMon.DocLoai(n.LoaiThanhPhan), n.GiaThem))
                .ToListAsync();
        }

        public async Task<List<LuaChon>> DonViAsync()
        {
            await using var db = AppDb.Create();
            return await db.DonVis.AsNoTracking().OrderBy(d => d.TenDonVi)
                .Select(d => new LuaChon(d.MaDonVi, d.TenDonVi)).ToListAsync();
        }

        public async Task<List<NguyenLieuLuaChon>> DangDungAsync()
        {
            await using var db = AppDb.Create();
            return await db.NguyenLieus.AsNoTracking().Where(n => n.DangHoatDong).OrderBy(n => n.TenNguyenLieu)
                .Select(n => new NguyenLieuLuaChon(n.MaNguyenLieu, n.TenNguyenLieu, n.MaDonViGocNavigation.TenDonVi,
                    ThanhPhanMon.DocLoai(n.LoaiThanhPhan)))
                .ToListAsync();
        }

        public async Task<bool> CoPhatSinhAsync(int ma)
        {
            await using var db = AppDb.Create();
            return await db.NguyenLieus.Where(n => n.MaNguyenLieu == ma)
                .AnyAsync(n => n.CongThucs.Any() || n.TonKhoChiNhanhs.Any() || n.NhatKyKhos.Any() || n.ChiTietNhapHangs.Any());
        }

        public async Task<int> DemMonDangBanAsync(int ma)
        {
            await using var db = AppDb.Create();
            return await db.CongThucs.CountAsync(c => c.MaNguyenLieu == ma && c.MaSanPhamNavigation.DangHoatDong);
        }

        public async Task<List<MonDungDong>> MonDungAsync(int ma)
        {
            await using var db = AppDb.Create();
            return await db.CongThucs.AsNoTracking().Where(c => c.MaNguyenLieu == ma)
                .OrderBy(c => c.MaSanPhamNavigation.TenSanPham)
                .Select(c => new MonDungDong(c.MaSanPhamNavigation.MaSku ?? "", c.MaSanPhamNavigation.TenSanPham, c.SoLuongTrenMotPhan))
                .ToListAsync();
        }

        public async Task<bool> TrungTenAsync(string ten, int boQuaMa)
        {
            await using var db = AppDb.Create();
            return await db.NguyenLieus.AnyAsync(n => n.TenNguyenLieu == ten && n.MaNguyenLieu != boQuaMa);
        }

        public async Task<int> LuuAsync(int? ma, string ten, int maDonVi, decimal tonToiThieu, bool dangHoatDong,
            LoaiThanhPhan? loaiThanhPhan, decimal? giaThem)
        {
            await using var db = AppDb.Create();
            NguyenLieu nl;
            if (ma == null)
            {
                nl = new NguyenLieu();
                db.NguyenLieus.Add(nl);
            }
            else
            {
                nl = await db.NguyenLieus.FindAsync(ma.Value)
                    ?? throw new InvalidOperationException(L.T("Không tìm thấy nguyên liệu (có thể đã bị xóa)."));
                // Lớp bảo vệ thật nằm ở đây; form chỉ khóa ô cho dễ nhìn.
                if (nl.MaDonViGoc != maDonVi && await CoPhatSinhAsync(ma.Value))
                    throw new InvalidOperationException(
                        L.T("Nguyên liệu đã có tồn kho, công thức hoặc phiếu nên không thể đổi đơn vị gốc ") +
                        L.T("(sẽ làm sai toàn bộ số liệu cũ)."));
            }
            nl.TenNguyenLieu = ten;
            nl.MaDonViGoc = maDonVi;
            nl.TonToiThieuCanhBao = tonToiThieu;
            nl.DangHoatDong = dangHoatDong;
            nl.LoaiThanhPhan = loaiThanhPhan?.ToString();
            nl.GiaThem = giaThem;
            await db.SaveChangesAsync();
            return nl.MaNguyenLieu;
        }

        public async Task<List<MonCongThucDong>> MonThanhPhamAsync(string tuKhoa)
        {
            await using var db = AppDb.Create();
            IQueryable<SanPham> q = db.SanPhams.AsNoTracking().Where(s => s.LoaiSanPham == "ThanhPham" && s.DangHoatDong);
            if (tuKhoa.Length > 0) q = q.Where(s => s.TenSanPham.Contains(tuKhoa) || (s.MaSku ?? "").Contains(tuKhoa));
            return await q.OrderBy(s => s.MaSku).ThenBy(s => s.TenSanPham)
                .Select(s => new MonCongThucDong(s.MaSanPham, s.MaSku ?? "", s.TenSanPham, s.MaDanhMucNavigation.TenDanhMuc, s.CongThucs.Count()))
                .ToListAsync();
        }

        public async Task<List<CongThucDong>> CongThucAsync(int maSanPham)
        {
            await using var db = AppDb.Create();
            return await db.CongThucs.AsNoTracking().Where(c => c.MaSanPham == maSanPham)
                .OrderBy(c => c.MaNguyenLieuNavigation.TenNguyenLieu)
                .Select(c => new CongThucDong
                {
                    MaNguyenLieu = c.MaNguyenLieu,
                    TenNguyenLieu = c.MaNguyenLieuNavigation.TenNguyenLieu,
                    TenDonVi = c.MaNguyenLieuNavigation.MaDonViGocNavigation.TenDonVi,
                    SoLuongTrenMotPhan = c.SoLuongTrenMotPhan,
                    Loai = ThanhPhanMon.DocLoai(c.MaNguyenLieuNavigation.LoaiThanhPhan)
                })
                .ToListAsync();
        }

        /// <summary>Món dưới dạng đối tượng Domain (đúng lớp con theo loại + nhóm món), để xét công thức hợp lệ.</summary>
        public async Task<SanPhamBanHang> MonAsync(int maSanPham)
        {
            await using var db = AppDb.Create();
            var mon = await db.SanPhams.AsNoTracking().Where(s => s.MaSanPham == maSanPham)
                .Select(s => new { s.TenSanPham, s.LoaiSanPham, s.MaDanhMucNavigation.TenDanhMuc, s.MaDanhMucNavigation.NhomMon })
                .SingleOrDefaultAsync()
                ?? throw new InvalidOperationException(L.T("Không tìm thấy món."));
            return SanPhamBanHangFactory.Create(maSanPham, mon.TenSanPham, mon.LoaiSanPham,
                SanPhamBanHangFactory.DocNhomMon(mon.NhomMon), mon.TenDanhMuc, 0m, null);
        }

        public async Task<List<(string Ten, LoaiThanhPhan? Loai)>> TenNguyenLieuAsync(IReadOnlyCollection<int> ma)
        {
            await using var db = AppDb.Create();
            var ds = await db.NguyenLieus.AsNoTracking().Where(n => ma.Contains(n.MaNguyenLieu))
                .OrderBy(n => n.TenNguyenLieu).Select(n => new { n.TenNguyenLieu, n.LoaiThanhPhan }).ToListAsync();
            return ds.Select(n => (n.TenNguyenLieu, ThanhPhanMon.DocLoai(n.LoaiThanhPhan))).ToList();
        }

        /// <summary>Tồn hiện tại của mọi nguyên liệu tại một chi nhánh (nguyên liệu chưa có dòng tồn thì không có trong kết quả).</summary>
        public async Task<Dictionary<int, decimal>> TonTheoChiNhanhAsync(int maChiNhanh)
        {
            await using var db = AppDb.Create();
            return await db.TonKhoChiNhanhs.AsNoTracking().Where(t => t.MaChiNhanh == maChiNhanh)
                .ToDictionaryAsync(t => t.MaNguyenLieu, t => t.SoLuongTon);
        }

        /// <summary>
        /// Ghi lại toàn bộ công thức của một món: nạp món kèm Include(CongThucs), so khớp từng dòng
        /// (thêm / sửa định lượng / bỏ) rồi một lần SaveChanges — EF gói tất cả trong một transaction.
        /// </summary>
        public async Task LuuCongThucAsync(int maSanPham, IReadOnlyList<(int MaNguyenLieu, decimal SoLuong)> dong)
        {
            await using var db = AppDb.Create();
            SanPham sp = await db.SanPhams.Include(s => s.CongThucs).SingleOrDefaultAsync(s => s.MaSanPham == maSanPham)
                ?? throw new InvalidOperationException(L.T("Không tìm thấy món."));
            if (!string.Equals(sp.LoaiSanPham, "ThanhPham", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    L.T("Chỉ món thành phẩm mới có công thức (combo trừ kho qua công thức của các món thành phần)."));
            if (dong.Count == 0 && sp.BatBuocCongThuc)
                throw new InvalidOperationException(L.T("Món này bắt buộc có công thức, hãy giữ lại ít nhất một nguyên liệu."));

            var moi = dong.ToDictionary(d => d.MaNguyenLieu, d => d.SoLuong);
            foreach (CongThuc cu in sp.CongThucs.ToList())
            {
                if (moi.TryGetValue(cu.MaNguyenLieu, out decimal sl)) cu.SoLuongTrenMotPhan = sl;
                else db.CongThucs.Remove(cu); // FK cấu hình ClientSetNull nên xóa tường minh thay vì dựa vào orphan delete
            }
            foreach (var (maNL, sl) in dong.Where(d => sp.CongThucs.All(c => c.MaNguyenLieu != d.MaNguyenLieu)))
                sp.CongThucs.Add(new CongThuc { MaNguyenLieu = maNL, SoLuongTrenMotPhan = sl });
            await db.SaveChangesAsync();
        }
    }
}
