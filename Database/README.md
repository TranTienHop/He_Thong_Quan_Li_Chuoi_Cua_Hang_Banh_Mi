# Database SQL Server — Quản lý bán bánh mì

Từ 23/11/2026 schema do **EF Core Code First + Migrations** quản lý (`QuanLyCuaHangBanhMi/Data/Migrations`).
Các script SQL trong thư mục này giữ lại làm tài liệu tham khảo và nguồn dữ liệu mẫu.

## Cách tạo / cập nhật CSDL

**Cách chính — để ứng dụng tự làm:** chạy ứng dụng. Lúc khởi động `DatabaseMigrator` sẽ:
- DB chưa có: tạo mới từ các migration (gồm cả dữ liệu mẫu);
- DB cũ tạo bằng script `01` + `02`: đánh dấu `InitialCreate` và `DuLieuMau` là đã áp, rồi áp các migration còn thiếu;
- DB đã cập nhật: không làm gì.

Hoặc chạy tay từ thư mục project:

```powershell
dotnet ef database update --project QuanLyCuaHangBanhMi.DAL --startup-project QuanLyCuaHangBanhMi
```

| Migration | Nội dung |
|---|---|
| `InitialCreate` | 35 bảng, PK / FK / UNIQUE / CHECK / giá trị mặc định (tương đương `01_TaoBang_Khoa.sql`) |
| `DuLieuMau` | Chạy `02_DuLieuMau.sql` (nhúng trong assembly) |
| `TichHopPhanCaVaKhoaDangNhap` | Cột khóa đăng nhập + bảng `DanhMuc_CaLam`, `LichPhanCa` (thay cho `03_Migration_TichHop_Login.sql`) |
| `ThemCauHinhBanHang` | Bảng `CauHinh_BanHang`: 10.000đ tích 1 điểm, 1 điểm đổi 1.000đ, ship nội bộ 15.000đ |
| `TatAutoClose` | Tắt `AUTO_CLOSE` (LocalDB bật sẵn, khiến database bị đóng/mở lại liên tục) |
| `ThemPhanLoaiThanhPhan` | Cột `DanhMuc.NhomMon` (BanhMiMan / BanhMiNgot / DoUong), `NguyenLieu.LoaiThanhPhan` + `GiaThem`; phân loại sẵn dữ liệu mẫu. Lớp Domain chọn theo các cột này thay cho so tên |
| `KiemKhoDeTrongThucTe` | `ChiTiet_KiemKho.SoLuongThucTe` cho phép NULL: phiếu kiểm mới để trống số thực tế, nhân viên phải tự đếm và nhập đủ mới hoàn thành được |

## File

| File | Nội dung |
|------|----------|
| `01_TaoBang_Khoa.sql` | Script tạo 35 bảng ban đầu (tham khảo; schema hiện hành xem migrations) |
| `02_DuLieuMau.sql` | Toàn bộ dữ liệu mẫu tháng 9/2026, chạy trong **1 transaction**; được migration `DuLieuMau` dùng lại |
| `03_Migration_TichHop_Login.sql` | Bản SQL cũ của phần khóa đăng nhập + lịch phân ca; **không cần chạy nữa**, đã có migration `TichHopPhanCaVaKhoaDangNhap` |
| `gen_banhang.py` | Công cụ sinh lại mục 26–30 trong `02_DuLieuMau.sql` |

Chạy script tay (chỉ khi cần dựng DB bằng SQL thuần, ví dụ để đối chiếu):

```bat
sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i "01_TaoBang_Khoa.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i "02_DuLieuMau.sql"
```

Sau đó mở ứng dụng để migration bổ sung phần còn lại.

**An toàn dữ liệu:** `01_TaoBang_Khoa.sql` chỉ tạo database khi chưa tồn tại. Không chạy `02_DuLieuMau.sql` nhiều lần trên cùng database. Trước khi áp migration lên môi trường khác, hãy sao lưu.

## Nội dung `02_DuLieuMau.sql`

| Nhóm | Mục | Nội dung |
|------|-----|----------|
| 1 | 1–8 | Vai trò, menu, phân quyền, chi nhánh, nhân viên, tài khoản, ca làm, thiết bị |
| 2 | 9–16 | Nhà cung cấp, đơn vị, danh mục, sản phẩm, giá, nguyên liệu, công thức, tồn kho 30/09 |
| 3 | 17–20 | Combo, khuyến mãi, hạng thành viên, khách hàng |
| 4 | 21–22 | Phiếu nhập và chi tiết nhập tháng 9 |
| 5 | 23–25 | Điều chuyển, hủy hao hụt, kiểm kho |
| 6 | 26–30 | Hóa đơn, chi tiết, thanh toán, giao hàng, tích điểm (do `gen_banhang.py` sinh, không sửa tay) |
| 7 | 31 | Nhật ký kho dẫn xuất từ nhóm 4, 5, 6 |

Khóa ngoại trong file dữ liệu mẫu được tra theo cột `MaCode` (`CN01`, `NV001`, `ADMIN`, `POS_ORDER`), không chèn tay khóa chính IDENTITY.

**Lưu ý `gen_banhang.py`:** tỷ lệ tích/đổi điểm và phí ship trong script phải khớp bảng `CauHinh_BanHang` (luật BR-07, BR-08, BR-10 trong `docs/YEU_CAU_PHAN_MEM.md`). Nếu quản lý đổi quy định trong bảng, dữ liệu mẫu cũ vẫn theo quy định cũ.

## Số bảng (38)

- Phân quyền RBAC: 3 (`VaiTro`, `MenuChucNang`, `VaiTro_Menu`)
- Chính + chi tiết nghiệp vụ: 29
- Thiết bị chi nhánh: 1 (`ThietBi`)
- Combo + khuyến mãi: 2 (`Combo_ChiTiet`, `KhuyenMai`)
- Lịch phân ca: 2 (`DanhMuc_CaLam`, `LichPhanCa`)
- Quy định bán hàng: 1 (`CauHinh_BanHang`)

## Lưu ý thiết kế trong script

- `HoaDon.PhiShip` — nguồn chính phí ship (không có trên `NhatKy_GiaoHang`)  
- `NhatKy_Kho.LoaiThamChieu` + `MaThamChieu` — tham chiếu mềm  
- `DiemHienTai`, `TongTienHang`, `TongThanhToan` — dẫn xuất có chủ đích  
- `Phieu_DieuChuyen`: `MaKhoGui <> MaKhoNhan` (CHECK)
- `ThietBi` — tài sản dùng lâu dài (lò, tủ, máy POS, bàn ghế), tách khỏi `NguyenLieu` vì không trừ kho khi bán. Quan hệ: ChiNhanh (1,1) — trang bị — (0,N) ThietBi
- Combo là một `SanPham` có `LoaiSanPham = 'Combo'`, `BatBuocCongThuc = 0`, giá nằm trong `SanPham_ChiNhanh`. `Combo_ChiTiet` là bảng trung gian của quan hệ nhiều-nhiều SanPham (combo) (1,N) — gồm — (0,N) SanPham (thành phần). Bán combo thì trừ kho theo `CongThuc` của từng món thành phần × `SoLuong`
- `KhuyenMai` — chương trình giảm giá theo % (có trần `GiamToiDa`) hoặc số tiền, điều kiện `DonToiThieu`, thời gian, chi nhánh (`NULL` = mọi chi nhánh). `HoaDon.MaKhuyenMai` (NULL được) cho biết hóa đơn dùng chương trình nào, số tiền giảm ghi ở `HoaDon.TienGiam`. Quan hệ: KhuyenMai (0,1) — áp dụng — (0,N) HoaDon; ChiNhanh (0,1) — có — (0,N) KhuyenMai
- `DiaChi` (ChiNhanh, NhaCungCap, NhatKy_GiaoHang) chỉ ghi cấp Quận/Huyện, Tỉnh/Thành phố
