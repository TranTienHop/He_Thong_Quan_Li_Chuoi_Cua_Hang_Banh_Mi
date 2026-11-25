using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyCuaHangBanhMi.Data.Migrations
{
    /// <summary>
    /// Tắt AUTO_CLOSE của database. SQL Server Express/LocalDB bật sẵn tùy chọn này: mỗi khi kết nối cuối
    /// cùng đóng, database bị đóng lại và lần mở sau phải nạp lại từ đĩa (khởi động ứng dụng chậm thêm).
    /// ALTER DATABASE không chạy được trong transaction nên tắt transaction cho lệnh này.
    /// </summary>
    public partial class TatAutoClose : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER DATABASE CURRENT SET AUTO_CLOSE OFF;", suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER DATABASE CURRENT SET AUTO_CLOSE ON;", suppressTransaction: true);
        }
    }
}
