# Intro video lần mở game đầu tiên

**ĐÃ DUYỆT 28/12/2026 (nhánh `feature/intro-loading`, chủ dự án xem clip và yêu cầu đưa lên main):** chủ dự án thấy video phát ngay khi mở app hơi bất ngờ, nên lần đầu vào game có lại màn Loading, rồi Loading tan dần sang video. Thanh Loading không còn chữ "LOADING... %".

**Cập nhật 28/12/2026:** chủ dự án thấy video dài và chốt bản ngắn 13,9 giây (nhánh `feature/intro-short`). Bỏ 10 giây đầu (đi ngoài phố, vào cửa, chạy giữa kệ hàng); câu nhạc mở đầu viết lại trên hợp âm chủ; từ cảnh nhặt cà chua trở đi giữ nguyên. Chuyển cảnh biển SALE không đổi.

**Trạng thái 24/12/2026:** đã đưa lên `main` theo yêu cầu chủ dự án để chơi thử, chờ xác nhận sau khi thử (nhánh `feature/intro-video`). Chủ dự án đã chọn bản dựng video và nhạc đoạn mất hàng ("kiểu 3 nhạc buồn"), và yêu cầu làm hiệu ứng nối vào Level 1.

## Luồng

Người chơi mới: **Loading → tan dần sang intro video → biển SALE mở ra → Level 1 → Win/Lose → Level Map** như cũ. Mọi người chơi khác vẫn đi **Loading → Level Map**.

- Chỉ phát khi chưa có tiến độ ở slot cũ và slot `.production`, và chưa từng phát (`rush.intro.seen.v1`). Debug Play Mode, các pack thử nghiệm và catalog playtest không phát.
- Đánh dấu đã xem khi Loading bắt đầu tan sang video, để máy không phát được video không bị thử lại mỗi lần mở.
- Loading dùng đúng màn Loading khi mở app, thanh chạy trong khoảng 1,2 giây. Dữ liệu game, Level 1 và video được chuẩn bị phía sau; video chưa sẵn sàng thì thanh đầy đứng chờ. Lượt, luật, dữ liệu level và save không đổi. Tracker tạm dừng trong lúc xem.
- Dữ liệu game lỗi thì màn Loading báo lỗi và có nút Retry như thường. Logo "Made with Unity" của bản build là phần riêng của Unity, vẫn hiện trước intro.
- **Skip** là nhãn hồng nhỏ cùng nền với nhãn SAFE và cùng font với nút PLAY (Lilita One, in hoa), ở góc trên bên phải trong Safe Area. Nhãn mờ dần hiện ra từ **giữa video (khoảng 7 giây)** và tự mờ đi trước khi máy quay lao vào biển SALE. Vùng bấm rộng hơn nhãn. Trước nửa video không bỏ qua được; Android Back chỉ có tác dụng khi nhãn đang hiện.
- Thoát game giữa chừng cũng tính là đã xem: lần mở sau vào Level Map.
- Video lỗi, không sẵn sàng sau 4 giây hoặc đứng hình 2,5 giây thì vào thẳng Level 1.
- Sound tắt thì video im lặng. App vào nền thì video tạm dừng và chạy tiếp khi quay lại.

## Loading tan sang video `ANIM_INTRO_ARRIVE` (1 giây)

1. Thanh đầy giữ 0,2 giây, rồi logo, nhân vật và thanh mờ đi trước (0,4 giây).
2. Nền phố chợ tan dần, để lộ `INTRO_POSTER_01` (đúng hình đầu của video) đang được máy quay tiến lại nhẹ từ 107% về đúng cỡ trong 2,2 giây.
3. Ở giây 0,7, khi nền gần tan hết, video bắt đầu chạy và thay hình tĩnh ngay từ khung đầu. Tiếng tăng dần từ im lặng tới đủ trong 1,1 giây.

Reduced Motion giữ đoạn mờ, bỏ chuyển động máy quay. Số liệu ở `IntroPlan`.

## Chuyển cảnh `ANIM_INTRO_SIGN` (khoảng 1 giây, một chuyển động liền)

1. **Lao vào (0,36 s):** khung cuối video tiếp tục phóng to đúng tốc độ máy quay của video rồi nhanh dần. `INTRO_SIGN_01` nằm trùng khít lên biển trong video và nền đỏ lan ra kín màn hình.
2. **Tách đôi (0,62 s):** ngay khung hình màu đỏ phủ kín, biển tách ở khe giữa chữ A và L (**SA | LE**), hai nửa trượt sang hai bên như cửa tự động siêu thị. `SFX_INTRO_SIGN` phát ở đây. Biển vẫn phóng tới, Level 1 tiến nhẹ từ 94% về đúng cỡ.

Không có nhịp dừng, chữ không bị cắt qua nét, kéo méo hay thu nhỏ lại. Chủ dự án chọn kiểu tách đôi ngày 24/12/2026 thay cho bản lật lên, rồi yêu cầu làm mượt hơn và đã duyệt bản này qua clip 60 hình/giây. Level 1 được bật phía sau video ở 2,4 giây cuối, lúc cảnh đứng yên, để không dựng gì khi biển đang chuyển động.

Bấm Skip giữa chừng: biển rơi từ trên xuống trong 0,24 giây rồi tách đôi như trên. Reduced Motion: video mờ dần trong 0,25 giây, không có biển tách.

## Màn hình

Video 720×1280 (9:16) luôn phủ kín màn hình và giữ tỷ lệ. Điện thoại 9:20 bị cắt khoảng 10% mỗi bên, tablet 3:4 bị cắt khoảng 12,5% trên và dưới. Nội dung chính nằm giữa khung. Khi lao vào biển, hai chữ ngoài của SALE ra khỏi mép màn hình ở điện thoại dài; khe tách luôn nằm giữa A và L.

## ID và file

| ID | File | Vai trò |
|---|---|---|
| `INTRO_VIDEO_01` | `Resources/Video/INTRO_VIDEO_01.mp4` | Video 13,9 giây, H.264 Baseline + AAC, 8,9 MB. Mở đầu bằng cảnh nhân vật chính nhặt quả cà chua (chủ dự án chốt 28/12/2026) |
| `INTRO_POSTER_01` | `Resources/Visuals/INTRO_POSTER_01.jpg` | Hình đầu của video, hiện ra khi Loading tan |
| `IntroGrade` | `Resources/Visuals/IntroGrade.shader`, số liệu ở `IntroPlan` | Chỉnh màu video và biển SALE sáng, tươi như game; file video giữ màu gốc |
| `INTRO_SIGN_01` | `Resources/Visuals/INTRO_SIGN_01.png` | Biển SALE cắt từ khung cuối, nối thêm nền đỏ trên và dưới |
| `INTRO_SKIP_01` | dùng `RIVAL_COUNTDOWN_BG` | Nhãn Skip |
| `ANIM_INTRO_ARRIVE` | `DissolveIntoIntro`, số liệu ở `IntroPlan` | Loading tan sang video, tiếng tăng dần |
| `ANIM_INTRO_SIGN` | `IntroSignGraphic`, số liệu ở `IntroPlan` | Lao vào, tách đôi |
| `SFX_INTRO_SIGN` | `Resources/Audio/SFX_INTRO_SIGN.wav` | Tiếng "cạch" nhẹ, gió và chuông khi tách (tổng hợp) |

Thay video khác: khung cuối phải có biển đỏ rộng hết khung; chỉnh `SignTop`, `SignBottom`, `SignCenter`, `Split`, `PushRate` (tốc độ phóng to cuối video) trong `IntroPlan` và cắt lại `INTRO_SIGN_01`, `INTRO_POSTER_01`.

## Xem lại và kiểm tra

- Menu **Supermarket Rush → Replay Intro Video On Next Play** phát lại một lần ở lần Play kế tiếp. Không xóa tiến độ.
- `IntroChecks` (CI và Unity Expanded Checks): điều kiện phát, hình học trên 7 kích thước màn hình, chuyển động liền không dừng, không giật lùi; Loading tan êm và tiếng chỉ tăng.
- `IntroSmoke.Run` (Play Mode, chạy được batchmode): `-introMode full|skip|reduced|novideo|retry` (hai chế độ cuối: máy không phát được video, dữ liệu lỗi rồi bấm Retry), `-introSize 390x844`, `-introShots <thư mục>`, `-introDense 1` (chụp mọi khung hình để soi chỗ cắt; có `-introShots` thì đoạn Loading luôn chụp mọi khung), `-introFixedFps 60` (quay chậm nhưng đúng nhịp). Smoke ghi số khung và khung chậm nhất của chuyển cảnh.

## Còn mở

- Video tạo bằng Google Flow và còn dấu ✦ ở góc dưới bên phải. Trước khi phát hành cần bản không dấu và xác nhận quyền dùng thương mại.
- Video thêm khoảng 9 MB vào bản cài.
- Chưa đo trên thiết bị Android/iOS thật. Trên Unity Editor video phát đúng thời lượng khi máy rảnh, và chậm lại khi máy quá tải.
