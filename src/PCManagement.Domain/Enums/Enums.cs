namespace PCManagement.Domain.Enums;

/// <summary>Ba mức cấu hình đề xuất (+ ghép tay).</summary>
public enum MucCauHinh { ToiThieu = 1, KhuyenNghi = 2, CaoCap = 3, ThuCong = 4 }

/// <summary>Kết quả kiểm tra tương thích: xanh / vàng / đỏ.</summary>
public enum MucDoLoi { Hop = 0, CanhBao = 1, Loi = 2 }

public enum TrangThaiBaoGia { Nhap = 0, DaGui = 1, DaChot = 2, Huy = 3 }

/// <summary>Chủ cửa hàng là quyền cao nhất và chỉ có một người. Quản lý dùng được mọi màn hình, thêm được Nhân viên nhưng không sửa hay khóa tài khoản.</summary>
public enum VaiTro { NhanVien = 0, ChuCuaHang = 1, QuanLy = 2 }

public enum LoaiRAM { DDR4 = 4, DDR5 = 5 }

/// <summary>Giá trị số càng lớn thì bo mạch/case càng lớn (dùng so sánh ở quy tắc R6).</summary>
public enum FormFactor { ITX = 1, mATX = 2, ATX = 3, EATX = 4 }

public enum GiaoTiepOCung { M2 = 1, SATA = 2 }

public enum LoaiOCung { SSD = 1, HDD = 2 }

public enum LoaiTanNhiet { Khi = 1, Nuoc = 2 }

public enum LoaiGia { Ban = 1, Nhap = 2 }

public enum NguonThayDoiGia { Tay = 1, File = 2 }
