/* =====================================================================
   05_StoredProcedures.sql : 15 stored procedure, chia 5 nhóm chức năng
   (mỗi nhóm 3 procedure)
   ---------------------------------------------------------------------
   CHƯA ÁP DỤNG. File này chỉ để tham khảo / nộp bài; app không tự chạy
   và chưa gọi procedure nào trong số này.
   Lỗi nghiệp vụ dùng THROW 6xxxx; procedure có ghi dữ liệu chạy trong
   transaction với XACT_ABORT ON nên lỗi giữa chừng sẽ rollback toàn bộ.
   ===================================================================== */
USE QuanLyBanhMi;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* =====================================================================
   NHÓM 1. QUẢN LÝ HỆ THỐNG & NGƯỜI DÙNG
   ===================================================================== */

-- 1.1 Tạo tài khoản đăng nhập cho nhân viên. Mật khẩu được app băm trước (PasswordHasher), procedure chỉ lưu chuỗi băm.
--     EXEC dbo.sp_TaoTaiKhoan @MaNhanVien = 5, @TenDangNhap = N'nv_moi', @MatKhauBam = N'...', @MaVaiTroCode = N'STAFF';
CREATE OR ALTER PROCEDURE dbo.sp_TaoTaiKhoan
    @MaNhanVien   INT,
    @TenDangNhap  NVARCHAR(50),
    @MatKhauBam   NVARCHAR(255),
    @MaVaiTroCode NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @TenDangNhap = LTRIM(RTRIM(@TenDangNhap));
    IF @TenDangNhap IS NULL OR LEN(@TenDangNhap) < 3
        THROW 60101, N'Tên đăng nhập phải có ít nhất 3 ký tự.', 1;
    IF @MatKhauBam IS NULL OR LEN(@MatKhauBam) = 0
        THROW 60102, N'Thiếu mật khẩu đã băm.', 1;

    DECLARE @MaVaiTro INT = (SELECT MaVaiTro FROM dbo.VaiTro WHERE MaCode = @MaVaiTroCode);
    IF @MaVaiTro IS NULL
        THROW 60103, N'Vai trò không tồn tại.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.NhanVien WHERE MaNhanVien = @MaNhanVien AND DangHoatDong = 1)
        THROW 60104, N'Nhân viên không tồn tại hoặc đã nghỉ việc.', 1;

    BEGIN TRAN;
        IF EXISTS (SELECT 1 FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK) WHERE MaNhanVien = @MaNhanVien)
            THROW 60105, N'Nhân viên này đã có tài khoản.', 1;
        IF EXISTS (SELECT 1 FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK) WHERE TenDangNhap = @TenDangNhap)
            THROW 60106, N'Tên đăng nhập đã được dùng.', 1;

        INSERT dbo.TaiKhoan (MaNhanVien, MaVaiTro, TenDangNhap, MatKhauBam, DangHoatDong, SoLanDangNhapThatBai)
        VALUES (@MaNhanVien, @MaVaiTro, @TenDangNhap, @MatKhauBam, 1, 0);

        DECLARE @MaTaiKhoan INT = SCOPE_IDENTITY();
    COMMIT;

    SELECT @MaTaiKhoan AS MaTaiKhoan;
END;
GO

-- 1.2 Mở khóa tài khoản bị khóa do đăng nhập sai nhiều lần.
--     EXEC dbo.sp_MoKhoaTaiKhoan @TenDangNhap = N'nv_q1';
CREATE OR ALTER PROCEDURE dbo.sp_MoKhoaTaiKhoan
    @TenDangNhap NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.TaiKhoan
    SET SoLanDangNhapThatBai = 0,
        KhoaDen = NULL
    WHERE TenDangNhap = @TenDangNhap;

    IF @@ROWCOUNT = 0
        THROW 60107, N'Không tìm thấy tài khoản.', 1;
END;
GO

-- 1.3 Danh sách chức năng (menu) mà một tài khoản được phép dùng, theo vai trò.
--     EXEC dbo.sp_QuyenCuaTaiKhoan @TenDangNhap = N'admin';
CREATE OR ALTER PROCEDURE dbo.sp_QuyenCuaTaiKhoan
    @TenDangNhap NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE TenDangNhap = @TenDangNhap)
        THROW 60108, N'Không tìm thấy tài khoản.', 1;

    SELECT tk.TenDangNhap, nv.HoTen, v.MaCode AS VaiTro,
           cha.TenHienThi AS NhomChucNang,
           m.MaCode, m.TenHienThi AS ChucNang, m.MaForm
    FROM dbo.TaiKhoan tk
    JOIN dbo.NhanVien nv     ON nv.MaNhanVien = tk.MaNhanVien
    JOIN dbo.VaiTro v        ON v.MaVaiTro = tk.MaVaiTro
    JOIN dbo.VaiTro_Menu vm  ON vm.MaVaiTro = v.MaVaiTro
    JOIN dbo.MenuChucNang m  ON m.MaMenu = vm.MaMenu
    LEFT JOIN dbo.MenuChucNang cha ON cha.MaMenu = m.MaMenuCha
    WHERE tk.TenDangNhap = @TenDangNhap
    ORDER BY ISNULL(cha.ThuTu, m.ThuTu), m.ThuTu;
END;
GO

/* =====================================================================
   NHÓM 2. THỰC ĐƠN
   ===================================================================== */

-- 2.1 Đặt giá bán một món cho một chi nhánh, hoặc mọi chi nhánh đang hoạt động khi @MaChiNhanh = NULL.
--     EXEC dbo.sp_CapNhatGiaBan @MaSanPham = 1, @GiaBan = 30000;            -- mọi chi nhánh
--     EXEC dbo.sp_CapNhatGiaBan @MaSanPham = 1, @GiaBan = 32000, @MaChiNhanh = 2;
CREATE OR ALTER PROCEDURE dbo.sp_CapNhatGiaBan
    @MaSanPham  INT,
    @GiaBan     DECIMAL(18,2),
    @MaChiNhanh INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @GiaBan IS NULL OR @GiaBan < 0
        THROW 60201, N'Giá bán không được âm.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.SanPham WHERE MaSanPham = @MaSanPham AND DangHoatDong = 1)
        THROW 60202, N'Món không tồn tại hoặc đã ngừng kinh doanh.', 1;
    IF @MaChiNhanh IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.ChiNhanh WHERE MaChiNhanh = @MaChiNhanh AND DangHoatDong = 1)
        THROW 60203, N'Chi nhánh không tồn tại hoặc đã ngừng hoạt động.', 1;

    BEGIN TRAN;
        MERGE dbo.SanPham_ChiNhanh WITH (HOLDLOCK) AS dich
        USING (SELECT cn.MaChiNhanh FROM dbo.ChiNhanh cn
               WHERE cn.DangHoatDong = 1
                 AND (@MaChiNhanh IS NULL OR cn.MaChiNhanh = @MaChiNhanh)) AS nguon
           ON dich.MaChiNhanh = nguon.MaChiNhanh AND dich.MaSanPham = @MaSanPham
        WHEN MATCHED THEN
            UPDATE SET GiaBan = @GiaBan
        WHEN NOT MATCHED THEN
            INSERT (MaChiNhanh, MaSanPham, GiaBan, ConBan)
            VALUES (nguon.MaChiNhanh, @MaSanPham, @GiaBan, 1);

        DECLARE @SoChiNhanh INT = @@ROWCOUNT;
    COMMIT;

    SELECT @SoChiNhanh AS SoChiNhanhDaCapNhat;
END;
GO

-- 2.2 Chép công thức từ món này sang món khác (thay toàn bộ công thức cũ của món đích).
--     EXEC dbo.sp_SaoChepCongThuc @TuSanPham = 1, @DenSanPham = 2;
CREATE OR ALTER PROCEDURE dbo.sp_SaoChepCongThuc
    @TuSanPham  INT,
    @DenSanPham INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @TuSanPham = @DenSanPham
        THROW 60204, N'Món nguồn và món đích phải khác nhau.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.CongThuc WHERE MaSanPham = @TuSanPham)
        THROW 60205, N'Món nguồn chưa có công thức.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.SanPham WHERE MaSanPham = @DenSanPham)
        THROW 60206, N'Món đích không tồn tại.', 1;
    IF EXISTS (SELECT 1 FROM dbo.SanPham WHERE MaSanPham = @DenSanPham AND LoaiSanPham = N'Combo')
        THROW 60207, N'Combo không có công thức riêng.', 1;

    BEGIN TRAN;
        DELETE dbo.CongThuc WHERE MaSanPham = @DenSanPham;

        INSERT dbo.CongThuc (MaSanPham, MaNguyenLieu, SoLuongTrenMotPhan)
        SELECT @DenSanPham, MaNguyenLieu, SoLuongTrenMotPhan
        FROM dbo.CongThuc
        WHERE MaSanPham = @TuSanPham;

        DECLARE @SoDong INT = @@ROWCOUNT;
    COMMIT;

    SELECT @SoDong AS SoNguyenLieuDaChep;
END;
GO

-- 2.3 Thực đơn đang bán của một chi nhánh: nhóm món, giá, số nguyên liệu trong công thức.
--     EXEC dbo.sp_ThucDonChiNhanh @MaChiNhanh = 1;
CREATE OR ALTER PROCEDURE dbo.sp_ThucDonChiNhanh
    @MaChiNhanh INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT dm.NhomMon, dm.TenDanhMuc,
           sp.MaSanPham, sp.TenSanPham, sp.LoaiSanPham,
           spcn.GiaBan, spcn.ConBan,
           (SELECT COUNT(*) FROM dbo.CongThuc ct WHERE ct.MaSanPham = sp.MaSanPham) AS SoNguyenLieu,
           (SELECT COUNT(*) FROM dbo.Combo_ChiTiet cb WHERE cb.MaCombo = sp.MaSanPham) AS SoMonTrongCombo
    FROM dbo.SanPham sp
    JOIN dbo.DanhMuc dm            ON dm.MaDanhMuc = sp.MaDanhMuc
    JOIN dbo.SanPham_ChiNhanh spcn ON spcn.MaSanPham = sp.MaSanPham AND spcn.MaChiNhanh = @MaChiNhanh
    WHERE sp.DangHoatDong = 1 AND dm.DangHoatDong = 1
    ORDER BY dm.NhomMon, dm.TenDanhMuc, sp.TenSanPham;
END;
GO

/* =====================================================================
   NHÓM 3. BÁN HÀNG & KHUYẾN MÃI
   ===================================================================== */

-- 3.1 Kiểm tra mã khuyến mãi và tính số tiền được giảm cho một đơn.
--     DECLARE @g DECIMAL(18,2);
--     EXEC dbo.sp_TinhGiamKhuyenMai @MaCode = N'GIAM10', @MaChiNhanh = 1, @TongTienHang = 120000, @TienGiam = @g OUTPUT;
CREATE OR ALTER PROCEDURE dbo.sp_TinhGiamKhuyenMai
    @MaCode       NVARCHAR(30),
    @MaChiNhanh   INT,
    @TongTienHang DECIMAL(18,2),
    @TienGiam     DECIMAL(18,2) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @TienGiam = 0;

    DECLARE @Ma INT, @Loai NVARCHAR(20), @GiaTri DECIMAL(18,2), @ToiDa DECIMAL(18,2),
            @DonToiThieu DECIMAL(18,2), @CN INT, @BatDau DATETIME2, @KetThuc DATETIME2, @Bat BIT;

    SELECT @Ma = MaKhuyenMai, @Loai = LoaiGiam, @GiaTri = GiaTriGiam, @ToiDa = GiamToiDa,
           @DonToiThieu = DonToiThieu, @CN = MaChiNhanh, @BatDau = NgayBatDau,
           @KetThuc = NgayKetThuc, @Bat = DangHoatDong
    FROM dbo.KhuyenMai
    WHERE MaCode = @MaCode;

    IF @Ma IS NULL
        THROW 60301, N'Mã khuyến mãi không tồn tại.', 1;
    IF @Bat = 0
        THROW 60302, N'Khuyến mãi đã bị tắt.', 1;
    IF SYSDATETIME() < @BatDau OR SYSDATETIME() > @KetThuc
        THROW 60303, N'Khuyến mãi chưa bắt đầu hoặc đã hết hạn.', 1;
    IF @CN IS NOT NULL AND @CN <> @MaChiNhanh
        THROW 60304, N'Khuyến mãi không áp dụng cho chi nhánh này.', 1;
    IF @TongTienHang < @DonToiThieu
        THROW 60305, N'Đơn hàng chưa đạt giá trị tối thiểu của khuyến mãi.', 1;

    SET @TienGiam = CASE WHEN @Loai = N'PhanTram'
                         THEN ROUND(@TongTienHang * @GiaTri / 100, 0)
                         ELSE @GiaTri END;
    IF @ToiDa IS NOT NULL AND @TienGiam > @ToiDa SET @TienGiam = @ToiDa;
    IF @TienGiam > @TongTienHang SET @TienGiam = @TongTienHang;

    SELECT @Ma AS MaKhuyenMai, @Loai AS LoaiGiam, @TienGiam AS TienGiam,
           @TongTienHang - @TienGiam AS ConPhaiTra;
END;
GO

-- 3.2 Tra cứu đầy đủ một hóa đơn: 3 bảng kết quả (thông tin chung, các món, các lần thanh toán).
--     EXEC dbo.sp_ChiTietHoaDon @MaHoaDon = 1;
CREATE OR ALTER PROCEDURE dbo.sp_ChiTietHoaDon
    @MaHoaDon INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.HoaDon WHERE MaHoaDon = @MaHoaDon)
        THROW 60306, N'Không tìm thấy hóa đơn.', 1;

    SELECT h.MaHoaDon, h.MaDonLocal, h.NgayTao, cn.TenChiNhanh, nv.HoTen AS ThuNgan,
           kh.HoTen AS KhachHang, kh.SoDienThoai, km.MaCode AS MaKhuyenMai,
           h.NguonDon, h.LoaiDon, h.TongTienHang, h.TienGiam, h.PhiShip, h.TongThanhToan,
           h.DiemCong, h.DiemTru, h.TrangThaiDon, h.TrangThaiThanhToan
    FROM dbo.HoaDon h
    JOIN dbo.ChiNhanh cn       ON cn.MaChiNhanh = h.MaChiNhanh
    JOIN dbo.NhanVien nv       ON nv.MaNhanVien = h.MaThuNgan
    LEFT JOIN dbo.KhachHang kh ON kh.MaKhachHang = h.MaKhachHang
    LEFT JOIN dbo.KhuyenMai km ON km.MaKhuyenMai = h.MaKhuyenMai
    WHERE h.MaHoaDon = @MaHoaDon;

    SELECT TenSanPhamChup AS TenMon, SoLuong, DonGia, GiamDong, ThanhTien, GhiChu
    FROM dbo.ChiTiet_HoaDon
    WHERE MaHoaDon = @MaHoaDon
    ORDER BY MaChiTiet;

    SELECT HinhThuc, SoTien, ThoiGian, MaThamChieu
    FROM dbo.ThanhToan_HoaDon
    WHERE MaHoaDon = @MaHoaDon
    ORDER BY ThoiGian;
END;
GO

-- 3.3 Lịch sử mua hàng của khách theo số điện thoại: thông tin khách + các hóa đơn.
--     EXEC dbo.sp_LichSuMuaKhachHang @SoDienThoai = N'0901234567';
CREATE OR ALTER PROCEDURE dbo.sp_LichSuMuaKhachHang
    @SoDienThoai NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @MaKH INT = (SELECT MaKhachHang FROM dbo.KhachHang WHERE SoDienThoai = @SoDienThoai);
    IF @MaKH IS NULL
        THROW 60307, N'Không tìm thấy khách hàng với số điện thoại này.', 1;

    SELECT kh.MaKhachHang, kh.HoTen, kh.SoDienThoai, hang.TenHang, kh.DiemHienTai,
           COUNT(h.MaHoaDon)              AS SoLanMua,
           ISNULL(SUM(h.TongThanhToan), 0) AS TongChiTieu,
           MAX(h.NgayTao)                 AS LanMuaGanNhat
    FROM dbo.KhachHang kh
    JOIN dbo.CauHinh_HangThanhVien hang ON hang.MaHang = kh.MaHang
    LEFT JOIN dbo.HoaDon h ON h.MaKhachHang = kh.MaKhachHang
                          AND h.TrangThaiDon = N'HoanThanh' AND h.TrangThaiThanhToan = N'DaTT'
    WHERE kh.MaKhachHang = @MaKH
    GROUP BY kh.MaKhachHang, kh.HoTen, kh.SoDienThoai, hang.TenHang, kh.DiemHienTai;

    SELECT h.MaHoaDon, h.NgayTao, cn.TenChiNhanh, h.TongThanhToan, h.DiemCong, h.DiemTru, h.TrangThaiDon
    FROM dbo.HoaDon h
    JOIN dbo.ChiNhanh cn ON cn.MaChiNhanh = h.MaChiNhanh
    WHERE h.MaKhachHang = @MaKH
    ORDER BY h.NgayTao DESC;
END;
GO

/* =====================================================================
   NHÓM 4. QUẢN LÝ KHO
   ===================================================================== */

-- 4.1 Nguyên liệu dưới mức tồn tối thiểu tại một chi nhánh (kể cả chưa có dòng tồn nào).
--     EXEC dbo.sp_CanhBaoTonThap @MaChiNhanh = 1;
CREATE OR ALTER PROCEDURE dbo.sp_CanhBaoTonThap
    @MaChiNhanh INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT nl.MaNguyenLieu, nl.TenNguyenLieu, dv.TenDonVi,
           ISNULL(tk.SoLuongTon, 0) AS TonHienTai,
           nl.TonToiThieuCanhBao,
           nl.TonToiThieuCanhBao - ISNULL(tk.SoLuongTon, 0) AS CanNhapThem
    FROM dbo.NguyenLieu nl
    JOIN dbo.DonVi dv ON dv.MaDonVi = nl.MaDonViGoc
    LEFT JOIN dbo.TonKho_ChiNhanh tk ON tk.MaNguyenLieu = nl.MaNguyenLieu AND tk.MaChiNhanh = @MaChiNhanh
    WHERE nl.DangHoatDong = 1
      AND ISNULL(tk.SoLuongTon, 0) <= nl.TonToiThieuCanhBao
    ORDER BY CanNhapThem DESC, nl.TenNguyenLieu;
END;
GO

-- 4.2 Thẻ kho: tồn đầu kỳ, từng lần nhập / xuất / chuyển / kiểm kê trong kỳ, tồn sau mỗi lần.
--     EXEC dbo.sp_TheKho @MaChiNhanh = 1, @MaNguyenLieu = 3, @TuNgay = '2026-12-01', @DenNgay = '2026-12-31';
CREATE OR ALTER PROCEDURE dbo.sp_TheKho
    @MaChiNhanh   INT,
    @MaNguyenLieu INT,
    @TuNgay       DATE,
    @DenNgay      DATE
AS
BEGIN
    SET NOCOUNT ON;

    IF @DenNgay < @TuNgay
        THROW 60401, N'Ngày kết thúc phải sau ngày bắt đầu.', 1;

    DECLARE @TonDau DECIMAL(18,3) = ISNULL((
        SELECT TOP (1) TonSau FROM dbo.NhatKy_Kho
        WHERE MaChiNhanh = @MaChiNhanh AND MaNguyenLieu = @MaNguyenLieu AND NgayTao < @TuNgay
        ORDER BY NgayTao DESC, MaNhatKy DESC), 0);

    SELECT @TonDau AS TonDauKy,
           ISNULL(SUM(CASE WHEN SoLuongThayDoi > 0 THEN SoLuongThayDoi END), 0)  AS TongNhap,
           ISNULL(SUM(CASE WHEN SoLuongThayDoi < 0 THEN -SoLuongThayDoi END), 0) AS TongXuat,
           @TonDau + ISNULL(SUM(SoLuongThayDoi), 0)                              AS TonCuoiKy
    FROM dbo.NhatKy_Kho
    WHERE MaChiNhanh = @MaChiNhanh AND MaNguyenLieu = @MaNguyenLieu
      AND NgayTao >= @TuNgay AND NgayTao < DATEADD(DAY, 1, @DenNgay);

    SELECT nk.NgayTao, nk.LoaiGiaoDich, nk.SoLuongThayDoi, nk.TonSau,
           nk.LoaiThamChieu, nk.MaThamChieu, nv.HoTen AS NguoiThucHien, nk.GhiChu
    FROM dbo.NhatKy_Kho nk
    LEFT JOIN dbo.NhanVien nv ON nv.MaNhanVien = nk.MaNhanVien
    WHERE nk.MaChiNhanh = @MaChiNhanh AND nk.MaNguyenLieu = @MaNguyenLieu
      AND nk.NgayTao >= @TuNgay AND nk.NgayTao < DATEADD(DAY, 1, @DenNgay)
    ORDER BY nk.NgayTao, nk.MaNhatKy;
END;
GO

-- 4.3 Chênh lệch của một phiếu kiểm kho quy ra tiền theo giá nhập gần nhất (để phát hiện thất thoát / đá bill).
--     EXEC dbo.sp_ChenhLechKiemKho @MaPhieu = 1;
CREATE OR ALTER PROCEDURE dbo.sp_ChenhLechKiemKho
    @MaPhieu INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @CN INT = (SELECT MaChiNhanh FROM dbo.Phieu_KiemKho WHERE MaPhieu = @MaPhieu);
    IF @CN IS NULL
        THROW 60402, N'Không tìm thấy phiếu kiểm kho.', 1;

    WITH Dong AS (
        SELECT nl.TenNguyenLieu, dv.TenDonVi,
               ct.SoLuongHeThong, ct.SoLuongThucTe, ct.ChenhLech,
               -- giá nhập gần nhất: ưu tiên chi nhánh của phiếu, không có thì lấy chi nhánh khác
               (SELECT TOP (1) c.DonGiaNhap
                FROM dbo.ChiTiet_NhapHang c
                JOIN dbo.Phieu_NhapHang p ON p.MaPhieuNhap = c.MaPhieuNhap
                WHERE c.MaNguyenLieu = ct.MaNguyenLieu AND p.TrangThai = N'DaNhap'
                ORDER BY CASE WHEN p.MaChiNhanh = @CN THEN 0 ELSE 1 END,
                         ISNULL(p.NgayNhan, p.NgayDat) DESC) AS DonGiaNhap
        FROM dbo.ChiTiet_KiemKho ct
        JOIN dbo.NguyenLieu nl ON nl.MaNguyenLieu = ct.MaNguyenLieu
        JOIN dbo.DonVi dv      ON dv.MaDonVi = nl.MaDonViGoc
        WHERE ct.MaPhieu = @MaPhieu
    )
    SELECT TenNguyenLieu, TenDonVi, SoLuongHeThong, SoLuongThucTe, ChenhLech, DonGiaNhap,
           ChenhLech * DonGiaNhap AS GiaTriChenhLech,
           CASE WHEN SoLuongThucTe IS NULL THEN N'Chưa nhập'
                WHEN ChenhLech < 0 THEN N'Thiếu'
                WHEN ChenhLech > 0 THEN N'Dư'
                ELSE N'Khớp' END AS KetQua
    FROM Dong
    ORDER BY CASE WHEN ChenhLech * DonGiaNhap IS NULL THEN 1 ELSE 0 END, ChenhLech * DonGiaNhap;

    SELECT COUNT(*) AS SoDong,
           SUM(CASE WHEN ct.ChenhLech < 0 THEN 1 ELSE 0 END)   AS SoDongThieu,
           SUM(CASE WHEN ct.SoLuongThucTe IS NULL THEN 1 ELSE 0 END) AS SoDongChuaNhap
    FROM dbo.ChiTiet_KiemKho ct
    WHERE ct.MaPhieu = @MaPhieu;
END;
GO

/* =====================================================================
   NHÓM 5. BÁO CÁO & THỐNG KÊ
   Chỉ tính hóa đơn Hoàn thành + Đã thanh toán. @MaChiNhanh = NULL là mọi chi nhánh.
   ===================================================================== */

-- 5.1 Doanh thu theo từng ngày.
--     EXEC dbo.sp_DoanhThuTheoNgay @TuNgay = '2026-12-01', @DenNgay = '2026-12-31';
CREATE OR ALTER PROCEDURE dbo.sp_DoanhThuTheoNgay
    @TuNgay     DATE,
    @DenNgay    DATE,
    @MaChiNhanh INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @DenNgay < @TuNgay
        THROW 60501, N'Ngày kết thúc phải sau ngày bắt đầu.', 1;

    SELECT CAST(h.NgayTao AS DATE) AS Ngay,
           COUNT(*)              AS SoHoaDon,
           SUM(h.TongTienHang)   AS TienHang,
           SUM(h.TienGiam)       AS TienGiam,
           SUM(h.PhiShip)        AS PhiShip,
           SUM(h.TongThanhToan)  AS DoanhThu,
           CAST(AVG(h.TongThanhToan) AS DECIMAL(18,0)) AS GiaTriTrungBinhDon
    FROM dbo.HoaDon h
    WHERE h.TrangThaiDon = N'HoanThanh' AND h.TrangThaiThanhToan = N'DaTT'
      AND h.NgayTao >= @TuNgay AND h.NgayTao < DATEADD(DAY, 1, @DenNgay)
      AND (@MaChiNhanh IS NULL OR h.MaChiNhanh = @MaChiNhanh)
    GROUP BY CAST(h.NgayTao AS DATE)
    ORDER BY Ngay;
END;
GO

-- 5.2 Top món bán chạy theo số lượng trong khoảng ngày.
--     EXEC dbo.sp_TopMonBanChay @TuNgay = '2026-12-01', @DenNgay = '2026-12-31', @Top = 10;
CREATE OR ALTER PROCEDURE dbo.sp_TopMonBanChay
    @TuNgay     DATE,
    @DenNgay    DATE,
    @MaChiNhanh INT = NULL,
    @Top        INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    IF @DenNgay < @TuNgay
        THROW 60502, N'Ngày kết thúc phải sau ngày bắt đầu.', 1;
    IF @Top IS NULL OR @Top <= 0 SET @Top = 10;

    SELECT TOP (@Top)
           sp.MaSanPham, sp.TenSanPham, dm.TenDanhMuc,
           SUM(ct.SoLuong)   AS SoLuongBan,
           SUM(ct.ThanhTien) AS DoanhThu,
           COUNT(DISTINCT ct.MaHoaDon) AS SoHoaDon
    FROM dbo.ChiTiet_HoaDon ct
    JOIN dbo.HoaDon h  ON h.MaHoaDon = ct.MaHoaDon
    JOIN dbo.SanPham sp ON sp.MaSanPham = ct.MaSanPham
    JOIN dbo.DanhMuc dm ON dm.MaDanhMuc = sp.MaDanhMuc
    WHERE h.TrangThaiDon = N'HoanThanh' AND h.TrangThaiThanhToan = N'DaTT'
      AND h.NgayTao >= @TuNgay AND h.NgayTao < DATEADD(DAY, 1, @DenNgay)
      AND (@MaChiNhanh IS NULL OR h.MaChiNhanh = @MaChiNhanh)
    GROUP BY sp.MaSanPham, sp.TenSanPham, dm.TenDanhMuc
    ORDER BY SoLuongBan DESC, DoanhThu DESC;
END;
GO

-- 5.3 Doanh thu theo hình thức thanh toán (tiền mặt, chuyển khoản, thẻ, ví) và tỷ lệ phần trăm.
--     EXEC dbo.sp_DoanhThuTheoHinhThuc @TuNgay = '2026-12-01', @DenNgay = '2026-12-31', @MaChiNhanh = 1;
CREATE OR ALTER PROCEDURE dbo.sp_DoanhThuTheoHinhThuc
    @TuNgay     DATE,
    @DenNgay    DATE,
    @MaChiNhanh INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @DenNgay < @TuNgay
        THROW 60503, N'Ngày kết thúc phải sau ngày bắt đầu.', 1;

    SELECT t.HinhThuc,
           COUNT(DISTINCT t.MaHoaDon) AS SoHoaDon,
           SUM(t.SoTien)              AS SoTien,
           CAST(100.0 * SUM(t.SoTien) / NULLIF(SUM(SUM(t.SoTien)) OVER (), 0) AS DECIMAL(5,2)) AS TyLePhanTram
    FROM dbo.ThanhToan_HoaDon t
    JOIN dbo.HoaDon h ON h.MaHoaDon = t.MaHoaDon
    WHERE h.TrangThaiDon = N'HoanThanh' AND h.TrangThaiThanhToan = N'DaTT'
      AND h.NgayTao >= @TuNgay AND h.NgayTao < DATEADD(DAY, 1, @DenNgay)
      AND (@MaChiNhanh IS NULL OR h.MaChiNhanh = @MaChiNhanh)
    GROUP BY t.HinhThuc
    ORDER BY SoTien DESC;
END;
GO
