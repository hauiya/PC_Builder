IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [CaiDat] (
        [Khoa] nvarchar(50) NOT NULL,
        [GiaTri] nvarchar(500) NOT NULL,
        CONSTRAINT [PK_CaiDat] PRIMARY KEY ([Khoa])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [ChipsetDoiCPU] (
        [Chipset] nvarchar(30) NOT NULL,
        [DoiCPU] nvarchar(50) NOT NULL,
        [CanCapNhatBIOS] bit NOT NULL,
        CONSTRAINT [PK_ChipsetDoiCPU] PRIMARY KEY ([Chipset], [DoiCPU])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [Hang] (
        [MaHang] nvarchar(20) NOT NULL,
        [TenHang] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Hang] PRIMARY KEY ([MaHang])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [HoSoNhuCau] (
        [MaHoSo] nvarchar(20) NOT NULL,
        [TenHoSo] nvarchar(100) NOT NULL,
        [MoTa] nvarchar(500) NULL,
        [CanVGARoi] bit NOT NULL,
        [RAMToiThieuGB] int NOT NULL,
        [SSDToiThieuGB] int NOT NULL,
        [DiemCPUToiThieu] int NOT NULL,
        [DiemVGAToiThieu] int NOT NULL,
        [DangDung] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK_HoSoNhuCau] PRIMARY KEY ([MaHoSo])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [KhachHang] (
        [MaKH] nvarchar(20) NOT NULL,
        [HoTen] nvarchar(100) NOT NULL,
        [SoDienThoai] varchar(15) NULL,
        [Email] varchar(100) NULL,
        [DiaChi] nvarchar(300) NULL,
        CONSTRAINT [PK_KhachHang] PRIMARY KEY ([MaKH])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [NguoiDung] (
        [MaND] nvarchar(20) NOT NULL,
        [TenDangNhap] nvarchar(50) NOT NULL,
        [MatKhauHash] char(64) NOT NULL,
        [Salt] char(32) NOT NULL,
        [HoTen] nvarchar(100) NOT NULL,
        [VaiTro] nvarchar(20) NOT NULL,
        [DangHoatDong] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK_NguoiDung] PRIMARY KEY ([MaND])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [NhaPhanPhoi] (
        [MaNPP] nvarchar(20) NOT NULL,
        [TenNPP] nvarchar(100) NOT NULL,
        [MauAnhXaCot] nvarchar(max) NULL,
        CONSTRAINT [PK_NhaPhanPhoi] PRIMARY KEY ([MaNPP])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [NhomLinhKien] (
        [MaNhom] nvarchar(20) NOT NULL,
        [TenNhom] nvarchar(100) NOT NULL,
        [CoKiemTraTuongThich] bit NOT NULL DEFAULT CAST(1 AS bit),
        [ThuTu] int NOT NULL,
        CONSTRAINT [PK_NhomLinhKien] PRIMARY KEY ([MaNhom])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [PhanMem] (
        [MaPM] nvarchar(20) NOT NULL,
        [TenPM] nvarchar(100) NOT NULL,
        [CanVGARoi] bit NOT NULL,
        [RAMToiThieuGB] int NOT NULL,
        [DiemCPUToiThieu] int NOT NULL,
        [DiemVGAToiThieu] int NOT NULL,
        [VRAMToiThieuGB] int NOT NULL,
        CONSTRAINT [PK_PhanMem] PRIMARY KEY ([MaPM])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [Socket] (
        [MaSocket] nvarchar(20) NOT NULL,
        [TenSocket] nvarchar(50) NOT NULL,
        CONSTRAINT [PK_Socket] PRIMARY KEY ([MaSocket])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [BaoGia] (
        [MaBG] nvarchar(20) NOT NULL,
        [SoBaoGia] char(15) NOT NULL,
        [MaKH] nvarchar(20) NOT NULL,
        [MaND] nvarchar(20) NOT NULL,
        [MaHoSo] nvarchar(20) NULL,
        [MucCauHinh] nvarchar(20) NULL,
        [NgayBaoGia] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
        [HieuLucDen] datetime2 NOT NULL,
        [ChietKhau] decimal(18,0) NOT NULL,
        [ThueVAT] decimal(5,2) NOT NULL,
        [TongTien] decimal(18,0) NOT NULL,
        [TrangThai] nvarchar(20) NOT NULL,
        [GhiChu] nvarchar(500) NULL,
        CONSTRAINT [PK_BaoGia] PRIMARY KEY ([MaBG]),
        CONSTRAINT [FK_BaoGia_HoSoNhuCau_MaHoSo] FOREIGN KEY ([MaHoSo]) REFERENCES [HoSoNhuCau] ([MaHoSo]),
        CONSTRAINT [FK_BaoGia_KhachHang_MaKH] FOREIGN KEY ([MaKH]) REFERENCES [KhachHang] ([MaKH]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BaoGia_NguoiDung_MaND] FOREIGN KEY ([MaND]) REFERENCES [NguoiDung] ([MaND]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [LanNhapFile] (
        [MaLan] nvarchar(20) NOT NULL,
        [MaNPP] nvarchar(20) NOT NULL,
        [MaND] nvarchar(20) NOT NULL,
        [TenFile] nvarchar(260) NOT NULL,
        [ThoiGian] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
        [SoDongMoi] int NOT NULL,
        [SoDongDoiGia] int NOT NULL,
        [SoDongLoi] int NOT NULL,
        CONSTRAINT [PK_LanNhapFile] PRIMARY KEY ([MaLan]),
        CONSTRAINT [FK_LanNhapFile_NguoiDung_MaND] FOREIGN KEY ([MaND]) REFERENCES [NguoiDung] ([MaND]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LanNhapFile_NhaPhanPhoi_MaNPP] FOREIGN KEY ([MaNPP]) REFERENCES [NhaPhanPhoi] ([MaNPP]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [LinhKien] (
        [MaLK] nvarchar(20) NOT NULL,
        [MaNhom] nvarchar(20) NOT NULL,
        [MaHang] nvarchar(20) NOT NULL,
        [PartNumber] nvarchar(50) NULL,
        [TenLK] nvarchar(200) NOT NULL,
        [Anh] nvarchar(260) NULL,
        [GiaBan] decimal(18,0) NOT NULL,
        [GiaNhap] decimal(18,0) NOT NULL,
        [BaoHanhThang] int NOT NULL DEFAULT 36,
        [SoLuongTon] int NOT NULL,
        [ThongSoKhac] nvarchar(max) NULL,
        [DaAn] bit NOT NULL,
        [NgayCapNhatGia] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
        [NgayTao] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
        CONSTRAINT [PK_LinhKien] PRIMARY KEY ([MaLK]),
        CONSTRAINT [CK_LinhKien_GiaBan] CHECK ([GiaBan] >= 0),
        CONSTRAINT [CK_LinhKien_GiaNhap] CHECK ([GiaNhap] >= 0),
        CONSTRAINT [FK_LinhKien_Hang_MaHang] FOREIGN KEY ([MaHang]) REFERENCES [Hang] ([MaHang]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LinhKien_NhomLinhKien_MaNhom] FOREIGN KEY ([MaNhom]) REFERENCES [NhomLinhKien] ([MaNhom]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [PhanBoNganSach] (
        [MaHoSo] nvarchar(20) NOT NULL,
        [MaNhom] nvarchar(20) NOT NULL,
        [TyLe] decimal(5,2) NOT NULL,
        [MucDoUuTien] int NOT NULL,
        CONSTRAINT [PK_PhanBoNganSach] PRIMARY KEY ([MaHoSo], [MaNhom]),
        CONSTRAINT [CK_PhanBo_TyLe] CHECK ([TyLe] BETWEEN 0 AND 100),
        CONSTRAINT [FK_PhanBoNganSach_HoSoNhuCau_MaHoSo] FOREIGN KEY ([MaHoSo]) REFERENCES [HoSoNhuCau] ([MaHoSo]) ON DELETE CASCADE,
        CONSTRAINT [FK_PhanBoNganSach_NhomLinhKien_MaNhom] FOREIGN KEY ([MaNhom]) REFERENCES [NhomLinhKien] ([MaNhom]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [CaseMayTinh] (
        [MaLK] nvarchar(20) NOT NULL,
        [FormFactorToiDa] nvarchar(10) NOT NULL,
        [VGAToiDaMM] int NOT NULL,
        [TanNhietToiDaMM] int NOT NULL,
        CONSTRAINT [PK_CaseMayTinh] PRIMARY KEY ([MaLK]),
        CONSTRAINT [FK_CaseMayTinh_LinhKien_MaLK] FOREIGN KEY ([MaLK]) REFERENCES [LinhKien] ([MaLK]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [ChiTietBaoGia] (
        [MaBG] nvarchar(20) NOT NULL,
        [MaLK] nvarchar(20) NOT NULL,
        [TenLKLuuLai] nvarchar(200) NOT NULL,
        [DonGia] decimal(18,0) NOT NULL,
        [SoLuong] int NOT NULL,
        [BaoHanhThang] int NOT NULL,
        CONSTRAINT [PK_ChiTietBaoGia] PRIMARY KEY ([MaBG], [MaLK]),
        CONSTRAINT [CK_CTBG_SoLuong] CHECK ([SoLuong] > 0),
        CONSTRAINT [FK_ChiTietBaoGia_BaoGia_MaBG] FOREIGN KEY ([MaBG]) REFERENCES [BaoGia] ([MaBG]) ON DELETE CASCADE,
        CONSTRAINT [FK_ChiTietBaoGia_LinhKien_MaLK] FOREIGN KEY ([MaLK]) REFERENCES [LinhKien] ([MaLK]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [CPU] (
        [MaLK] nvarchar(20) NOT NULL,
        [MaSocket] nvarchar(20) NOT NULL,
        [DoiCPU] nvarchar(50) NOT NULL,
        [SoNhan] int NOT NULL,
        [SoLuongXuLy] int NOT NULL,
        [TDP] int NOT NULL,
        [CoIGPU] bit NOT NULL,
        [KemTanNhiet] bit NOT NULL,
        [LoaiRAMHoTro] nvarchar(20) NOT NULL,
        [DiemHieuNang] int NOT NULL,
        CONSTRAINT [PK_CPU] PRIMARY KEY ([MaLK]),
        CONSTRAINT [FK_CPU_LinhKien_MaLK] FOREIGN KEY ([MaLK]) REFERENCES [LinhKien] ([MaLK]) ON DELETE CASCADE,
        CONSTRAINT [FK_CPU_Socket_MaSocket] FOREIGN KEY ([MaSocket]) REFERENCES [Socket] ([MaSocket]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [LichSuGia] (
        [MaLS] int NOT NULL IDENTITY,
        [MaLK] nvarchar(20) NOT NULL,
        [GiaCu] decimal(18,0) NOT NULL,
        [GiaMoi] decimal(18,0) NOT NULL,
        [LoaiGia] nvarchar(10) NOT NULL,
        [NgayThayDoi] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
        [Nguon] nvarchar(10) NOT NULL,
        [MaLan] nvarchar(20) NULL,
        [MaND] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_LichSuGia] PRIMARY KEY ([MaLS]),
        CONSTRAINT [FK_LichSuGia_LanNhapFile_MaLan] FOREIGN KEY ([MaLan]) REFERENCES [LanNhapFile] ([MaLan]),
        CONSTRAINT [FK_LichSuGia_LinhKien_MaLK] FOREIGN KEY ([MaLK]) REFERENCES [LinhKien] ([MaLK]) ON DELETE CASCADE,
        CONSTRAINT [FK_LichSuGia_NguoiDung_MaND] FOREIGN KEY ([MaND]) REFERENCES [NguoiDung] ([MaND]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [Mainboard] (
        [MaLK] nvarchar(20) NOT NULL,
        [MaSocket] nvarchar(20) NOT NULL,
        [Chipset] nvarchar(30) NOT NULL,
        [FormFactor] nvarchar(10) NOT NULL,
        [LoaiRAM] nvarchar(10) NOT NULL,
        [SoKheRAM] int NOT NULL,
        [RAMToiDaGB] int NOT NULL,
        [SoKheM2] int NOT NULL,
        [SoCongSATA] int NOT NULL,
        CONSTRAINT [PK_Mainboard] PRIMARY KEY ([MaLK]),
        CONSTRAINT [FK_Mainboard_LinhKien_MaLK] FOREIGN KEY ([MaLK]) REFERENCES [LinhKien] ([MaLK]) ON DELETE CASCADE,
        CONSTRAINT [FK_Mainboard_Socket_MaSocket] FOREIGN KEY ([MaSocket]) REFERENCES [Socket] ([MaSocket]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [OCung] (
        [MaLK] nvarchar(20) NOT NULL,
        [GiaoTiep] nvarchar(10) NOT NULL,
        [LoaiOCung] nvarchar(10) NOT NULL,
        [DungLuongGB] int NOT NULL,
        CONSTRAINT [PK_OCung] PRIMARY KEY ([MaLK]),
        CONSTRAINT [FK_OCung_LinhKien_MaLK] FOREIGN KEY ([MaLK]) REFERENCES [LinhKien] ([MaLK]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [PSU] (
        [MaLK] nvarchar(20) NOT NULL,
        [CongSuatW] int NOT NULL,
        [SoDauPCIe] int NOT NULL,
        [ChuanHieuSuat] nvarchar(20) NULL,
        CONSTRAINT [PK_PSU] PRIMARY KEY ([MaLK]),
        CONSTRAINT [FK_PSU_LinhKien_MaLK] FOREIGN KEY ([MaLK]) REFERENCES [LinhKien] ([MaLK]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [RAM] (
        [MaLK] nvarchar(20) NOT NULL,
        [LoaiRAM] nvarchar(10) NOT NULL,
        [DungLuongGB] int NOT NULL,
        [SoThanh] int NOT NULL,
        [BusMHz] int NOT NULL,
        CONSTRAINT [PK_RAM] PRIMARY KEY ([MaLK]),
        CONSTRAINT [FK_RAM_LinhKien_MaLK] FOREIGN KEY ([MaLK]) REFERENCES [LinhKien] ([MaLK]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [TanNhiet] (
        [MaLK] nvarchar(20) NOT NULL,
        [Loai] nvarchar(10) NOT NULL,
        [ChieuCaoMM] int NOT NULL,
        [TDPToiDa] int NOT NULL,
        CONSTRAINT [PK_TanNhiet] PRIMARY KEY ([MaLK]),
        CONSTRAINT [FK_TanNhiet_LinhKien_MaLK] FOREIGN KEY ([MaLK]) REFERENCES [LinhKien] ([MaLK]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [VGA] (
        [MaLK] nvarchar(20) NOT NULL,
        [VRAMGB] int NOT NULL,
        [ChieuDaiMM] int NOT NULL,
        [TDP] int NOT NULL,
        [SoDauNguonPhu] int NOT NULL,
        [DiemHieuNang] int NOT NULL,
        CONSTRAINT [PK_VGA] PRIMARY KEY ([MaLK]),
        CONSTRAINT [FK_VGA_LinhKien_MaLK] FOREIGN KEY ([MaLK]) REFERENCES [LinhKien] ([MaLK]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE TABLE [TanNhiet_Socket] (
        [MaLK] nvarchar(20) NOT NULL,
        [MaSocket] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_TanNhiet_Socket] PRIMARY KEY ([MaLK], [MaSocket]),
        CONSTRAINT [FK_TanNhiet_Socket_Socket_MaSocket] FOREIGN KEY ([MaSocket]) REFERENCES [Socket] ([MaSocket]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TanNhiet_Socket_TanNhiet_MaLK] FOREIGN KEY ([MaLK]) REFERENCES [TanNhiet] ([MaLK]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BaoGia_MaHoSo] ON [BaoGia] ([MaHoSo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BaoGia_MaKH] ON [BaoGia] ([MaKH]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BaoGia_MaND] ON [BaoGia] ([MaND]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BaoGia_NgayBaoGia] ON [BaoGia] ([NgayBaoGia]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BaoGia_SoBaoGia] ON [BaoGia] ([SoBaoGia]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ChiTietBaoGia_MaLK] ON [ChiTietBaoGia] ([MaLK]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CPU_DiemHieuNang] ON [CPU] ([DiemHieuNang]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CPU_MaSocket] ON [CPU] ([MaSocket]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Hang_TenHang] ON [Hang] ([TenHang]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_KhachHang_SoDienThoai] ON [KhachHang] ([SoDienThoai]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LanNhapFile_MaND] ON [LanNhapFile] ([MaND]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LanNhapFile_MaNPP] ON [LanNhapFile] ([MaNPP]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LichSuGia_MaLan] ON [LichSuGia] ([MaLan]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LichSuGia_MaLK_NgayThayDoi] ON [LichSuGia] ([MaLK], [NgayThayDoi]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LichSuGia_MaND] ON [LichSuGia] ([MaND]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LinhKien_MaHang] ON [LinhKien] ([MaHang]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LinhKien_MaNhom_DaAn] ON [LinhKien] ([MaNhom], [DaAn]) INCLUDE ([GiaBan], [TenLK]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_LinhKien_PartNumber] ON [LinhKien] ([PartNumber]) WHERE [PartNumber] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LinhKien_TenLK] ON [LinhKien] ([TenLK]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Mainboard_MaSocket] ON [Mainboard] ([MaSocket]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_NguoiDung_TenDangNhap] ON [NguoiDung] ([TenDangNhap]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PhanBoNganSach_MaNhom] ON [PhanBoNganSach] ([MaNhom]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TanNhiet_Socket_MaSocket] ON [TanNhiet_Socket] ([MaSocket]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VGA_DiemHieuNang] ON [VGA] ([DiemHieuNang]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208072922_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208072922_InitialCreate', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208080830_ChoPhepSocketTrong'
)
BEGIN
    DECLARE @var0 sysname;
    SELECT @var0 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Mainboard]') AND [c].[name] = N'MaSocket');
    IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [Mainboard] DROP CONSTRAINT [' + @var0 + '];');
    ALTER TABLE [Mainboard] ALTER COLUMN [MaSocket] nvarchar(20) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208080830_ChoPhepSocketTrong'
)
BEGIN
    DECLARE @var1 sysname;
    SELECT @var1 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CPU]') AND [c].[name] = N'MaSocket');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [CPU] DROP CONSTRAINT [' + @var1 + '];');
    ALTER TABLE [CPU] ALTER COLUMN [MaSocket] nvarchar(20) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208080830_ChoPhepSocketTrong'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208080830_ChoPhepSocketTrong', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208161352_ThemBaoHanhDen'
)
BEGIN
    ALTER TABLE [BaoGia] ADD [BaoHanhDen] date NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208161352_ThemBaoHanhDen'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208161352_ThemBaoHanhDen', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222170316_DungChungNhieuMay'
)
BEGIN
    ALTER TABLE [LinhKien] ADD [PhienBan] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222170316_DungChungNhieuMay'
)
BEGIN
    ALTER TABLE [BaoGia] ADD [PhienBan] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222170316_DungChungNhieuMay'
)
BEGIN
    CREATE TABLE [AnhLuuTru] (
        [TenFile] nvarchar(260) NOT NULL,
        [NoiDung] varbinary(max) NOT NULL,
        CONSTRAINT [PK_AnhLuuTru] PRIMARY KEY ([TenFile])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222170316_DungChungNhieuMay'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261222170316_DungChungNhieuMay', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223041256_MotChuCuaHang'
)
BEGIN
    ALTER TABLE [NguoiDung] ADD [YeuCauMatKhauLuc] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223041256_MotChuCuaHang'
)
BEGIN
    UPDATE [NguoiDung] SET [VaiTro] = N'QuanLy' WHERE [VaiTro] = N'ChuCuaHang';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223041256_MotChuCuaHang'
)
BEGIN
    UPDATE [NguoiDung] SET [HoTen] = N'Quản lý' WHERE [TenDangNhap] = N'admin' AND [HoTen] = N'Chủ cửa hàng';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223041256_MotChuCuaHang'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_NguoiDung_MotChuCuaHang] ON [NguoiDung] ([VaiTro]) WHERE [VaiTro] = N''ChuCuaHang''');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223041256_MotChuCuaHang'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223041256_MotChuCuaHang', N'8.0.11');
END;
GO

COMMIT;
GO

