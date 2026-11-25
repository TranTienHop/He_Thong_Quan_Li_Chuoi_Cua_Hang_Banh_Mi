/*
    Bổ sung schema cho database đã tạo bằng bản 01 cũ (chưa có khóa đăng nhập, phân ca, quy định bán hàng).
    Chạy tay trên QuanLyBanhMi. Có thể chạy lại: chỉ thêm phần còn thiếu, không xóa dữ liệu.
    Ứng dụng không tự chạy file này. Lúc khởi động, EF ghi nhận những phần đã có rồi migration phần còn lại.
*/

SET XACT_ABORT ON;

IF DB_NAME() <> N'QuanLyBanhMi'
BEGIN
    THROW 50010, N'Phải chọn đúng database QuanLyBanhMi trước khi chạy migration.', 1;
END;

IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NULL
   OR OBJECT_ID(N'dbo.NhanVien', N'U') IS NULL
   OR OBJECT_ID(N'dbo.ChiNhanh', N'U') IS NULL
BEGIN
    THROW 50011, N'Thiếu bảng nền TaiKhoan, NhanVien hoặc ChiNhanh; migration đã dừng.', 1;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.TaiKhoan', N'SoLanDangNhapThatBai') IS NULL
    BEGIN
        ALTER TABLE dbo.TaiKhoan
            ADD SoLanDangNhapThatBai TINYINT NOT NULL
                CONSTRAINT DF_TaiKhoan_SoLanDangNhapThatBai DEFAULT (0);
    END;

    IF COL_LENGTH(N'dbo.TaiKhoan', N'KhoaDen') IS NULL
    BEGIN
        ALTER TABLE dbo.TaiKhoan
            ADD KhoaDen DATETIME2(0) NULL;
    END;

    IF OBJECT_ID(N'dbo.DanhMuc_CaLam', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.DanhMuc_CaLam
        (
            MaCaLam       INT            NOT NULL IDENTITY(1,1),
            MaCode        NVARCHAR(30)   NOT NULL,
            TenCa         NVARCHAR(100)  NOT NULL,
            GioBatDau     TIME(0)        NOT NULL,
            GioKetThuc    TIME(0)        NOT NULL,
            DangHoatDong  BIT            NOT NULL
                CONSTRAINT DF_DanhMuc_CaLam_DangHoatDong DEFAULT (1),
            CONSTRAINT PK_DanhMuc_CaLam PRIMARY KEY (MaCaLam),
            CONSTRAINT UQ_DanhMuc_CaLam_MaCode UNIQUE (MaCode),
            CONSTRAINT CK_DanhMuc_CaLam_GioKhacNhau CHECK (GioBatDau <> GioKetThuc)
        );
    END
    ELSE IF COL_LENGTH(N'dbo.DanhMuc_CaLam', N'MaCaLam') IS NULL
         OR COL_LENGTH(N'dbo.DanhMuc_CaLam', N'MaCode') IS NULL
         OR COL_LENGTH(N'dbo.DanhMuc_CaLam', N'TenCa') IS NULL
         OR COL_LENGTH(N'dbo.DanhMuc_CaLam', N'GioBatDau') IS NULL
         OR COL_LENGTH(N'dbo.DanhMuc_CaLam', N'GioKetThuc') IS NULL
         OR COL_LENGTH(N'dbo.DanhMuc_CaLam', N'DangHoatDong') IS NULL
         OR OBJECT_ID(N'dbo.PK_DanhMuc_CaLam', N'PK') IS NULL
         OR OBJECT_ID(N'dbo.UQ_DanhMuc_CaLam_MaCode', N'UQ') IS NULL
         OR OBJECT_ID(N'dbo.CK_DanhMuc_CaLam_GioKhacNhau', N'C') IS NULL
    BEGIN
        THROW 50012, N'Bảng dbo.DanhMuc_CaLam đã tồn tại nhưng không đúng schema dự kiến; cần rà soát thủ công.', 1;
    END;

    IF OBJECT_ID(N'dbo.LichPhanCa', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LichPhanCa
        (
            MaLich       INT            NOT NULL IDENTITY(1,1),
            MaCaLam      INT            NOT NULL,
            MaNhanVien   INT            NOT NULL,
            MaChiNhanh   INT            NOT NULL,
            NgayLam      DATE           NOT NULL,
            TrangThai    NVARCHAR(20)   NOT NULL
                CONSTRAINT DF_LichPhanCa_TrangThai DEFAULT (N'DaXep'),
            GhiChu       NVARCHAR(255)  NULL,
            CONSTRAINT PK_LichPhanCa PRIMARY KEY (MaLich),
            CONSTRAINT UQ_LichPhanCa_NhanVien_Ca_Ngay
                UNIQUE (MaNhanVien, MaCaLam, NgayLam),
            CONSTRAINT FK_LichPhanCa_CaLam
                FOREIGN KEY (MaCaLam) REFERENCES dbo.DanhMuc_CaLam (MaCaLam),
            CONSTRAINT FK_LichPhanCa_NhanVien
                FOREIGN KEY (MaNhanVien) REFERENCES dbo.NhanVien (MaNhanVien),
            CONSTRAINT FK_LichPhanCa_ChiNhanh
                FOREIGN KEY (MaChiNhanh) REFERENCES dbo.ChiNhanh (MaChiNhanh),
            CONSTRAINT CK_LichPhanCa_TrangThai
                CHECK (TrangThai IN (N'DaXep', N'HoanThanh', N'Huy'))
        );
    END
    ELSE IF COL_LENGTH(N'dbo.LichPhanCa', N'MaLich') IS NULL
         OR COL_LENGTH(N'dbo.LichPhanCa', N'MaCaLam') IS NULL
         OR COL_LENGTH(N'dbo.LichPhanCa', N'MaNhanVien') IS NULL
         OR COL_LENGTH(N'dbo.LichPhanCa', N'MaChiNhanh') IS NULL
         OR COL_LENGTH(N'dbo.LichPhanCa', N'NgayLam') IS NULL
         OR COL_LENGTH(N'dbo.LichPhanCa', N'TrangThai') IS NULL
         OR OBJECT_ID(N'dbo.PK_LichPhanCa', N'PK') IS NULL
         OR OBJECT_ID(N'dbo.UQ_LichPhanCa_NhanVien_Ca_Ngay', N'UQ') IS NULL
         OR OBJECT_ID(N'dbo.FK_LichPhanCa_CaLam', N'F') IS NULL
         OR OBJECT_ID(N'dbo.FK_LichPhanCa_NhanVien', N'F') IS NULL
         OR OBJECT_ID(N'dbo.FK_LichPhanCa_ChiNhanh', N'F') IS NULL
         OR OBJECT_ID(N'dbo.CK_LichPhanCa_TrangThai', N'C') IS NULL
    BEGIN
        THROW 50013, N'Bảng dbo.LichPhanCa đã tồn tại nhưng không đúng schema dự kiến; cần rà soát thủ công.', 1;
    END;

    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.LichPhanCa')
          AND name = N'IX_LichPhanCa_Ngay_ChiNhanh'
    )
    BEGIN
        CREATE INDEX IX_LichPhanCa_Ngay_ChiNhanh
            ON dbo.LichPhanCa (NgayLam, MaChiNhanh)
            INCLUDE (MaNhanVien, MaCaLam, TrangThai);
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.LichPhanCa') AND name = N'IX_LichPhanCa_MaCaLam'
    )
        CREATE INDEX IX_LichPhanCa_MaCaLam ON dbo.LichPhanCa (MaCaLam);

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.LichPhanCa') AND name = N'IX_LichPhanCa_MaChiNhanh'
    )
        CREATE INDEX IX_LichPhanCa_MaChiNhanh ON dbo.LichPhanCa (MaChiNhanh);

    IF OBJECT_ID(N'dbo.CauHinh_BanHang', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.CauHinh_BanHang
        (
            MaCauHinh            INT            NOT NULL,
            TienTichMotDiem      DECIMAL(18,2)  NOT NULL,
            TienMotDiemDoi       DECIMAL(18,2)  NOT NULL,
            PhiShipNoiBoMacDinh  DECIMAL(18,2)  NOT NULL,
            CONSTRAINT PK_CauHinhBanHang PRIMARY KEY (MaCauHinh),
            CONSTRAINT CK_CauHinhBanHang_MotDong CHECK (MaCauHinh = 1),
            CONSTRAINT CK_CauHinhBanHang_TienTich CHECK (TienTichMotDiem > 0),
            CONSTRAINT CK_CauHinhBanHang_TienDoi CHECK (TienMotDiemDoi > 0),
            CONSTRAINT CK_CauHinhBanHang_PhiShip CHECK (PhiShipNoiBoMacDinh >= 0)
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.CauHinh_BanHang WHERE MaCauHinh = 1)
        INSERT INTO dbo.CauHinh_BanHang (MaCauHinh, TienTichMotDiem, TienMotDiemDoi, PhiShipNoiBoMacDinh)
        VALUES (1, 10000, 1000, 15000);

    IF COL_LENGTH(N'dbo.Phieu_NhapHang', N'GhiChu') IS NULL
        ALTER TABLE dbo.Phieu_NhapHang ADD GhiChu NVARCHAR(255) NULL;

    IF COL_LENGTH(N'dbo.Phieu_NhapHang', N'NguoiLap') IS NULL
    BEGIN
        ALTER TABLE dbo.Phieu_NhapHang ADD NguoiLap INT NULL;
        ALTER TABLE dbo.Phieu_NhapHang ADD CONSTRAINT FK_PN_NguoiLap
            FOREIGN KEY (NguoiLap) REFERENCES dbo.NhanVien (MaNhanVien);
    END;

    IF COL_LENGTH(N'dbo.Phieu_DieuChuyen', N'GhiChu') IS NULL
        ALTER TABLE dbo.Phieu_DieuChuyen ADD GhiChu NVARCHAR(255) NULL;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Phieu_NhapHang') AND name = N'IX_Phieu_NhapHang_NguoiLap'
    )
        CREATE INDEX IX_Phieu_NhapHang_NguoiLap ON dbo.Phieu_NhapHang (NguoiLap);

    COMMIT TRANSACTION;

    ALTER DATABASE CURRENT SET AUTO_CLOSE OFF;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
