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

Năm vị trí cố định trên băng chuyền dành cho Current ở thấp nhất và tối đa bốn level có thật phía trên. Sau khi thắng Level 4, giỏ 4 rời đi, 5–8 tiến về phía trước và giỏ 9 đi vào từ xa. Giỏ xanh chỉ có trong animation hoàn thành. Khi hết catalog, giỏ cuối rời băng chuyền và nút Replay mở lại màn cuối. Băng chuyền không nhận thao tác kéo, vuốt hay cuộn.

LevelMapLayout căn tâm đáy theo mặt băng chuyền của MAIN_CHECKOUT_BG ở khung 941×1672. Các mặt giỏ dùng cùng canvas 768×768 và pivot tại điểm chạm đất. Số level dùng Lilita One với viền và bóng scale theo phối cảnh. Glow lấy từ silhouette Final Polish, có lõi sáng và lớp tán sáng riêng. Bóng tiếp xúc bám đáy và có sắc tím nhẹ theo lòng băng. Nền, ray, kiosk và bumper nằm chung một PNG cố định. MainBackdropBleed phủ lề ngoài khung và UI bám Safe Area. Preview tiếp tục dùng các sprite Lives, Coin, LiveOps, Shop và Challenge minh họa. Production chỉ hiển thị các nút có chức năng.

21/12/2026 — Current Basket focus: tăng chiều rộng silhouette slot gần nhất từ 26,5% lên 27,9% chiều rộng map (+5,3%), giữ nguyên tọa độ và pivot chạm băng chuyền, bốn slot Locked giữ nguyên. Lõi viền vàng trắng sáng rõ từ chính mask glow hiện có, halo vàng mềm và pulse nhẹ. Material Locked nén contrast phần thân/bảng số, bảo vệ màu thực phẩm; nhãn độ khó và số level được làm dịu, alpha/ổ khóa giữ nguyên. Contrast trở về màu Current mượt theo crossfade đã có khi unlock. Nút Play, nhân vật, cảnh vật và bố cục giữ đúng bản duyệt.

ProgressFlow lưu kết quả trước khi Main phát animation. Một lần thắng progression lưu một sự kiện trình diễn trong bộ nhớ, gắn với vị trí level vừa thắng và catalog đang chạy. Về Main tiêu thụ sự kiện một lần. Giỏ Current chuyển xanh với dấu tích, scan và spark, nhún nhẹ rồi tăng tốc về phía phải với trail. Hàng giỏ sau đó tiến dọc spline và tăng kích thước theo phối cảnh. Trong pha này, mesh UI lấy mẫu mặt slat trực tiếp từ nền gốc, dịch theo chiều tiến trên băng và hòa ở mép trong của ray. Giỏ kế tiếp bỏ khóa, nhận màu Current của loại level và hiện glow. Settings, pause, Play và Reduced Motion có thể đưa hình ảnh về trạng thái đã lưu ngay. Khi mở ứng dụng lại, Main dựng trực tiếp progression đã lưu.

## Difficulty Add-on V1

Level Tool có mục **Level Type** với Normal, Hard và Super Hard. Draft JSON dùng trường `difficultyClass` đã có của catalog. Khi thiếu trường, Level Type là Normal. Class `Easy` của Generator V5 hiển thị nhãn Normal. Kết quả đo của Generator tiếp tục nằm trong `meta`. Production mirror giữ class đã khai báo, hoặc dùng class đo được khi entry chưa khai báo. Analytics thêm trường `levelType` cho cùng sự kiện theo level ID.

| Level Type | Current | Locked | Completed |
|---|---|---|---|
| Normal | Vàng | Xám tím nhạt | Xanh lá và nhãn NORMAL |
| Hard | Đỏ | Xám ánh hồng | Xanh lá và nhãn HARD |
| Super Hard | Tím viền vàng | Xám tím sâu | Xanh lá và nhãn SUPER HARD |

Loại level giữ nguyên trên từng giỏ từ Locked qua Current đến Completed. Số level dùng Lilita One tím trên bảng kem. Badge độ khó nằm dưới bảng số và dấu tích nằm ở góc phải khi hoàn thành. Quỹ đạo, phối cảnh và điểm chạm của năm giỏ dùng chung trên mọi loại.

## Review art

MASTER_CHECKOUT_FINAL_V2.png là chuẩn bố cục, APPROVED_LEVEL_UP_MOTION.gif là chuẩn chuyển động và APPROVED_DIFFICULTY_DEMO.png là chuẩn phối màu ba loại. Checkout dùng PNG tách sẵn trong Difficulty Add-on và lấy glow, bóng, khóa, dấu tích, scan, spark và trail từ Final Polish. Badge đi kèm là raster 512×192. Hai vị trí xa là điểm kiểm tra độ nét trên màn hình nhỏ.
