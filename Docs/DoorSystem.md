# Door System

Cửa xoay quanh bản lề: mở/đóng bằng tay, khoá cần chìa, khoá chỉ script mở được, và hé cửa bằng script.

## File chính

| File | Vai trò |
|---|---|
| `Environment/Doors/Door.cs` | Interactable: xoay bản lề, phát cue, kiểm tra chìa, hiện phụ đề khi bị khoá |
| `Environment/Doors/DoorLogic.cs` | State machine C# thuần, không biết gì về scene |
| `Environment/Doors/DoorState.cs` | `Closed`, `Open`, `Locked`, `Ajar`. Giá trị được lưu trong scene và prefab nên chỉ thêm vào cuối |
| `Environment/Doors/DoorConfig.cs` | Góc mở, góc hé, thời gian, ease, năm cue |
| `Data/Doors/DoorConfig_Default.asset` | Config mặc định |
| `Prefabs/Interactables/Door_Base.prefab` | Cửa khối đơn giản để đặt vào scene |

## Trạng thái

| Đang ở | Người chơi tương tác | `Unlock()` | `SetAjar()` | `Open()` | `Close()` |
|---|---|---|---|---|---|
| `Locked` | Có chìa: thành `Closed`. Không có: lắc cửa và phụ đề | `Closed` | `Ajar` | `Open` | - |
| `Closed` | `Open` | - | `Ajar` | `Open` | - |
| `Ajar` | `Open` | - | - | `Open` | `Closed` |
| `Open` | `Closed` | - | - | - | `Closed` |

`-` nghĩa là không làm gì và method trả `false`.

- Mở khoá và mở cửa là hai lần tương tác. Chìa không bị trừ khỏi inventory.
- Script mở được cửa khoá mà không cần chìa.
- Người chơi mở cửa đóng thì cánh xoay ra xa họ. Cửa đang hé luôn mở tiếp cùng chiều, để cánh không quét xuyên khung.
- Trong lúc cửa xoay, người chơi không tương tác được. Script vẫn gọi được: tween cũ bị huỷ và cửa xoay tiếp từ góc hiện tại.

## Đặt cửa vào scene

1. Kéo `Door_Base` vào dưới root `Interactables` (root này được auto-inject). Đặt cửa ở tư thế đóng.
2. Chọn `Start State`:
   - Cửa thường: `Closed`.
   - Cửa cần chìa: `Locked`, gán `Required Item` (ví dụ `ShrineKey`).
   - Cửa chỉ script mở: `Locked`, để trống `Required Item`.
3. Cửa hé sai chiều khi script gọi thì bật `Invert Default Swing`.

Thử hé cửa bằng tay: vào Play Mode, mở menu của component `Door`, chọn **Set Ajar (Play Mode)**.

## Âm thanh

Năm cue nằm trong `Data/Audio/Cues/`: `Door_Open`, `Door_Close`, `Door_Locked`, `Door_Unlock`, `Door_Ajar`. Cue chưa có clip thì cửa chạy bình thường nhưng im. Cách gán clip: [AudioSystem.md](AudioSystem.md).

## Lỗi thường gặp

| Hiện tượng | Nguyên nhân |
|---|---|
| Nhìn vào cửa không có prompt | Cửa không nằm dưới root được auto-inject, hoặc thiếu `Config` / `Hinge` |
| Có chìa vẫn báo khoá | `Required Item` trống hoặc trỏ sang item khác |
| Cửa hé xuyên vào tường | Bật `Invert Default Swing` |
