# Main Screen Pot-Free

## Progression

ProgressFlow lưu số level đã thắng theo thứ tự. Khi một kết quả hợp lệ kết thúc lần đầu, UI ghi tiến độ và streak cùng lượt lưu AttemptReplay. Một ván restore đã kết thúc giữ kết quả cũ. Thắng replay, Quit và Debug giữ nguyên chuỗi thắng; một lần thua hợp lệ đưa streak về 0. Chuỗi lấy từ các khóa rush.progress.v1.streak, rush.progress.v1.timepack.streak và rush.progress.v1.salepack.streak. Các bản save cũ bắt đầu streak ở 0.

| Pose | Sự kiện | Thời lượng |
|---|---|---|
| MAIN_CHAR_IDLE | Mở phiên, quay về giữa ván, hoặc hết reaction | Mặc định |
| MAIN_CHAR_WIN | Quay về sau Win với streak từ 0 đến 2 | 1,35 giây |
| MAIN_CHAR_LOSE | Quay về sau Lose | 1,7 giây |
| MAIN_CHAR_WIN_STREAK | Quay về sau Win với streak từ 3 | 2 giây |

Bốn pose giữ đồng nhất canvas, pivot, scale và điểm đặt bánh xe. Cart nằm trong ảnh composite. Contact shadow được chuẩn hóa chung dưới bánh xe. Pose Win giữ tia gốc, Lose giữ cloud, Win Streak bỏ hai sao. Reduced Motion giữ pose tĩnh. Mỗi kết quả mới giữ một reaction chờ. Mở Settings hoặc mở app với ván đã lưu không phát lại reaction. Play nhận input trong lúc pose hoặc node đang chuyển động.

## Fixed Progression Map

Map giữ năm vị trí đo từ Pot-Free. Current đứng ở vị trí thứ hai từ dưới lên, với tối đa một Completed dưới và ba Locked trên. Các vị trí ngoài catalog để trống. Vuốt hoặc kéo không dịch chuyển map.

LevelMapLayout giữ tọa độ đầu mối và tim đường. Sprite MAP_PATH_01 lấy chất liệu cream từ Asset Pack Preview rồi căn theo cùng đường cong. Khi thắng một level mới, chỉ node đi theo spline và đổi cỡ theo phối cảnh. Node cũ rời ở đoạn dưới, node mới xuất hiện ở đầu trên. Reduced Motion hiển thị kết quả ngay. Sau khi thắng màn cuối, node cuối chuyển xanh và nút chính chuyển sang Replay.

Ảnh nền giữ toàn bộ chiều rộng của khung tham chiếu, kể cả trên điện thoại dài. Giá trị fit cũ dùng Cover, làm hai mép bị xén khi tỷ lệ màn hẹp hơn ảnh nguồn. Hai chậu được báo thiếu vẫn có trong MAIN_BG_01. Khung mới giữ nguyên tranh gốc. MainBackdropBleed tiếp nối màu trời và làm mềm lề ngoài khung, nơi không có thêm cảnh vật. Các sprite nhân vật giữ chung kích thước, pivot và vị trí bánh xe.

Bản sprite đang dùng lấy từ hai sheet Asset Pack Preview và Asset Guide. Mặt node bị số và huy hiệu che được phục hồi bằng ImageGen, sau đó cắt alpha cùng canvas 448×324. Icon và FX được tách riêng, số hiển thị bằng Text runtime. Công cụ tools/render-fixed-map.mjs tái tạo bản render vòng trước và chỉ nên xuất vào thư mục riêng khi cần so sánh. Giữ .meta hiện có khi thay sprite.

## Review art

Đối chiếu Pot-Free Playfield và mặt phố xuất từ tấm nền đã phục hồi. Các vùng từng bị che bởi badge hai bên và bên dưới xe/đường là vùng cần kiểm tra kỹ với Artist. Dùng tấm clean plate gốc có layer nếu được chuyển giao sau. Artwork notification, timer và discount có thể bổ sung khi có layer riêng. Preview hiển thị giá trị Lives/Coin minh họa trong sprite từ ảnh chuẩn; production ẩn các slot chưa hoạt động.