---
description: Project rules for Car Match covering assignment requirements, Unity architecture, level data, WebGL builds, and testing.
---

# Workspace rules for Car Match

These rules apply to the Car Match project in repository `DeM3n/CarMatch`, built on Unity `6000.6.11f1` for WebGL. Full game design specifications live in `docs/GDD.md`.

## 1. Quy tắc tuân thủ đề bài

1. Giữ đúng luật Car Match.
   - Xe chỉ thoát được khi có đường đi 4 hướng qua các ô `Empty` hoặc `ColorGate` cùng màu dẫn xuống cạnh dưới (`y == height - 1`) hoặc đi qua một `ColorGate` cùng màu nằm trên biên trên, trái hoặc phải. Ba cạnh trên, trái và phải còn lại là tường kín.
   - Xe thoát khỏi bãi đi vào khay chứa có sức chứa đọc từ `trayCapacity` (mặc định 7 ô) và tự xếp cạnh xe cùng màu.
   - Khi khay có 3 xe cùng màu đã vào vị trí, hệ thống xóa 3 xe đó và dồn các xe bên phải sang trái.
   - Game phải có đủ 3 trạng thái: thắng khi xóa sạch xe trên bãi, trong đường hầm, trong thang máy và trong khay; thua khi khay đầy 7 ô mà không tạo được bộ 3 hoặc khi không còn xe nào thoát được; và nút chơi lại hoạt động ở mọi thời điểm.
2. Lưu toàn bộ màn chơi dưới dạng dữ liệu tách rời.
   - Đặt cấu hình mỗi màn chơi trong một file JSON riêng tại `Assets/Resources/Levels/` (`level_01.json` đến `level_05.json`).
   - Không viết cứng danh sách màn, tên file màn hay bố cục màn trong code C#.
   - Nạp toàn bộ màn qua `Resources.LoadAll<TextAsset>("Levels")` và sắp xếp tăng dần theo `levelId`. Khi thêm `level_06.json`, game phải nhận màn mới mà không cần sửa file `.cs`.
3. Giữ tính nguyên bản và ghi nhật ký AI trung thực.
   - Không sao chép mã nguồn, hình ảnh hay âm thanh từ game gốc. Chỉ dùng khối màu hình học tạo bằng code trong Unity.
   - Ghi lại mọi mốc công việc có dùng AI vào `docs/AI_LOG.md`.

## 2. Quy tắc kiến trúc và lập trình

1. Tách logic lõi khỏi lớp hiển thị Unity.
   - Thư mục `Assets/_Project/Scripts/Core/` chỉ chứa code C# thuần với `"noEngineReferences": true` trong `CarMatch.Core.asmdef` và không kế thừa `MonoBehaviour`. Mọi luật về đường đi BFS, thùng gỗ, đường hầm, thang máy, vùng tối, cổng màu, khay chứa và trạng thái thắng thua nằm trong tầng này.
   - Thư mục `Assets/_Project/Scripts/Gameplay/` và `Assets/_Project/Scripts/UI/` chỉ nhận thao tác người chơi, gọi `GameSession` và chạy hiển thị hoặc hoạt ảnh.
2. Giữ cấu trúc thư mục gọn gàng.
   - Đặt toàn bộ mã nguồn và tài nguyên tự tạo trong `Assets/_Project/`. Không sửa hoặc viết lẫn vào `Assets/Welcome/`.
   - Đặt toàn bộ file JSON màn chơi trong `Assets/Resources/Levels/`.
3. Đảm bảo chạy ổn định trên WebGL.
   - Không dùng `System.IO.File`, `Directory.GetFiles` hay `System.Threading.Thread` trong code gameplay runtime.
   - Chỉ đọc dữ liệu màn chơi bằng `Resources.LoadAll<TextAsset>("Levels")`.
   - Hỗ trợ cả chuột trên máy tính và chạm trên điện thoại thông qua Unity UI và `InputSystemUIInputModule`.
   - Giữ toàn bộ gameplay trong một scene duy nhất tại `Assets/_Project/Scenes/Main.unity` và tránh cấp phát bộ nhớ thừa trong `Update()`.
4. Xử lý an toàn khi người chơi bấm nhanh.
   - Đặt chỗ ô khay ngay lúc bấm chọn xe hợp lệ để tránh vượt quá `trayCapacity` khi bấm liên tiếp.
   - Chỉ báo thua do đầy khay khi không còn xe đang di chuyển vào khay và không còn bộ 3 chờ xóa.
5. Thống nhất quy ước viết code C#.
   - Dùng 4 namespace: `CarMatch.Core`, `CarMatch.Data`, `CarMatch.Gameplay` và `CarMatch.UI`.
   - Đặt tên PascalCase cho class, method và property. Đặt tên `_camelCase` cho private field. Dùng `[SerializeField]` thay vì `public` field trên `MonoBehaviour`.
   - Không để lại lỗi biên dịch hoặc cảnh báo trong Unity Console.

## 3. Quy tắc dữ liệu và kiểm định màn chơi

1. Dùng hệ tọa độ lưới thống nhất. Gốc `(0, 0)` nằm ở góc trên bên trái, `x` tăng sang phải và `y` tăng xuống dưới. Tầng View đảo trục Y khi vẽ lên Unity.
2. Kiểm định mọi màn chơi bằng `LevelValidator`.
   - Tổng số xe của mỗi màu trên bãi, trong mọi `Tunnel.queue` và trong mọi tầng `Elevator.floors` phải chia hết cho 3.
   - Tất cả tọa độ phải nằm trong phạm vi `0` đến `width - 1` và `0` đến `height - 1`, không có hai thực thể trùng ô.
   - Mọi `Tunnel` phải có ô xuất hầm hợp lệ trong lưới và không trùng tường, hầm khác, cổng màu hay sàn thang máy.
   - Mọi `DarkZone` khóa tương tác phải đặt ô công tắc đèn nằm ngoài vùng tối của chính nó.
   - Cả 5 màn chính phải vượt qua bài kiểm thử giải tự động trong `LevelResourcesTests.cs` và tăng dần độ khó theo `docs/GDD.md`.

## 4. Quy tắc làm việc với Unity MCP, kiểm thử và Git

1. Ưu tiên dùng các công cụ `unityMCP` khi thao tác scene, làm mới asset, đọc Console hoặc chạy test. Sau mỗi đợt thay đổi lớn, kiểm tra `read_console` để chắc chắn không có lỗi.
2. Duy trì bộ kiểm thử EditMode trong `Assets/_Project/Tests/EditMode/` bao phủ BFS, phá thùng, đường hầm, thang máy, vùng tối, cổng màu, khay 7 ô, điều kiện thắng thua và xác thực toàn bộ JSON trong `Assets/Resources/Levels/`.
3. Không commit các thư mục sinh tự động gồm `Library/`, `Temp/`, `Logs/`, `UserSettings/` và `Builds/`. Chia commit gọn theo từng cột mốc.
4. Cập nhật `docs/AI_LOG.md` sau mỗi cột mốc gồm yêu cầu chính, kết quả AI tạo ra và phần kiểm tra thực tế.
