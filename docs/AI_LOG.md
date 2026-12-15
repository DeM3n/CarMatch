# Nhật ký sử dụng AI (AI Usage Log)

> **Dự án:** Car Match (`DeM3n/CarMatch`)  
> **Ghi chú:** Mẫu này sẽ được cập nhật xuyên suốt quá trình phát triển và điều chỉnh theo đúng biểu mẫu trong file PDF hướng dẫn của bài tập (nếu có yêu cầu định dạng cụ thể).

---

## Bảng tổng hợp phiên làm việc

| STT | Thời gian | Công cụ AI | Mục đích / Prompt chính | Kết quả AI hỗ trợ | Kiểm tra & Chỉnh sửa thủ công |
| :---: | :--- | :--- | :--- | :--- | :--- |
| 1 | 2026-12-15 | Antigravity | Thiết lập GitHub repo và cài đặt Unity MCP cho dự án `CarOut` | Tạo `.gitignore` chuẩn Unity, khởi tạo repo `DeM3n/CarOut` (public), thêm OpenUPM registry & `com.coplaydev.unity-mcp` `10.3.0` vào `Packages/manifest.json`, kiểm tra `mcpforunityserver==10.3.0` | Mở Unity Editor kiểm tra Package Manager tải đúng bản `10.3.0` và xác nhận cảnh báo `Signature: Missing` là bình thường với OpenUPM |
| 2 | 2026-12-15 | Antigravity | Nghiên cứu luật game Car Match từ yêu cầu đề bài, viết GDD và thiết lập bộ rule phát triển | Phân tích đúng game **Car Match** theo đề (tránh nhầm với Parking Jam), chọn build **WebGL**, viết `docs/GDD.md`, thiết lập workspace rules trong `GEMINI.md`, khởi tạo `docs/AI_LOG.md` | Xác nhận lại lựa chọn game **Car Match** và nền tảng **WebGL**, rà soát GDD & rule trước khi code |
| 3 | 2026-12-15 | Antigravity | Đổi tên dự án & GitHub repo từ `CarOut` sang `Car Match` / `CarMatch` | Đổi Unity `productName` sang `Car Match`, cập nhật tài liệu/rules và đổi tên GitHub repo sang `DeM3n/CarMatch` | Giữ nguyên thư mục local để không gián đoạn Unity Editor đang mở |
| 4 | 2026-12-15 | Antigravity | Mở rộng mục Extra Mechanics theo chủ đề bãi đỗ xe và triển khai Milestone 2 (Core Logic + Data + EditMode Tests) | Cập nhật GDD mục 5 theo chủ đề bãi đỗ xe (trạm kiểm soát, quẹt thẻ, làn 1 chiều, khóa bánh, xe cứu hộ); xây dựng tầng Core Pure C# (`noEngineReferences: true`), `LevelValidator`, `LevelRepository`, menu Editor kiểm định màn và 19 Unit Tests (EditMode) | Biên dịch qua Unity MCP (0 lỗi, 0 cảnh báo) và chạy thành công 19/19 EditMode tests |

---

## Chi tiết các quyết định thiết kế có sự hỗ trợ của AI
- **Phiên 1 (Setup):** Tự động hóa cấu hình `.gitignore`, git init/push và cài gói Unity MCP phiên bản khớp với local MCP server.
- **Phiên 2 (Design & Rules):** Phát hiện sớm sự khác biệt giữa tên thư mục `CarOut` và danh sách 3 game trong đề (`Car Match`, `Block Out!`, `Maze Out!`), chốt cơ chế chuẩn của **Car Match** (Open-Path BFS + 7-slot Holding Tray + Match-3 + Obstacles) và kiến trúc JSON Data-Driven tương thích WebGL (`Resources.LoadAll<TextAsset>("Levels")`).
- **Phiên 4 (Milestone 2 — Core & Tests):** Tách biệt hoàn toàn tầng `CarMatch.Core` (`noEngineReferences: true`) khỏi UnityEngine, hỗ trợ đặt chỗ slot khay (`ReserveCar`) chống race-condition khi bấm nhanh và kiểm chứng toàn bộ luật cốt lõi bằng 19 EditMode tests tự động.
