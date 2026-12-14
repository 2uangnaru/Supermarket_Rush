# Main Screen Pot-Free

## Progression

ProgressFlow lưu số level đã thắng theo thứ tự. Khi một kết quả hợp lệ kết thúc lần đầu, UI ghi tiến độ và streak cùng lượt lưu AttemptReplay. Một ván restore đã kết thúc giữ kết quả cũ. Thắng replay, Quit và Debug giữ nguyên chuỗi thắng; một lần thua hợp lệ đưa streak về 0. Chuỗi lấy từ các khóa rush.progress.v1.streak, rush.progress.v1.timepack.streak và rush.progress.v1.salepack.streak. Các bản save cũ bắt đầu streak ở 0.

| Pose | Sự kiện | Thời lượng |
|---|---|---|
| MAIN_CHAR_IDLE | Mở phiên, quay về giữa ván, hoặc hết reaction | Mặc định |
| MAIN_CHAR_WIN | Quay về sau Win với streak từ 0 đến 2 | 1,35 giây |
| MAIN_CHAR_LOSE | Quay về sau Lose | 1,7 giây |
| MAIN_CHAR_WIN_STREAK | Quay về sau Win với streak từ 3 | 2 giây |

Bốn pose giữ đồng nhất canvas, pivot, scale và điểm đặt bánh xe. Cart nằm trong ảnh composite. Contact shadow được chuẩn hóa chung dưới bánh xe. Pose Win giữ tia gốc, Lose giữ cloud, Win Streak bỏ hai sao. Reduced Motion giữ pose tĩnh. Mỗi kết quả mới giữ một reaction chờ. Mở Settings, kéo map hoặc mở app với ván đã lưu không phát lại reaction. Play nhận input trong lúc pose hoặc đường đang chuyển động.

## Review art

Đối chiếu Pot-Free Playfield và mặt phố xuất từ tấm nền đã phục hồi. Các vùng từng bị che bởi badge hai bên và bên dưới xe/đường là vùng cần kiểm tra kỹ với Artist. Dùng tấm clean plate gốc có layer nếu được chuyển giao sau. Artwork notification, timer và discount có thể bổ sung khi có layer riêng. Preview hiển thị giá trị Lives/Coin minh họa trong sprite từ ảnh chuẩn; production ẩn các slot chưa hoạt động.