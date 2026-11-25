using System;
using System.IO;
using System.Reflection;

namespace QuanLyCuaHangBanhMi.Data.Migrations.Seed;

/// <summary>
/// Đọc Database/02_DuLieuMau.sql (nhúng trong assembly) để migration DuLieuMau nạp dữ liệu mẫu
/// khi database được tạo mới từ code (máy khác, bản publish).
/// </summary>
internal static class DuLieuMauScript
{
    private const string ResourceName = "QuanLyCuaHangBanhMi.DuLieuMau.sql";

    /// <summary>
    /// Khối chính của script: từ "SET NOCOUNT ON;" sau dòng USE tới "COMMIT TRANSACTION;".
    /// Bỏ dòng USE (tên database lấy từ chuỗi kết nối) và các câu SELECT kiểm tra ở cuối file.
    /// </summary>
    public static string KhoiChinh()
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Không tìm thấy tài nguyên {ResourceName}.");
        using var reader = new StreamReader(stream);
        string script = reader.ReadToEnd();

        int start = script.IndexOf("SET NOCOUNT ON;", StringComparison.Ordinal);
        const string commit = "COMMIT TRANSACTION;";
        int end = script.LastIndexOf(commit, StringComparison.Ordinal);
        if (start < 0 || end < start)
            throw new InvalidOperationException("Script dữ liệu mẫu không đúng cấu trúc mong đợi.");

        return "SET QUOTED_IDENTIFIER ON;\nSET ANSI_NULLS ON;\n" + script.Substring(start, end - start + commit.Length);
    }
}
