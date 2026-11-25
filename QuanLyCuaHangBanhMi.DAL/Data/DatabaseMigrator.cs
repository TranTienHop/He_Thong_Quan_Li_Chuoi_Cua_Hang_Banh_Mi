using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace QuanLyCuaHangBanhMi.Data;

/// <summary>
/// Đưa database lên phiên bản mới nhất bằng EF Core Migrations khi app khởi động:
/// <list type="bullet">
/// <item>Máy mới chưa có database → tạo toàn bộ từ code (InitialCreate) và nạp dữ liệu mẫu (DuLieuMau).</item>
/// <item>Database tạo bằng script SQL (chưa có bảng __EFMigrationsHistory) → ghi nhận những migration
///       mà schema script đã có, theo thứ tự. Không tạo lại bảng, không nạp lại dữ liệu mẫu.</item>
/// <item>Phần script chưa có (bản 01 cũ thiếu khóa đăng nhập, phân ca, quy định bán hàng) để MigrateAsync thêm một lần.</item>
/// </list>
/// </summary>
public static class DatabaseMigrator
{
    /// <summary>
    /// Hậu tố migration, đúng thứ tự áp dụng. Script 01 mới đã gồm đủ các phần này.
    /// Database dựng bằng 01 cũ chỉ khớp hai mục đầu; các mục sau để EF thêm.
    /// </summary>
    private static readonly string[] MigrationNenTheoThuTu =
    {
        "_InitialCreate",
        "_DuLieuMau",
        "_TichHopPhanCaVaKhoaDangNhap",
        "_ThemCauHinhBanHang",
        "_TatAutoClose",
        "_ThemGhiChuPhieuKho"
    };

    public static async Task CapNhatAsync()
    {
        // Phải chắc máy chủ đã lên trước khi hỏi "có database chưa": nếu không, một lần LocalDB khởi động hụt
        // sẽ bị hiểu là "chưa có database" và MigrateAsync sẽ đi tạo lại từ đầu.
        await ChoMayChuSanSangAsync();

        await using BanhMiDbContext db = AppDb.Create();

        bool coDatabase = await db.Database.CanConnectAsync();
        if (coDatabase && await LaDatabaseTaoBangScriptAsync(db))
            await GhiNhanMigrationNenAsync(db);

        // Đa số lần khởi động database đã mới nhất: so tên migration mới nhất trong code (đọc bằng reflection)
        // với bảng __EFMigrationsHistory bằng một câu SQL. Không gọi GetPendingMigrations/MigrateAsync vì hai hàm
        // này dựng model cho bảng lịch sử và so toàn bộ model với snapshot (~1 s) dù không có gì để làm.
        string? moiNhat = db.Database.GetMigrations().LastOrDefault();
        if (coDatabase && moiNhat != null && await DaApDungAsync(db, moiNhat))
            return;

        await db.Database.MigrateAsync();
    }

    /// <summary>
    /// Mở kết nối tới <c>master</c>, thử lại vài lần nếu máy chủ chưa sẵn sàng. SQL Server LocalDB tự tắt sau vài phút
    /// không dùng; nếu ứng dụng gọi đúng lúc nó đang tắt, lần khởi động đó thất bại
    /// ("LocalDB instance startup: SQL Server process failed to start", lỗi 50) nhưng lần sau vài giây sẽ được.
    /// </summary>
    private static async Task ChoMayChuSanSangAsync()
    {
        var csb = new SqlConnectionStringBuilder(DatabaseHelper.ConnectionString)
        {
            InitialCatalog = "master",
            Pooling = false
        };

        const int soLanThu = 5;
        for (int lan = 1; ; lan++)
        {
            try
            {
                await using var conn = new SqlConnection(csb.ConnectionString);
                await conn.OpenAsync();
                return;
            }
            catch (SqlException ex) when (lan < soLanThu && LaLoiMayChuChuaLen(ex))
            {
                await Task.Delay(TimeSpan.FromSeconds(lan));
            }
        }
    }

    /// <summary>Lỗi kiểu "chưa tới được máy chủ" (đáng thử lại), không phải lỗi quyền hay sai tên database.</summary>
    private static bool LaLoiMayChuChuaLen(SqlException ex) =>
        ex.Number is 50 or -1 or -2 or 2 or 53 or 233 or 10054 or 10060 or 10061;

    private static async Task<bool> DaApDungAsync(BanhMiDbContext db, string migrationId)
    {
        int ketQua = await db.Database.SqlQueryRaw<int>(@"
            SELECT CASE WHEN OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NOT NULL
                         AND EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = {0})
                        THEN 1 ELSE 0 END AS [Value]", migrationId).SingleAsync();
        return ketQua == 1;
    }

    private static async Task<bool> LaDatabaseTaoBangScriptAsync(BanhMiDbContext db)
    {
        int ketQua = await db.Database.SqlQueryRaw<int>(@"
            SELECT CASE WHEN OBJECT_ID(N'dbo.HoaDon', N'U') IS NOT NULL
                         AND OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
                        THEN 1 ELSE 0 END AS [Value]").SingleAsync();
        return ketQua == 1;
    }

    private static async Task GhiNhanMigrationNenAsync(BanhMiDbContext db)
    {
        string version = ProductInfo.GetVersion();

        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE [__EFMigrationsHistory] (
                [MigrationId] nvarchar(150) NOT NULL CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY,
                [ProductVersion] nvarchar(32) NOT NULL);");

        // Dừng ở migration đầu tiên mà script chưa tạo. Không ghi nhận migration sau đó,
        // nếu không MigrateAsync sẽ bỏ qua và để lại schema thiếu.
        foreach (string id in db.Database.GetMigrations())
        {
            string? hauTo = MigrationNenTheoThuTu.FirstOrDefault(ten => id.EndsWith(ten, StringComparison.Ordinal));
            if (hauTo == null || !await ScriptDaCoPhanNayAsync(db, hauTo))
                break;

            if (hauTo == "_ThemCauHinhBanHang")
                await DamBaoDongCauHinhBanHangAsync(db);

            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES ({0}, {1});", id, version);
        }
    }

    /// <summary>Phần schema của migration đã có trong database tạo bằng script hay chưa.</summary>
    private static async Task<bool> ScriptDaCoPhanNayAsync(BanhMiDbContext db, string hauTo)
    {
        string sql = hauTo switch
        {
            "_InitialCreate" or "_DuLieuMau" =>
                "SELECT CASE WHEN OBJECT_ID(N'dbo.HoaDon', N'U') IS NOT NULL THEN 1 ELSE 0 END AS [Value]",
            "_TichHopPhanCaVaKhoaDangNhap" => @"
                SELECT CASE WHEN COL_LENGTH(N'dbo.TaiKhoan', N'SoLanDangNhapThatBai') IS NOT NULL
                             AND COL_LENGTH(N'dbo.TaiKhoan', N'KhoaDen') IS NOT NULL
                             AND OBJECT_ID(N'dbo.DanhMuc_CaLam', N'U') IS NOT NULL
                             AND OBJECT_ID(N'dbo.LichPhanCa', N'U') IS NOT NULL
                            THEN 1 ELSE 0 END AS [Value]",
            "_ThemCauHinhBanHang" =>
                "SELECT CASE WHEN OBJECT_ID(N'dbo.CauHinh_BanHang', N'U') IS NOT NULL THEN 1 ELSE 0 END AS [Value]",
            "_TatAutoClose" =>
                "SELECT CASE WHEN is_auto_close_on = 0 THEN 1 ELSE 0 END AS [Value] FROM sys.databases WHERE name = DB_NAME()",
            "_ThemGhiChuPhieuKho" => @"
                SELECT CASE WHEN COL_LENGTH(N'dbo.Phieu_NhapHang', N'NguoiLap') IS NOT NULL
                             AND COL_LENGTH(N'dbo.Phieu_NhapHang', N'GhiChu') IS NOT NULL
                             AND COL_LENGTH(N'dbo.Phieu_DieuChuyen', N'GhiChu') IS NOT NULL
                            THEN 1 ELSE 0 END AS [Value]",
            _ => "SELECT 0 AS [Value]"
        };

        int ketQua = await db.Database.SqlQueryRaw<int>(sql).SingleAsync();
        return ketQua == 1;
    }

    /// <summary>Bảng quy định đã có nhưng thiếu dòng mặc định thì thêm, để không bỏ lượt InsertData của migration.</summary>
    private static async Task DamBaoDongCauHinhBanHangAsync(BanhMiDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync(@"
            IF NOT EXISTS (SELECT 1 FROM dbo.CauHinh_BanHang WHERE MaCauHinh = 1)
                INSERT INTO dbo.CauHinh_BanHang (MaCauHinh, TienTichMotDiem, TienMotDiemDoi, PhiShipNoiBoMacDinh)
                VALUES (1, 10000, 1000, 15000);");
    }
}
