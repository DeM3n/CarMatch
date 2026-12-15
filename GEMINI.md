---
description: Project-wide engineering, architecture, level-data, WebGL, and assignment rules for Car Match.
---

# Workspace Rules — Car Match Assignment

Đây là bộ quy tắc bắt buộc áp dụng xuyên suốt quá trình phát triển dự án **Car Match** (repo `DeM3n/CarMatch`) trên Unity `6000.6.11f1`, build **WebGL**. Mọi tài liệu thiết kế chi tiết nằm tại `docs/GDD.md`.

---

## 1. Quy tắc Tuân thủ Assignment (Bắt buộc)
1. **Đúng luật Car Match:**
   - Xe chỉ được chọn để thoát khi tồn tại đường đi trống (BFS 4 hướng) từ xe ra biên ngoài lưới (`Outer Exit Road`).
   - Xe thoát ra đi vào khay chứa tối đa `7` ô (`trayCapacity` đọc từ dữ liệu màn), tự động nhóm cạnh xe cùng màu.
   - Đủ `3` xe cùng màu trong khay → tự động xóa bộ 3 và dồn các xe còn lại sang trái.
   - Đủ 3 trạng thái bắt buộc: **Thắng** (xóa sạch mọi xe kể cả trong Tunnel & khay), **Thua** (khay đầy 7 ô không tạo được bộ 3, hoặc hết xe có đường thoát), và **Chơi lại (Restart)** mọi lúc.
2. **100% Data-Driven cho màn chơi:**
   - Toàn bộ cấu hình màn chơi lưu dưới dạng file JSON riêng biệt trong `Assets/Resources/Levels/` (`level_01.json` … `level_05.json`).
   - **CẤM** hardcode danh sách màn, tên file màn, hay bố cục màn trong code C#.
   - Hệ thống phải tự động phát hiện màn mới qua `Resources.LoadAll<TextAsset>("Levels")` và sắp xếp theo `levelId` — thêm `level_06.json` phải hoạt động ngay mà không sửa bất kỳ file `.cs` nào.
3. **Tính nguyên bản & Trung thực AI:**
   - Không sao chép mã nguồn, sprite, hay âm thanh từ game gốc. Chỉ dùng hình khối/sprite hình học tối giản tự tạo.
   - Mọi cột mốc có sử dụng AI hỗ trợ phải được ghi nhận trung thực vào `docs/AI_LOG.md`.

---

## 2. Quy tắc Kiến trúc & Coding (Unity C#)
1. **Tách biệt Core Logic và Unity View:**
   - Thư mục `Assets/_Project/Scripts/Core/` chỉ chứa **Pure C#** (không `using UnityEngine;` trừ khi thật cần kiểu dữ liệu cơ bản, không kế thừa `MonoBehaviour`). Toàn bộ luật di chuyển BFS, xử lý Crate/Tunnel/Mystery, quản lý Tray, kiểm tra Win/Lose phải nằm ở tầng Core để dễ viết Unit Test.
   - Thư mục `Assets/_Project/Scripts/Gameplay/` và `UI/` chỉ làm nhiệm vụ hiển thị, animation, nhận input và gọi vào Core.
2. **Cấu trúc thư mục chuẩn:**
   - Mọi asset/script tự viết đặt trong `Assets/_Project/` (không viết lẫn vào `Assets/Welcome/` hay thư mục mẫu của template).
   - File dữ liệu màn chơi đặt tại `Assets/Resources/Levels/`.
3. **Tương thích tuyệt đối với WebGL:**
   - **CẤM** dùng `System.IO.File`, `Directory.GetFiles`, `System.Threading.Thread` trong runtime gameplay code.
   - Mọi thao tác đọc dữ liệu màn chơi dùng `Resources.LoadAll<TextAsset>("Levels")`.
   - Hỗ trợ đầy đủ cả chuột (Desktop Web) lẫn chạm (Mobile Web); ưu tiên Unity UI / Physics2D raycast hoặc Pointer Events gọn nhẹ.
   - Tối ưu single-scene (`Assets/_Project/Scenes/Main.unity`), hạn chế cấp phát rác (GC alloc) trong `Update()`.
4. **Input & Animation Safety:**
   - Đặt chỗ (reserve) slot khay ngay khi người chơi bấm chọn xe hợp lệ để tránh race-condition khi click nhanh liên tiếp.
   - Chỉ kích hoạt kết quả **Lose (Tray Full)** khi không còn xe nào đang di chuyển vào khay và không còn match-3 chờ xử lý.
5. **Coding Conventions:**
   - Namespace thống nhất: `CarMatch.Core`, `CarMatch.Data`, `CarMatch.Gameplay`, `CarMatch.UI`.
   - Đặt tên PascalCase cho class/method/property, `_camelCase` cho private field, `[SerializeField]` thay vì `public` field trên MonoBehaviour.
   - Không để lại compiler warning hoặc lỗi đỏ trong Unity Console.

---

## 3. Quy tắc Thiết kế & Kiểm định Dữ liệu Màn chơi
1. **Hệ tọa độ thống nhất:** `(0, 0)` ở góc **trên-trái** (`x` tăng sang phải, `y` tăng xuống dưới). Khi render lên thế giới 2D Unity (`+Y` hướng lên), tầng View chịu trách nhiệm đảo trục `Y` nhất quán.
2. **Bắt buộc hợp lệ toán học (`LevelValidator`):**
   - Tổng số xe của **mỗi màu** (trên lưới + trong mọi `Tunnel.queue`) phải **chia hết cho 3**.
   - Không có 2 thực thể trùng tọa độ `(x, y)`; tất cả tọa độ nằm trong `[0..width-1, 0..height-1]`.
   - Mọi `Tunnel` phải có ô cửa ra hợp lệ trong lưới.
   - Mỗi màn trong 5 màn chính phải được kiểm chứng giải được (solvable) và tăng dần độ khó rõ rệt theo đúng lộ trình trong `docs/GDD.md`.

---

## 4. Quy tắc Làm việc với Unity MCP, Testing & Git
1. **Unity MCP First:** Khi thao tác Scene, Prefab, GameObject, Script hoặc kiểm tra Console/Tests trong Unity, ưu tiên dùng `unityMCP` tools và kiểm tra `read_console` sạch lỗi sau mỗi thay đổi lớn.
2. **Kiểm thử bắt buộc:**
   - Viết Unity EditMode tests kiểm tra Core Logic (BFS pathfinding, Crate break, Tunnel spawn, Mystery reveal, Tray auto-group & match-3, Win/Lose detection) và test tự động validate toàn bộ file JSON trong `Assets/Resources/Levels/`.
3. **Git Hygiene:**
   - Không commit các thư mục sinh tự động (`Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`).
   - Commit gọn gàng theo từng milestone rõ ràng (ví dụ: `docs: add GDD and rules`, `feat(core): implement board and tray logic`, `feat(levels): add 5 data-driven levels`, ...).
4. **Cập nhật Nhật ký AI:** Sau mỗi milestone hoàn thành, cập nhật tóm tắt prompt, kết quả AI tạo ra và phần kiểm tra/chỉnh sửa của sinh viên vào `docs/AI_LOG.md`.
