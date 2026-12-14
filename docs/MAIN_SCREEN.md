# Main Screen Pot-Free

## Progression

ProgressFlow lưu số level đã thắng theo thứ tự. Khi một kết quả hợp lệ kết thúc lần đầu, UI ghi tiến độ và streak cùng lượt lưu AttemptReplay. Một ván restore đã kết thúc giữ kết quả cũ. Thắng replay, Quit và Debug giữ nguyên chuỗi thắng; một lần thua hợp lệ đưa streak về 0. Chuỗi lấy từ các khóa rush.progress.v1.streak, rush.progress.v1.timepack.streak và rush.progress.v1.salepack.streak. Các bản save cũ bắt đầu streak ở 0.

## Persistent Character State

| Pose | Kết quả gần nhất |
|---|---|
| MAIN_CHAR_IDLE | Hồ sơ mới hoặc hồ sơ cũ chưa có dữ liệu pose |
| MAIN_CHAR_WIN | Thắng với streak từ 0 đến 2 |
| MAIN_CHAR_LOSE | Thua. ProgressFlow reset streak về 0 |
| MAIN_CHAR_WIN_STREAK | Thắng với streak từ 3 trở lên |

Main đọc pose từ khóa rush.progress.v1.character-state theo cùng profile đang lưu progression. Hai pack dùng khóa rush.progress.v1.timepack.character-state và rush.progress.v1.salepack.character-state. Kết quả hợp lệ cập nhật pose trong cùng lần lưu AttemptReplay, tiến độ và streak. Một callback đã xử lý hoặc ván debug giữ nguyên pose production. Thắng replay có thể cập nhật pose theo streak hiện tại mà không tăng streak.

Pose mới nhất giữ qua Settings, resize, dựng lại Main, pause/resume, Quit ván chưa có kết quả và mở lại ứng dụng. Next Level cập nhật pose theo từng kết quả nên lúc về Main chỉ hiện kết quả mới nhất. Bốn sprite, pivot, scale và vị trí xe hàng giữ đúng bộ đã duyệt. Tia và cloud nằm trong pose nhân vật là chi tiết tĩnh của sprite, không phát lặp.

## Fixed Progression Map

Map giữ năm vị trí đo từ Pot-Free. Current đứng ở vị trí thứ hai từ dưới lên, với tối đa một Completed dưới và ba Locked trên. Các vị trí ngoài catalog để trống. Vuốt hoặc kéo không dịch chuyển map.

LevelMapLayout giữ tọa độ đầu mối và tim đường. MAP_PATH_01 và MAP_PATH_FIRST_01 lấy cùng chất liệu cream từ Asset Pack Preview và dùng chung spline. Current ở khoảng 70% từ trên xuống và Completed ở khoảng 82% trong khung 941×1672. Đường kết thúc gần chân node cuối. Level 1 dùng bản ngắn với Completed Slot trống. Khi thắng một level mới, chỉ node đi theo spline và đổi cỡ theo phối cảnh. Node cũ rời ở đoạn dưới, node mới xuất hiện ở đầu trên. Reduced Motion hiển thị kết quả ngay. Sau khi thắng màn cuối, node cuối chuyển xanh và nút chính chuyển sang Replay.

Ảnh nền giữ toàn bộ chiều rộng của khung tham chiếu, kể cả trên điện thoại dài. Giá trị fit cũ dùng Cover, làm hai mép bị xén khi tỷ lệ màn hẹp hơn ảnh nguồn. Hai chậu được báo thiếu vẫn có trong MAIN_BG_01. Khung mới giữ nguyên tranh gốc. MainBackdropBleed tiếp nối màu trời và làm mềm lề ngoài khung, nơi không có thêm cảnh vật. Các sprite nhân vật giữ chung kích thước, pivot và vị trí bánh xe.

Bản sprite đang dùng lấy từ hai sheet Asset Pack Preview và Asset Guide. Mặt node bị số và huy hiệu che được phục hồi bằng ImageGen, sau đó cắt alpha cùng canvas 448×324. Huy hiệu và glow là các sprite riêng. Current dùng viền sáng và glow nhẹ. Bóng alpha cũ dưới mặt node được giảm để chỉ còn một lớp contact shadow nâu hồng. Số hiển thị bằng Text runtime. Công cụ tools/render-fixed-map.mjs tái tạo bản render vòng trước và chỉ nên xuất vào thư mục riêng khi cần so sánh. Giữ .meta hiện có khi thay sprite.

## Review art

Đối chiếu Pot-Free Playfield và mặt phố xuất từ tấm nền đã phục hồi. Các vùng từng bị che bởi badge hai bên và bên dưới xe/đường là vùng cần kiểm tra kỹ với Artist. Dùng tấm clean plate gốc có layer nếu được chuyển giao sau. Artwork notification, timer và discount có thể bổ sung khi có layer riêng. Preview hiển thị giá trị Lives/Coin minh họa trong sprite từ ảnh chuẩn; production ẩn các slot chưa hoạt động.