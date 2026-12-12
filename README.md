# OrderScheduler-DSA

Đồ án cuối khóa môn **Cấu trúc dữ liệu và Giải thuật** (UEH, C# `.NET 10`) — **Lập lịch đóng gói đơn hàng kho Thương mại điện tử** trên một bàn đóng gói duy nhất, không ngắt việc giữa chừng, đơn vị thời gian tính theo phút (`int`).

## Mốc thời gian quan trọng
- **Hạn nộp cứng LMS / Turnitin:** **23:59 Thứ Ba 15/12/2026** (nộp báo cáo `NhomX.docx` và mã nguồn `NhomX.zip <= 50MB`).
- **Bảo vệ trực tuyến:** **Thứ Sáu 18/12/2026**.

---

## Cấu trúc thư mục
```text
OrderScheduler-DSA/
├── OrderScheduler.sln
├── README.md
├── data/                       # 11 bộ dữ liệu CSV 7 cột (chuẩn, ca biên, Flash Sale, 1.000 đơn)
├── src/
│   ├── OrderScheduler.Core/    # Thư viện lõi: Models, MinHeap<T> tự cài, Comparers, Schedulers, Benchmark, CsvOrderLoader, OrderDataGenerator
│   └── OrderScheduler.App/     # Ứng dụng Console (menu tiếng Việt + cờ CLI cho demo bảo vệ & benchmark)
└── tests/
    └── OrderScheduler.Tests/   # Bộ kiểm thử xUnit (MinHeap, đúng đắn, ca biên, vét cạn SJF/EDF, BenchmarkRunner, 11 file CSV)
```

---

## Yêu cầu môi trường & lệnh build / test
- Đã cài **.NET 10 SDK** (`net10.0`). Kiểm tra bằng `dotnet --version`.

```bash
# 1. Build toàn bộ solution ở chế độ Release
dotnet build OrderScheduler.sln -c Release

# 2. Chạy toàn bộ bộ kiểm thử tự động xUnit
dotnet test OrderScheduler.sln -c Release --verbosity normal
```

---

## Hướng dẫn chạy demo bảo vệ 3 phút (CLI)
Ứng dụng hỗ trợ **menu tương tác tiếng Việt** (khi chạy không tham số) và các **cờ CLI chạy thẳng** để tránh gõ nhầm khi bảo vệ:

```bash
# 1. Demo chuẩn trên bộ 6 đơn kho mẫu (so sánh FIFO, Priority, SJF, EDF)
dotnet run --project src/OrderScheduler.App -c Release -- --demo-standard

# 2. Demo các ca biên: nhảy đồng hồ khi bàn rảnh, đơn đến giữa chừng, và luật phá hòa
dotnet run --project src/OrderScheduler.App -c Release -- --demo-edge

# 3. So sánh 4 chiến lược + kiểm chứng Heap vs LinearScan trên file CSV bất kỳ
dotnet run --project src/OrderScheduler.App -c Release -- --compare data/01_standard_4_orders.csv
dotnet run --project src/OrderScheduler.App -c Release -- --compare data/11_flash_sale_20_orders.csv

# 4. Xem các cờ CLI hoặc mở menu tương tác tiếng Việt
dotnet run --project src/OrderScheduler.App -c Release -- --help
dotnet run --project src/OrderScheduler.App -c Release
```

Bốn chiến lược dùng chung hai cách cài đặt qua `IScheduler`. Heap dùng `MinHeap<Order>` tự cài, LinearScan quét danh sách đơn sẵn sàng. Cả hai nhảy đồng hồ tới đơn kế tiếp khi bàn rảnh, xử lý trọn từng đơn và phá hòa theo thời điểm đến rồi mã đơn (thứ tự ordinal).

Menu gồm 1 demo bộ 02, 2 đối chiếu bộ 01 tính tay, 3 ca biên 07/10, 4 so sánh CSV, 5 liệt kê CSV, 6 benchmark và 0 thoát. Demo bộ 02 và mục 2 dùng vét cạn để đối chiếu thời gian chờ trung bình của SJF và độ trễ lớn nhất của EDF khi lô có tối đa 8 đơn, tất cả đến ở phút 0.

---

## Đo hiệu năng thực nghiệm (Release Benchmark)
Chạy ở chế độ **Release** (dùng `Stopwatch`, có lượt warm-up trước khi đo, không in Console trong vòng đo) để xuất 3 file CSV chuẩn UTF-8 (không BOM) vào `docs/ket-qua-do/`:

```bash
dotnet run -c Release --project src/OrderScheduler.App -- --benchmark docs/ket-qua-do
```

Ba file CSV đầu ra gồm:
1. `benchmark_scaling.csv` — Thời gian chạy Priority bằng Heap và LinearScan (`AvgMs`, `MedianMs`, `GrowthVsPrev`) từ $n = 100$ tới $100.000$ (`LinearScan` tự dừng/bỏ qua có ghi `Skipped_O_n2` ở cỡ lớn, đối chiếu khớp 100% với `HeapScheduler`).
2. `benchmark_scenarios.csv` — So sánh 5 kịch bản dữ liệu tại $n = 5.000$ (`Random`, `SamePriority`, `PreSorted`, `ReverseSorted`, `FlashSalePeak`). Mỗi kịch bản có bốn hàng cho Priority bằng Heap và LinearScan, EDF bằng Heap và FIFO bằng Heap. `MatchesHeap` dùng lịch Heap của cùng chiến lược.
3. `benchmark_quality_static.csv` — So sánh chất lượng lịch (4 chiến lược `FIFO`, `Priority`, `SJF`, `EDF` bằng Heap) trên bộ `01`, `02` và lô tĩnh $n = 1.000$.

---

## Danh sách 11 bộ dữ liệu mẫu trong `data/`
1. `01_standard_4_orders.csv` — Bộ 4 đơn A, B, C, D tính tay chuẩn hóa.
2. `02_warehouse_6_orders.csv` — Bộ 6 đơn kho TMĐT đầu ca phân hóa giữa bốn chiến lược.
3. `03_empty.csv` — File CSV chỉ có header (0 đơn).
4. `04_single_order.csv` — Trường hợp chỉ có 1 đơn hàng đến ở phút 5.
5. `05_same_priority.csv` — Tất cả đơn có cùng `Priority = 3`.
6. `06_same_arrival_burst.csv` — Nhiều đơn đổ về đồng thời trong 2 đợt.
7. `07_idle_gap_clock_jump.csv` — Có khoảng trống buộc đồng hồ nhảy và đơn đến trong lúc đang đóng gói.
8. `08_all_late_overload.csv` — Tất cả đơn đều quá tải (trễ hạn).
9. `10_tie_breaker_check.csv` — Trùng tiêu chí chính để kiểm chứng luật phá hòa `ArrivalTime -> OrderId`.
10. `11_flash_sale_20_orders.csv` — 20 đơn giả lập 2 đợt cao điểm Flash Sale (seed `2026`).
11. `12_large_1000_orders.csv` — 1.000 đơn ngẫu nhiên sinh bằng seed cố định `20261215`.

---

## Lưu ý quan trọng trước khi nén ZIP nộp LMS (`<= 50MB`)
Trước khi nén thư mục thành `NhomX.zip` để nộp lên LMS, **bắt buộc phải xóa** các thư mục build tạm và lịch sử git để tránh vượt giới hạn `50MB`:
- Xóa toàn bộ thư mục `bin/` và `obj/` trong `src/OrderScheduler.Core/`, `src/OrderScheduler.App/`, `tests/OrderScheduler.Tests/` (hoặc chạy `dotnet clean` rồi xóa tay `bin/`, `obj/`).
- Xóa thư mục ẩn `.git/` trong bản sao dùng để đóng gói ZIP (giữ nguyên repo làm việc gốc).
- Kiểm tra dung lượng file `NhomX.zip` chắc chắn **<= 50MB** và giải nén thử sang thư mục khác để chạy `dotnet test` trước khi nộp.
