# OrderScheduler-DSA

**Đề tài: Lập lịch đóng gói đơn hàng thương mại điện tử bằng Binary Heap.**

Mô phỏng một bàn đóng gói: mỗi đơn được xử lý đến xong rồi mới làm đơn khác, đơn vị là phút. Dự án dùng C# và .NET 10 SDK, gồm bốn project:

- `OrderScheduler.Core`: Binary Heap tự cài, bộ lập lịch, đọc CSV và benchmark.
- `OrderScheduler.App`: menu CLI, demo và đối chiếu kết quả.
- `OrderScheduler.Web`: web demo local bằng ASP.NET Core Razor Pages.
- `OrderScheduler.Tests`: kiểm thử xUnit.

## Dữ liệu và quy tắc

Thư mục `data/` chỉ có hai CSV bảy cột:
- `01_standard_4_orders.csv`: A, B, C, D cùng đến lúc 0.
- `02_dynamic_5_orders.csv`: các dòng A, B, C, E, D đến ở các thời điểm khác nhau.

Header: `OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel`. Mô tả và kênh không chứa dấu phẩy. Mã phải duy nhất, ưu tiên từ 1 đến 5 (1 là cao nhất, 5 là thấp nhất), thời điểm đến và hạn không âm, xử lý phải dương. File đầu vào có thể có UTF-8 BOM.

Bốn chiến lược là đến trước làm trước (FIFO), ưu tiên cao trước (Priority, giá trị 1 đứng trước 5), xử lý ngắn trước (SPT — Shortest Processing Time), hạn sớm trước (EDD — Earliest Due Date). Cả bốn đều chọn phần tử có khóa chính nhỏ hơn trên `MinHeap<Order>`, khi bằng tiêu chí chính thì chọn đến sớm hơn rồi mã theo thứ tự Ordinal. Hai cách giải dùng cùng quy tắc: heap nhị phân tự cài và quét tuyến tính. Khi đối chiếu, chương trình chạy cả hai và kiểm mọi dòng cùng mọi chỉ số.

## Build, test và chạy

Chạy các lệnh sau từ thư mục gốc repository:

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

Mở `http://127.0.0.1:5180`. Chọn bộ mẫu, chiến lược, cách cài đặt rồi nhấn **Chạy lập lịch**. Mặc định: 5 đơn động, Priority, Binary Heap; lịch A → C → B → D → E, bàn rảnh 11–15 phút. Timeline, lịch và bốn chỉ số lấy trực tiếp từ `OrderScheduler.Core`; nút **Từng bước** giải thích mỗi lần chọn đơn và khoảng rảnh. Tab để chuyển điều khiển, Enter để chạy; trên màn hình hẹp, bảng và timeline có thể cuộn ngang bằng phím mũi tên khi được focus.

Demo chỉ sử dụng hai CSV có sẵn, được copy vào output khi build. Không có nhập dữ liệu tùy ý, tài khoản hoặc lưu kết quả. Mỗi lần chạy tải lại trang; không cần Node.js, thư viện frontend hay kết nối Internet.

## Đo mới

```bash
dotnet run --project src/OrderScheduler.App -c Release -- --benchmark ./ket-qua-do-moi
```

Chỉ đo thời gian thực trôi qua của lời gọi `Schedule` bằng Stopwatch, đơn vị ms. Đây không phải thời gian CPU. Sinh dữ liệu, đọc/ghi file và in bảng nằm ngoài vùng đo. Warm-up gồm 3 vòng × 40 lần lập lịch mỗi thuật toán trên 300 đơn; trước mỗi nhóm đo chạy thêm 2 lần rồi thu gom rác. Tại mỗi mốc đo Heap trước, sau đó quét tuyến tính trên cùng input.

Mặc định: `Dynamic_Random`, seed `20261215`, chín mốc 100/500/1.000/2.000/5.000/10.000/25.000/50.000/100.000, mỗi phương án (Heap và quét tuyến tính) ba lượt tại mọi mốc, không dừng theo ngưỡng thời gian. Lượt đo mới có thể khác thời gian lịch sử do môi trường chạy; hãy chọn thư mục đầu ra mới chưa có kết quả để tránh ghi đè. Lệnh trên chỉ định `./ket-qua-do-moi`; nếu bỏ đường dẫn, CLI dùng `docs/ket-qua-do`. API `RunAll` vẫn nhận cỡ dữ liệu, giới hạn quét, số lượt và seed truyền tường minh; khi truyền số lượt lớn hơn ba, quét tuyến tính vẫn tối đa ba lượt từ 10.000 đơn.

Đầu ra UTF-8 không BOM:
- `benchmark_scaling.csv`: 18 nhóm Priority (chín mốc × hai thuật toán), mỗi nhóm ba lượt mặc định; đối chiếu cùng lịch và chỉ số tại từng mốc. Giới hạn quét truyền tường minh qua API vẫn xuất trạng thái bỏ qua khi vượt giới hạn đó.
- `benchmark_quality.csv`: hai CSV mẫu nhân bốn chiến lược, tám hàng chất lượng, không trộn thời gian thực thi.
- `benchmark_raw.csv`: từng lượt elapsed wall time; mặc định đủ 54 lượt OK, không bỏ qua.
- `benchmark_metadata.json`: seed tái lập nội bộ, SHA, trạng thái source, máy, CPU, RAM, OS, SDK, cấu hình biên dịch và thời điểm đo.

Bộ sinh chỉ tạo dữ liệu Random với seed truyền vào, hỗ trợ lô cùng đến lúc 0. Các kịch bản và CSV ca biên cũ được thay bằng fixture kiểm thử cố định. Kết quả chất lượng chỉ áp dụng cho hai bộ mẫu, không khẳng định một chiến lược luôn tốt nhất cho mọi dữ liệu.
