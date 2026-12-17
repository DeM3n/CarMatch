# Tài liệu thiết kế game Car Match

Dự án lưu tại repository `DeM3n/CarMatch`, phát triển trên Unity `6000.6.11f1` (2D URP) cho nền tảng WebGL. Game thuộc thể loại giải đố thoát xe kết hợp ghép 3 từ góc nhìn trên xuống, dùng khối màu hình học đơn giản vẽ bằng code.

## 1. Tổng quan và mục tiêu bài tập

Dự án tái hiện lối chơi chính của Car Match theo 4 yêu cầu của bài tập:

1. Dựng đúng luật chơi chính: đưa xe có đường thoát ra khay chứa giới hạn và ghép 3 xe cùng màu để xóa. Game có đủ màn hình thắng, màn hình thua và nút chơi lại.
2. Thiết kế 5 màn chơi tăng dần độ khó dưới dạng dữ liệu JSON riêng trong `Assets/Resources/Levels/`. Khi thêm file `level_06.json` vào thư mục này, game tự nhận diện màn mới mà không cần sửa code C#.
3. Xuất bản chạy trực tiếp trên trình duyệt web bằng WebGL với bố cục dọc tỷ lệ 9:16, hỗ trợ cả chuột và cảm ứng.
4. Nộp đủ bản build web, mã nguồn công khai tại `https://github.com/DeM3n/CarMatch`, file `README.md` dài một trang trả lời 4 câu hỏi và nhật ký dùng AI tại `docs/AI_LOG.md`.

## 2. Luật chơi cốt lõi

### 2.1. Bãi đỗ xe và các thành phần trên lưới

Bãi đỗ là một lưới 2D kích thước `width` nhân `height`, nằm trên một mặt phẳng đường nhựa liền mạch. Ba cạnh trên, trái và phải là tường kín. Chỉ cạnh dưới (`y == height - 1`) mở lối thoát dẫn thẳng xuống khay chứa.

Mỗi ô `(x, y)` trên lưới có một trạng thái cơ bản:

- `Empty`: ô đường trống mà xe khác có thể chạy qua.
- `Car`: một xe mang màu sắc cố định, có thể gắn thêm thuộc tính ẩn màu `isMystery`.
- `Wall`: tường bê tông cố định, chặn đường đi và không thể phá. Các ô tường liền kề tự dính liền thành một khối không khe hở.
- `Crate`: thùng gỗ chắn đường có thể chứa một xe ẩn màu (`hiddenColor`) bên trong. Khi một xe ở 4 ô kề cạnh rời đi, thùng vỡ và mở ra chiếc xe bên trong tại đúng ô đó (hoặc thành `Empty` nếu thùng rỗng).
- `Tunnel`: cửa hầm chứa hàng đợi màu xe. Khi ô xuất hầm theo hướng `spawnDirection` (`Up`, `Down`, `Left`, `Right`) trống, hầm đẩy chiếc xe kế tiếp ra ô đó. Khi bật `rotateClockwiseOnSpawn`, sau mỗi lần đẩy xe ra, hầm tự xoay hướng theo chiều kim đồng hồ sang hướng hợp lệ tiếp theo và bỏ qua các hướng hướng vào tường, biên lưới, cổng màu, hầm khác hay sàn thang máy.
- `ColorGate`: cổng soát vé theo màu, chỉ cho xe trùng màu `allowedColor` đi xuyên qua và chặn các xe màu khác. Khi đặt ở biên trên, trái hoặc phải, `ColorGate` mở một lối thoát riêng ngay trên tường cho đúng màu xe đó.

Ngoài các ô đơn lẻ, bãi đỗ hỗ trợ hai loại vùng phủ nhiều ô:

- `Elevator`: sàn thang máy gồm một hoặc nhiều ô dính liền nhau 4 hướng (hình chữ nhật, chữ L, chữ T...) chứa danh sách các tầng hầm `floors`. Khi toàn bộ các ô thuộc sàn trống sạch, thang máy hạ xuống và đưa loạt xe của tầng tiếp theo lên sàn.
- `DarkZone`: khu vực mất điện gồm một hoặc nhiều ô dính liền nhau 4 hướng gắn với một ô công tắc đèn `(switchX, switchY)`. Khi đèn tắt, toàn bộ xe trong vùng tối bị ẩn màu và khóa không cho bấm. Khi ô công tắc trống, đèn bật sáng và mở khóa toàn bộ xe bên trong. Một màn có thể chứa nhiều `DarkZone` độc lập, tự động ghép cặp bằng màu và số (`SW #N` ứng với `DARK #N`).

### 2.2. Luật mở đường và di chuyển xe

Một xe tại `(x, y)` chọn được khi xe không bị khóa bởi vùng tối và tồn tại đường đi 4 hướng qua các ô `Empty` hoặc `ColorGate` cùng màu nối tới cạnh dưới (`y == height - 1`) hoặc tới một `ColorGate` cùng màu nằm trên biên trên, trái hoặc phải.

Xe chọn được hiển thị màu sáng với viền trắng bao quanh. Xe bị chặn hiển thị màu tối hơn và rung ngang khi người chơi bấm vào. Nếu người chơi bấm vào xe đang nằm trong vùng tối chưa bật đèn, khung công tắc đèn nhấp nháy để báo vị trí cần giải phóng.

Khi người chơi bấm chọn một xe hợp lệ, hệ thống thực hiện theo 2 bước:

1. Tầng lõi xóa xe khỏi lưới, đặt chỗ ngay một ô trong khay, phá các `Crate` ở 4 ô kề cạnh, đẩy xe mới từ các `Tunnel` có cửa trống, nâng tầng mới cho `Elevator` vừa trống sạch, bật đèn cho `DarkZone` có công tắc vừa trống, rồi tính lại trạng thái mở đường cho mọi xe còn lại.
2. Tầng hiển thị cho xe chạy dọc đường đi ngắn nhất do thuật toán BFS tìm được, xoay đầu theo hướng chạy ra làn thoát phía dưới, rồi trượt vào ô khay đã đặt chỗ.

### 2.3. Khay chứa 7 ô và cơ chế ghép 3

Khay chứa nằm cố định phía dưới màn hình với sức chứa đọc từ `trayCapacity` (mặc định 7 ô).

Khi một xe được đặt chỗ vào khay, nếu khay đã có xe cùng màu, xe mới chèn ngay sau xe cùng màu cuối cùng và đẩy các xe phía sau sang phải 1 ô. Nếu chưa có màu đó, xe đi vào ô trống đầu tiên bên phải.

Khi có đủ 3 xe cùng màu đều đã chạy tới vị trí trong khay, cả 3 xe biến mất và các xe còn lại dồn sang trái. Việc đặt chỗ trước giúp người chơi bấm nhanh nhiều xe liên tiếp mà không vượt quá sức chứa khay. Nếu xe thứ 7 hoàn thành một bộ 3, hệ thống chờ xe đó hạ cánh và xóa bộ 3 thay vì báo thua sớm.

### 2.4. Điều kiện thắng, thua và chơi lại

- Người chơi thắng khi không còn xe trên bãi, trong các `Tunnel`, trong các tầng `Elevator` và trong khay. Màn hình thắng hiện nút chuyển màn kế tiếp và nút chơi lại.
- Người chơi thua trong hai trường hợp: cả 7 ô khay đều đã hạ cánh mà không tạo thành bộ 3 nào, hoặc còn xe trên bãi nhưng không còn xe nào có đường thoát. Màn hình thua ghi rõ nguyên nhân và hiện nút chơi lại.
- Thanh HUD phía trên luôn có nút `RESTART` để đặt lại màn hiện tại ở mọi lúc.

## 3. Bảng màu và hình ảnh

Game không dùng tài nguyên bên ngoài. Lớp `ProceduralSpriteLibrary` tự sinh các sprite hình học đơn giản lúc chạy. Mỗi xe hiển thị thêm một chữ cái viết tắt màu trên nóc để hỗ trợ phân biệt màu sắc.

| `CarColor` | Tên màu | Mã màu Hex | Chữ cái trên nóc |
| :--- | :--- | :--- | :---: |
| `Red` | Đỏ | `#E74C3C` | `R` |
| `Blue` | Xanh dương | `#3498DB` | `B` |
| `Green` | Xanh lá | `#2ECC71` | `G` |
| `Yellow` | Vàng | `#F1C40F` | `Y` |
| `Purple` | Tím | `#9B59B6` | `P` |
| `Orange` | Cam | `#E67E22` | `O` |

Các vật thể khác dùng hình khối nhận diện trực tiếp:

- Xe là khối chữ nhật bo góc có phần mái sáng màu và hai đèn pha phía trước.
- Tường là khối xám đậm kẻ sọc chéo, tự nối liền khi đặt cạnh nhau.
- Thùng gỗ là khối nâu vẽ dấu `X` sáng màu.
- Đường hầm là khối tối có mũi tên vàng chỉ hướng xuất hầm và con số đếm xe còn lại.
- Sàn thang máy là khối ghép liền mạch có viền xanh sáng bọc các cạnh ngoài cùng kèm nhãn `ELEV xN` hiển thị số tầng hầm còn lại.
- Vùng tối phủ lớp đen mờ ghép liền mạch kèm nhãn `LIGHTS OFF` liên kết với ô `LIGHT SW` (khi màn có từ 2 vùng tối trở lên, mỗi cặp dùng màu viền và số riêng `DARK #N` / `SW #N`).
- Cổng màu có viền và thanh chắn mang đúng màu xe được phép đi qua cùng nhãn `GATE R` hoặc `GATE O`.

## 4. Thiết kế 5 màn chơi

Tổng số xe của từng màu trong mỗi màn, tính gộp trên bãi, trong mọi `Crate` chứa xe, trong mọi `Tunnel` và trong mọi tầng `Elevator`, phải chia hết cho 3. Kích thước lưới tối đa là `7 × 7`.

| Màn | Tên màn | Lưới | Số màu | Tổng xe (bộ 3) | Cơ chế xuất hiện | Mục tiêu thiết kế |
| :---: | :--- | :---: | :---: | :---: | :--- | :--- |
| 1 | Bãi Đỗ Đầu Tiên | `4 × 4` | 3 | 12 (4) | Luật cơ bản mở đường và ghép 3 | Giúp người chơi nắm cách bấm xe, ghép 3 và lối thoát dưới. |
| 2 | Hầm Ngầm Và Thùng Gỗ | `6 × 6` | 4 | 36 (12) | 2 đường hầm, 4 thùng gỗ chứa xe, 6 tường | Tường chia bãi thành các hành lang hẹp, kết hợp phá thùng mở xe ẩn và 2 hầm nhả xe. |
| 3 | Thang Máy Tầng Hầm | `6 × 6` | 5 | 45 (15) | Thang máy `3 × 3` có 2 tầng hầm, 2 đường hầm, 6 tường, 2 thùng gỗ chứa xe | Buộc người chơi dọn sạch từng tầng trên sàn thang máy giữa bãi để lấy các màu còn thiếu bên dưới. |
| 4 | Tầng Hầm Mất Điện | `7 × 6` | 5 | 48 (16) | Vùng tối `3 × 3` kèm công tắc đèn, 3 đường hầm, 8 tường, 4 thùng gỗ chứa xe | Tường ngăn đôi khu sáng và khu tối. Người chơi phải phá thùng mở đường tới công tắc đèn để bật sáng khu bên phải. |
| 5 | Giờ Cao Điểm | `7 × 7` | 6 | 60 (20) | 2 cổng màu ở tường trái (`Red`) và tường phải (`Orange`), 1 đường hầm cố định và 2 đường hầm xoay theo chiều kim đồng hồ, thang máy `3 × 2` có 2 tầng hầm, vùng tối `3 × 2`, 9 tường, 4 thùng gỗ chứa xe | Màn tổng hợp lớn nhất ở kích thước `7 × 7` với đủ 6 màu và toàn bộ cơ chế bãi đỗ. |

## 5. Cơ chế mở rộng theo chủ đề bãi đỗ xe

Các ý tưởng dưới đây là phần mở rộng tiềm năng cho các màn sau (màn 6 trở đi), chỉ triển khai sau khi bản nộp bài 5 màn chạy ổn định trên WebGL. Toàn bộ cấu hình dùng trường tùy chọn trong JSON để giữ tương thích với 5 màn hiện tại.

### 5.1. Vật cản bãi đỗ mở rộng

- Thanh chắn đếm lượt (`Toll Barrier`): chặn một lối đi và hiển thị số lượt còn lại. Mỗi lần người chơi ghép xong 1 bộ 3, số đếm giảm 1 cho đến khi về 0 và thanh chắn mở vĩnh viễn.
- Thanh chắn đóng mở luân phiên (`Alternating Gate`): đổi trạng thái đóng và mở sau mỗi lượt rút xe hợp lệ, buộc người chơi canh nhịp chẵn lẻ.
- Trạm quẹt thẻ từ (`Keycard Booth`): một xe trên bãi mang thẻ tương ứng với một cổng khóa. Khi xe mang thẻ thoát khỏi bãi, cổng tương ứng mở vĩnh viễn.
- Làn đường một chiều (`One-Way Lane`): ô nền vẽ mũi tên cố định hướng đi qua ô trong thuật toán tìm đường BFS.
- Xe bị khóa bánh (`Wheel Clamp`): xe mang bộ đếm khóa. Mỗi bộ Match-3 thành công giảm bộ đếm 1 cho tới khi xe được mở khóa.
- Cọc tiêu bảo trì nhiều lớp (`Multi-Hit Bollard`): mở rộng từ `Crate` với `hp` từ 2 đến 3, cần nhiều xe kề cạnh rời đi mới dọn sạch.

### 5.2. Công cụ hỗ trợ điều phối

- Lùi xe (`Undo`): trả xe gần nhất từ khay về lại ô cũ trên bãi dựa trên bản lưu trạng thái ở tầng lõi.
- Xe cứu hộ (`Tow Truck`): bốc trực tiếp 1 hoặc 2 xe cùng màu với nhóm đang có trong khay để hoàn thành ngay một bộ 3.
- Ô đỗ tạm (`Valet Bay`): mở thêm 1 ô đỗ tạm bên ngoài để giữ 1 xe từ khay khi khay đạt 6 trên 7 ô.
- Điều phối lại bãi (`Shuffle`): hoán đổi màu sắc giữa các xe còn trên bãi nhưng giữ nguyên tổng số xe mỗi màu.

### 5.3. Phản hồi và xếp hạng

- Chuỗi ghép liên tiếp (`Rush Hour Combo`) kèm âm thanh ngắn như tiếng còi, tiếng nâng thanh chắn và tiếng ghép bộ 3.
- Xếp hạng 1 đến 3 sao dựa trên số lần bấm lỗi và số lần dùng công cụ hỗ trợ.
- Gợi ý bước đi (`Hint`) dựa trên bộ giải nhẹ ở tầng lõi khi người chơi dừng thao tác lâu.

### 5.4. Ví dụ trường JSON tùy chọn cho màn mở rộng

```json
"checkpoints": [
  { "x": 2, "y": 1, "mode": "Counter", "unlockAfterMatches": 2 }
],
"ticketGates": [
  { "x": 3, "y": 3, "ticketId": "VIP_A" }
],
"oneWayLanes": [
  { "x": 1, "y": 2, "direction": "Right" }
]
```

## 6. Cấu trúc dữ liệu màn chơi

### 6.1. Cơ chế nạp dữ liệu không sửa code

Mọi màn chơi lưu dưới dạng file JSON trong `Assets/Resources/Levels/` (`level_01.json` đến `level_05.json`). Khi khởi động, `LevelRepository` gọi `Resources.LoadAll<TextAsset>("Levels")`, phân tích JSON bằng `JsonUtility.FromJson<LevelData>` và sắp xếp tăng dần theo `levelId`.

Để thêm màn thứ 6, chỉ cần đặt thêm file `Assets/Resources/Levels/level_06.json` theo đúng cấu trúc bên dưới (hoặc dùng trực tiếp công cụ `Tools/Car Match/Level Designer` trong Unity Editor để vẽ lưới, chạy `Validate & Solve` và xuất file JSON). Danh sách chọn màn và nút chuyển màn kế tiếp tự nhận diện màn mới.

### 6.2. Cấu trúc JSON của một màn chơi

```json
{
  "levelId": 1,
  "levelName": "Bai Do Dau Tien",
  "width": 4,
  "height": 4,
  "trayCapacity": 7,
  "cars": [
    { "x": 1, "y": 0, "color": "Red", "isMystery": false }
  ],
  "walls": [
    { "x": 0, "y": 0 }
  ],
  "crates": [
    { "x": 1, "y": 2 }
  ],
  "tunnels": [
    {
      "x": 0,
      "y": 3,
      "spawnDirection": "Right",
      "queue": ["Red", "Green", "Blue"]
    }
  ],
  "elevators": [
    {
      "x": 1,
      "y": 1,
      "width": 2,
      "height": 2,
      "floors": [
        {
          "cars": [
            { "localX": 0, "localY": 0, "color": "Blue", "isMystery": false }
          ]
        }
      ]
    }
  ],
  "darkZones": [
    {
      "x": 2,
      "y": 1,
      "width": 2,
      "height": 2,
      "switchX": 0,
      "switchY": 2,
      "lockCarsWhileDark": true
    }
  ],
  "colorGates": [
    { "x": 1, "y": 3, "allowedColor": "Red" }
  ]
}
```

Tọa độ `(0, 0)` nằm ở góc trên bên trái, `x` tăng sang phải và `y` tăng xuống dưới. Các mảng `walls`, `crates`, `tunnels`, `elevators`, `darkZones` và `colorGates` có thể bỏ trống nếu màn không dùng.

### 6.3. Kiểm định dữ liệu tự động

Lớp `LevelValidator` và `LevelSolver` kiểm tra màn chơi lúc nạp, qua menu Unity `Tools/Car Match/Validate All Levels` và trực tiếp trong `Tools/Car Match/Level Designer`:

- Tọa độ mọi thực thể nằm trong lưới và không trùng nhau.
- Các ô thuộc cùng một `Elevator` hoặc `DarkZone` phải tạo thành một khối liền nhau 4 hướng và không đè lên vùng cùng loại khác.
- Ô xuất hầm nằm trong lưới và không trùng `Wall`, `Tunnel`, `ColorGate` hay vùng `Elevator`.
- Công tắc của `DarkZone` khóa tương tác không nằm bên trong chính vùng tối đó.
- Tổng số xe mỗi màu trên bãi, trong mọi `Crate` chứa xe, trong mọi `Tunnel` và trong mọi tầng `Elevator` chia hết cho 3.
- Bàn chơi lúc mở màn có ít nhất một xe có đường thoát và vượt qua bộ giải DFS tự động `LevelSolver`.

## 7. Kiến trúc phần mềm

Mã nguồn tách thành 4 assembly riêng biệt, trong đó `CarMatch.Core` bật `"noEngineReferences": true` để tách hoàn toàn logic khỏi Unity.

```text
Assets/
├── Resources/
│   └── Levels/                       # level_01.json .. level_05.json
└── _Project/
    ├── Scenes/
    │   └── Main.unity                # Scene duy nhất cho WebGL
    ├── Scripts/
    │   ├── Core/                     # Pure C# (CarMatch.Core)
    │   │   ├── Models/               # GridPos, CarColor, Direction, CellType, LevelData, CarModel, MoveResult
    │   │   ├── Logic/                # PathFinder, BoardState, TrayController, GameSession
    │   │   └── Validation/           # LevelValidator, LevelSolver
    │   ├── Data/                     # LevelRepository (CarMatch.Data)
    │   ├── Gameplay/                 # VisualPalette, ProceduralSpriteLibrary, CarView, BoardView, TrayView, GameManager
    │   ├── UI/                       # GameHUD (CarMatch.UI)
    │   └── Editor/                   # LevelValidatorMenu, LevelDesignerWindow, MainSceneBuilder (CarMatch.Editor)
    └── Tests/
        └── EditMode/                 # PathFinderTests, BoardMechanicsTests, TrayControllerTests, GameSessionTests, LevelValidatorTests, LevelResourcesTests
```

## 8. Giao diện người dùng

- Khung hình tham chiếu là màn hình dọc `1080 × 1920` dùng `CanvasScaler` chế độ `ScaleWithScreenSize` (`matchWidthOrHeight = 0.5`), giữ cột nội dung ở giữa trên màn hình máy tính và vừa khít trên điện thoại.
- Thanh trên cùng (`TopBar`) chứa nút `LEVELS`, tiêu đề màn chơi, bộ đếm số xe còn lại `CARS: N` và nút `RESTART`.
- Vùng giữa (`BoardViewport`) tự tính kích thước ô để vừa khít lưới từ `4 × 4` đến `7 × 7` trên nền nhựa liền mạch, có 3 tường viền vạch vàng và làn thoát `EXIT ROAD` ở cạnh dưới.
- Vùng dưới (`TrayPanel`) hiển thị khay 7 ô và nhấp nháy viền đỏ khi số xe trong khay đạt 6 ô.
- Hai lớp phủ modal gồm bảng chọn màn sinh động từ danh sách JSON và bảng kết quả thắng hoặc thua.

## 9. Lộ trình triển khai

1. Mốc 1 (Hoàn tất): thiết lập repository GitHub `DeM3n/CarMatch`, cài đặt Unity MCP, viết `docs/GDD.md`, `GEMINI.md` và `docs/AI_LOG.md`.
2. Mốc 2 (Hoàn tất): xây dựng tầng `CarMatch.Core` C# thuần, `LevelValidator`, `LevelRepository` và bộ EditMode unit tests.
3. Mốc 3 (Hoàn tất): thiết kế 5 màn chơi JSON tăng dần độ khó tới `7 × 7` kèm bài test Solver tự động chứng minh cả 5 màn đều hợp lệ và giải được.
4. Mốc 4 (Hoàn tất): dựng `Main.unity`, tầng Gameplay View, sprite hình học tạo bằng code, hoạt ảnh chạy theo đường BFS vào khay 7 ô và UI đầy đủ.
5. Mốc 5 (Hoàn tất): kiểm chứng thêm màn 6 không sửa code bằng `Level Designer`, xuất bản build WebGL khung dọc 9:16 cho `itch.io`, viết `README.md` trả lời 4 câu hỏi và hoàn thiện `docs/AI_LOG.md`.
