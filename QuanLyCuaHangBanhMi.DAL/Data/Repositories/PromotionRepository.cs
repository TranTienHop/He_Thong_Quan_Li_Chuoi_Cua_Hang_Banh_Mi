using System.Data;

namespace QuanLyCuaHangBanhMi.Data.Repositories
{
    /// <summary>
    /// ADO.NET thuần cho màn hình bán hàng: khuyến mãi đang chạy tại một chi nhánh.
    /// CRUD khuyến mãi dùng EF Core (EfKhuyenMaiRepository).
    /// </summary>
    public static class PromotionRepository
    {
        public static DataTable GetActiveForBranch(int maChiNhanh)
        {
            return DatabaseHelper.ExecuteQuery(@"
                SELECT MaKhuyenMai, MaCode, TenKhuyenMai, LoaiGiam, GiaTriGiam, GiamToiDa, DonToiThieu, NgayKetThuc
                FROM dbo.KhuyenMai
                WHERE DangHoatDong = 1
                  AND (MaChiNhanh IS NULL OR MaChiNhanh = @MaChiNhanh)
                  AND SYSDATETIME() BETWEEN NgayBatDau AND NgayKetThuc
                ORDER BY TenKhuyenMai",
                new[] { DatabaseHelper.Param("@MaChiNhanh", SqlDbType.Int, maChiNhanh) });
        }
    }
}
