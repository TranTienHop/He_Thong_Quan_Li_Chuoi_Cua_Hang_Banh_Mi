using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace QuanLyCuaHangBanhMi.Data;

/// <summary>Tạo BanhMiDbContext dùng chung chuỗi kết nối với phần ADO.NET (appsettings.json).</summary>
public static class AppDb
{
    public static DbContextOptions<BanhMiDbContext> Options(string connectionString) =>
        new DbContextOptionsBuilder<BanhMiDbContext>()
            .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(3))
            .Options;

    /// <summary>DbContext mới cho một đơn vị công việc; dùng xong phải Dispose (using).</summary>
    public static BanhMiDbContext Create() => new(Options(DatabaseHelper.ConnectionString));
}

/// <summary>Cho lệnh <c>dotnet ef migrations …</c> biết cách tạo DbContext lúc thiết kế.</summary>
public sealed class BanhMiDbContextDesignFactory : IDesignTimeDbContextFactory<BanhMiDbContext>
{
    public BanhMiDbContext CreateDbContext(string[] args)
        => new(AppDb.Options(DatabaseConfiguration.LoadConnectionString()));
}
