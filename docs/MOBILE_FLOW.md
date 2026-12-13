# Mobile flow

**Loading → Level Map → Gameplay → Win/Lose** là luồng chính thức. Level Map là màn hình chính. Debug Play Mode vẫn mở board trực tiếp và bỏ qua progression normal.

## Loading

Loading phủ toàn màn hình khi mở app, khi chọn level từ map và khi khôi phục ván bằng Continue. Thanh và số phần trăm bắt đầu từ 0%, đi tới mốc công việc đã xong và giữ 100% trong một nhịp ngắn trước khi chuyển màn. Lúc mở app, 100% nghĩa là catalog, Settings, saved attempt, session và map đã sẵn sàng. Lúc vào level, 100% nghĩa là ván đã được tạo hoặc khôi phục, HUD và board đã dựng xong. Board chỉ nhận thao tác và đếm Rival Timer sau khi Loading đóng. Reduced Motion giữ phần trăm và bỏ fade. Continue sau Win, Retry và debug vào board trực tiếp.

## Level Map và progression

Map đi từ Level 1 ở dưới. Khi bắt đầu, cả sáu level đầu nằm trong khung map, với Level 1 có thể chơi và Level 2–6 khóa. Khi tiến lên, map giữ các level đã thắng, level đang mở và tối đa năm level khóa kế tiếp. Node, đường nối và vùng cuộn dừng ở level cuối đang hiển thị. Số hiển thị bằng vị trí catalog + 1. Node lưu ID nội bộ để khôi phục attempt. Catalog thường có 15 level. Catalog ghép với Time Rival Pack có 24 theo thứ tự LevelPacks. Pack vẫn tắt mặc định.

- **Completed** màu vàng, có dấu tích và có thể chơi lại. **Current** màu xám sáng, có viền sáng và có thể chơi. **Locked** màu xám tím, có ổ khóa và không mở gameplay. Khi thắng hết catalog, mọi node đều vàng và có thể chơi lại.
- Chỉ ProgressFlow ghi nhận thắng đúng thứ tự, lưu ngay bằng `rush.progress.v1` hoặc `rush.progress.v1.timepack`. Lose, Retry, Quit, replay và debug tiếp tục dùng quy tắc cũ.
- Map mở ở current node. Sau khi có unlock trong phiên, map phát một nhịp completion và đưa màn hình đến level mới nhất. Khi hai node đã nằm trong vùng nhìn và scroll chạm đáy, chỉ phát hiệu ứng node. Người chơi kéo map thì dừng auto-scroll. Reduced Motion áp dụng trạng thái và vị trí ngay.
- Win có **Next Level** để sang level kế tiếp và biểu tượng ngôi nhà để về Level Map. Ở level cuối, dùng **Map** hoặc **Replay**. Lose có **Retry** và biểu tượng về Level Map. Cả hai màn dùng cùng vị trí cho tiêu đề, kết quả và các nút.
- Settings mở từ map hoặc gameplay. Back và nút đóng trả về đúng màn, giữ vị trí cuộn của map và không bỏ attempt. Cuộn map tạm dừng khi Settings hoặc hộp xác nhận bỏ ván lưu đang mở.
- Giao diện người chơi dùng tiếng Anh trên Loading, Map, Gameplay, Settings, Win và Lose. Gameplay dùng **Goals** và **Turns**. **Turns** đếm lượt hợp lệ đã chơi.

## Saved attempt và Back

Save vẫn dùng `rush.attempt.v1` hoặc `rush.attempt.v1.timepack`. Map đánh dấu đúng node có attempt và có nút **Continue Level …**. Chạm node đó hoặc Continue sẽ dựng lại board, turn, goals, Rival, SOLD OUT và active timer bằng AttemptReplay/RivalClock. Attempt đã kết thúc sẽ mở lại kết quả. Khi có save và chọn level khác, hủy hộp xác nhận sẽ giữ save và vị trí map; xác nhận sẽ bỏ lượt cũ và mở level đã chọn.

**Home** từ gameplay hoặc kết quả, Restart, Retry và Continue sau Win giữ chính sách dọn attempt cũ. Android Back đi theo cùng luồng Back với Settings và hộp xác nhận hoặc về map từ gameplay/kết quả. Back ở map để nguyên màn hình.

## ID review

- Loading `LOADING_01`, `LOADING_BG_01`, `LOADING_LOGO`, `LOADING_CHAR_01`, `LOADING_TEXT`, `LOADING_BAR_TRACK`, `LOADING_BAR_FILL`, `LOADING_TIP_PANEL`, `LOADING_TIP_ICON`.
- Map `MAP_01`, `MAP_HEADER`, `MAP_SETTINGS`, `MAP_VIEWPORT`, `MAP_BG_01`, `MAP_PATH_01`, `MAP_LEVEL_{NN}`, `MAP_CONTINUE`, `MAP_DISCARD_01`. `ANIM_15` là nhịp completion/scroll/reveal và `ANIM_16` là glow current.
- Các ID `HOME_*` cũ dành cho review lịch sử. Win/Lose, Settings và toàn bộ ID gameplay giữ tên đã dùng. [Bản đồ Visual ID](VISUAL_ASSET_ANIMATION_MAP.md)
