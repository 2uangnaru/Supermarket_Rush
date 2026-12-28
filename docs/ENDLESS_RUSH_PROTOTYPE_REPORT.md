# Endless Rush (Challenge) — Báo cáo Playable Prototype & Phân tích Balance

- **Trạng thái:** `ĐỀ XUẤT` (Playable Prototype độc lập trên nhánh `feature/endless-rush-prototype`, **chưa merge vào `main`**).
- **Phạm vi an toàn (`ĐÃ KIỂM CHỨNG`):** Không chỉnh sửa bất kỳ file nào của Play mode (`unity/`, `levels/`, progression, catalog). Toàn bộ prototype nằm trong [prototype/endless-rush/](../prototype/endless-rush/index.html) và tài liệu báo cáo này.
- **Asset & Audio thật của dự án:** Dùng trực tiếp PNG/Font/WAV hiện có trên `main`: `ITEM_01..06.png`, `BOARD_SOLD_OUT_01.png`, `HAND_02.png`, `FLASH_SALE_BODY_GRAY/GOLD.png`, `HUD_08.png`, `MAIN_SHOP/PLAY/CHALLENGE/SETTINGS_01.png`, font `LilitaOne` / `Baloo2` / `Nunito`, và `SFX_01..10.wav` + `SFX_INTRO_SIGN.wav`.

---

## 1. Cách chạy & chơi thử trực tiếp

1. **Chạy 1-click trên Windows:** Mở file [play.bat](../prototype/endless-rush/play.bat) — tự khởi chạy HTTP server cục bộ cổng `8765` và mở trình duyệt tại `http://localhost:8765/prototype/endless-rush/index.html`.
2. **Hoặc chạy bằng PowerShell:**
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File prototype/endless-rush/serve.ps1 -Port 8765
   ```
   Sau đó mở `http://localhost:8765/prototype/endless-rush/index.html`.
3. **Thao tác trong game:**
   - **Tap-to-swap** (chạm chọn ô → chạm ô kề) hoặc **Swipe 4 hướng** trực tiếp bằng chuột/cảm ứng.
   - Bấm nút **DEBUG / DBG** để chỉnh thông số nóng (Board Size, Item Types, Flash Sale Energy, Refill Count / Refill All, AI Grab Cells, AI Interval, Reference Best Score), chọn nhanh 4 Preset, kích nhanh 8 trạng thái QA (Combo ×3, Warn 2, Warn 1, Rival Grab, SOLD OUT, Flash Sale, New Record, Game Over), và chạy nhanh **60-Seed Sim** ngay trên UI.

---

## 2. Kiến trúc & Quy tắc đã triển khai (`ĐÃ KIỂM CHỨNG`)

| File | Vai trò |
| :--- | :--- |
| [engine.mjs](../prototype/endless-rush/engine.mjs) | Rule engine deterministic (Mulberry32 RNG) dùng chung cho cả UI và simulator. |
| [sim.mjs](../prototype/endless-rush/sim.mjs) | Unit test 4 bất biến cốt lõi + bộ mô phỏng đa seed với 4 chính sách bot (`balanced`, `smart`, `greedy`, `random`). |
| [app.js](../prototype/endless-rush/app.js) | Controller gameplay, input tap/swipe, sequencer VFX (collect trails bay về Score HUD & Flash Sale bar, floating score, combo callout, shake, SOLD OUT stamp slam, Rival Hand `HAND_02.png` lao từ 2 biên chộp tuần tự, Flash Sale sweep + drop-in, New Record confetti), lưu `localStorage`. |
| [index.html](../prototype/endless-rush/index.html) & [styles.css](../prototype/endless-rush/styles.css) | Giao diện Arcade Checkout: nền siêu thị teal sáng, khay board vàng cam, ô xanh teal, Cash-Register Score HUD + Record bar, thanh Flash Sale riêng, flow `Challenge Lobby → TUT lần đầu → Gameplay → Game Over / New Record → Retry / Lobby`. |
| [audio.js](../prototype/endless-rush/audio.js) | WebAudio playback cho 11 file SFX thật của project, tăng pitch theo wave combo + vibration haptic. |

### Thứ tự resolve mỗi nước đi hợp lệ (nhất quán 100% với Play mode)
1. **Player swap & match** (ngang/dọc 3+, vuông 2×2, union không đếm trùng) → **Gravity & Cascade** (cộng điểm Wave 1 `×1`, Wave 2 `×1.5`, Wave 3 `×2`, Wave 4 `×2.5`, Wave 5+ `×3`; **tích tối đa +1 năng lượng Flash Sale**, cascade không cộng thêm).
2. **Rival Grab (nếu hết đếm ngược 2 nước):** Chỉ lấy hàng thực sự còn tại 4 tọa độ đã công bố (tối ưu 4 ô rời nhau không liền kề, không đổi vị trí) → nếu người chơi đã dọn/rơi trống thì AI hụt (`SAVED!`) → Gravity + resolve (không cộng điểm, không cộng năng lượng Sale). **Luôn xử lý trước Flash Sale nếu trùng lượt.**
3. **Flash Sale (nếu đủ năng lượng):** Nạp hàng mới vào các ô trống `SOLD OUT`, xóa dấu `SOLD OUT`, reset năng lượng về 0 → resolve cascade tự phát (cộng điểm, **không** cộng năng lượng Sale).
4. **Công bố đợt AI mới** (nếu đã hết nhịp nghỉ của Difficulty Director và chưa có warning hoạt động).
5. **Kiểm tra Game Over:** Chỉ kết thúc khi không còn nước hợp lệ và không còn Flash Sale đang chờ.

---

## 3. Kết quả kiểm chứng kỹ thuật

### A. Unit Test bất biến (`node sim.mjs`) — **PASS 4/4**
- `100%` board khởi tạo đầy 49/49 ô, 0 match sẵn, ≥ 2 nước hợp lệ (25 seed kiểm tra).
- Bảng hệ số nhân Wave 1..8+ đúng `1 / 1.5 / 2 / 2.5 / 3`.
- Thứ tự `Rival Grab → Flash Sale` cùng lượt, tích tối đa `+1` năng lượng/nước, reset về `0` sau khi kích hoạt.
- Deterministic byte-identical giữa hai lần chạy cùng seed.

### B. Kiểm thử trực tiếp trên trình duyệt (`http://localhost:8765/prototype/endless-rush/index.html`) — **PASS**
- **0** console error, **0** page error, **34/34** asset/font/audio requests trả về thành công.
- Kiểm chứng đầy đủ flow: `Challenge Lobby → TUT popup lần đầu → Gameplay 7×7 (49/49) → 2 nước thật (Score tăng, Sale 0/4 → 2/4, ô trống đóng dấu SOLD OUT) → toàn bộ QA triggers (Combo ×3, Warn 2 tím, Warn 1 đỏ, Rival Grab, Flash Sale refill 20 món, New Record!, Game Over modal) → Retry board đầy mới → Back về Lobby giữ nguyên Best Score`.

---

## 4. Kết quả mô phỏng đa seed (200 seed/cấu hình, ước lượng 3.5s/nước)

> **Giải thích 4 bot thử nghiệm:**
> - **Balanced (Human-Proxy):** Giữ lượng hàng & số nước còn lại để sống tới Flash Sale, ưu tiên cứu ô bị cảnh báo, và bung combo mạnh nhất vào đúng lượt kích Flash Sale.
> - **Smart Combo-Chaser:** Luôn chọn nước tạo tổng điểm cascade cao nhất + cứu hàng, không kìm độ hao hụt hàng.
> - **Greedy:** Luôn chọn match đầu tiên lớn nhất.
> - **Random:** Chọn ngẫu nhiên một nước hợp lệ.

| Cấu hình & Bot | Số nước (Avg / Med / P90) | Thời lượng ước tính (Med / Avg) | Điểm (Avg / Med / P90 / Max) | Tần suất Combo | Max Combo Avg | Flash Sales / ván | Rival Grabs (Stolen / Saved) | Chết sớm (`<12` nước) | Quá dài (`>110` nước) | Chết trước Sale #1 | Vượt Best (5 ván) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Baseline** `7×7, 4 item, Sale 4/20` — **Balanced** | 17.6 / 16 / 29 | 0.93m / 1.03m | 1,165 / 1,115 / 1,695 / 2,330 | 20.4% | 3.31 | 3.9 | 2.5 (6.4 / 3.7) | 31.5% | 0% | 0% | 38.1% |
| **Baseline** `7×7, 4 item, Sale 4/20` — **Smart** | 10.7 / 11 / 15 | 0.64m / 0.62m | 894 / 880 / 1,200 / 1,780 | 36.9% | 3.50 | 2.1 | 1.2 (3.0 / 2.0) | 66.0% | 0% | 4.5% | 37.5% |
| **Baseline** `7×7, 4 item, Sale 4/20` — **Greedy** | 10.9 / 11 / 17 | 0.64m / 0.63m | 772 / 745 / 1,090 / 1,455 | 19.6% | 2.49 | 2.1 | 1.2 (3.5 / 1.2) | 71.0% | 0% | 2.5% | 29.4% |
| **Baseline** `7×7, 4 item, Sale 4/20` — **Random** | 15.7 / 15 / 23 | 0.88m / 0.92m | 981 / 950 / 1,405 / 2,340 | 18.0% | 2.64 | 3.3 | 2.1 (6.3 / 1.9) | 35.0% | 0% | 1.0% | 31.3% |
| **Rec 1:** `7×7, 4 item, Sale 4 / Refill All` — **Balanced** | **43.9 / 37 / 79** | **2.16m / 2.56m** | **3,500 / 3,010 / 6,380 / 13,255** | 20.8% | 3.62 | 10.4 | 8.4 (21.8 / 11.7) | **11.0%** | **3.0%** | **0%** | 30.6% |
| **Rec 2:** `7×7, 4 item, Sale 3 / Refill 24` — **Balanced** | **41.8 / 35 / 83** | **2.04m / 2.44m** | **3,573 / 3,230 / 6,565 / 18,455** | **27.3%** | **3.73** | 13.4 | 8.4 (21.8 / 11.9) | 14.0% | **3.5%** | **0%** | **34.4%** |
| **Rec 3:** `8×8, 4 item, Sale 4 / Refill 28` — **Balanced** | **48.8 / 43 / 83** | **2.51m / 2.85m** | **3,852 / 3,430 / 6,055 / 12,820** | 22.7% | **4.32** | 11.6 | 9.6 (25.4 / 12.9) | **5.5%** | 6.0% | **0%** | **34.4%** |
| `7×7, 4 item, Sale 3 / Refill All` — **Balanced** | 74.6 / 55 / 161 | 3.21m / 4.35m | 7,248 / 5,520 / 15,290 / 38,075 | 28.3% | 4.01 | 24.3 | 17.7 (46.1 / 24.7) | 9.5% | 21.5% | 0% | 37.5% |
| `7×7, 4 item, Sale 3 / Refill All` — **Smart** | 33.5 / 26 / 69 | 1.52m / 1.95m | 4,004 / 3,220 / 7,920 / 18,125 | 45.9% | 4.08 | 10.6 | 6.5 (16.2 / 9.9) | 20.0% | 1.0% | 1.0% | 37.5% |
| `7×7, 5 item, Sale 4 / Refill All` — **Balanced** | 59.1 / 47 / 107 | 2.74m / 3.45m | 3,529 / 2,905 / 6,425 / 14,340 | 16.7% | 3.17 | 14.2 | 12.5 (35.6 / 14.3) | 4.0% | 10.0% | 0% | 30.0% |

---

## 5. Phát hiện cốt lõi & Đề xuất Tuning (`CHƯA CHỐT` — chờ owner playtest)

### Phát hiện quan trọng: "Nghịch lý hụt hàng" (Stock-Drain Paradox) trên Baseline `4 / 20`
1. **Điểm tích cực:** Core loop thực sự có chiều sâu chiến thuật — **Balanced Bot** (biết tiết kiệm hàng và xả combo vào lượt kích Sale) đứng đầu bảng (`1,165` điểm, `0%` chết trước Sale đầu) vượt hẳn Greedy (`772`), Smart xả bừa (`894`) và Random (`981`).
2. **Vấn đề của thông số Baseline (`7×7, 4 item, Sale 4 / Refill 20`):**
   - Trên board 4 màu không tự refill, một nước có cascade tự nhiên thường cuốn mất **8–14 ô**, trong khi chỉ cộng **+1 năng lượng**. Sau 4 nước, người chơi tiêu hao khoảng **30–38 ô**, cộng thêm AI lấy 4 ô, nhưng Flash Sale chỉ trả lại tối đa **20 ô** (và ~35–45% số món mới rơi xuống lại tự cascade mất ngay vì board 4 màu rất dày!).
   - Hệ quả: Người chơi thích tạo combo lớn (Smart Combo-Chaser) bị **trừng phạt nặng** — chết sớm `<12` nước tới **66%** (thua cả đánh bừa Random `35%`!), thời lượng trung vị chỉ **0.64–0.93 phút**, chưa chạm mốc 2–4 phút và chưa kịp trải nghiệm hết nhịp leo thang của Difficulty Director gần Best Score.

### 3 đề xuất Tuning sẵn có ngay trong Debug Panel để owner chơi thử so sánh

1. **Đề xuất #1 — `Rec 1: 7×7, 4 item, Sale 4 / Refill All Empty` (ít thay đổi nhất so với spec gốc)**
   - Giữ nguyên board `7×7`, 4 loại item và ngưỡng 4 nước/Sale; chỉ bật **Refill All Empty** mỗi đợt Flash Sale.
   - Thời lượng vào đúng điểm ngọt **2.16–2.56 phút** (trung vị 37 nước, P90 79 nước), `0%` chết trước Sale đầu, chết sớm giảm từ `31.5% → 11%`, quá dài chỉ `3%`.
   - Cảm giác Flash Sale cực đã mắt: toàn bộ ô `SOLD OUT` được lấp đầy hàng mới rồi tự tạo cascade bonus!

2. **Đề xuất #2 — `Rec 2: 7×7, 4 item, Sale 3 / Refill 24` (nhịp Arcade nhanh, nhiều combo hơn)**
   - Hạ ngưỡng Flash Sale còn **3 nước**, nạp **24 món/đợt** (vẫn giữ cảm giác board luôn có vài ô `SOLD OUT` chứ không đầy hẳn 100%).
   - Thời lượng **2.04–2.44 phút**, tỷ lệ nước có combo tăng mạnh lên **27.3%** (trung bình `13.4` đợt Flash Sale/ván, `34.4%` vượt Best Score trong chuỗi 5 ván).

3. **Đề xuất #3 — `Rec 3: 8×8, 4 item, Sale 4 / Refill 28` (ít chết xui nhất, max combo cao nhất)**
   - Mở board lên `8×8` (64 ô), giữ ngưỡng 4 nước, nạp 28 món/đợt.
   - Chết sớm giảm xuống chỉ còn **5.5%**, trung bình đạt **Max Combo Wave 4.32** (chạm `SUPER RUSH ×3` gần như mọi ván), thời lượng **2.51–2.85 phút**, không có cảm giác bị chết oan do thiếu nước.

### Khuyến nghị bước tiếp theo sau khi owner trực tiếp chơi thử
- Nếu chọn **Rec 1 (`7×7, 4 / All`)** hoặc **Rec 2 (`7×7, 3 / 24`)**, bước balance vòng 2 có thể tinh chỉnh thêm Difficulty Director ở giai đoạn vượt `100% Best Score` (tăng số ô AI lấy `4 → 5` hoặc giảm nhẹ số refill về cuối ván) để giữ mốc `tooLong (>110 nước)` luôn `< 5%` mà không bao giờ ép thua đột ngột.
- Chỉ sau khi owner duyệt trải nghiệm core trên prototype mới bàn tới việc port sang Unity C# / tích hợp vào tab Challenge trên `main`.
