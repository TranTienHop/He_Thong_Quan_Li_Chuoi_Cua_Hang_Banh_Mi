# Đa ngôn ngữ (i18n) – Tiếng Việt / English

## Cách dùng
- Màn hình **Đăng nhập**: bấm `🌐 English` / `🌐 Tiếng Việt` ở góc phải trên.
- Màn hình **chính (FormMain)**: nút `🌐 English` / `🌐 Tiếng Việt` cạnh nút Đăng xuất. Màn hình chính được mở lại bằng ngôn ngữ mới, không phải đăng nhập lại.
- Ngôn ngữ đã chọn được lưu ở `%LOCALAPPDATA%\QuanLyCuaHangBanhMi\language.txt` và dùng lại cho lần chạy sau.

## Cấu trúc
| File | Vai trò |
|---|---|
| `QuanLyCuaHangBanhMi.Core/Localization/L.cs` | Lớp i18n: `L.T("chuỗi")`, `L.F("… {0} …", x)`, `L.SetLanguage("en")` |
| `QuanLyCuaHangBanhMi.Core/Localization/Strings.resx` | Chuỗi tiếng Việt (ngôn ngữ mặc định) |
| `QuanLyCuaHangBanhMi.Core/Localization/Strings.en.resx` | Bản dịch tiếng Anh (cùng `name`) |
| `QuanLyCuaHangBanhMi/Localization/UiTranslator.cs` | Dịch giao diện WinForms lúc chạy: Text của control, menu, ToolTip, tiêu đề cột và ô DataGridView, mục ComboBox |
| `*/GlobalUsings.Localization.cs` | `global using` để gọi `L.T(...)` ở mọi file |

- Code vẫn viết chuỗi tiếng Việt, chỉ bọc trong `L.T(...)`; khi chọn English, `L.T` tra `Strings.en.resx`. Chuỗi chưa có bản dịch thì giữ nguyên tiếng Việt (không lỗi).
- File `*.Designer.cs` giữ nguyên tiếng Việt để Visual Studio Designer mở bình thường; `UiTranslator` dịch khi form hiện lên.
- Chuỗi là **dữ liệu** (mã trạng thái, tên cột SQL/DataTable, chuỗi được so sánh trong code) **không** bị bọc `L.T` để không làm sai logic; phần hiển thị của chúng được dịch ở tầng giao diện.
- Định dạng số, tiền (đ), ngày vẫn theo kiểu Việt Nam ở cả hai ngôn ngữ.

## Thêm chuỗi mới
1. Trong code: `MessageBox.Show(L.T("Đã lưu."));` hoặc `L.F("Đã xóa {0} đơn", n)`.
2. Mở `Strings.resx`, thêm dòng: Name = `Da_Luu`, Value = `Đã lưu.` (giống hệt chuỗi trong code).
3. Mở `Strings.en.resx`, thêm dòng cùng Name `Da_Luu`, Value = `Saved.`

## Thêm ngôn ngữ khác (ví dụ tiếng Nhật)
Tạo `Strings.ja.resx` cùng các `name`, rồi thêm `("ja", "日本語")` vào `L.Supported` và xử lý mã `ja` trong `L.Normalize` / `L.UICulture`.
