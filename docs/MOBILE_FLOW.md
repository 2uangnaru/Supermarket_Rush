# Mobile flow

**Loading → Level Map → Gameplay → Win/Lose** là luồng chính thức. Level Map là màn hình chính. Debug Play Mode vẫn mở board trực tiếp và bỏ qua progression normal.

## Loading

Loading phủ toàn màn hình khi mở app, khi chọn level từ map và khi khôi phục ván bằng Continue. Thanh và số phần trăm bắt đầu từ 0%, đi tới mốc công việc đã xong và giữ 100% trong một nhịp ngắn trước khi chuyển màn. Lúc mở app, 100% nghĩa là catalog, Settings, saved attempt, session và map đã sẵn sàng. Lúc vào level, 100% nghĩa là ván đã được tạo hoặc khôi phục, HUD và board đã dựng xong. Board chỉ nhận thao tác và đếm Rival Timer sau khi Loading đóng. Reduced Motion giữ phần trăm và bỏ fade. Continue sau Win, Retry và debug vào board trực tiếp.

## Main Screen và Level Map (Pot-Free Playfield)

Main Screen thay Level Map cũ và là điểm đến sau Loading. Nền phố chợ, nhân vật và xe hàng, header, khu LiveOps và thanh dưới đứng yên. Đường cream là một lớp cố định trên nền. Chỉ node, số và huy hiệu đi dọc theo đường sau một chiến thắng progression. Main giữ bố cục Pot-Free và hai vùng trống phía trên Shop và Challenge. Production ẩn Lives, Coin, Shop, Challenge và sáu vị trí LiveOps trong lúc chưa có tính năng. Inspector **Main Visual Preview** hiện bố cục đầy đủ để review trên Editor hoặc Development Build.

Map lấy thứ tự và số level từ catalog đang bật. Mặc định thấy ba level tương lai phía trên Current và một Completed phía dưới nếu tồn tại. Lần đầu mở, Level 1 ở vị trí Current, Slot 5 trống và đường kết thúc ngay dưới Current. Khi có Completed, đường kết thúc gần node đó. Sau màn cuối, node cuối là Completed và nút giữa đổi sang **Replay**. Nút giữa luôn trỏ vào level thực tế của ProgressFlow. Bản đồ có năm vị trí cố định và không nhận thao tác vuốt, kéo hoặc cuộn. Có thể chạm Current hoặc một Completed đang hiển thị. Continue vẫn truy cập được từ nút lưu ván khi level đó nằm ngoài năm vị trí.

- **Completed** xanh lá, dấu tích và cho replay. **Current** vàng, viền vàng pulse nhẹ và có thể vào chơi. **Locked** xám, ổ khóa và chỉ hiện để xem tiến trình. Số level là runtime text, còn ID nội bộ dùng để lưu và khôi phục ván.
- Thắng level mới cập nhật ProgressFlow trước khi phát hiệu ứng. Khi về Main, node vừa thắng chuyển xanh, dấu tích pop, các node đi xuống theo đường cong cố định và Current mới chuyển vàng. Continue nhiều màn chỉ giữ kết quả gần nhất. Thắng replay và Lose giữ nguyên vị trí progression. Reduced Motion áp dụng màu và vị trí focus tức thì.
- Win dùng **Next Level** để vào thẳng màn kế tiếp hoặc **Home** để về Main. Level cuối giữ **Map** và **Replay**. Lose dùng **Retry** cho đúng màn vừa thua. Settings và Android Back giữ luồng hiện tại. Quay lại Main từ Settings giữ bố cục hiện tại.
- Các màn chơi dùng tiếng Anh. Gameplay giữ **Goals** và **Turns**.

Nhân vật giữ pose của kết quả gameplay mới nhất qua Settings, Quit chưa có kết quả và mở lại game. Xem [Progression và nhân vật Main](MAIN_SCREEN.md) để biết cách lưu pose và streak.

## Saved attempt và Back

Save vẫn dùng `rush.attempt.v1`, `rush.attempt.v1.timepack` hoặc `rush.attempt.v1.salepack`. Map đánh dấu node có attempt. **Continue** thay Play nếu attempt thuộc Current. **Continue Level …** hiện riêng nếu attempt thuộc level khác. Chạm node đó hoặc Continue sẽ dựng lại board, turn, goals, Rival, SOLD OUT và active timer bằng AttemptReplay/RivalClock. Attempt đã kết thúc sẽ mở lại kết quả. Khi có save và chọn level khác, hủy hộp xác nhận sẽ giữ save và bố cục map; xác nhận sẽ bỏ lượt cũ và mở level đã chọn.

**Home** từ gameplay hoặc kết quả, Restart, Retry và Continue sau Win giữ chính sách dọn attempt cũ. Android Back đi theo cùng luồng Back với Settings và hộp xác nhận hoặc về map từ gameplay/kết quả. Back ở map để nguyên màn hình.

## ID review

- Loading `LOADING_01`, `LOADING_BG_01`, `LOADING_LOGO`, `LOADING_CHAR_01`, `LOADING_TEXT`, `LOADING_BAR_TRACK`, `LOADING_BAR_FILL`, `LOADING_TIP_PANEL`, `LOADING_TIP_ICON`.
- Map `MAP_01`, `MAP_HEADER`, `MAP_SETTINGS`, `MAP_VIEWPORT`, `MAIN_BG_01`, `MAP_PATH_01`, `MAP_LEVEL_{NN}`, `MAP_CONTINUE`, `MAP_DISCARD_01`. `ANIM_15` là nhịp completion, chuyển node và reveal và `ANIM_16` là glow current.
- Các ID `HOME_*` cũ dành cho review lịch sử. Win/Lose, Settings và toàn bộ ID gameplay giữ tên đã dùng. [Bản đồ Visual ID](VISUAL_ASSET_ANIMATION_MAP.md)
