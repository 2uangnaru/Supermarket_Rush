# Mobile flow

**Loading → Level Map → Gameplay → Win/Lose** là luồng chính thức. Level Map là màn hình chính. Debug Play Mode vẫn mở board trực tiếp và bỏ qua progression normal.

## Loading

Loading hiện trước khi đọc catalog và dựng UI gameplay. Thanh tiến trình cập nhật theo các việc đã hoàn thành gồm đọc catalog, đọc progression và Settings, kiểm tra attempt, chuẩn bị sprite cần cho map và khởi tạo session. Map mở sau khi các việc đó xong, với chuyển cảnh ngắn có thể bỏ qua bằng Reduced Motion. Gameplay HUD được dựng khi vào level đầu tiên.

## Level Map và progression

Map cuộn dọc từ Level 1 ở dưới, dựng node và đường nối từ catalog đang active. Số hiển thị bằng vị trí catalog + 1. Node lưu cả ID nội bộ để khôi phục attempt. Catalog thường hiện 15 level; catalog ghép với Time Rival Pack hiện 24 và giữ thứ tự do LevelPacks quyết định. Pack vẫn tắt mặc định.

- **Completed** có dấu tích và có thể chơi lại. **Current** là level tiếp theo, màu vàng sáng và có glow. **Locked** có màu xám tím và không mở gameplay. Khi hoàn thành cả catalog, mọi node đều có thể chơi lại.
- Chỉ ProgressFlow ghi nhận thắng đúng thứ tự, lưu ngay bằng `rush.progress.v1` hoặc `rush.progress.v1.timepack`. Lose, Retry, Quit, replay và debug tiếp tục dùng quy tắc cũ.
- Map mở ở current node. Sau khi có unlock trong phiên, map phát một nhịp completion và đưa màn hình đến level mới nhất. Khi hai node đã nằm trong vùng nhìn và scroll chạm đáy, chỉ phát hiệu ứng node. Người chơi kéo map thì dừng auto-scroll. Reduced Motion áp dụng trạng thái và vị trí ngay.
- Win có **Continue** sang level kế tiếp và **Home** mở map. Ở level cuối, dùng **Home** hoặc **Replay**. Lose có **Retry** và **Home**.
- Settings mở từ map hoặc gameplay. Back và nút đóng trả về đúng màn, giữ vị trí cuộn của map và không bỏ attempt. Cuộn map tạm dừng khi Settings hoặc hộp xác nhận bỏ ván lưu đang mở.

## Saved attempt và Back

Save vẫn dùng `rush.attempt.v1` hoặc `rush.attempt.v1.timepack`. Map đánh dấu đúng node có attempt và có nút **Continue Level …**. Chạm node đó hoặc Continue sẽ dựng lại board, turn, goals, Rival, SOLD OUT và active timer bằng AttemptReplay/RivalClock. Attempt đã kết thúc sẽ mở lại kết quả. Khi có save và chọn level khác, hủy hộp xác nhận sẽ giữ save và vị trí map; xác nhận sẽ bỏ lượt cũ và mở level đã chọn.

**Home** từ gameplay hoặc kết quả, Restart, Retry và Continue sau Win giữ chính sách dọn attempt cũ. Android Back đi theo cùng luồng Back với Settings và hộp xác nhận hoặc về map từ gameplay/kết quả. Back ở map để nguyên màn hình.

## ID review

- Loading `LOADING_01`, `LOADING_BG_01`, `LOADING_LOGO`, `LOADING_CHAR_01`, `LOADING_TEXT`, `LOADING_BAR_TRACK`, `LOADING_BAR_FILL`, `LOADING_TIP_PANEL`, `LOADING_TIP_ICON`.
- Map `MAP_01`, `MAP_HEADER`, `MAP_SETTINGS`, `MAP_VIEWPORT`, `MAP_BG_01`, `MAP_PATH_01`, `MAP_LEVEL_{NN}`, `MAP_CONTINUE`, `MAP_DISCARD_01`. `ANIM_15` là nhịp completion/scroll/reveal và `ANIM_16` là glow current.
- Các ID `HOME_*` cũ dành cho review lịch sử. Win/Lose, Settings và toàn bộ ID gameplay giữ tên đã dùng. [Bản đồ Visual ID](VISUAL_ASSET_ANIMATION_MAP.md)
