# Thuật toán đề xuất cấu hình (V3)

Mã nguồn: `src/PCManagement.Application/Recommendation/Services/BoChonLinhKien.cs`. Test: `tests/PCManagement.Tests/Recommendation/BoChonLinhKienTests.cs`.

## 1. Bài toán

Cho kho linh kiện còn hàng, ngân sách và hồ sơ nhu cầu (điểm CPU / VGA, RAM, SSD tối thiểu, tỷ lệ phân bổ ngân sách). Tìm:

1. Bộ **rẻ nhất** đạt yêu cầu, để biết ngân sách có đủ không và còn thiếu bao nhiêu.
2. Bộ **điểm cao nhất** trong ngân sách (phương án Khuyến nghị), rồi thêm một bộ với ngân sách cao hơn 20–30% (Nâng cấp).

Bộ hợp lệ là bộ không vướng quy tắc R1–R8. R9 (cân bằng CPU / VGA) chỉ trừ điểm.

Điểm = điểm CPU × tỷ trọng CPU + điểm VGA × tỷ trọng VGA, bị nghẽn cổ chai thì trừ 10%. Điểm chỉ phụ thuộc cặp CPU + VGA, nên bộ mạnh nhất trong ngân sách chính là cặp điểm cao nhất mà *phiên bản rẻ nhất* của nó còn nằm trong ngân sách.

## 2. Cách cũ sai ở đâu

Với mỗi cặp CPU + VGA, bản 2.7 chọn lần lượt mainboard → RAM → SSD → tản → case → nguồn, mỗi bước lấy món rẻ nhất hợp với những gì đã chọn (chọn tham).

| Tình huống | Bản 2.7 | Đúng ra |
|---|---|---|
| Mainboard rẻ nhất là DDR4, kho chỉ còn RAM DDR5 | Báo kho không đủ linh kiện | Chọn mainboard DDR5 |
| Mainboard rẻ hơn 300 nghìn nhưng RAM đi kèm đắt hơn 1 triệu | Lấy mainboard rẻ | Tính tổng cả bộ |
| Tản rẻ nhất quá cao nên phải mua case đắt | Lấy tản rẻ | Lấy tản thấp với case nhỏ |
| Kho trên 30 CPU hoặc VGA | Chỉ xét 25 món mạnh nhất và 5 món rẻ nhất | Xét hết |

## 3. Cách mới

Các quy tắc chỉ ràng buộc một số nhóm với nhau:

| Quy tắc | Liên quan tới |
|---|---|
| R1 socket, R2 chipset | CPU, mainboard |
| R3 loại RAM, R4 khe RAM | RAM, mainboard, CPU |
| R8 khe M.2, cổng SATA | SSD, mainboard |
| R7 tản nhiệt | Tản, CPU |
| R6 kích thước | Case với mainboard, VGA, tản |
| R5 công suất | Nguồn, CPU, VGA |

Khi đã cố định cặp CPU + VGA, phần còn lại tách thành ba mảnh:

- **Nền** = mainboard + RAM + SSD. Chỉ phụ thuộc CPU.
- **Vỏ** = case + tản nhiệt. Phụ thuộc CPU và chiều dài VGA.
- **Nguồn**. Phụ thuộc tổng công suất và số đầu nguồn phụ.

Nền và vỏ chỉ gặp nhau ở một điểm là kích thước mainboard (ITX, mATX, ATX, E-ATX). Vì vậy:

```text
giá nhỏ nhất(cpu, vga) = cpu + vga + min [ nền(cpu, k) + vỏ(cpu, vga, k) ] + nguồn(cpu, vga)
                                      k ∈ 4 kích thước
```

Công thức này cho đúng giá trị nhỏ nhất, vì mỗi ràng buộc nằm trọn trong một mảnh hoặc nằm ở biến `k`.

### Tính một lần, dùng lại nhiều lần

| Bảng nhớ | Khóa |
|---|---|
| Nền và danh sách vỏ | Loại CPU: socket, đời, RAM hỗ trợ, TDP, có kèm tản không |
| RAM rẻ nhất | RAM CPU hỗ trợ, loại RAM, số khe, dung lượng tối đa của mainboard |
| SSD rẻ nhất | Số khe M.2, số cổng SATA |
| Nền + vỏ | Loại CPU, chiều dài VGA |
| Nguồn rẻ nhất | Công suất cần, số đầu nguồn phụ |

RAM xét theo bộ (một hoặc hai kit) và so tổng tiền, không so giá một thanh.

### Bỏ qua sớm

Khi tìm bộ mạnh nhất, CPU và VGA được duyệt từ mạnh xuống yếu. Điểm chưa trừ của một cặp đã thấp hơn điểm cặp đang giữ thì mọi VGA sau nó cũng thua, nên dừng vòng lặp trong.

### Dùng tiền dư

1. Nâng từng nhóm theo mức ưu tiên, không quá tỷ lệ phân bổ của nhóm.
2. Còn dư thì nâng tiếp mọi nhóm, mỗi lượt một nhóm dùng tối đa nửa số dư.
3. Không nâng thêm được theo cách đó nữa thì cho một nhóm dùng hết phần dư.

Mỗi lần nâng phải giữ được: tổng tiền trong ngân sách, tương thích, đạt yêu cầu tối thiểu, xuất được hình, không giảm điểm.

### Độ phức tạp

Gọi `n` là số món mỗi nhóm, `t` là số loại CPU khác nhau (thường dưới 40), `d` là số chiều dài VGA khác nhau.

| | Bản 2.7 | V3 |
|---|---|---|
| Dựng phần còn lại | O(số cặp × n × 9 quy tắc), phải chặn số cặp ở 900 | O(t × n) để tính các mảnh, O(t × d × n) để ghép vỏ |
| Xét các cặp | – | O(n²), mỗi cặp hai lần tra bảng |

## 4. Kết quả đo

Đo trên cùng một máy, bản Release, .NET 8, chỉ tính trong bộ nhớ (không gồm thời gian đọc CSDL). Kho được sinh ngẫu nhiên với hạt giống cố định.

**Đúng hay sai**, so với vét cạn mọi tổ hợp hợp lệ. 800 kho, mỗi nhóm 3 hoặc 4 món; 501 kho ghép được ít nhất một bộ:

| | V2.7 | V3 |
|---|---:|---:|
| Tìm đúng giá rẻ nhất | 341 (68,1%) | 501 (100%) |
| Đắt hơn mức rẻ nhất thật | 112 (22,4%) | 0 |
| Báo kho không đủ dù vẫn ghép được | 48 (9,6%) | 0 |

**Nhanh hay chậm**, trung bình một lần đề xuất đủ hai phương án:

| Số linh kiện | V2.7 | V3 |
|---:|---:|---:|
| 96 | 7,9 ms | 0,9 ms |
| 400 | 50,7 ms | 4,6 ms |
| 1.600 | 128 ms | 23,8 ms |
| 4.000 | không đo | 59,3 ms |

**Chất lượng đề xuất** trên 95 linh kiện có sẵn, 7 nhu cầu × 13 mức ngân sách từ 12 đến 100 triệu. 63 lần ngân sách đủ cho ít nhất một bộ:

| So với V2.7 | Điểm cao hơn | Bằng | Thấp hơn |
|---|---:|---:|---:|
| Khuyến nghị | 5 | 58 | 0 |
| Nâng cấp | 6 | 57 | 0 |

Mức dùng ngân sách trung bình của Khuyến nghị tăng từ 93,9% lên 94,8%. Cấu hình rẻ nhất cho nhu cầu Văn phòng giảm từ 11,10 xuống 10,19 triệu.

## 5. Lỗi của bản cũ đã sửa

| Lỗi | Hậu quả |
|---|---|
| Nâng CPU cho máy không có VGA mà không xét iGPU | Có thể đề xuất bộ máy không xuất được hình |
| Nâng VGA mà không xét VRAM tối thiểu | Chọn VGA mạnh hơn nhưng thiếu VRAM cho phần mềm khách dùng |
| Nhu cầu không cần VGA nhưng CPU không có iGPU thì chỉ ghép thử 3 VGA mạnh nhất | Bộ "rẻ nhất" bị đội giá |
| Dừng nâng cấp khi còn tiền dư | Bỏ phí ngân sách |
| Số kit RAM cố định theo bộ rẻ nhất | Không lên được hai kit khi còn nhiều tiền |

## 6. Nhập bảng giá và truy vấn

- **Chuẩn hóa chữ** (`ChuanHoa.Chu`): duyệt một lượt thay cho hai lần dùng biểu thức chính quy. Kết quả giống hệt cách cũ, có test đối chiếu trên 3.000 chuỗi ngẫu nhiên.
- **Nhận dạng nhóm**: cột Danh mục chỉ có vài giá trị lặp lại ở mọi dòng nên nhớ kết quả lần đầu.
- Xem trước 5.000 dòng với 2.000 linh kiện có sẵn: 236 ms còn 23 ms (file không có cột Hãng), 88 ms còn 23 ms (có cột Hãng).
- **Truy vấn**: linh kiện lưu theo kiểu mỗi nhóm một bảng thông số. Màn Danh mục chỉ cần cột chung nên đọc 3 bảng thay vì 11; nạp ứng viên của một nhóm chỉ nối bảng của nhóm đó, 2 bảng (tản nhiệt 3) thay vì 10.

## 7. Khi sửa quy tắc tương thích

Khóa của các bảng nhớ ở mục 3 phải gồm đủ mọi thông số mà quy tắc dùng tới. Ví dụ R3 sau này xét thêm bus RAM thì phải thêm bus vào khóa của bảng RAM. Quên thì test `ReNhat_VaDiemCaoNhatTrongNganSach_KhopVetCan_TrenNhieuKhoNgauNhien` sẽ báo, miễn là bộ sinh kho trong test có thông số mới đó.
