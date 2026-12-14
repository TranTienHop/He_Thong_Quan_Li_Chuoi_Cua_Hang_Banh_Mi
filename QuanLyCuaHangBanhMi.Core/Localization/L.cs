using System.Collections;
using System.Globalization;
using System.Resources;

namespace QuanLyCuaHangBanhMi.Localization
{
    /// <summary>
    /// Đa ngôn ngữ (i18n) cho toàn ứng dụng.
    /// <para>
    /// Chuỗi gốc trong code vẫn là tiếng Việt; mỗi chuỗi có một khóa trong
    /// <c>Localization/Strings.resx</c> (giá trị tiếng Việt, ngôn ngữ mặc định) và bản dịch trong
    /// <c>Localization/Strings.en.resx</c>. Gọi <see cref="T"/> để lấy chuỗi theo ngôn ngữ đang chọn,
    /// <see cref="F"/> cho chuỗi có tham số {0}, {1}...
    /// </para>
    /// Chuỗi chưa có trong resx sẽ được giữ nguyên (không bao giờ lỗi), nên thêm chuỗi mới
    /// chỉ cần bổ sung một dòng vào hai file resx.
    /// </summary>
    public static class L
    {
        public const string Vietnamese = "vi";
        public const string English = "en";

        private static readonly ResourceManager Resources =
            new("QuanLyCuaHangBanhMi.Localization.Strings", typeof(L).Assembly);

        private static readonly Lazy<Dictionary<string, string>> KeyByText = new(BuildIndex);

        private static readonly string SettingsFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "QuanLyCuaHangBanhMi", "language.txt");

        /// <summary>Mã ngôn ngữ đang dùng: "vi" hoặc "en".</summary>
        public static string Current { get; private set; } = Vietnamese;

        public static bool IsVietnamese => Current == Vietnamese;

        private static readonly CultureInfo ViCulture = new("vi-VN");
        private static readonly CultureInfo EnCulture = new("en-US");

        public static CultureInfo UICulture => IsVietnamese ? ViCulture : EnCulture;

        /// <summary>Các ngôn ngữ hỗ trợ: (mã, tên hiển thị bằng chính ngôn ngữ đó).</summary>
        public static IReadOnlyList<(string Code, string Name)> Supported { get; } =
            new[] { (Vietnamese, "Tiếng Việt"), (English, "English") };

        /// <summary>Phát ra sau khi đổi ngôn ngữ.</summary>
        public static event EventHandler? LanguageChanged;

        /// <summary>Đọc ngôn ngữ đã lưu (gọi một lần lúc khởi động, trước khi tạo form).</summary>
        public static void Initialize()
        {
            string code = Vietnamese;
            try
            {
                if (File.Exists(SettingsFile))
                    code = File.ReadAllText(SettingsFile).Trim();
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Apply(Normalize(code));
        }

        /// <summary>Đổi ngôn ngữ và lưu lại cho lần chạy sau.</summary>
        public static void SetLanguage(string code)
        {
            code = Normalize(code);
            if (code == Current) return;
            Apply(code);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!);
                File.WriteAllText(SettingsFile, code);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            LanguageChanged?.Invoke(null, EventArgs.Empty);
        }

        /// <summary>Dịch một chuỗi tiếng Việt sang ngôn ngữ hiện tại (giữ nguyên nếu chưa có bản dịch).</summary>
        public static string T(string? text)
        {
            if (string.IsNullOrEmpty(text) || IsVietnamese) return text ?? string.Empty;
            if (!KeyByText.Value.TryGetValue(text, out string? key)) return text;
            return Resources.GetString(key, UICulture) ?? text;
        }

        /// <summary>Dịch chuỗi định dạng rồi chèn tham số, giống <see cref="string.Format(IFormatProvider, string, object[])"/>.</summary>
        public static string F(string format, params object?[] args)
            => string.Format(CultureInfo.CurrentCulture, T(format), args);

        /// <summary>Chuỗi có trong bảng dịch hay không.</summary>
        public static bool Has(string? text) => !string.IsNullOrEmpty(text) && KeyByText.Value.ContainsKey(text);

        /// <summary>Lấy chuỗi theo khóa resx (khi muốn dùng khóa thay cho câu tiếng Việt).</summary>
        public static string Get(string key) => Resources.GetString(key, UICulture) ?? key;

        private static string Normalize(string? code)
            => string.Equals(code, English, StringComparison.OrdinalIgnoreCase) ? English : Vietnamese;

        private static void Apply(string code)
        {
            Current = code;
            CultureInfo ui = UICulture;
            // Chỉ đổi UICulture (ngôn ngữ hiển thị); CurrentCulture (định dạng số, tiền, ngày) giữ nguyên.
            CultureInfo.DefaultThreadCurrentUICulture = ui;
            Thread.CurrentThread.CurrentUICulture = ui;
        }

        private static Dictionary<string, string> BuildIndex()
        {
            var index = new Dictionary<string, string>(StringComparer.Ordinal);
            ResourceSet? set = Resources.GetResourceSet(CultureInfo.InvariantCulture, true, true);
            if (set == null) return index;
            foreach (DictionaryEntry entry in set)
            {
                if (entry.Value is string vi && entry.Key is string key)
                    index.TryAdd(vi, key);
            }
            return index;
        }
    }
}
