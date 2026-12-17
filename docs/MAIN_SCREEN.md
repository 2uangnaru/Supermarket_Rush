# Main Screen Checkout Conveyor Final V2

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

Pose mới nhất giữ qua Settings, resize, dựng lại Main, pause/resume, Quit ván chưa có kết quả và mở lại ứng dụng. Next Level cập nhật pose theo từng kết quả nên lúc về Main chỉ hiện kết quả mới nhất. Bốn sprite dùng cùng anchor, pivot và tỉ lệ. Cụm nhân vật và xe dịch sang trái để chừa khoảng hở với ray. Tia và cloud nằm trong pose nhân vật là chi tiết tĩnh của sprite.

## Checkout Conveyor

Năm vị trí cố định trên băng chuyền dành cho Current ở thấp nhất và tối đa bốn level có thật phía trên. Level 1 hiện 1 vàng và 2–5 xám nếu catalog có đủ. Sau khi thắng Level 4, giỏ 4 rời đi, 5–8 tiến về phía trước và giỏ 9 đi vào từ xa. Giỏ xanh chỉ có trong animation hoàn thành. Khi hết catalog, giỏ cuối rời băng chuyền và nút Replay mở lại màn cuối. Băng chuyền không nhận thao tác kéo, vuốt hay cuộn.

LevelMapLayout căn tâm đáy theo mặt băng chuyền của MAIN_CHECKOUT_BG ở khung 941×1672. Ba mặt giỏ dùng cùng canvas 768×768 và pivot tại điểm chạm đất. Số level dùng Lilita One với viền và bóng scale theo phối cảnh. Glow lấy từ silhouette Final Polish, có lõi sáng và lớp tán sáng riêng. Bóng tiếp xúc bám đáy và có sắc tím nhẹ theo lòng băng. Nền, ray, kiosk và bumper nằm chung một PNG cố định. MainBackdropBleed phủ lề ngoài khung và UI bám Safe Area. Preview tiếp tục dùng các sprite Lives, Coin, LiveOps, Shop và Challenge minh họa. Production chỉ hiển thị các nút có chức năng.

ProgressFlow lưu kết quả trước khi Main phát animation. Một lần thắng progression lưu một sự kiện trình diễn trong bộ nhớ, gắn với vị trí level vừa thắng và catalog đang chạy. Về Main tiêu thụ sự kiện một lần. Giỏ vàng chuyển xanh với dấu tích, scan và spark, nhún nhẹ rồi tăng tốc về phía phải với trail. Hàng giỏ sau đó tiến dọc spline và tăng kích thước theo phối cảnh. Trong pha này, mesh UI lấy mẫu mặt slat trực tiếp từ nền gốc, dịch theo chiều tiến trên băng và hòa ở mép trong của ray. Giỏ kế tiếp bỏ khóa, chuyển vàng và hiện glow. Settings, pause, Play và Reduced Motion có thể đưa hình ảnh về trạng thái đã lưu ngay. Khi mở ứng dụng lại, Main dựng trực tiếp progression đã lưu.

## Review art

MASTER_CHECKOUT_FINAL_V2.png là chuẩn bố cục và APPROVED_LEVEL_UP_MOTION.gif là chuẩn chuyển động. Runtime lấy nguyên 11 PNG trong thư mục Assets của ZIP FinalPolish. Giỏ khóa giữ bộ rau củ và biểu tượng xe của ZIP, còn Master vẽ hộp hàng. Nền sạch có đoạn uốn của băng chuyền khác nhẹ so với Master. Mesh bám vào lòng băng của PNG đang dùng; mask và mẫu mặt băng bản thử chỉ dùng để tham chiếu.
