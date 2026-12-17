# Car Match

Bản dựng lại gameplay lõi của **Car Match** bằng Unity `6000.6.11f1` (WebGL), tách hoàn toàn logic luật chơi khỏi tầng hiển thị Unity và lưu toàn bộ màn chơi dưới dạng file JSON độc lập.

- **Mã nguồn:** https://github.com/DeM3n/CarMatch
- **Bản chơi WebGL (itch.io):** https://dem3n.itch.io/la-316328-builder-lytrungquan
- **Nhật ký sử dụng AI:** [docs/AI_LOG.md](docs/AI_LOG.md)
- **Tài liệu thiết kế (GDD):** [docs/GDD.md](docs/GDD.md)

## 1. Bạn chọn game nào, và vì sao?

Tôi chọn **Car Match**. Lý do chính là luật chơi của game dễ hiểu ngay từ lần nhìn đầu tiên (tìm đường thoát ra khỏi bãi đỗ, gom bộ 3 cùng màu vào khay 7 ô), đồng thời chủ đề bãi đỗ xe cho phép tôi dễ dàng hình dung và mở rộng thêm nhiều cơ chế mới gắn với thực tế như thùng gỗ chặn đường, đường hầm tự xoay, thang máy đỗ xe nhiều tầng, tầng hầm mất điện kèm công tắc đèn và cổng soát vé theo màu.

## 2. Bạn làm được gì, chưa làm được gì?

**Đã làm được:**
- Hoàn thiện trọn bộ hệ thống lõi của game: tìm đường BFS 4 hướng xuống làn thoát cạnh dưới (và lối thoát riêng qua cổng màu ở 3 biên tường), khay chứa 7 ô tự dồn nhóm cùng màu, xóa bộ 3, xử lý bấm nhanh an toàn bằng cơ chế đặt chỗ trước, đầy đủ 3 trạng thái Thắng, Thua và Chơi lại ở mọi thời điểm.
- Tách tầng logic thuần C# (`CarMatch.Core`, không tham chiếu `UnityEngine`) đi kèm 38 bài kiểm thử tự động EditMode và bộ giải tự động `LevelSolver` kiểm chứng tính giải được của mọi màn.
- Xây dựng 5 màn chơi tăng dần độ khó lưu hoàn toàn bằng JSON tại `Assets/Resources/Levels/`, nạp động qua `Resources.LoadAll<TextAsset>("Levels")`. Thêm `level_06.json` là game tự nhận mà không cần sửa bất kỳ file `.cs` nào.
- Xây dựng thêm công cụ trực quan `Tools/Car Match/Level Designer` ngay trong Unity Editor để vẽ lưới, tạo thang máy và vùng tối hình bất kỳ (chữ L, chữ T), kiểm tra cân bằng chia hết cho 3, chạy giải thử và xuất thẳng file JSON.

**Chưa làm được:**
- Thiếu âm thanh (SFX/BGM) và các hiệu ứng cảm giác chạm (game feel như hạt nổ, rung nhẹ khi xóa bộ 3).
- Thiếu các vật phẩm hỗ trợ (booster như hoàn tác nước đi, xáo màu xe, hoặc hút nhanh 1 bộ 3).
- Thiếu cơ chế biến thể màn khi thua: hiện tại khi người chơi thua và bấm chơi lại thì bàn chơi giữ nguyên bố cục màu cũ, chưa tự động đổi sang một biến thể màu khác của cùng màn đó để giảm cảm giác lặp lại.

## 3. Màn 5 khó hơn màn 1 ở chỗ nào? Bạn tăng độ khó bằng cách nào?

Màn 1 chỉ là màn nhập môn đơn giản để người chơi mới làm quen với luật di chuyển và khay 7 ô, còn màn 5 là màn tổng hợp toàn bộ các cơ chế đã giới thiệu ở các màn trước trên kích thước bàn lớn nhất.

Cách tăng độ khó theo từng bước:
- **Mở rộng quy mô và áp lực khay 7 ô:** từ lưới `4x4` với 3 màu và 12 xe ở màn 1 lên lưới `7x7` với 6 màu và 60 xe ở màn 5. Khi có 6 màu trên khay 7 ô, chỉ cần chọn sai thứ tự vài xe là khay rất nhanh bị kẹt.
- **Tăng dần cơ chế và thông tin ẩn:** màn 2 thêm tường chia luồng, thùng gỗ giấu xe bên trong và đường hầm; màn 3 thêm thang máy đỗ nhiều tầng; màn 4 thêm vùng tối khóa xe buộc phải giải phóng ô công tắc đèn trước; màn 5 kết hợp tất cả cùng đường hầm tự xoay theo chiều kim đồng hồ và 2 cổng thoát riêng theo màu ở biên trái và phải.
- **Kiểm soát độ công bằng bằng `LevelSolver`:** mọi màn đều được kiểm tra bằng bộ giải tự động để đảm bảo 100% giải được và có độ thử thách tăng dần thay vì gây bế tắc vô lý.

## 4. Nếu có thêm 1 tuần, bạn làm gì trước tiên?

1. **Âm thanh và game feel (ưu tiên 1):** thêm hiệu ứng âm thanh khi bấm xe, khớp bộ 3, vỡ thùng, bật đèn, thắng/thua cùng hiệu ứng hạt và phản hồi rung nhẹ để trải nghiệm chơi liền mạch hơn.
2. **Vật phẩm hỗ trợ và biến thể màn khi thua (ưu tiên 2):** thêm các booster cơ bản (`Undo`, `Shuffle` đổi màu xe trên bãi) và cơ chế tự hoán vị bảng màu (đồng bộ cả cổng màu) khi người chơi thua và thử lại để mỗi lượt chơi lại có cảm giác mới mẻ mà vẫn giữ nguyên tính giải được.
3. **Tinh chỉnh giao diện di động (ưu tiên 3):** tối ưu tỷ lệ hiển thị và vùng bấm cho nhiều khung hình điện thoại khác nhau trên bản WebGL.

## Cách chạy và thêm màn mới không sửa code

- Mở dự án bằng Unity `6000.6.11f1`, mở scene `Assets/_Project/Scenes/Main.unity` và nhấn Play.
- Chạy kiểm thử tự động: mở `Window > General > Test Runner` (tab `EditMode`) và chọn `Run All`.
- Thêm màn mới không sửa code: thả file JSON mới vào `Assets/Resources/Levels/` (hoặc mở `Tools > Car Match > Level Designer`, vẽ màn, bấm `Validate & Solve` rồi bấm `Save`).
