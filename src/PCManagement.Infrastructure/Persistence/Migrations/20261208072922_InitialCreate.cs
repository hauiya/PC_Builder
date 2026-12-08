using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CaiDat",
                columns: table => new
                {
                    Khoa = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    GiaTri = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaiDat", x => x.Khoa);
                });

            migrationBuilder.CreateTable(
                name: "ChipsetDoiCPU",
                columns: table => new
                {
                    Chipset = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DoiCPU = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CanCapNhatBIOS = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChipsetDoiCPU", x => new { x.Chipset, x.DoiCPU });
                });

            migrationBuilder.CreateTable(
                name: "Hang",
                columns: table => new
                {
                    MaHang = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenHang = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hang", x => x.MaHang);
                });

            migrationBuilder.CreateTable(
                name: "HoSoNhuCau",
                columns: table => new
                {
                    MaHoSo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenHoSo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CanVGARoi = table.Column<bool>(type: "bit", nullable: false),
                    RAMToiThieuGB = table.Column<int>(type: "int", nullable: false),
                    SSDToiThieuGB = table.Column<int>(type: "int", nullable: false),
                    DiemCPUToiThieu = table.Column<int>(type: "int", nullable: false),
                    DiemVGAToiThieu = table.Column<int>(type: "int", nullable: false),
                    DangDung = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HoSoNhuCau", x => x.MaHoSo);
                });

            migrationBuilder.CreateTable(
                name: "KhachHang",
                columns: table => new
                {
                    MaKH = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SoDienThoai = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: true),
                    Email = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    DiaChi = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhachHang", x => x.MaKH);
                });

            migrationBuilder.CreateTable(
                name: "NguoiDung",
                columns: table => new
                {
                    MaND = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenDangNhap = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MatKhauHash = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    Salt = table.Column<string>(type: "char(32)", unicode: false, fixedLength: true, maxLength: 32, nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    VaiTro = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDung", x => x.MaND);
                });

            migrationBuilder.CreateTable(
                name: "NhaPhanPhoi",
                columns: table => new
                {
                    MaNPP = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenNPP = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MauAnhXaCot = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhaPhanPhoi", x => x.MaNPP);
                });

            migrationBuilder.CreateTable(
                name: "NhomLinhKien",
                columns: table => new
                {
                    MaNhom = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenNhom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CoKiemTraTuongThich = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ThuTu = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhomLinhKien", x => x.MaNhom);
                });

            migrationBuilder.CreateTable(
                name: "PhanMem",
                columns: table => new
                {
                    MaPM = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenPM = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CanVGARoi = table.Column<bool>(type: "bit", nullable: false),
                    RAMToiThieuGB = table.Column<int>(type: "int", nullable: false),
                    DiemCPUToiThieu = table.Column<int>(type: "int", nullable: false),
                    DiemVGAToiThieu = table.Column<int>(type: "int", nullable: false),
                    VRAMToiThieuGB = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhanMem", x => x.MaPM);
                });

            migrationBuilder.CreateTable(
                name: "Socket",
                columns: table => new
                {
                    MaSocket = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenSocket = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Socket", x => x.MaSocket);
                });

            migrationBuilder.CreateTable(
                name: "BaoGia",
                columns: table => new
                {
                    MaBG = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SoBaoGia = table.Column<string>(type: "char(15)", unicode: false, fixedLength: true, maxLength: 15, nullable: false),
                    MaKH = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaND = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaHoSo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    MucCauHinh = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    NgayBaoGia = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    HieuLucDen = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChietKhau = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    ThueVAT = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    TongTien = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaoGia", x => x.MaBG);
                    table.ForeignKey(
                        name: "FK_BaoGia_HoSoNhuCau_MaHoSo",
                        column: x => x.MaHoSo,
                        principalTable: "HoSoNhuCau",
                        principalColumn: "MaHoSo");
                    table.ForeignKey(
                        name: "FK_BaoGia_KhachHang_MaKH",
                        column: x => x.MaKH,
                        principalTable: "KhachHang",
                        principalColumn: "MaKH",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BaoGia_NguoiDung_MaND",
                        column: x => x.MaND,
                        principalTable: "NguoiDung",
                        principalColumn: "MaND",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LanNhapFile",
                columns: table => new
                {
                    MaLan = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaNPP = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaND = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenFile = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ThoiGian = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    SoDongMoi = table.Column<int>(type: "int", nullable: false),
                    SoDongDoiGia = table.Column<int>(type: "int", nullable: false),
                    SoDongLoi = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LanNhapFile", x => x.MaLan);
                    table.ForeignKey(
                        name: "FK_LanNhapFile_NguoiDung_MaND",
                        column: x => x.MaND,
                        principalTable: "NguoiDung",
                        principalColumn: "MaND",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LanNhapFile_NhaPhanPhoi_MaNPP",
                        column: x => x.MaNPP,
                        principalTable: "NhaPhanPhoi",
                        principalColumn: "MaNPP",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LinhKien",
                columns: table => new
                {
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaNhom = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaHang = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PartNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TenLK = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Anh = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    GiaBan = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    GiaNhap = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    BaoHanhThang = table.Column<int>(type: "int", nullable: false, defaultValue: 36),
                    SoLuongTon = table.Column<int>(type: "int", nullable: false),
                    ThongSoKhac = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DaAn = table.Column<bool>(type: "bit", nullable: false),
                    NgayCapNhatGia = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LinhKien", x => x.MaLK);
                    table.CheckConstraint("CK_LinhKien_GiaBan", "[GiaBan] >= 0");
                    table.CheckConstraint("CK_LinhKien_GiaNhap", "[GiaNhap] >= 0");
                    table.ForeignKey(
                        name: "FK_LinhKien_Hang_MaHang",
                        column: x => x.MaHang,
                        principalTable: "Hang",
                        principalColumn: "MaHang",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LinhKien_NhomLinhKien_MaNhom",
                        column: x => x.MaNhom,
                        principalTable: "NhomLinhKien",
                        principalColumn: "MaNhom",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PhanBoNganSach",
                columns: table => new
                {
                    MaHoSo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaNhom = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TyLe = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MucDoUuTien = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhanBoNganSach", x => new { x.MaHoSo, x.MaNhom });
                    table.CheckConstraint("CK_PhanBo_TyLe", "[TyLe] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_PhanBoNganSach_HoSoNhuCau_MaHoSo",
                        column: x => x.MaHoSo,
                        principalTable: "HoSoNhuCau",
                        principalColumn: "MaHoSo",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PhanBoNganSach_NhomLinhKien_MaNhom",
                        column: x => x.MaNhom,
                        principalTable: "NhomLinhKien",
                        principalColumn: "MaNhom",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CaseMayTinh",
                columns: table => new
                {
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FormFactorToiDa = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    VGAToiDaMM = table.Column<int>(type: "int", nullable: false),
                    TanNhietToiDaMM = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseMayTinh", x => x.MaLK);
                    table.ForeignKey(
                        name: "FK_CaseMayTinh_LinhKien_MaLK",
                        column: x => x.MaLK,
                        principalTable: "LinhKien",
                        principalColumn: "MaLK",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChiTietBaoGia",
                columns: table => new
                {
                    MaBG = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenLKLuuLai = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DonGia = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    SoLuong = table.Column<int>(type: "int", nullable: false),
                    BaoHanhThang = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietBaoGia", x => new { x.MaBG, x.MaLK });
                    table.CheckConstraint("CK_CTBG_SoLuong", "[SoLuong] > 0");
                    table.ForeignKey(
                        name: "FK_ChiTietBaoGia_BaoGia_MaBG",
                        column: x => x.MaBG,
                        principalTable: "BaoGia",
                        principalColumn: "MaBG",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ChiTietBaoGia_LinhKien_MaLK",
                        column: x => x.MaLK,
                        principalTable: "LinhKien",
                        principalColumn: "MaLK",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CPU",
                columns: table => new
                {
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaSocket = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DoiCPU = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SoNhan = table.Column<int>(type: "int", nullable: false),
                    SoLuongXuLy = table.Column<int>(type: "int", nullable: false),
                    TDP = table.Column<int>(type: "int", nullable: false),
                    CoIGPU = table.Column<bool>(type: "bit", nullable: false),
                    KemTanNhiet = table.Column<bool>(type: "bit", nullable: false),
                    LoaiRAMHoTro = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DiemHieuNang = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CPU", x => x.MaLK);
                    table.ForeignKey(
                        name: "FK_CPU_LinhKien_MaLK",
                        column: x => x.MaLK,
                        principalTable: "LinhKien",
                        principalColumn: "MaLK",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CPU_Socket_MaSocket",
                        column: x => x.MaSocket,
                        principalTable: "Socket",
                        principalColumn: "MaSocket",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LichSuGia",
                columns: table => new
                {
                    MaLS = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GiaCu = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    GiaMoi = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    LoaiGia = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    NgayThayDoi = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    Nguon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaLan = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    MaND = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichSuGia", x => x.MaLS);
                    table.ForeignKey(
                        name: "FK_LichSuGia_LanNhapFile_MaLan",
                        column: x => x.MaLan,
                        principalTable: "LanNhapFile",
                        principalColumn: "MaLan");
                    table.ForeignKey(
                        name: "FK_LichSuGia_LinhKien_MaLK",
                        column: x => x.MaLK,
                        principalTable: "LinhKien",
                        principalColumn: "MaLK",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LichSuGia_NguoiDung_MaND",
                        column: x => x.MaND,
                        principalTable: "NguoiDung",
                        principalColumn: "MaND",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Mainboard",
                columns: table => new
                {
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaSocket = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Chipset = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FormFactor = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LoaiRAM = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SoKheRAM = table.Column<int>(type: "int", nullable: false),
                    RAMToiDaGB = table.Column<int>(type: "int", nullable: false),
                    SoKheM2 = table.Column<int>(type: "int", nullable: false),
                    SoCongSATA = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mainboard", x => x.MaLK);
                    table.ForeignKey(
                        name: "FK_Mainboard_LinhKien_MaLK",
                        column: x => x.MaLK,
                        principalTable: "LinhKien",
                        principalColumn: "MaLK",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Mainboard_Socket_MaSocket",
                        column: x => x.MaSocket,
                        principalTable: "Socket",
                        principalColumn: "MaSocket",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OCung",
                columns: table => new
                {
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GiaoTiep = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LoaiOCung = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    DungLuongGB = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OCung", x => x.MaLK);
                    table.ForeignKey(
                        name: "FK_OCung_LinhKien_MaLK",
                        column: x => x.MaLK,
                        principalTable: "LinhKien",
                        principalColumn: "MaLK",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PSU",
                columns: table => new
                {
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CongSuatW = table.Column<int>(type: "int", nullable: false),
                    SoDauPCIe = table.Column<int>(type: "int", nullable: false),
                    ChuanHieuSuat = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PSU", x => x.MaLK);
                    table.ForeignKey(
                        name: "FK_PSU_LinhKien_MaLK",
                        column: x => x.MaLK,
                        principalTable: "LinhKien",
                        principalColumn: "MaLK",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RAM",
                columns: table => new
                {
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LoaiRAM = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    DungLuongGB = table.Column<int>(type: "int", nullable: false),
                    SoThanh = table.Column<int>(type: "int", nullable: false),
                    BusMHz = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RAM", x => x.MaLK);
                    table.ForeignKey(
                        name: "FK_RAM_LinhKien_MaLK",
                        column: x => x.MaLK,
                        principalTable: "LinhKien",
                        principalColumn: "MaLK",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TanNhiet",
                columns: table => new
                {
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Loai = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ChieuCaoMM = table.Column<int>(type: "int", nullable: false),
                    TDPToiDa = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TanNhiet", x => x.MaLK);
                    table.ForeignKey(
                        name: "FK_TanNhiet_LinhKien_MaLK",
                        column: x => x.MaLK,
                        principalTable: "LinhKien",
                        principalColumn: "MaLK",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VGA",
                columns: table => new
                {
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VRAMGB = table.Column<int>(type: "int", nullable: false),
                    ChieuDaiMM = table.Column<int>(type: "int", nullable: false),
                    TDP = table.Column<int>(type: "int", nullable: false),
                    SoDauNguonPhu = table.Column<int>(type: "int", nullable: false),
                    DiemHieuNang = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VGA", x => x.MaLK);
                    table.ForeignKey(
                        name: "FK_VGA_LinhKien_MaLK",
                        column: x => x.MaLK,
                        principalTable: "LinhKien",
                        principalColumn: "MaLK",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TanNhiet_Socket",
                columns: table => new
                {
                    MaLK = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaSocket = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TanNhiet_Socket", x => new { x.MaLK, x.MaSocket });
                    table.ForeignKey(
                        name: "FK_TanNhiet_Socket_Socket_MaSocket",
                        column: x => x.MaSocket,
                        principalTable: "Socket",
                        principalColumn: "MaSocket",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TanNhiet_Socket_TanNhiet_MaLK",
                        column: x => x.MaLK,
                        principalTable: "TanNhiet",
                        principalColumn: "MaLK",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BaoGia_MaHoSo",
                table: "BaoGia",
                column: "MaHoSo");

            migrationBuilder.CreateIndex(
                name: "IX_BaoGia_MaKH",
                table: "BaoGia",
                column: "MaKH");

            migrationBuilder.CreateIndex(
                name: "IX_BaoGia_MaND",
                table: "BaoGia",
                column: "MaND");

            migrationBuilder.CreateIndex(
                name: "IX_BaoGia_NgayBaoGia",
                table: "BaoGia",
                column: "NgayBaoGia");

            migrationBuilder.CreateIndex(
                name: "IX_BaoGia_SoBaoGia",
                table: "BaoGia",
                column: "SoBaoGia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietBaoGia_MaLK",
                table: "ChiTietBaoGia",
                column: "MaLK");

            migrationBuilder.CreateIndex(
                name: "IX_CPU_DiemHieuNang",
                table: "CPU",
                column: "DiemHieuNang");

            migrationBuilder.CreateIndex(
                name: "IX_CPU_MaSocket",
                table: "CPU",
                column: "MaSocket");

            migrationBuilder.CreateIndex(
                name: "IX_Hang_TenHang",
                table: "Hang",
                column: "TenHang",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KhachHang_SoDienThoai",
                table: "KhachHang",
                column: "SoDienThoai");

            migrationBuilder.CreateIndex(
                name: "IX_LanNhapFile_MaND",
                table: "LanNhapFile",
                column: "MaND");

            migrationBuilder.CreateIndex(
                name: "IX_LanNhapFile_MaNPP",
                table: "LanNhapFile",
                column: "MaNPP");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuGia_MaLan",
                table: "LichSuGia",
                column: "MaLan");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuGia_MaLK_NgayThayDoi",
                table: "LichSuGia",
                columns: new[] { "MaLK", "NgayThayDoi" });

            migrationBuilder.CreateIndex(
                name: "IX_LichSuGia_MaND",
                table: "LichSuGia",
                column: "MaND");

            migrationBuilder.CreateIndex(
                name: "IX_LinhKien_MaHang",
                table: "LinhKien",
                column: "MaHang");

            migrationBuilder.CreateIndex(
                name: "IX_LinhKien_MaNhom_DaAn",
                table: "LinhKien",
                columns: new[] { "MaNhom", "DaAn" })
                .Annotation("SqlServer:Include", new[] { "GiaBan", "TenLK" });

            migrationBuilder.CreateIndex(
                name: "IX_LinhKien_PartNumber",
                table: "LinhKien",
                column: "PartNumber",
                unique: true,
                filter: "[PartNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LinhKien_TenLK",
                table: "LinhKien",
                column: "TenLK");

            migrationBuilder.CreateIndex(
                name: "IX_Mainboard_MaSocket",
                table: "Mainboard",
                column: "MaSocket");

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_TenDangNhap",
                table: "NguoiDung",
                column: "TenDangNhap",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhanBoNganSach_MaNhom",
                table: "PhanBoNganSach",
                column: "MaNhom");

            migrationBuilder.CreateIndex(
                name: "IX_TanNhiet_Socket_MaSocket",
                table: "TanNhiet_Socket",
                column: "MaSocket");

            migrationBuilder.CreateIndex(
                name: "IX_VGA_DiemHieuNang",
                table: "VGA",
                column: "DiemHieuNang");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CaiDat");

            migrationBuilder.DropTable(
                name: "CaseMayTinh");

            migrationBuilder.DropTable(
                name: "ChipsetDoiCPU");

            migrationBuilder.DropTable(
                name: "ChiTietBaoGia");

            migrationBuilder.DropTable(
                name: "CPU");

            migrationBuilder.DropTable(
                name: "LichSuGia");

            migrationBuilder.DropTable(
                name: "Mainboard");

            migrationBuilder.DropTable(
                name: "OCung");

            migrationBuilder.DropTable(
                name: "PhanBoNganSach");

            migrationBuilder.DropTable(
                name: "PhanMem");

            migrationBuilder.DropTable(
                name: "PSU");

            migrationBuilder.DropTable(
                name: "RAM");

            migrationBuilder.DropTable(
                name: "TanNhiet_Socket");

            migrationBuilder.DropTable(
                name: "VGA");

            migrationBuilder.DropTable(
                name: "BaoGia");

            migrationBuilder.DropTable(
                name: "LanNhapFile");

            migrationBuilder.DropTable(
                name: "Socket");

            migrationBuilder.DropTable(
                name: "TanNhiet");

            migrationBuilder.DropTable(
                name: "HoSoNhuCau");

            migrationBuilder.DropTable(
                name: "KhachHang");

            migrationBuilder.DropTable(
                name: "NguoiDung");

            migrationBuilder.DropTable(
                name: "NhaPhanPhoi");

            migrationBuilder.DropTable(
                name: "LinhKien");

            migrationBuilder.DropTable(
                name: "Hang");

            migrationBuilder.DropTable(
                name: "NhomLinhKien");
        }
    }
}
