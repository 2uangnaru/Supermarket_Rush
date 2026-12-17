# Mobile flow

**Loading → Level Map → Gameplay → Win/Lose** là luồng chính thức. Level Map là màn hình chính. Debug Play Mode vẫn mở board trực tiếp và bỏ qua progression normal.

## Loading

Loading phủ toàn màn hình khi mở app, khi chọn level từ map và khi khôi phục ván bằng Continue. Thanh và số phần trăm bắt đầu từ 0%, đi tới mốc công việc đã xong và giữ 100% trong một nhịp ngắn trước khi chuyển màn. Lúc mở app, 100% nghĩa là catalog, Settings, saved attempt, session và map đã sẵn sàng. Lúc vào level, 100% nghĩa là ván đã được tạo hoặc khôi phục, HUD và board đã dựng xong. Board chỉ nhận thao tác và đếm Rival Timer sau khi Loading đóng. Reduced Motion giữ phần trăm và bỏ fade. Continue sau Win, Retry và debug vào board trực tiếp.

## Main Screen và Checkout Conveyor

Main Screen là điểm đến sau Loading. Băng chuyền cố định nằm trong nền phố chợ. Nhân vật, xe hàng và các nút giữ bố cục theo khung an toàn. Inspector **Main Visual Preview** hiện các slot LiveOps, kinh tế và navigation minh họa trong Editor hoặc Development Build.

Current màu vàng nằm ở vị trí thấp nhất. Tối đa bốn level có thật tiếp theo hiển thị bằng giỏ xám với ổ khóa. Số giỏ lấy từ thứ tự catalog. Giỏ hoàn thành chuyển xanh, xuất hiện dấu tích rồi rời bên phải. Các giỏ còn lại đi xuống cùng mặt slat băng chuyền trong một lần thắng progression. Khi đã thắng hết catalog, băng chuyền trống và **Replay** mở level cuối. Vượt màn cũ, thua hoặc Quit không tạo thêm bước progression.

Chạm Current hoặc **Play** để vào level thực tế. **Continue** và **Continue Level …** tiếp tục dùng hệ thống saved attempt. Play trong animation chuyển thẳng đến trạng thái đã lưu. Reduced Motion hiển thị kết quả ngay. Win vẫn dùng **Next Level** để vào tiếp và **Home** để về Main. Lose dùng **Retry** cho màn vừa thua.

Nhân vật giữ pose của kết quả mới nhất qua Settings, Quit và mở lại game. Xem [Progression và nhân vật Main](MAIN_SCREEN.md).

## Saved attempt và Back

Save vẫn dùng `rush.attempt.v1`, `rush.attempt.v1.timepack` hoặc `rush.attempt.v1.salepack`. **Continue** thay Play nếu attempt thuộc Current. **Continue Level …** hiện riêng nếu attempt thuộc level khác. Chạm Continue sẽ dựng lại board, turn, goals, Rival, SOLD OUT và active timer bằng AttemptReplay/RivalClock. Attempt đã kết thúc sẽ mở lại kết quả. Khi có save và chọn level khác, hủy hộp xác nhận sẽ giữ save và bố cục map; xác nhận sẽ bỏ lượt cũ và mở level đã chọn.

**Home** từ gameplay hoặc kết quả, Restart, Retry và Continue sau Win giữ chính sách dọn attempt cũ. Android Back đi theo cùng luồng Back với Settings và hộp xác nhận hoặc về map từ gameplay/kết quả. Back ở map để nguyên màn hình.

## ID review

- Loading `LOADING_01`, `LOADING_BG_01`, `LOADING_LOGO`, `LOADING_CHAR_01`, `LOADING_TEXT`, `LOADING_BAR_TRACK`, `LOADING_BAR_FILL`, `LOADING_TIP_PANEL`, `LOADING_TIP_ICON`.
- Map `MAP_01`, `MAP_HEADER`, `MAP_SETTINGS`, `MAP_VIEWPORT`, `MAIN_CHECKOUT_BG`, `MAP_LEVEL_{NN}`, `MAP_CONTINUE`, `MAP_DISCARD_01`. `ANIM_15` là nhịp completion, chuyển giỏ và reveal và `ANIM_16` là glow current.
- Các ID `HOME_*` cũ dành cho review lịch sử. Win/Lose, Settings và toàn bộ ID gameplay giữ tên đã dùng. [Bản đồ Visual ID](VISUAL_ASSET_ANIMATION_MAP.md)
