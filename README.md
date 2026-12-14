# OrderScheduler-DSA

Lập lịch trên một bàn đóng gói. Mỗi đơn được xử lý đến xong rồi mới làm đơn khác, đơn vị mô phỏng là phút. Dự án dùng C# và .NET 10, gồm thư viện Core, ứng dụng console và kiểm thử xUnit.

## Dữ liệu và quy tắc

Thư mục `data/` chỉ có hai CSV bảy cột:
- `01_standard_4_orders.csv`: A, B, C, D cùng đến lúc 0.
- `02_dynamic_5_orders.csv`: các dòng A, B, C, E, D đến ở các thời điểm khác nhau.

Header: `OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel`. Mô tả và kênh không chứa dấu phẩy. Mã phải duy nhất, ưu tiên từ 1 đến 5 (1 là cao nhất, 5 là thấp nhất), thời điểm đến và hạn không âm, xử lý phải dương. File đầu vào có thể có UTF-8 BOM.

Bốn chiến lược là đến trước làm trước (FIFO), ưu tiên cao trước (Priority, giá trị 1 đứng trước 5), xử lý ngắn trước (SPT — Shortest Processing Time), hạn sớm trước (EDD — Earliest Due Date). Cả bốn đều chọn phần tử có khóa chính nhỏ hơn trên `MinHeap<Order>`, khi bằng tiêu chí chính thì chọn đến sớm hơn rồi mã theo thứ tự Ordinal. Hai cách giải dùng cùng quy tắc: heap nhị phân tự cài và quét tuyến tính. Khi đối chiếu, chương trình chạy cả hai và kiểm mọi dòng cùng mọi chỉ số.

## Build, test và chạy

```bash
dotnet build OrderScheduler.sln -c Release
dotnet test OrderScheduler.sln -c Release
dotnet run --project src/OrderScheduler.App -c Release
dotnet run --project src/OrderScheduler.App -c Release -- --demo-standard
dotnet run --project src/OrderScheduler.App -c Release -- --demo-dynamic
dotnet run --project src/OrderScheduler.App -c Release -- --compare data/02_dynamic_5_orders.csv
dotnet run --project src/OrderScheduler.App -c Release -- --csv "data/01_standard_4_orders.csv" priority compare
dotnet run --project src/OrderScheduler.App -c Release -- --help
```

Menu gồm ví dụ bốn đơn, ví dụ năm đơn, so sánh bốn chiến lược, đọc CSV, đo thời gian và thoát. Hai ví dụ mặc định ưu tiên cao trước, hiển thị một lịch Heap và đối chiếu quét tuyến tính. Mục đọc CSV cho chọn chiến lược và cách giải.

Cờ `--csv <path> <fifo|priority|spt|edd> <heap|linear|compare>` vẫn nhận `sjf` và `edf` làm alias đầu vào tương ứng của `spt` và `edd`, hỗ trợ đường dẫn có khoảng trắng khi đặt trong dấu nháy. `--demo-edge` là tên gọi cũ của ví dụ năm đơn, tương đương `--demo-dynamic`. Chạy DLL đã build từ thư mục khác vẫn tự tìm hai CSV cạnh cây dự án. EOF kết thúc menu hoặc hủy câu hỏi đang nhập.

Kiểm thử giữ các ca validation, BOM và roundtrip, heap với PriorityQueue, đáp án độc lập của tám lịch, ca biên, phá hòa, hoán vị và không chồng lấn, 1.000 đơn, parity ngẫu nhiên, CLI và vét cạn. Vét cạn chỉ nằm trong dự án Tests, dùng đối chứng SPT và EDD với lô tĩnh tối đa tám đơn.

## Web demo local

Chạy từ thư mục gốc repository với .NET 10:

```bash
dotnet run --project src/OrderScheduler.Web -c Release --no-launch-profile --urls http://127.0.0.1:5180
```

Mở `http://127.0.0.1:5180`. Chọn bộ mẫu, chiến lược, cách cài đặt rồi nhấn **Chạy lập lịch**. Mặc định: 5 đơn động, Priority, Binary Heap; lịch A → C → B → D → E, bàn rảnh 11–15 phút. Timeline, lịch và bốn chỉ số lấy trực tiếp từ `OrderScheduler.Core`; thời gian tính bằng phút. Tab để chuyển điều khiển, Enter để chạy; trên màn hình hẹp, bảng và timeline có thể cuộn ngang bằng phím mũi tên khi được focus.

Demo chỉ sử dụng hai CSV có sẵn, được copy vào output khi build. Không có nhập dữ liệu tùy ý, tài khoản hoặc lưu kết quả. Mỗi lần chạy tải lại trang; không cần Node.js, thư viện frontend hay kết nối Internet.

## Đo mới

```bash
dotnet run --project src/OrderScheduler.App -c Release -- --benchmark docs/ket-qua-do
```

Chỉ đo thời gian thực trôi qua của lời gọi lập lịch bằng Stopwatch, đơn vị ms. Đây không phải thời gian CPU. Sinh dữ liệu, đọc/ghi file và in bảng nằm ngoài vùng đo. Có warm-up và thu gom rác trước từng nhóm đo.

Đầu ra UTF-8 không BOM:
- `benchmark_scaling.csv`: Priority, n = 100 đến 100.000, Heap năm lượt mỗi mốc, quét tuyến tính năm lượt khi n < 10.000 và ba lượt từ 10.000. Quét tối đa 25.000 đơn, các mốc bỏ qua có trạng thái rõ. Nếu trung bình một nhóm quét vượt 5.000 ms thì bỏ qua các nhóm quét tiếp theo.
- `benchmark_quality.csv`: hai CSV mẫu nhân bốn chiến lược, tám hàng chất lượng, không trộn thời gian thực thi.
- `benchmark_raw.csv`: từng lượt elapsed wall time và trạng thái bỏ qua.
- `benchmark_metadata.json`: seed tái lập nội bộ, SHA, trạng thái source, máy, CPU, RAM, OS, SDK, cấu hình biên dịch và thời điểm đo.

Bộ sinh chỉ tạo dữ liệu Random với seed truyền vào, hỗ trợ lô cùng đến lúc 0. Các kịch bản và CSV ca biên cũ được thay bằng fixture kiểm thử cố định. Kết quả chất lượng chỉ áp dụng cho hai bộ mẫu, không khẳng định một chiến lược luôn tốt nhất cho mọi dữ liệu.
