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
| 5 | 2026-12-15 | Antigravity | Triển khai Milestone 3 (đợt 1): tạo 2 file JSON màn chơi (`level_01` hướng dẫn cơ bản, `level_02` giới thiệu Tunnel & Crate) + test kiểm chứng tự động | Tạo `Assets/Resources/Levels/level_01.json` (`4×4`, 12 xe, 3 màu), `level_02.json` (`5×5`, 18 xe, 4 màu, 3 Crate, 1 Tunnel) và thêm `LevelResourcesTests.cs` tích hợp Solver tự động kiểm chứng toàn bộ màn nạp từ `Resources/Levels` | Chạy Unity EditMode Tests đạt 22/22 Passed (bao gồm kiểm chứng hợp lệ & giải được cho cả 2 màn) |
| 6 | 2026-12-16 | Antigravity | Bổ sung cơ chế Thang máy đỗ xe nhiều tầng (`Car Elevator` vùng `3×3`) vào Core Logic, Validator, Unit Tests và thiết kế `level_03.json` | Thêm `ElevatorSpawnData`/`ElevatorModel`/`ElevatorTriggerResult` vào Core & `BoardState`, mở rộng `LevelValidator`, thiết kế `level_03.json` (`5×5`, 27 xe, sàn thang máy `3×3` với 2 tầng hầm + 1 Tunnel hướng `Up`) và viết thêm unit tests | Kiểm chứng biên dịch sạch, 24/24 EditMode tests Passed (Solver chứng minh cả 3 màn giải được) |
| 7 | 2026-12-16 | Antigravity | Thiết kế & cài đặt cơ chế Khu vực tắt đèn tầng hầm + Công tắc đèn (`DarkZone & LightSwitch`) cho `level_04.json` | Thêm `DarkZoneSpawnData`/`DarkZoneModel`/`DarkZoneLitResult` vào Core & `LevelValidator`, tạo `level_04.json` (`6×5`, 24 xe, vùng tối `3×3` + công tắc tại `(1,2)` + Crate + Tunnel `Left`) và viết unit tests | Biên dịch sạch (0 lỗi, 0 cảnh báo) và chạy 26/26 EditMode tests Passed (Solver chứng minh cả 4 màn giải được) |
| 8 | 2026-12-16 | Antigravity | Thảo luận chọn cơ chế cuối (`ColorGate` - Cổng soát vé theo màu), cài đặt vào Core/PathFinder/Validator và thiết kế `level_05.json` tổng hợp tất cả cơ chế | Bỏ phương án Alternating Gate sau thảo luận, chọn `ColorGate`; cập nhật BFS trong `PathFinder`, `BoardState`, `LevelValidator`, tạo `level_05.json` (`6×6`, 30 xe, 6 màu, kết hợp Wall + Crate + Tunnel `Right` + Elevator `2×2` + DarkZone + 2 ColorGate `Red`/`Orange`) và bổ sung unit tests | Kiểm chứng biên dịch sạch, 28/28 EditMode tests Passed (Solver chứng minh cả 5/5 màn giải được) |

---

## Chi tiết các quyết định thiết kế có sự hỗ trợ của AI
- **Phiên 1 (Setup):** Tự động hóa cấu hình `.gitignore`, git init/push và cài gói Unity MCP phiên bản khớp với local MCP server.
- **Phiên 2 (Design & Rules):** Phát hiện sớm sự khác biệt giữa tên thư mục `CarOut` và danh sách 3 game trong đề (`Car Match`, `Block Out!`, `Maze Out!`), chốt cơ chế chuẩn của **Car Match** (Open-Path BFS + 7-slot Holding Tray + Match-3 + Obstacles) và kiến trúc JSON Data-Driven tương thích WebGL (`Resources.LoadAll<TextAsset>("Levels")`).
- **Phiên 4 (Milestone 2 — Core & Tests):** Tách biệt hoàn toàn tầng `CarMatch.Core` (`noEngineReferences: true`) khỏi UnityEngine, hỗ trợ đặt chỗ slot khay (`ReserveCar`) chống race-condition khi bấm nhanh và kiểm chứng toàn bộ luật cốt lõi bằng 19 EditMode tests tự động.
