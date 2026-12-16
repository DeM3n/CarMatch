# Game Design Document (GDD) — Car Match

> **Tên dự án / Repository:** `Car Match` (`DeM3n/CarMatch`)  
> **Thể loại:** Traffic Escape × Triple-Match Puzzle (2D Top-Down)  
> **Nền tảng mục tiêu:** WebGL (chơi trực tiếp trên trình duyệt desktop & mobile)  
> **Engine:** Unity `6000.6.11f1` (2D URP)  
> **Phong cách hình ảnh:** Tối giản bằng khối màu hình học (Geometric Minimalist), rõ ràng, dễ đọc trạng thái ngay lập tức.

---

## 1. Tổng quan & Mục tiêu Assignment

Dự án tái hiện lối chơi cốt lõi của **Car Match** theo đúng các tiêu chí của bài tập:
1. **Đúng luật chơi cốt lõi:** Thoát xe khỏi bãi đỗ có đường mở → đưa vào khay chứa giới hạn → ghép 3 xe cùng màu để xóa. Có đủ trạng thái **Thắng**, **Thua**, và nút **Chơi lại**.
2. **5 màn chơi khó dần, hoàn toàn Data-Driven:** Dữ liệu từng màn lưu tách biệt dưới dạng file JSON trong `Assets/Resources/Levels/`. Muốn thêm màn thứ 6, chỉ cần tạo file `level_06.json` đặt vào thư mục này — **không cần sửa bất kỳ dòng code nào**.
3. **Chơi được trên Web (WebGL):** Điều khiển bằng chuột/chạm mượt mà, bố cục dọc 9:16 tự thích ứng màn hình trình duyệt.
4. **Hồ sơ nộp bài đầy đủ:** Bản build chơi được trên web, mã nguồn công khai trên GitHub (`https://github.com/DeM3n/CarMatch`), `README.md` 1 trang trả lời 4 câu hỏi, và nhật ký sử dụng AI (`docs/AI_LOG.md`).

---

## 2. Luật chơi Cốt lõi (Core Gameplay Rules)

### 2.1. Bàn chơi (Parking Grid & Exit Road)
- Bàn chơi là một lưới 2D kích thước `W × H` (bãi đỗ xe), được bao quanh bởi **Làn đường thoát (Outer Exit Road)** ở viền ngoài.
- Mỗi ô `(x, y)` trên lưới có thể chứa:
  - `Empty` — ô đường trống, xe khác có thể đi qua để thoát ra viền.
  - `Car` — một chiếc xe có màu sắc (`ColorId`), có thể có trạng thái đặc biệt (`Mystery`).
  - `Wall` — tường/chướng ngại cố định, không thể đi xuyên qua hay phá vỡ.
  - `Crate` — thùng gỗ chắn đường (vỡ khi một xe đứng ở 4 ô kề cạnh rời đi).
  - `Tunnel` — cửa hầm chứa một hàng đợi (queue) các xe ẩn; khi ô cửa hầm phía trước hướng xuất hầm trống, xe tiếp theo tự động chui ra ô đó.

### 2.2. Luật mở đường & Di chuyển xe (Open-Path Rule)
- Một xe tại ô `(x, y)` **có thể chọn để thoát (Movable / Unlocked)** khi và chỉ khi tồn tại đường đi 4 hướng (Lên, Xuống, Trái, Phải) qua các ô `Empty` nối từ ô xe đó tới **biên ngoài của lưới** (tức là chính xe nằm ở viền lưới `x == 0`, `x == W-1`, `y == 0`, `y == H-1`, hoặc kề với 1 chuỗi ô `Empty` dẫn ra viền lưới).
- **Trạng thái trực quan:**
  - Xe **mở đường (Movable):** màu sáng rõ, có viền trắng/highlight nhẹ, hover phóng to nhẹ.
  - Xe **bị vây (Blocked):** màu tối/mờ hơn (`dimmed`), khi bấm vào sẽ rung ngang (shake feedback) báo hiệu chưa thể ra.
- **Hành động khi bấm chọn xe hợp lệ:**
  1. Ô của xe trên lưới lập tức trở thành `Empty` về mặt logic (hoặc ngay khi bắt đầu rời ô), đồng thời kích hoạt:
     - Kiểm tra các `Crate` ở 4 ô kề cạnh → phá vỡ `Crate` thành `Empty`.
     - Kiểm tra các `Tunnel` có ô xuất hầm vừa trống → đẩy xe kế tiếp từ hàng đợi ra ô xuất hầm.
     - Cập nhật lại trạng thái `Movable / Blocked` cho toàn bộ xe còn lại (đồng thời lật mở màu thật cho xe `Mystery` nếu xe đó vừa có đường thoát!).
  2. Xe chạy mượt theo đường đi ngắn nhất (BFS) ra viền bãi đỗ rồi tiến vào **Khay chứa (Holding Tray)**.

### 2.3. Khay chứa & Cơ chế Ghép 3 (7-Slot Holding Tray & Match-3)
- Khay chứa nằm cố định ở phía dưới màn hình, có sức chứa cố định **7 ô** (`maxTraySlots = 7`).
- **Quy tắc chèn xe vào khay (Auto-Grouping):**
  - Nếu trong khay đã có sẵn xe cùng màu `C`, xe mới sẽ được chèn **ngay sau xe cùng màu cuối cùng** trong khay; các xe phía sau tự động trượt sang phải 1 ô.
  - Nếu chưa có màu `C` trong khay, xe đi vào ô trống đầu tiên bên phải.
- **Quy tắc ghép 3 (Triple-Match):**
  - Ngay khi có **3 xe cùng màu liên tiếp** trong khay (và cả 3 xe đã vào vị trí), bộ 3 này phát sáng + thu nhỏ/biến mất khỏi khay.
  - Các xe bên phải tự động dồn sang trái để lấp chỗ trống.
- **Quy tắc chống lỗi thao tác nhanh (Input Buffer / Reservation):**
  - Slot trong khay được đặt chỗ (reserve) ngay khi người chơi bấm chọn xe, cho phép bấm liên tiếp mượt mà mà không làm vượt quá 7 ô.
  - Đánh giá điều kiện **Thua** chỉ thực hiện sau khi các xe đang bay vào khay đã hạ cánh và mọi bộ 3 hợp lệ đã được xóa.

### 2.4. Điều kiện Thắng & Thua (Win / Lose Conditions)
- **Thắng (WIN):**
  - Tổng số xe còn lại trên lưới = `0`, tổng số xe còn trong các `Tunnel` = `0`, và số xe trong khay = `0`.
  - Hiển thị bảng **Level Complete** với các nút: **Next Level** (nếu còn màn kế tiếp) và **Replay**.
- **Thua (LOSE):**
  - **Trường hợp 1 — Đầy khay (Tray Jam):** Cả 7 ô trong khay đều đã có xe, không còn xe nào đang xử lý match-3, và không có bộ 3 cùng màu nào trong khay.
  - **Trường hợp 2 — Bế tắc (Gridlock / Deadlock):** Còn xe trên bàn chơi nhưng không có bất kỳ xe nào có đường thoát hợp lệ.
  - Hiển thị bảng **Game Over** (ghi rõ lý do: *"Khay chứa đã đầy!"* hoặc *"Không còn đường thoát!"*) với nút **Retry (Chơi lại)**.
- **Nút Chơi lại (Restart):** Luôn hiện sẵn trên thanh HUD phía trên trong suốt màn chơi để người chơi reset màn ngay lập tức.

---

## 3. Bảng màu & Ngôn ngữ hình ảnh (Simple Colored Blocks)

Theo yêu cầu đề bài (*"Không cần hình ảnh đẹp, khối màu đơn giản là đủ"*), game dùng các khối hình chữ nhật bo góc (hoặc sprite hình học tạo trực tiếp trong Unity) kết hợp bảng màu tương phản cao (Colorblind-friendly hơn bằng cách thêm ký hiệu/số nhỏ hoặc icon hình học tùy chọn):

| `ColorId` | Tên màu | Mã Hex đề xuất | Ký hiệu phụ (tùy chọn) |
| :--- | :--- | :--- | :--- |
| `Red` | Đỏ san hô | `#E74C3C` | `●` |
| `Blue` | Xanh dương | `#3498DB` | `■` |
| `Green` | Xanh lá | `#2ECC71` | `▲` |
| `Yellow` | Vàng nắng | `#F1C40F` | `◆` |
| `Purple` | Tím oải hương | `#9B59B6` | `★` |
| `Orange` | Cam tươi | `#E67E22` | `✚` |

- **Xe:** Khối bo góc màu chủ đạo + phần kính chắn gió/mái sáng nhẹ để nhận diện ngay là chiếc xe từ góc nhìn trên xuống.
- **Tường (`Wall`):** Khối xám đậm `#34495E` có gạch chéo.
- **Thùng gỗ (`Crate`):** Khối nâu `#A67C52` có chữ `X` và viền đậm.
- **Đường hầm (`Tunnel`):** Khối đen/xám `#1E272E` có mũi tên chỉ hướng xuất hầm và con số hiển thị **số xe còn lại trong hầm**.
- **Xe ẩn màu (`Mystery`):** Khi bị chặn hiển thị màu xám nhạt `#95A5A6` kèm dấu `?`; ngay khi có đường thoát lập tức lật sang màu thật.

---

## 4. Thiết kế 5 Màn chơi Khó dần (Level Progression)

> **Ràng buộc toán học bắt buộc cho MỌI màn:** Tổng số xe của từng màu (trên bàn chơi + trong mọi `Tunnel` + các tầng trong `Elevator`) **phải luôn chia hết cho 3** (`count(color) % 3 == 0`).

| Màn | Tên màn | Kích thước lưới | Số màu | Tổng số xe | Cơ chế mới giới thiệu | Mục tiêu thiết kế |
| :---: | :--- | :---: | :---: | :---: | :--- | :--- |
| **1** | Bãi Đỗ Đầu Tiên | `4 × 4` | 3 | 12 (4 bộ) | Core loop: mở đường & ghép 3 | Giúp người chơi hiểu luật tương tác ngay trong 15 giây đầu, khó thua. |
| **2** | Hầm Ngầm Và Thùng Gỗ | `5 × 5` | 4 | 18 (6 bộ) | **Tunnel (Đường hầm)** + **Crate (Thùng gỗ)** | Giới thiệu phá thùng gỗ kề cạnh và đường hầm nhả xe mới khi ô cửa hầm trống. |
| **3** | Thang Máy Tầng Hầm | `5 × 5` | 5 | 27 (9 bộ) | **Car Elevator (`3×3` nhiều tầng)** + **Tunnel (`Up`)** + **Wall** | Sàn thang máy `3×3` chứa 2 tầng hầm xe bên dưới kết hợp đường hầm hướng lên; dọn sạch sàn `3×3` để lấy tầng xe mới lên. |
| **4** | Tầng Hầm Mất Điện | `6 × 5` | 5 | 24 (8 bộ) | **Dark Zone & Light Switch (Khu tối & Công tắc đèn)** + Tunnel (`Left`) + Crate | Khu vực tầng hầm bên phải mất điện (tối đen, ẩn màu & khóa tương tác); giải phóng xe đè lên ô Công tắc đèn để bật sáng toàn khu vực. |
| **5** | Giờ Cao Điểm | `6 × 6` | 6 | 30 (10 bộ) | **Cổng Soát Vé Theo Màu (`ColorGate`)** + tổng hợp tất cả | Kết hợp đủ Wall + Crate + Tunnel (`Right`) + Elevator (`2×2`) + DarkZone/LightSwitch + 2 ColorGate (`Red`, `Orange`); thử thách tổng hợp cao nhất. |

---

## 5. Extra Mechanics — Chủ đề Bãi Đỗ Xe (Potential / Stretch Goals)

> **Phạm vi ưu tiên:** Các cơ chế dưới đây đều bám sát chủ đề **quản lý bãi đỗ xe / hầm gửi xe** (**Potential / Stretch Goals**), chỉ cân nhắc triển khai **sau khi hoàn thiện 100% Core MVP** (đúng luật Car Match, 5 màn data-driven chạy ổn định trên WebGL). Toàn bộ cấu hình mở rộng dùng **optional fields trong JSON** để giữ tương thích ngược 100% với 5 màn cơ bản.

### 5.1. Hệ thống Kiểm soát & Vật cản Bãi đỗ (Parking Lot Mechanics)
- **Trạm Kiểm Soát / Thanh Chắn Barrier (`Checkpoint / Boom Barrier`):**
  - Thanh chắn sọc đỏ–trắng chặn 1 ô đường đi hoặc cửa ra của một phân khu bãi đỗ.
  - *Biến thể đếm lượt (Toll Counter):* Thanh chắn hiển thị số lượt (ví dụ `3`). Mỗi khi có 1 xe rời bãi (hoặc mỗi lần ghép thành công 1 bộ 3), bộ đếm giảm `1`; khi về `0` thanh chắn tự nâng lên mở đường vĩnh viễn.
  - *Biến thể đóng/mở luân phiên (Alternating Gate):* Thanh chắn đóng–mở xen kẽ sau mỗi lượt chọn xe (`Open ↔ Closed`), buộc người chơi canh đúng nhịp để cho xe chạy qua trạm.
- **Trạm Quẹt Thẻ Từ / Cổng Vé (`Keycard Booth & Card Gate`):**
  - Một chiếc xe trên bãi mang biểu tượng **Thẻ từ / Vé VIP (`ticketId`)** gắn liền với một **Cổng Quẹt Thẻ** đang khóa khu vực đỗ sâu bên trong.
  - Khi người chơi điều xe mang thẻ thoát ra ngoài (mô phỏng hành động quẹt thẻ tại trạm), Cổng Quẹt Thẻ tương ứng bật đèn xanh và mở khóa toàn bộ làn xe phía sau.
- **Làn Đường Một Chiều (`One-Way Parking Lane`):**
  - Ô nền vẽ mũi tên sơn vàng (`Up / Down / Left / Right`) giống phân luồng hầm gửi xe: xe chỉ được phép đi qua hoặc rời khỏi ô theo đúng chiều mũi tên (ảnh hưởng trực tiếp tới BFS tìm đường thoát).
- **Xe Bị Khóa Bánh (`Wheel Clamp / Parking Ticket Lock`):**
  - Xe đỗ sai quy định bị bảo vệ kẹp khóa bánh với bộ đếm `clampTurns` (ví dụ `2`). Người chơi phải ghép thành công `N` bộ 3 (như nộp phí giải tỏa) hoặc giải phóng các xe kề bên để tháo khóa trước khi xe chạy ra được.
- **Thang Máy Đỗ Xe Nhiều Tầng (`Car Elevator / Parking Lift`):**
  - Phiên bản đậm chất bãi đỗ hiện đại của `Tunnel`: đặt ngay giữa bãi, mỗi khi xe trên sàn thang máy rời đi, thang máy nháy đèn rồi nâng chiếc xe tiếp theo từ tầng hầm B1/B2 lên đúng ô đó.
- **Cổng Soát Vé Theo Màu (`Color-Coded Toll Gate`):**
  - Một ô lối ra ở viền bãi đỗ gắn đèn màu cụ thể (ví dụ chỉ cho xe `Blue` đi qua); các xe màu khác muốn thoát phải đi vòng sang lối ra tự do khác.
- **Cọc Tiêu / Rào Chắn Bảo Trì (`Traffic Cone / Bollard — Multi-Hit`):**
  - Mở rộng của `Crate` theo đúng theme bãi đỗ: khu vực đang bảo trì đặt cọc tiêu cam–trắng (`hp = 1..2`), được dọn đi khi các xe đỗ kế bên lần lượt rời bãi.

### 5.2. Công cụ Điều phối Bãi đỗ (Parking-Themed Boosters)
- **Lùi Xe (`Reverse / Undo`):** Cho chiếc xe vừa chạy xuống khay lùi về đúng ô đỗ cũ trên bãi (dựa trên `BoardSnapshot` ở tầng Core; giới hạn `1–3` lần/màn).
- **Xe Cứu Hộ / Xe Cẩu (`Tow Truck / Magnet`):** Điều xe cứu hộ bốc trực tiếp `1–2` xe cùng màu với nhóm đang có trong khay (bất kể bị kẹt sâu bên trong) để chốt ngay bộ 3 giải phóng khay.
- **Ô Đỗ Tạm Nhân Viên (`Valet VIP Bay`):** Mở thêm `1` ô đỗ tạm bên lề (`+1 temp slot`) để nhân viên Valet giữ hộ 1 xe từ khay khi khay chạm ngưỡng nguy hiểm `6/7`.
- **Điều Phối Lại Bãi (`Valet Re-Park / Shuffle`):** Sắp xếp lại màu sắc giữa các xe còn trên bãi (giữ nguyên tổng số xe mỗi màu và trạng thái các trạm kiểm soát) để tháo thế bí.

### 5.3. Không khí Bãi đỗ & Trải nghiệm Nâng cao (Atmosphere & Polish)
- **Chuỗi Thoát Kẹt (`Rush Hour Combo`):** Ghép nhiều bộ 3 liên tiếp tạo combo kèm hiệu ứng âm thanh đặc trưng bãi đỗ (tiếng *bíp* quẹt thẻ, tiếng thanh chắn nâng lên, tiếng động cơ ngắn).
- **Xếp Hạng Điều Phối (`Valet Rating 1–3 ★`):** Chấm sao dựa trên độ gọn gàng khi giải tỏa bãi (không bấm nhầm xe bị chặn nhiều lần, không cần gọi xe cứu hộ).
- **Nhân Viên Điều Phối Gợi Ý (`Parking Marshal Hint`):** Highlight xe an toàn nên cho ra tiếp theo nếu người chơi đứng yên lâu.
- **Chế Độ Biển Số / Ký Hiệu (`License Plate / Colorblind Mode`):** Cho phép bật/tắt ký hiệu `● ■ ▲ ◆ ★ ✚` hoặc mã ngắn (`A/B/C`) trên nóc xe để hỗ trợ người chơi phân biệt màu.

### 5.4. Minh họa mở rộng JSON Schema (Tùy chọn cho Màn 6+)
```json
"checkpoints": [
  { "x": 2, "y": 1, "mode": "Counter", "unlockAfterMatches": 2 },
  { "x": 4, "y": 2, "mode": "Alternating", "startOpen": false }
],
"ticketGates": [
  { "x": 3, "y": 3, "ticketId": "VIP_A" }
],
"oneWayLanes": [
  { "x": 1, "y": 2, "direction": "Right" }
]
```
*(Nếu file màn chơi không khai báo các mảng trên — như 5 màn cơ bản — game tự coi là rỗng và vận hành bình thường.)*

---

## 6. Thiết kế Data-Driven (JSON Level Schema)

### 6.1. Cơ chế nạp màn không cần sửa code
- Tất cả file màn chơi đặt tại: `Assets/Resources/Levels/` với quy ước đặt tên `level_01.json`, `level_02.json`, ..., `level_05.json`.
- Khi khởi động, `LevelRepository` gọi `Resources.LoadAll<TextAsset>("Levels")`, parse JSON bằng `JsonUtility` (hoặc `Newtonsoft.Json`), sau đó sắp xếp tăng dần theo trường `levelId`.
- **Thêm màn thứ 6:** Chỉ cần tạo file `Assets/Resources/Levels/level_06.json` theo đúng schema bên dưới (không chỉnh sửa bất kỳ script C# hay danh sách hardcoded nào). Menu chọn màn và luồng `Next Level` tự động nhận diện màn 6.

### 6.2. JSON Schema chuẩn cho mỗi màn chơi
```json
{
  "levelId": 1,
  "levelName": "Bai Do Dau Tien",
  "width": 4,
  "height": 4,
  "trayCapacity": 7,
  "cars": [
    { "x": 0, "y": 0, "color": "Red", "isMystery": false },
    { "x": 1, "y": 0, "color": "Blue", "isMystery": false }
  ],
  "walls": [
    { "x": 2, "y": 2 }
  ],
  "crates": [
    { "x": 1, "y": 2 }
  ],
  "tunnels": [
    {
      "x": 0,
      "y": 3,
      "spawnDirection": "Down",
      "queue": ["Red", "Green", "Blue"]
    }
  ]
}
```
*Quy ước tọa độ:* `(0, 0)` là góc **trên-trái** (`x` tăng sang phải `0..width-1`, `y` tăng xuống dưới `0..height-1`) để khi đọc file JSON khớp tự nhiên với bố cục nhìn thấy trên màn hình. `spawnDirection` nhận một trong 4 giá trị: `"Up"`, `"Down"`, `"Left"`, `"Right"`.

### 6.3. Tự động kiểm tra hợp lệ dữ liệu (Level Validation)
Mỗi khi nạp màn (và có công cụ Editor Menu `Tools/CarMatch/Validate All Levels`), hệ thống tự động kiểm tra:
- Tọa độ mọi thực thể nằm trong `[0..width-1, 0..height-1]` và không chồng chéo nhau.
- Ô xuất hầm (`(x, y) + spawnDirection`) hợp lệ và nằm trong lưới.
- Tổng số xe của từng màu (bao gồm cả `cars` và `tunnels[].queue`) chia hết cho `3` và `> 0`.
- Trạng thái ban đầu có ít nhất 1 xe mở đường (`Movable`).

---

## 7. Kiến trúc Phần mềm (Unity 2D)

Áp dụng mô hình tách biệt rõ ràng **Core Logic (Pure C#)** và **Presentation/View (Unity MonoBehaviour)** để dễ kiểm thử, dễ bảo trì và không phụ thuộc chặt vào Scene:

```text
Assets/
└── _Project/
    ├── Scripts/
    │   ├── Core/                 # Pure C# (không kế thừa MonoBehaviour)
    │   │   ├── Models/           # LevelData, CarModel, CellType, TunnelModel, GameState
    │   │   ├── Logic/            # BoardState, PathFinder (BFS), TrayController, MatchEvaluator
    │   │   └── Validation/       # LevelValidator
    │   ├── Data/                 # LevelRepository (load & sort từ Resources/Levels)
    │   ├── Gameplay/             # MonoBehaviour: GameManager, BoardView, CarView, TrayView, ObstacleView
    │   ├── UI/                   # HUDController, LevelSelectPanel, ResultPopup (Win/Lose)
    │   └── Audio/                # Simple procedural/SFX audio feedback (optional)
    ├── Prefabs/                  # CarPrefab, CellPrefab, WallPrefab, CratePrefab, TunnelPrefab, TraySlotPrefab
    ├── Scenes/
    │   └── Main.unity            # Single-scene gọn nhẹ tối ưu WebGL
    └── Art/                      # Sprites hình học đơn giản (bo góc, icon mũi tên, kính xe)
Assets/Resources/Levels/          # level_01.json .. level_05.json
```

---

## 8. Giao diện & Trải nghiệm người dùng (UI / UX)

- **Tỷ lệ khung hình:** Portrait `9:16` (ví dụ `1080×1920` Canvas Scaler `Scale With Screen Size`), hoạt động tốt trên cả trình duyệt máy tính lẫn điện thoại.
- **Bố cục màn hình chơi (Main Scene):**
  1. **Top Bar (HUD):** Nút `Levels` (mở danh sách chọn nhanh 5 màn), tiêu đề `Level X - Tên màn`, bộ đếm số xe còn lại, nút `Restart` (biểu tượng xoay vòng).
  2. **Center Area (Parking Grid):** Camera tự động fit/căn giữa lưới theo `width × height` của từng màn, có viền đường chạy xung quanh.
  3. **Bottom Area (Holding Tray):** Khay 7 ô nổi bật, cảnh báo viền đỏ/nhấp nháy nhẹ khi khay đạt `6/7` ô để tạo kịch tính.
  4. **Popups:**
     - **Level Select Overlay:** Hiển thị động toàn bộ danh sách màn đọc từ `Resources/Levels/`.
     - **Win Popup:** Thông báo thắng + nút `Next Level` + `Replay`.
     - **Lose Popup:** Thông báo lý do thua + nút `Retry`.

---

## 9. Lộ trình Triển khai (Milestones)

1. **M1 — Setup & Rules (Hoàn tất):** GitHub repo, Unity MCP, `docs/GDD.md`, `GEMINI.md`, `docs/AI_LOG.md`.
2. **M2 — Core Logic & Data Schema:** Viết toàn bộ Pure C# Core (`BoardState`, `PathFinder`, `TrayController`, `LevelValidator`, `LevelRepository`) + Unit Test (EditMode).
3. **M3 — 5 Data-Driven Levels:** Thiết kế & kiểm chứng tính giải được của `level_01.json` → `level_05.json`.
4. **M4 — Gameplay View & UI:** Dựng `Main.unity`, hiển thị lưới/xe/vật cản khối màu, animation chạy theo đường BFS, khay 7 ô tự dồn & ghép 3, HUD, Win/Lose, Level Select.
5. **M5 — Polish, WebGL Build & Nộp bài:** Test chơi hết cả 5 màn + test thử thêm màn 6 không sửa code, build WebGL, deploy chạy trên web, viết `README.md` (trả lời 4 câu) và hoàn thiện `docs/AI_LOG.md`.
