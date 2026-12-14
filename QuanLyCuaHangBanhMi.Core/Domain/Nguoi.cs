using System;
using QuanLyCuaHangBanhMi.Models;

namespace QuanLyCuaHangBanhMi.Domain
{
    /// <summary>Người trong hệ thống (lớp trừu tượng): khách hàng thành viên và nhân viên kế thừa.</summary>
    public abstract class Nguoi
    {
        protected Nguoi(string hoTen, string? soDienThoai)
        {
            HoTen = hoTen ?? "";
            SoDienThoai = soDienThoai ?? "";
        }

        public string HoTen { get; }
        public string SoDienThoai { get; }

        /// <summary>Một dòng mô tả để hiển thị (mỗi lớp con tự quyết định).</summary>
        public abstract string MoTa { get; }

        public override string ToString() => MoTa;
    }

    /// <summary>Khách hàng thành viên: có hạng (kèm % giảm) và điểm tích lũy.</summary>
    public sealed class KhachHangThanhVien : Nguoi
    {
        public KhachHangThanhVien(int maKhachHang, string hoTen, string? soDienThoai,
            string tenHang, decimal phanTramGiam, int diemHienTai)
            : base(hoTen, soDienThoai)
        {
            MaKhachHang = maKhachHang;
            TenHang = tenHang ?? "";
            PhanTramGiam = phanTramGiam;
            DiemHienTai = diemHienTai;
        }

        public int MaKhachHang { get; }
        public string TenHang { get; }
        public decimal PhanTramGiam { get; }
        public int DiemHienTai { get; }

        /// <summary>Tiền giảm theo hạng thành viên trên phần tiền được tính (làm tròn xuống nghìn).</summary>
        public decimal TinhGiamTheoHang(decimal nen)
            => Math.Floor(Math.Max(0, nen) * PhanTramGiam / 100m / 1000m) * 1000m;

        /// <summary>Số điểm tối đa được đổi cho một số tiền (không vượt điểm đang có).</summary>
        public int DiemDoiToiDa(decimal tienConLai, decimal tienMotDiem)
            => (int)Math.Max(0, Math.Min(DiemHienTai, Math.Floor(tienConLai / tienMotDiem)));

        public override string MoTa
        {
            get
            {
                string giam = PhanTramGiam > 0 ? L.F(" (giảm {0:0.##}%)", PhanTramGiam) : "";
                return L.F("⭐ {0}  •  Hạng {1}{2}  •  {3:N0} điểm", HoTen, TenHang, giam, DiemHienTai);
            }
        }
    }

    /// <summary>Vai trò của nhân viên (lấy từ dữ liệu phân quyền, không phải lớp con).</summary>
    public sealed class VaiTroNhanVien
    {
        public VaiTroNhanVien(string maCode) => MaCode = maCode ?? "";

        public string MaCode { get; }

        public string TenHienThi => MaCode.ToUpperInvariant() switch
        {
            RoleCodes.Admin => L.T("Quản trị viên"),
            RoleCodes.Manager => L.T("Quản lý"),
            RoleCodes.Staff => L.T("Nhân viên"),
            _ => MaCode
        };
    }

    /// <summary>
    /// Nhân viên. Nhân viên CÓ một vai trò (composition) thay vì kế thừa ThuNgan / QuanLy:
    /// vai trò và quyền do admin cấu hình trong cơ sở dữ liệu, thêm vai trò không phải sửa code.
    /// </summary>
    public sealed class NhanVienBanHang : Nguoi
    {
        public NhanVienBanHang(int maNhanVien, string hoTen, VaiTroNhanVien vaiTro)
            : base(hoTen, null)
        {
            MaNhanVien = maNhanVien;
            VaiTro = vaiTro;
        }

        public int MaNhanVien { get; }
        public VaiTroNhanVien VaiTro { get; }

        public override string MoTa => $"{HoTen} · {VaiTro.TenHienThi}";

        /// <summary>Nhân viên đang đăng nhập.</summary>
        public static NhanVienBanHang HienTai()
            => new(UserSession.EmployeeID, UserSession.FullName, new VaiTroNhanVien(UserSession.RoleName));

        /// <summary>
        /// Kiểm tra nhân viên có thể lập (thanh toán) đơn này không — quan hệ phụ thuộc NhanVien ··> DonHang.
        /// Trả về thông báo lỗi, hoặc null nếu được phép.
        /// </summary>
        public string? KiemTraLapDon(DonHang donHang)
        {
            if (!UserSession.HasPermission(PermissionCodes.PosPayment))
                return L.T("Tài khoản không có quyền thanh toán đơn hàng.");
            if (donHang.Trong)
                return L.T("Đơn hàng đang trống. Hãy chọn món.");
            return null;
        }
    }
}
