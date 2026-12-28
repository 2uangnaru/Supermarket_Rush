# Mobile flow

**Loading → Level Map → Gameplay → Win/Lose** là luồng chính thức. Level Map là màn hình chính. Debug Play Mode vẫn mở board trực tiếp và bỏ qua progression normal.

## Intro lần mở đầu (đề xuất 24/12/2026)

Người chơi chưa có tiến độ xem Loading tan dần sang intro video một lần, rồi vào thẳng Level 1; mọi trường hợp khác vẫn vào Level Map. Xem [Intro video](INTRO_VIDEO.md).

## Loading

Loading phủ toàn màn hình khi mở app và khi chọn level từ map. Thanh bắt đầu từ 0%, đi tới mốc công việc đã xong và giữ 100% trong một nhịp ngắn trước khi chuyển màn. Lúc mở app, 100% nghĩa là catalog, Settings, progression, session và map đã sẵn sàng. Lúc vào level, 100% nghĩa là ván mới, HUD và board đã dựng xong. Board chỉ nhận thao tác và đếm Rival Timer sau khi Loading đóng. Không hiện số phần trăm; `LOADING_TEXT` chỉ hiện khi tải lỗi. Reduced Motion bỏ fade. Next Level sau Win, Retry và debug vào board trực tiếp.

## Main Screen và Checkout Conveyor

Main Screen là điểm đến sau Loading. Băng chuyền cố định nằm trong nền phố chợ. Nhân vật, xe hàng và các nút giữ bố cục theo khung an toàn. Inspector **Main Visual Preview** hiện các slot LiveOps, kinh tế và navigation minh họa trong Editor hoặc Development Build.

Current màu vàng nằm ở vị trí thấp nhất. Tối đa bốn level có thật tiếp theo hiển thị bằng giỏ xám với ổ khóa. Số giỏ lấy từ thứ tự catalog. Giỏ hoàn thành chuyển xanh, xuất hiện dấu tích rồi rời bên phải. Các giỏ còn lại đi xuống cùng mặt slat băng chuyền trong một lần thắng progression. Khi đã thắng hết catalog, băng chuyền trống và **Replay** mở level cuối. Vượt màn cũ, thua hoặc Quit không tạo thêm bước progression.

Chạm Current hoặc **Play** để bắt đầu level hiện tại từ lượt 0. Play trong animation mở level mới theo progression đã lưu. Reduced Motion hiển thị kết quả ngay. Win dùng **Next Level** để vào tiếp và **Home** để về Main. Lose dùng **Retry** cho màn vừa thua.

Nhân vật giữ pose của kết quả mới nhất qua Settings, Quit và mở lại game. Xem [Progression và nhân vật Main](MAIN_SCREEN.md).

## Lưu tiến độ và Back

Từ 18/12/2026, game chỉ lưu progression, Win Streak, pose Main và Settings. Ván đang chơi dở sẽ bị bỏ khi về map hoặc thoát hẳn ứng dụng. Play tạo lại board, turn, goals, Rival, SOLD OUT và FLASH SALE từ trạng thái khởi đầu của level hiện tại. Các key `rush.attempt.v1*` cũ được dọn khi mở catalog tương ứng.

**Home** từ gameplay hoặc kết quả về map. Restart và Retry bắt đầu lại level từ đầu. Android Back đóng Settings hoặc về map từ gameplay/kết quả. Back ở map giữ màn hình hiện tại. App tạm vào nền khi đang ở gameplay vẫn pause/resume phiên mở.

## ID review

- Loading `LOADING_01`, `LOADING_BG_01`, `LOADING_LOGO`, `LOADING_CHAR_01`, `LOADING_TEXT`, `LOADING_BAR_TRACK`, `LOADING_BAR_FILL`, `LOADING_TIP_PANEL`, `LOADING_TIP_ICON`.
- Map `MAP_01`, `MAP_HEADER`, `MAP_SETTINGS`, `MAP_VIEWPORT`, `MAIN_CHECKOUT_BG`, `MAP_LEVEL_{NN}`, `MAP_PLAY`. `MAP_CONTINUE` và `MAP_DISCARD_01` được giữ làm ID lịch sử. `ANIM_15` là nhịp completion, chuyển giỏ và reveal và `ANIM_16` là glow current.
- Các ID `HOME_*` cũ dành cho review lịch sử. Win/Lose, Settings và toàn bộ ID gameplay giữ tên đã dùng. [Bản đồ Visual ID](VISUAL_ASSET_ANIMATION_MAP.md)
