# OrderScheduler-DSA

**Lập lịch đóng gói đơn hàng thương mại điện tử bằng Binary Heap**

Dự án mô phỏng một bàn đóng gói. Mỗi đơn được xử lý liên tục đến khi hoàn thành, sau đó bàn mới chọn đơn tiếp theo. Thời gian trong lịch tính bằng phút. Chương trình so sánh hai phương án lập lịch trên cùng dữ liệu và cùng quy tắc chọn đơn. Một phương án dùng Binary Heap tự cài và phương án còn lại dùng danh sách tuyến tính.

## Chạy nhanh

Cài **.NET 10 SDK**, sau đó chạy các lệnh dưới đây từ thư mục gốc của repo.

```bash
dotnet build OrderScheduler.sln -c Release
dotnet test OrderScheduler.sln -c Release
dotnet run --project src/OrderScheduler.App -c Release
```

Ứng dụng dòng lệnh có menu để chạy hai ví dụ mẫu, so sánh bốn chiến lược, đọc tệp CSV và đo thời gian lập lịch. Hai ví dụ mẫu mặc định dùng chiến lược Priority, hiển thị lịch của Binary Heap và đối chiếu với lịch của danh sách tuyến tính. Khi đọc CSV, người dùng có thể chọn chiến lược và phương án lập lịch.

## Cấu trúc dự án

| Project | Vai trò |
|---|---|
| `OrderScheduler.Core` | Cài đặt Binary Heap, thuật toán lập lịch, chức năng đọc CSV và đo hiệu năng. |
| `OrderScheduler.App` | Cung cấp menu dòng lệnh, chạy ví dụ và đối chiếu kết quả. |
| `OrderScheduler.Web` | Cung cấp giao diện web demo chạy trên máy cục bộ bằng ASP.NET Core Razor Pages. |
| `OrderScheduler.Tests` | Kiểm thử tự động bằng xUnit. |

## Dữ liệu đầu vào

Thư mục `data/` có hai tệp CSV mẫu:

| Tệp | Nội dung |
|---|---|
| `01_standard_4_orders.csv` | Bốn đơn A, B, C và D cùng đến ở phút 0. |
| `02_dynamic_5_orders.csv` | Năm đơn đến ở nhiều thời điểm. Thứ tự các dòng trong tệp là A, B, C, E, D. |

Mỗi tệp có dòng tiêu đề gồm bảy cột theo thứ tự sau.

```csv
OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel
```

Mã đơn phải duy nhất. Mức ưu tiên từ 1 đến 5, trong đó 1 là mức cao nhất. Thời điểm đến và hạn hoàn thành không âm. Thời gian xử lý phải lớn hơn 0. Hai trường mô tả và kênh bán không chứa dấu phẩy. Chương trình đọc được tệp CSV UTF-8 có hoặc không có BOM.

## Quy tắc lập lịch

Khi bàn đóng gói rảnh, chương trình chỉ chọn trong số các đơn đã đến và đang chờ. Nếu hàng chờ rỗng, thời điểm lập lịch được chuyển đến lúc đơn tiếp theo đến.

| Chiến lược | Đơn được chọn trước |
|---|---|
| FIFO | Đơn đến sớm nhất. |
| Priority | Đơn có mức ưu tiên cao nhất. Mức 1 được chọn trước mức 5. |
| SPT (*Shortest Processing Time*) | Đơn có thời gian xử lý ngắn nhất. |
| EDD (*Earliest Due Date*) | Đơn có hạn hoàn thành sớm nhất. |

Khi hai đơn có cùng giá trị ở tiêu chí chính, chương trình chọn đơn đến sớm hơn. Nếu thời điểm đến cũng bằng nhau, chương trình chọn theo mã đơn, dùng phép so sánh `Ordinal`. Với FIFO, thời điểm đến đã là tiêu chí chính, nên dùng mã đơn để phá hòa.

Hai phương án áp dụng cùng quy tắc so sánh. Phương án Binary Heap dùng `MinHeap<Order>` để lấy đơn ở gốc heap. Phương án danh sách tuyến tính quét toàn bộ tập đơn đang chờ, chọn đơn đứng đầu rồi xóa đơn đó khỏi danh sách. Ở chế độ đối chiếu, chương trình chạy cả hai phương án và so sánh từng dòng lịch cùng các chỉ số tổng hợp.

## Chạy bằng dòng lệnh

Chạy các lệnh dưới đây từ thư mục gốc repo.

```bash
dotnet run --project src/OrderScheduler.App -c Release -- --demo-standard
dotnet run --project src/OrderScheduler.App -c Release -- --demo-dynamic
dotnet run --project src/OrderScheduler.App -c Release -- --compare data/02_dynamic_5_orders.csv
dotnet run --project src/OrderScheduler.App -c Release -- --csv "data/01_standard_4_orders.csv" priority compare
dotnet run --project src/OrderScheduler.App -c Release -- --help
```

Dùng cú pháp sau để chạy với một tệp CSV.

```text
--csv <path> <fifo|priority|spt|edd> <heap|linear|compare>
```

Đặt đường dẫn trong dấu nháy nếu có khoảng trắng. Khi chạy DLL đã build từ thư mục khác, chương trình vẫn tự tìm hai tệp CSV mẫu trong cây thư mục dự án.

**Tương thích với lệnh cũ.** Các tên `sjf` và `edf` vẫn được chấp nhận làm bí danh của `spt` và `edd`. Cờ `--demo-edge` tương đương `--demo-dynamic`. Khi luồng nhập kết thúc (EOF), chương trình thoát menu hoặc hủy câu hỏi đang nhập.

## Web demo

Chạy lệnh sau từ thư mục gốc repo.

```bash
dotnet run --project src/OrderScheduler.Web -c Release --no-launch-profile --urls http://127.0.0.1:5180
```

Mở [http://127.0.0.1:5180](http://127.0.0.1:5180), chọn bộ dữ liệu mẫu, chiến lược và phương án lập lịch, rồi nhấn **Chạy lập lịch**. Khi đổi bộ dữ liệu, bảng đầu vào cập nhật ngay. Bấm **Chạy lập lịch** để cập nhật kết quả.

Mặc định, demo dùng bộ năm đơn với Priority và Binary Heap. Kết quả là **A → C → B → D → E**, với khoảng bàn rảnh từ phút 11 đến phút 15. Biểu đồ thời gian, bảng lịch và bốn chỉ số tổng hợp lấy kết quả trực tiếp từ `OrderScheduler.Core`. Nút **Từng bước** hiển thị các đơn đang chờ, lý do chọn đơn tiếp theo và khoảng thời gian bàn đóng gói rảnh nếu có. Khi dùng Binary Heap, giao diện còn hiển thị cây heap ngay trước thao tác `Pop`, với đơn sắp được chọn ở nút gốc.

- Dùng **Tab** để chuyển giữa các điều khiển và **Enter** để chạy lập lịch. Trên màn hình hẹp, có thể cuộn ngang bảng và biểu đồ bằng phím mũi tên khi đã chọn vùng đó.
- Web demo chỉ dùng hai CSV mẫu được sao chép vào thư mục đầu ra khi build. Demo không có chức năng nhập dữ liệu tùy ý, tài khoản hoặc lưu kết quả.
- Trang tải lại sau mỗi lần chạy. Demo không cần Node.js, thư viện frontend hay kết nối Internet.

## Kiểm thử

12 ca kiểm thử trong Bảng 7.1 của báo cáo được chạy cho cả hai phương án lập lịch bằng [ApprovedCasesTests.cs](tests/OrderScheduler.Tests/ApprovedCasesTests.cs). Dữ liệu và kết quả kỳ vọng của các ca được lưu trong [ApprovedExpected.json](tests/OrderScheduler.Tests/ApprovedExpected.json).

Bộ kiểm thử tự động bao phủ ba nhóm sau.

- **CSV.** Kiểm tra dữ liệu hợp lệ và không hợp lệ, đọc UTF-8 có BOM, ghi dữ liệu rồi đọc lại để đối chiếu.
- **Cấu trúc dữ liệu và lịch xử lý.** Đối chiếu heap tự cài với `PriorityQueue`, kiểm tra quy tắc phá hòa, ca biên, lịch không chồng lấn và mỗi đơn xuất hiện đúng một lần.
- **Kết quả lập lịch.** Đối chiếu tám lịch mẫu với đáp án độc lập, kiểm tra lô 1.000 đơn, so sánh hai phương án trên dữ liệu ngẫu nhiên và kiểm thử CLI.

Phép vét cạn nằm trong `OrderScheduler.Tests` để đối chứng SPT và EDD trên các lô có tối đa tám đơn cùng đến lúc 0.

## Đo hiệu năng

Dùng lệnh sau để chạy một phiên đo mới.

```bash
dotnet run --project src/OrderScheduler.App -c Release -- --benchmark ./ket-qua-do-moi
```

Nên chọn thư mục đầu ra mới để tránh ghi đè kết quả cũ. Nếu bỏ đường dẫn, CLI dùng `docs/ket-qua-do`. Thời gian đo lại có thể khác số liệu trong báo cáo do môi trường chạy.

### Cách đo

`Stopwatch` đo thời gian thực trôi qua của lời gọi `Schedule`, tính bằng mili giây. Phạm vi đo loại trừ thời gian sinh dữ liệu, đọc và ghi tệp, và in bảng.

- **Dữ liệu mặc định.** Dùng kịch bản `Dynamic_Random` với seed `20261215`. Chín mốc gồm 100, 500, 1.000, 2.000, 5.000, 10.000, 25.000, 50.000 và 100.000 đơn.
- **Làm nóng.** Chạy ba vòng, mỗi vòng chạy 40 lần lập lịch cho mỗi phương án trên bộ 300 đơn. Trước mỗi nhóm đo, chương trình chạy thêm hai lần rồi thu gom rác.
- **Đo chính thức.** Tại mỗi mốc, chương trình đo Binary Heap trước, sau đó đo danh sách tuyến tính trên cùng đầu vào. Mỗi phương án có ba lượt ở mọi mốc theo cấu hình mặc định và không dừng theo ngưỡng thời gian.

Bộ sinh tạo dữ liệu ngẫu nhiên theo seed truyền vào và hỗ trợ lô có tất cả đơn cùng đến lúc 0. Các tình huống biên được lưu dưới dạng dữ liệu cố định trong dự án kiểm thử.

### Tệp kết quả

Các tệp đầu ra được ghi bằng UTF-8 không BOM.

| Tệp | Nội dung |
|---|---|
| `benchmark_scaling.csv` | Kết quả với chiến lược Priority theo chín mốc và hai phương án, tổng cộng 18 nhóm. Cấu hình mặc định đo ba lượt mỗi nhóm và đối chiếu lịch cùng các chỉ số ở từng mốc. |
| `benchmark_quality.csv` | Tám kết quả chất lượng lịch từ hai tệp CSV mẫu và bốn chiến lược. Tệp này không chứa thời gian chạy chương trình. |
| `benchmark_raw.csv` | Thời gian thực trôi qua của từng lượt đo. Một phiên chạy đầy đủ theo cấu hình mặc định có 54 lượt đo thành công. |
| `benchmark_metadata.json` | Seed, mã commit Git (SHA), trạng thái mã nguồn, thông tin máy, CPU, RAM, hệ điều hành, SDK, cấu hình build và thời điểm đo. |

Kết quả chất lượng lịch chỉ phản ánh hai bộ dữ liệu mẫu. Chiến lược phù hợp phụ thuộc vào dữ liệu đầu vào và tiêu chí đánh giá.

**Tùy chọn nâng cao.** API `RunAll` cho phép truyền cỡ dữ liệu, giới hạn của phương án quét tuyến tính, số lượt đo và seed. Nếu yêu cầu trên ba lượt, phương án quét tuyến tính vẫn đo tối đa ba lượt từ mốc 10.000 đơn. Nếu một mốc vượt giới hạn quét được truyền vào API, `benchmark_scaling.csv` ghi trạng thái bỏ qua ở mốc đó.
