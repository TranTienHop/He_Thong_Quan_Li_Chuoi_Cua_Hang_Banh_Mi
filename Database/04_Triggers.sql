/* =====================================================================
   04_Triggers.sql : 15 trigger, chia 5 nhóm chức năng (mỗi nhóm 3 trigger)
   ---------------------------------------------------------------------
   CHƯA ÁP DỤNG. File này chỉ để tham khảo / nộp bài; app không tự chạy nó.

   Lưu ý trước khi chạy vào database thật:
   1. EF Core không ghi được vào bảng có trigger nếu chưa khai báo. Với mỗi bảng
      có trigger mà EF ghi (TaiKhoan, NhanVien, ChiNhanh, SanPham, Combo_ChiTiet,
      CongThuc, KhuyenMai, NhatKy_CaLam), thêm vào BanhMiDbContext:
          entity.ToTable("TenBang", tb => tb.HasTrigger("trg_..."));
      rồi sinh lại Data/CompiledModels.
   2. SQL Server từ chối câu "INSERT/UPDATE ... OUTPUT INSERTED.x" (không có INTO)
      khi bảng có trigger cho đúng thao tác đó. Các câu như vậy của app hiện chỉ
      INSERT vào HoaDon và các bảng Phieu_*, những bảng này không có trigger INSERT
      trong file này nên vẫn chạy được. Thêm trigger INSERT cho chúng thì phải đổi
      câu đó sang OUTPUT ... INTO @bien.
   3. Mọi lỗi nghiệp vụ dùng THROW 5xxxx, giao dịch đang chạy sẽ bị rollback.
   ===================================================================== */
USE QuanLyBanhMi;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* =====================================================================
   NHÓM 1. QUẢN LÝ HỆ THỐNG & NGƯỜI DÙNG
   ===================================================================== */

-- 1.1 Nhân viên nghỉ việc (DangHoatDong 1 -> 0) thì khóa luôn tài khoản đăng nhập.
CREATE OR ALTER TRIGGER dbo.trg_NhanVien_NghiViec_KhoaTaiKhoan
ON dbo.NhanVien
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT UPDATE(DangHoatDong) RETURN;

    UPDATE tk
    SET tk.DangHoatDong = 0
    FROM dbo.TaiKhoan tk
    JOIN inserted i ON i.MaNhanVien = tk.MaNhanVien
    JOIN deleted  d ON d.MaNhanVien = i.MaNhanVien
    WHERE d.DangHoatDong = 1 AND i.DangHoatDong = 0 AND tk.DangHoatDong = 1;
END;
GO

-- 1.2 Luôn còn ít nhất một tài khoản ADMIN đang hoạt động (chặn xóa / khóa / đổi vai trò admin cuối cùng).
CREATE OR ALTER TRIGGER dbo.trg_TaiKhoan_GiuAdminCuoi
ON dbo.TaiKhoan
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted d
                   JOIN dbo.VaiTro v ON v.MaVaiTro = d.MaVaiTro
                   WHERE v.MaCode = N'ADMIN' AND d.DangHoatDong = 1)
        RETURN;

    IF NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan tk
                   JOIN dbo.VaiTro v ON v.MaVaiTro = tk.MaVaiTro
                   WHERE v.MaCode = N'ADMIN' AND tk.DangHoatDong = 1)
        THROW 50101, N'Phải còn ít nhất một tài khoản ADMIN đang hoạt động.', 1;
END;
GO

-- 1.3 Không ngừng hoạt động chi nhánh khi chi nhánh đó còn ca làm đang mở.
CREATE OR ALTER TRIGGER dbo.trg_ChiNhanh_KhongNgungKhiDangMoCa
ON dbo.ChiNhanh
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT UPDATE(DangHoatDong) RETURN;

    IF EXISTS (SELECT 1
               FROM inserted i
               JOIN deleted d ON d.MaChiNhanh = i.MaChiNhanh
               JOIN dbo.NhatKy_CaLam ca ON ca.MaChiNhanh = i.MaChiNhanh AND ca.TrangThai = N'DangMo'
               WHERE d.DangHoatDong = 1 AND i.DangHoatDong = 0)
        THROW 50102, N'Chi nhánh còn ca làm đang mở. Hãy đóng ca trước khi ngừng hoạt động chi nhánh.', 1;
END;
GO

/* =====================================================================
   NHÓM 2. THỰC ĐƠN
   ===================================================================== */

-- 2.1 Món bị ngừng kinh doanh thì tắt "còn bán" ở mọi chi nhánh.
CREATE OR ALTER TRIGGER dbo.trg_SanPham_NgungBan_TatChiNhanh
ON dbo.SanPham
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT UPDATE(DangHoatDong) RETURN;

    UPDATE spcn
    SET spcn.ConBan = 0
    FROM dbo.SanPham_ChiNhanh spcn
    JOIN inserted i ON i.MaSanPham = spcn.MaSanPham
    JOIN deleted  d ON d.MaSanPham = i.MaSanPham
    WHERE d.DangHoatDong = 1 AND i.DangHoatDong = 0 AND spcn.ConBan = 1;
END;
GO

-- 2.2 Combo chỉ gồm món thường: món cha phải là Combo, món con không được là Combo.
CREATE OR ALTER TRIGGER dbo.trg_ComboChiTiet_KiemTraLoai
ON dbo.Combo_ChiTiet
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted i
               JOIN dbo.SanPham s ON s.MaSanPham = i.MaCombo
               WHERE s.LoaiSanPham <> N'Combo')
        THROW 50201, N'Chỉ thêm thành phần cho sản phẩm loại Combo.', 1;

    IF EXISTS (SELECT 1 FROM inserted i
               JOIN dbo.SanPham s ON s.MaSanPham = i.MaSanPham
               WHERE s.LoaiSanPham = N'Combo')
        THROW 50202, N'Không được đặt combo bên trong combo khác.', 1;
END;
GO

-- 2.3 Combo không có công thức riêng: kho được trừ theo công thức của từng món trong combo.
CREATE OR ALTER TRIGGER dbo.trg_CongThuc_KhongChoCombo
ON dbo.CongThuc
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted i
               JOIN dbo.SanPham s ON s.MaSanPham = i.MaSanPham
               WHERE s.LoaiSanPham = N'Combo')
        THROW 50203, N'Combo không có công thức riêng; hãy khai báo công thức cho từng món trong combo.', 1;
END;
GO

/* =====================================================================
   NHÓM 3. BÁN HÀNG & KHUYẾN MÃI
   ===================================================================== */

-- 3.1 Thành tiền mỗi dòng hóa đơn = Số lượng x Đơn giá - Giảm dòng.
CREATE OR ALTER TRIGGER dbo.trg_ChiTietHoaDon_KiemTraThanhTien
ON dbo.ChiTiet_HoaDon
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted
               WHERE ThanhTien <> SoLuong * DonGia - GiamDong)
        THROW 50301, N'Thành tiền của dòng hóa đơn phải bằng Số lượng x Đơn giá - Giảm dòng.', 1;
END;
GO

-- 3.2 Tổng các lần thanh toán của một hóa đơn không vượt quá tổng phải trả.
CREATE OR ALTER TRIGGER dbo.trg_ThanhToan_KhongVuotTongTien
ON dbo.ThanhToan_HoaDon
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1
               FROM dbo.HoaDon h
               WHERE h.MaHoaDon IN (SELECT MaHoaDon FROM inserted)
                 AND (SELECT SUM(t.SoTien) FROM dbo.ThanhToan_HoaDon t WHERE t.MaHoaDon = h.MaHoaDon) > h.TongThanhToan)
        THROW 50302, N'Tổng tiền thanh toán vượt quá số tiền phải trả của hóa đơn.', 1;
END;
GO

-- 3.3 Khuyến mãi đã dùng cho hóa đơn thì không sửa mức giảm / điều kiện nữa (giữ đúng lịch sử).
CREATE OR ALTER TRIGGER dbo.trg_KhuyenMai_KhoaKhiDaDung
ON dbo.KhuyenMai
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT (UPDATE(LoaiGiam) OR UPDATE(GiaTriGiam) OR UPDATE(GiamToiDa) OR UPDATE(DonToiThieu))
        RETURN;

    IF EXISTS (SELECT 1
               FROM inserted i
               JOIN deleted d ON d.MaKhuyenMai = i.MaKhuyenMai
               WHERE (i.LoaiGiam <> d.LoaiGiam
                      OR i.GiaTriGiam <> d.GiaTriGiam
                      OR ISNULL(i.GiamToiDa, -1) <> ISNULL(d.GiamToiDa, -1)
                      OR i.DonToiThieu <> d.DonToiThieu)
                 AND EXISTS (SELECT 1 FROM dbo.HoaDon h WHERE h.MaKhuyenMai = i.MaKhuyenMai))
        THROW 50303, N'Khuyến mãi đã được dùng cho hóa đơn nên không sửa mức giảm. Hãy tạo khuyến mãi mới.', 1;
END;
GO

/* =====================================================================
   NHÓM 4. QUẢN LÝ KHO
   ===================================================================== */

-- 4.1 Tồn kho chi nhánh không bao giờ âm.
CREATE OR ALTER TRIGGER dbo.trg_TonKho_KhongAm
ON dbo.TonKho_ChiNhanh
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted WHERE SoLuongTon < 0)
        THROW 50401, N'Tồn kho không được âm.', 1;
END;
GO

-- 4.2 Sổ kho chỉ được ghi thêm; sai thì ghi bút toán điều chỉnh, không sửa / xóa dòng cũ.
CREATE OR ALTER TRIGGER dbo.trg_NhatKyKho_KhongSuaXoa
ON dbo.NhatKy_Kho
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted)
        THROW 50402, N'Sổ kho chỉ được ghi thêm, không sửa hoặc xóa. Hãy lập phiếu điều chỉnh.', 1;
END;
GO

-- 4.3 Tổng tiền phiếu nhập luôn bằng tổng thành tiền các dòng chi tiết.
CREATE OR ALTER TRIGGER dbo.trg_ChiTietNhapHang_CapNhatTongTien
ON dbo.ChiTiet_NhapHang
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE p
    SET p.TongTien = ISNULL((SELECT SUM(c.ThanhTien) FROM dbo.ChiTiet_NhapHang c
                             WHERE c.MaPhieuNhap = p.MaPhieuNhap), 0)
    FROM dbo.Phieu_NhapHang p
    WHERE p.MaPhieuNhap IN (SELECT MaPhieuNhap FROM inserted
                            UNION
                            SELECT MaPhieuNhap FROM deleted);
END;
GO

/* =====================================================================
   NHÓM 5. BÁO CÁO & THỐNG KÊ (giữ số liệu gốc của báo cáo không bị sửa)
   ===================================================================== */

-- 5.1 Không xóa hóa đơn: báo cáo doanh thu dựa trên toàn bộ lịch sử. Muốn bỏ thì đổi trạng thái DaHuy.
CREATE OR ALTER TRIGGER dbo.trg_HoaDon_KhongXoa
ON dbo.HoaDon
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted)
        THROW 50501, N'Không được xóa hóa đơn. Hãy chuyển trạng thái đơn sang Đã hủy.', 1;
END;
GO

-- 5.2 Hóa đơn đã thanh toán thì khóa các cột tiền, chi nhánh và ngày tạo (chỉ còn được đổi trạng thái đơn).
CREATE OR ALTER TRIGGER dbo.trg_HoaDon_KhoaTienSauThanhToan
ON dbo.HoaDon
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1
               FROM inserted i
               JOIN deleted d ON d.MaHoaDon = i.MaHoaDon
               WHERE d.TrangThaiThanhToan = N'DaTT'
                 AND (i.TongTienHang  <> d.TongTienHang
                      OR i.TienGiam      <> d.TienGiam
                      OR i.PhiShip       <> d.PhiShip
                      OR i.TongThanhToan <> d.TongThanhToan
                      OR i.MaChiNhanh    <> d.MaChiNhanh
                      OR i.NgayTao       <> d.NgayTao))
        THROW 50502, N'Hóa đơn đã thanh toán nên không sửa được số tiền, chi nhánh hoặc ngày tạo.', 1;
END;
GO

-- 5.3 Ca đã đóng thì khóa số tiền và giờ ca (báo cáo cuối ca không bị đổi sau khi chốt).
CREATE OR ALTER TRIGGER dbo.trg_CaLam_KhoaSauKhiDong
ON dbo.NhatKy_CaLam
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1
               FROM inserted i
               JOIN deleted d ON d.MaCa = i.MaCa
               WHERE d.TrangThai = N'DaDong'
                 AND (i.TrangThai <> d.TrangThai
                      OR i.GioMo <> d.GioMo
                      OR ISNULL(i.GioDong, '19000101') <> ISNULL(d.GioDong, '19000101')
                      OR i.TienDauCa <> d.TienDauCa
                      OR ISNULL(i.TienCuoiCa, -1)   <> ISNULL(d.TienCuoiCa, -1)
                      OR ISNULL(i.TienHeThong, -1)  <> ISNULL(d.TienHeThong, -1)
                      OR ISNULL(i.TienThucDem, -1)  <> ISNULL(d.TienThucDem, -1)))
        THROW 50503, N'Ca đã đóng nên không sửa được giờ ca và số tiền.', 1;
END;
GO
