using System.Data;

namespace QuanLyCuaHangBanhMi.Data.Repositories
{
    /// <summary>
    /// ADO.NET thuần (SqlCommand) cho màn hình bán hàng: tra khách theo số điện thoại.
    /// Giữ lại để đối chiếu với cách làm EF Core (EfKhachHangRepository) theo yêu cầu Chương 7.
    /// </summary>
    public static class CustomerRepository
    {
        public static DataTable FindByPhone(string phone)
        {
            return DatabaseHelper.ExecuteQuery(@"
                SELECT kh.MaKhachHang, kh.HoTen, kh.SoDienThoai, kh.DiemHienTai, kh.DangHoatDong, h.TenHang, h.PhanTramGiam
                FROM dbo.KhachHang kh
                JOIN dbo.CauHinh_HangThanhVien h ON h.MaHang = kh.MaHang
                WHERE kh.SoDienThoai = @SoDienThoai",
                new[] { DatabaseHelper.Param("@SoDienThoai", SqlDbType.NVarChar, phone, 20) });
        }
    }
}
