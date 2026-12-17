# Nhật ký sử dụng AI

Dự án **Car Match** (`DeM3n/CarMatch`), sử dụng công cụ AI **Antigravity**. Nhật ký tổng hợp theo từng mốc phát triển (Mốc 1 đến Mốc 4), giữ đúng mẫu 4 cột và ghi lại các phản hồi, chỉnh sửa trực tiếp của tôi lên GDD và bản chạy thử.

| Việc | Công cụ | AI làm gì | Bạn phải sửa gì |
| :--- | :--- | :--- | :--- |
| Mốc 1 - Khung GDD và luật chơi | Antigravity | Soạn bản GDD đầu tiên và bộ quy tắc dự án theo đề bài | Chốt chọn Car Match thay vì Parking Jam, đổi tên sang `Car Match`, yêu cầu bổ sung mục cơ chế mở rộng theo chủ đề bãi đỗ xe |
| Mốc 2 - Logic lõi Core (C# thuần) | Antigravity | Xây dựng `CarMatch.Core` tách khỏi `MonoBehaviour`, viết `LevelValidator`, `LevelRepository` và bộ unit test | Kiểm tra lý do tách Core khỏi `MonoBehaviour`, rà soát lại luật BFS, khay 7 ô và điều kiện kiểm định chia hết cho 3 |
| Mốc 3 - Màn 1 và 2 (JSON + Solver) | Antigravity | Tạo `level_01.json`, `level_02.json` và bộ giải DFS tự động kiểm chứng màn chơi | Duyệt cấu trúc màn 1 hướng dẫn người mới, màn 2 giới thiệu đường hầm và thùng gỗ trước khi mở rộng tiếp |
| Mốc 3 - Cơ chế thang máy (Màn 3) | Antigravity | Mở rộng Core, `LevelValidator` và tạo `level_03.json` | Tự thiết kế cơ chế thang máy đỗ nhiều tầng (dọn sạch ô trên thì đưa tầng dưới lên) và yêu cầu bổ sung đường hầm đa hướng |
| Mốc 3 - Cơ chế vùng tối (Màn 4) | Antigravity | Gợi ý `Mystery Car`, sau đó cài đặt `DarkZone` và `level_04.json` | Chỉnh từ `Mystery Car` thuần sang ý tưởng tầng hầm tắt đèn buộc người chơi giải phóng ô công tắc để mở sáng |
| Mốc 3 - Tổng hợp cơ chế (Màn 5) | Antigravity | Thảo luận cơ chế mới, đề xuất cổng đóng mở luân phiên rồi tạo `level_05.json` | Bác bỏ cổng luân phiên sau khi thảo luận, chốt dùng `ColorGate` tổng hợp toàn bộ cơ chế vào màn 5 |
| Mốc 4 - Sửa lỗi chơi thử View và BFS | Antigravity | Dựng `Main.unity`, sprite hình học bằng code và hoạt ảnh chạy xe vào khay | Chơi thử phát hiện xe bị trắng màu, xe bay khỏi bàn và xe ở biên trên thoát xuyên biên; yêu cầu sửa màu và khóa 3 cạnh tường chỉ mở cạnh dưới |
| Mốc 4 - Tinh chỉnh đồ họa và độ khó | Antigravity | Vẽ sàn ô tile, tường tách ô và sinh bộ màn ban đầu | Yêu cầu bỏ tile sàn thành mặt phẳng, nối liền các khối tường kề nhau, thu gọn HUD và nâng độ khó màn 2–5 lên tối đa `7x7` (thêm xe, tường, đường hầm) |
| Mốc 4 - Nâng cấp cơ chế từ chơi thử | Antigravity | Đặt `ColorGate` ở cạnh dưới, hầm cố định và thùng gỗ rỗng | Yêu cầu dời `ColorGate` lên biên trái/phải, thêm hầm xoay theo chiều kim đồng hồ (sửa lỗi xoay vào ô trống không tự nhả xe ngay) và cho thùng gỗ giấu 1 xe bên trong |
| Mốc 4 - Công cụ thiết kế Level Designer | Antigravity | Tách `LevelSolver` dùng chung và tạo cửa sổ vẽ màn trong Unity Editor | Góp ý bỏ thanh cuộn ngang 2 panel, thêm thu gọn panel, mặc định công cụ `Select`, thêm `Ctrl+Z/Y`, mở rộng `Elevator`/`DarkZone` sang hình chữ L bất kỳ và ghép màu cặp `SW #N` |
| Mốc 5 - Build WebGL và đóng gói nộp bài | Antigravity | Tạo template WebGL khung dọc 9:16, cấu hình xuất WebGL, viết `README.md` và script build tiết kiệm RAM | Chốt giữ `level_06.json` ở local để demo riêng, xuất bản 5 màn chính lên `itch.io` và rà soát lại nội dung `README.md` cùng `AI_LOG.md` theo đúng mẫu |
