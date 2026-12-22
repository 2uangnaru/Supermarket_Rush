# Fresh Market: lịch giới thiệu 6 món mới

**Trạng thái:** ĐỀ XUẤT 22/12/2026, nhánh `feature/fresh-market-items`, chờ chủ dự án duyệt. Chưa push, chưa merge main.

- ĐÃ KIỂM CHỨNG: solver, unit/regression test (JS, Mono, Unity batchmode Expanded Checks; xem §9).
- CHƯA KIỂM CHỨNG: hình ảnh runtime trong Play Mode.
- Không có telemetry thật. Mọi tỷ lệ thắng, near-loss và thời gian chơi trong tài liệu là **proxy mô phỏng** (bot Casual/Beginner trên đồ thị trạng thái chính xác, `v5charge`), không phải số liệu người chơi.

## 1. Quyết định

| Dòng level | Món | Lần đầu | Level (ID) | Gặp lại |
|---|---|---:|---|---|
| Production V5.0 (run mặc định, 20 level) | Súp lơ xanh (ITEM_12, `O`) | #6 | L506 Easy, Gravity Rescue | #7, #8, #11, #16 |
| | Cá (ITEM_09, `F`) | #9 | L509 Easy, Relief, không Rival | #10, #11, #15, #19 |
| | Đùi gà (ITEM_10, `D`) | #14 | L514 Easy, Release, không Rival | #15, #16, #20 |
| | Cà rốt (ITEM_08, `R`) | #18 | L518 Easy, Relief, không Rival, ngay sau Hard đầu tiên | #19, #20 |
| | Nho, Chuối | — | không xuất hiện trong 20 level này (§6) | |
| Balanced V5.2 + Scale 21–50 (ứng viên, 50 level) | Nho (ITEM_07, `G`) | #14 | L614 Easy, Relief, không Rival | #17, #18, #21, #24, … (12 level) |
| | Cà rốt | #25 | L725 Easy, Relief | #26, #27, #30, … (8 level) |
| | Đùi gà | #31 | L731 Easy, Release, không Rival | #32, #33, #36, … (7 level) |
| | Chuối (ITEM_11, `B`) | #35 | L735 Easy, Relief | #36, #37, #41, … (6 level) |
| | Cá | #40 | L740 Easy, Relief, không Rival | #41, #42, #46, #49 |
| | Súp lơ xanh | #45 | L745 Easy, Relief | #46, #47, #50 |

Nguyên tắc: mỗi level giữ đúng 4 loại hàng như bản gốc. Món mới vào bằng cách **đổi tên** một món cũ trong level, nhất quán trên board, Shopping List, mục tiêu/kích hoạt của Rival và hàng FLASH SALE. Luật không phân biệt danh tính món, nên kết quả solver và mọi chỉ số độ khó **giữ nguyên tuyệt đối** (đã đo: 70 level × 65 chỉ số, 0 khác biệt). Lịch chỉ thay đổi điều người chơi nhìn thấy: độ mới, độ rõ và tải nhận thức.

## 2. Asset

- Sáu PNG `ITEM_07`–`ITEM_12` lấy từ `SR_Fresh_Market_Expansion.zip`, đặt ở `unity/Assets/Resources/Visuals/`. Định dạng RGBA 512×512.
- `.meta` sao chép importer của `ITEM_01` (sáu sprite cũ có importer giống hệt nhau): Sprite single, 100 PPU, pivot giữa, max 512, không mipmap, alphaIsTransparency, không nén. Mỗi file có GUID và spriteID mới, không trùng GUID nào trong `unity/Assets`.
- `ITEM_01`–`ITEM_06` và meta/GUID cũ không đổi. `Preview_All_12.png` chỉ dùng để đối chiếu, không import.
- Ký tự logic nối thêm sau bộ cũ: `RuleEngine.Items = "TMCELS" + "GRFDBO"`. Không đánh số lại. Save chỉ lưu id level, số level đã qua và danh sách nước đi (`AttemptReplay`), không lưu ký tự món, nên save cũ vẫn hợp lệ. Check: cùng chuỗi nước đi cho cùng kết quả trên level đã đổi tên.
- `VisualIds.Grocery` thêm `G→ITEM_07 … O→ITEM_12`. Slot `GOAL_ITEM_07`–`12` dùng cơ chế sẵn có. Nhãn debug: GRAPE, CARROT, FISH, CHICKEN, BANANA, BROCCOLI. Không đổi UI/UX, animation hay layout.

## 3. Audit progression hiện tại

- Cả 9 catalog dùng đúng 4 món: cà chua, sữa, phô mai, trứng, ở **mọi** level. Jaccard pool giữa hai level liền kề = 1,00. Xà lách và thịt chưa từng được dùng.
- Production 1–20 (#: lớp đo được, AI, SALE, mechanic gặp lần đầu):
  - Vùng dạy: #1–#5.
    - #2 Rival đầu tiên.
    - #3 Normal đầu tiên, đồng thời là level cứu hàng.
    - #4 FLASH SALE đầu tiên.
    - #5 là ví dụ năng lượng FLASH SALE, đã ghim phô mai và sữa.
  - #11 Rival thời gian đầu tiên.
  - #13 hai đợt SALE.
  - #15 vùng thích ứng.
  - #17 Hard đầu tiên.
  - #20 Hard.
  - Các level không Rival: #4, #5, #9, #14, #18.
  - Đoạn lặp dài nhất (không có gì mới): 6 level.
- Dòng V5.2 1–50: mechanic mới ở #2, #4, #6, #8, #11, #12, #13, #15 và #20 (SuperHard đầu tiên). Sau đó **#21–#50 không có luật mới nào trong 30 level**: đây là vùng nhàm chán lớn nhất. Mức "nợ độ mới" (tổng độ sâu các chuỗi lặp) là 409, so với 11 ở Production.
- Bảng audit đầy đủ (lớp, intent, board, Shopping List, Rival, SALE, mechanic gặp lần đầu) do `v5items compare` in ra. Số liệu từng level ở §7.

## 4. Đo độ rõ của món (trên PNG 512 px)

Độ nhầm 0..1 = khoảng cách màu Lab + độ trùng hue + IoU silhouette ở 24 px. Ngưỡng ghép chung một level: ≤ 0,45. Bộ gốc tệ nhất là phô mai/trứng 0,43.

| Cặp dễ nhầm | Độ nhầm | Hệ quả |
|---|---:|---|
| Phô mai / Chuối | 0,88 | chuối chỉ thay phô mai, không bao giờ đứng cạnh |
| Trứng / Đùi gà | 0,71 | đùi gà chỉ thay trứng |
| Sữa / Cá | 0,70 | cá chỉ thay sữa |
| Xà lách / Súp lơ | 0,56 | xà lách chưa dùng; giữ cách nhau |
| Cà chua / Cà rốt | 0,53 | cà rốt chỉ thay cà chua |

- Tương phản ΔE trên nền cảnh báo Rival (#7F3780): cà chua 84, sữa 59, phô mai 115, trứng 74, nho **8**, cà rốt 98, cá 75, đùi gà 70, chuối 118, súp lơ 108.
- Nho gần như cùng màu với nền vùng đỏ. Vì vậy nho chỉ được ra mắt và củng cố (2 lần đầu) ở level **không có Rival**; sau đó silhouette chùm đã quen.
- Đùi gà có tương phản thấp nhất trên mặt gỗ (ΔE 29; trứng 34, sữa 37) nhưng vẫn đọc rõ ở ô 46 px (ảnh preview §8).

## 5. Phương án và so sánh

Công cụ: `timed-rival.exe v5items compare` trên catalog gốc.
- Mỗi triết lý là lịch tốt nhất của một tìm kiếm có seed: 4 seed × 4000 mẫu (vị trí × thứ tự món), sau đó local search (dời, đổi, thêm hoặc bớt một món).
- Mọi phương án được chấm trên cùng tiêu chí. Điểm thấp là tốt; mỗi vi phạm cứng +100.

**Vi phạm cứng:**
- món mới trùng level dạy luật mới, hoặc trên Hard/SuperHard;
- nho ra mắt trong level có Rival;
- món mới không nằm trong Shopping List, hoặc không có nước ghép mở màn;
- cặp dễ nhầm trong cùng level;
- không gặp lại 2 lần trong 4 level kế tiếp;
- đổi level đã ghim.

**Điểm mềm:**
- ra mắt sát level dạy luật mới;
- ra mắt ở level Normal;
- món gặp dưới 3 lần;
- nợ độ mới;
- cặp level liền kề giống hệt;
- pool đổi quá nhiều (Jaccard < 0,65);
- món mới giống món cũ;
- phần món mới nằm trong vùng đỏ lúc ra mắt;
- điểm thưởng nếu ra mắt ngay sau đỉnh khó.

**Ràng buộc chung khi lập pool:**
- tối đa 2 món mới mỗi level;
- tối đa 1 món chưa quen (dưới 2 lần gặp);
- không món chưa quen trên Hard/SuperHard;
- luôn còn ≥ 2 món gốc làm điểm tựa;
- level ra mắt chỉ có đúng 1 món mới.

### Production V5.0 (1–20)

| Lịch | Mở món (level) | Vi phạm | Điểm (thấp = tốt) | Cạnh mechanic mới | Ra mắt ở Normal | Nợ độ mới | Món gặp < 3 lần | Chuỗi không có gì mới dài nhất | Cặp level lặp | Jaccard pool liền kề | Tỷ lệ ô hàng mới | Cặp dễ nhầm tệ nhất | Gặp lại trong 4 level |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| baseline | (none) | 0 | 3.4 | 0 | 0 | 11 | 0 | 6 | 2 | 1.00 | 0% | 0.43 |  |
| hypothesis | nho #6, cà rốt #9, cá #14, chuối #18 | 8 | 805.3 | 1 | 0 | 0 | 1 | 2 | 2 | 0.80 | 15% | 0.44 | G:0 R:2 F:2 B:2 |
| conservative | súp lơ #18 | 0 | 2.6 | 0 | 0 | 10 | 0 | 6 | 2 | 0.94 | 4% | 0.43 | O:2 |
| balanced | súp lơ #6, cá #9, đùi gà #14, cà rốt #18 | 0 | 2.1 | 1 | 0 | 0 | 0 | 2 | 1 | 0.66 | 21% | 0.44 | O:2 F:2 D:2 R:2 |
| active | cá #6, chuối #8, súp lơ #12, đùi gà #14, cà rốt #18 | 0 | 6.6 | 2 | 1 | 0 | 0 | 2 | 1 | 0.61 | 25% | 0.44 | F:2 B:2 O:2 D:2 R:2 |
- Giả thuyết trong brief vi phạm: #6 intro G blocked; #6 intro G inside a Rival level (low warning contrast); #9 intro R not in the Shopping List; #14 intro F not in the Shopping List; #14 intro F has no opening match; #18 intro B not in the Shopping List; #18 intro B has no opening match; #6 G reappears 0x in the next 4 levels
Độ nhạy trọng số: 16/18 biến thể giữ nguyên lựa chọn (đổi: cạnh mechanic mới x2 -> conservative; nợ độ mới x0.5 -> conservative).

### Dòng V5.2 (Balanced 1–20 + Scale 21–50)

| Lịch | Mở món (level) | Vi phạm | Điểm (thấp = tốt) | Cạnh mechanic mới | Ra mắt ở Normal | Nợ độ mới | Món gặp < 3 lần | Chuỗi không có gì mới dài nhất | Cặp level lặp | Jaccard pool liền kề | Tỷ lệ ô hàng mới | Cặp dễ nhầm tệ nhất | Gặp lại trong 4 level |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| baseline | (none) | 0 | 103.2 | 0 | 0 | 409 | 0 | 30 | 3 | 1.00 | 0% | 0.43 |  |
| hypothesis | nho #7, cà rốt #9, cá #14, chuối #21, đùi gà #25, súp lơ #28 | 5 | 560.4 | 1 | 0 | 214 | 1 | 22 | 2 | 0.45 | 28% | 0.44 | G:0 R:2 F:2 B:2 D:2 O:2 |
| conservative | súp lơ #25, đùi gà #31, cá #37, cà rốt #45 | 0 | 10.1 | 0 | 0 | 39 | 0 | 7 | 3 | 0.75 | 14% | 0.44 | O:2 D:2 F:2 R:2 |
| balanced | nho #14, cà rốt #25, đùi gà #31, chuối #35, cá #40, súp lơ #45 | 0 | 8.1 | 1 | 0 | 25 | 0 | 5 | 3 | 0.62 | 21% | 0.44 | G:2 R:2 D:2 B:2 F:2 O:2 |
| active | nho #14, cà rốt #25, đùi gà #31, chuối #35, cá #40, súp lơ #45 | 0 | 8.1 | 1 | 0 | 25 | 0 | 5 | 3 | 0.62 | 21% | 0.44 | G:2 R:2 D:2 B:2 F:2 O:2 |
- Giả thuyết trong brief vi phạm: #7 intro G blocked; #7 intro G inside a Rival level (low warning contrast); #9 intro R not in the Shopping List; #21 intro B has no opening match; #7 G reappears 0x in the next 4 levels
Độ nhạy trọng số: 17/18 biến thể giữ nguyên lựa chọn (đổi: cạnh mechanic mới x2 -> conservative).

**Kết luận so sánh**
- Production: lịch **cân bằng** có điểm tốt nhất (2,1, không vi phạm).
  - Chuỗi lặp dài nhất giảm từ 6 xuống 2. Nợ độ mới từ 11 xuống 0. Jaccard pool liền kề từ 1,00 xuống 0,66. 21% ô hàng là món mới. Cặp tệ nhất vẫn ≤ 0,45.
  - Lịch thận trọng (chỉ súp lơ ở #18) gần như giữ nguyên độ nhàm (nợ 10).
  - Lịch chủ động (5 món) có 2 lần ra mắt sát level dạy luật mới, 1 lần ra mắt ở Normal và pool đổi quá nhanh.
  - Giả thuyết của brief (nho #6, cà rốt #9, cá #14, chuối #18) có 8 vi phạm cứng:
    - nho #6 nằm trong level Rival có vùng đỏ cùng màu, và không gặp lại;
    - cà rốt, cá, chuối không thể vào Shopping List hoặc không có nước ghép mở màn ở các vị trí đó.
- Dòng V5.2: cân bằng và chủ động hội tụ cùng một lịch (8,1). Lịch này đưa đủ 6 món, nợ độ mới từ 409 xuống 25, chuỗi lặp dài nhất từ 30 xuống 5. Lịch thận trọng chỉ đưa 4 món (10,1).
- Độ nhạy: nhân đôi hoặc giảm nửa từng trọng số, Production giữ lựa chọn 16/18 lần, V5.2 giữ 17/18 lần.
  - Chỉ khi phạt "ra mắt sát luật mới" gấp đôi, hoặc coi nhẹ độ nhàm một nửa, thì lịch thận trọng mới thắng.
  - Đây là đánh đổi để A/B test xác nhận (§11).
- Lặp lại từ catalog gốc cho ra đúng catalog đã commit, từng byte (`v5items apply`).

## 6. Lý do từng món và vì sao không chọn ô lân cận

### Production V5.0

- **Súp lơ #6 (L506):** level yên đầu tiên sau khi FLASH SALE được dạy (#4) và củng cố (#5).
  - Súp lơ không có cặp nhầm trong bộ gốc và có tương phản cao trên vùng đỏ (108), nên an toàn cả trong level có Rival.
  - Thay phô mai, là mục tiêu chính (Súp lơ ×9), có nước ghép mở màn, 12% ô súp lơ nằm trong vùng đỏ: một tình huống cứu hàng nhẹ.
  - Không chọn #4 (dạy FLASH SALE), #5 (đã ghim phô mai và sữa), #7/#8 (Normal).
- **Cá #9 (L509):** level Relief không Rival. Cá chỉ có thể thay sữa (cặp nhầm 0,70), và ở đây sữa là toàn bộ Shopping List (Cá ×9).
  - Không chọn #8 (Normal, cách súp lơ chưa đủ 3 level), #10 (Normal), #11 (dạy Rival thời gian).
- **Đùi gà #14 (L514):** level Release không Rival duy nhất trong đoạn #12–#16. Đùi gà thay trứng (0,71).
  - Đánh đổi: #14 nằm giữa #13 (hai đợt SALE) và #15 (vùng thích ứng), được tính là 1 lần "sát luật mới".
  - #12 cũng sát #11 và #13. #16 sát #15 và Hard đầu tiên #17.
  - Chọn đùi gà thay vì chuối vì chuối phải thay phô mai, cặp giống nhau nhất (0,88). Hai phương án có điểm ngang nhau, nên tie-break theo độ giống món cũ.
- **Cà rốt #18 (L518):** Relief không Rival, ngay sau Hard đầu tiên: phần thưởng sau đỉnh. Cà rốt thay cà chua (0,53) và là toàn bộ Shopping List (×13).
  - Gặp lại ở #19 và #20. Đến Hard #20, cà rốt đã gặp 2 lần nên được coi là đã quen.
- **Nho và chuối không vào Production 1–20:**
  - Nho cần 2 level không Rival trong 4 level sau lần ra mắt. Production không có cặp level không Rival nào gần nhau như vậy sau #5 (chỉ có #9, #14, #18).
  - Món thứ 5 (chuối) làm tăng học dồn và ra mắt ở Normal (lịch chủ động có điểm 6,6 so với 2,1).
  - Hai món này xuất hiện trong dòng V5.2 và các content sau.

### Dòng V5.2

- **Nho #14 (L614):** Relief không Rival, ngay sau cụm luật mới #11–#13.
  - Hai lần củng cố: #17 không Rival; #18 (lúc này nho đã gặp 2 lần nên được vào level có Rival).
  - Không chọn #9 (sau #9 là 4 level có Rival nên nho không gặp lại được), #10–#13 (cụm luật mới).
- **Cà rốt #25, Đùi gà #31, Chuối #35, Cá #40, Súp lơ #45:** đều là level Easy Relief/Release, rải đều mỗi 4–6 level trong đoạn #21–#50 vốn không có luật mới. Mỗi món mới là "sự kiện" thay thế cho mechanic còn thiếu.
  - Thứ tự đặt món ít nhầm trước (cà rốt), các món có cặp nhầm mạnh (chuối/phô mai, cá/sữa) về sau. Chỉ ra mắt sau khi người chơi đã quen đọc board nhiều món.
  - Chuối #35 có 25% ô nằm trong vùng đỏ.
  - Súp lơ #45 có 50% ô nằm trong vùng đỏ. Chấp nhận được vì tương phản cao (108), và cứu hàng khỏi vùng đỏ là USP. Vẫn ghi lại để Designer xem.

## 7. Bảng từng level

Số liệu là proxy mô phỏng, giống hệt trước và sau thay đổi (§8). Các cột:
- **Casual/Beginner win:** tỷ lệ thắng của bot.
- **Near-loss:** tỷ lệ ván chạm trạng thái suýt thua.
- **Cứu được:** tỷ lệ thắng sau khi suýt thua.
- **Thời gian:** số nước × thời gian nghĩ (`ChargeAnalysis.ThinkSeconds`).

### Production V5.0

| # | ID | Lớp | Mechanic / AI | Pool cũ → mới | Món mới (lần thứ) | Chi phí nhận thức | Casual / Beginner win | Near-loss / cứu được | Thời gian | Solver (min) | Hành động |
|---:|---:|---|---|---|---|---|---|---|---:|---|---|
| 1 | 1 | Easy | không Rival, SALE 0 | CEMT | — | thấp | 100% / 100% | 0% / 0% | 5 s | solvable (1) | giữ nguyên |
| 2 | 2 | Easy | 1× lượt, SALE 0; mới: Rival | CEMT | — | học mechanic | 89% / 72% | 0% / 0% | 14 s | solvable (3) | giữ nguyên |
| 3 | 3 | Normal | 1× lượt, SALE 0; mới: Normal đầu | CEMT | — | học mechanic | 95% / 81% | 21% / 91% | 5 s | solvable (1) | giữ nguyên |
| 4 | 504 | Easy | không Rival, SALE 1; mới: FLASH SALE | CEMT | — | học mechanic | 96% / 83% | 0% / 0% | 12 s | solvable (2) | giữ nguyên |
| 5 | 505 | Easy | không Rival, SALE 1 | CEMT | — | thấp | 99% / 93% | 0% / 15% | 12 s | solvable (2) | giữ nguyên |
| 6 | 506 | Easy | 1× lượt, SALE 1 | CEMT → EMOT | Súp lơ (lần đầu) | học 1 món | 80% / 58% | 0% / 44% | 13 s | solvable (2) | đổi tên C=O |
| 7 | 507 | Normal | 1× lượt, SALE 1 | CEMT → CMOT | Súp lơ (2) | thấp, 1 món đang quen | 92% / 72% | 100% / 92% | 16 s | solvable (3) | đổi tên E=O |
| 8 | 508 | Normal | 1× lượt, SALE 1 | CEMT → EMOT | Súp lơ (3) | thấp | 80% / 56% | 4% / 62% | 14 s | solvable (3) | đổi tên C=O |
| 9 | 509 | Easy | không Rival, SALE 1 | CEMT → CEFT | Cá (lần đầu) | học 1 món | 98% / 91% | 0% / 31% | 15 s | solvable (2) | đổi tên M=F |
| 10 | 510 | Normal | 1× lượt, SALE 1 | CEMT → CEFT | Cá (2) | thấp, 1 món đang quen | 83% / 54% | 47% / 84% | 21 s | solvable (4) | đổi tên M=F |
| 11 | 511 | Easy | 1× thời gian, SALE 1; mới: Rival thời gian | CEMT → CFOT | Cá (3), Súp lơ (4) | học mechanic | 95% / 85% | 0% / 0% | 16 s | solvable (3) | đổi tên E=F,M=O |
| 12 | 512 | Easy | 1× lượt, SALE 1 | CEMT | — | thấp | 93% / 78% | 3% / 43% | 13 s | solvable (2) | giữ nguyên |
| 13 | 513 | Normal | 1× lượt, SALE 2; mới: 2 đợt SALE | CEMT | — | học mechanic | 87% / 63% | 1% / 52% | 17 s | solvable (3) | giữ nguyên |
| 14 | 514 | Easy | không Rival, SALE 1 | CEMT → CDMT | Đùi gà (lần đầu) | học 1 món | 99% / 95% | 0% / 0% | 12 s | solvable (2) | đổi tên E=D |
| 15 | 515 | Normal | 1× lượt, SALE 1; mới: vùng thích ứng | CEMT → CDFT | Đùi gà (2), Cá (4) | học mechanic, 1 món đang quen | 85% / 59% | 0% / 10% | 15 s | solvable (3) | đổi tên E=D,M=F |
| 16 | 516 | Easy | 1× lượt, SALE 1 | CEMT → CDMO | Đùi gà (3), Súp lơ (5) | thấp | 99% / 95% | 0% / 7% | 11 s | solvable (2) | đổi tên E=D,T=O |
| 17 | 517 | Hard | 1× lượt, SALE 1; mới: Hard đầu | CEMT | — | học mechanic | 42% / 17% | 100% / 42% | 16 s | solvable (4) | giữ nguyên |
| 18 | 518 | Easy | không Rival, SALE 1 | CEMT → CEMR | Cà rốt (lần đầu) | học 1 món | 96% / 84% | 0% / 0% | 11 s | solvable (2) | đổi tên T=R |
| 19 | 519 | Normal | 1× lượt, SALE 1 | CEMT → CEFR | Cá (5), Cà rốt (2) | thấp, 1 món đang quen | 79% / 70% | 100% / 79% | 16 s | solvable (3) | đổi tên M=R,T=F |
| 20 | 520 | Hard | 1× lượt, SALE 2 | CEMT → CDMR | Đùi gà (4), Cà rốt (3) | thấp | 64% / 34% | 100% / 64% | 19 s | solvable (4) | đổi tên E=R,T=D |

### Dòng V5.2 (Balanced 1–20, Scale 21–50)

| # | ID | Lớp | Mechanic / AI | Pool cũ → mới | Món mới (lần thứ) | Chi phí nhận thức | Casual / Beginner win | Near-loss / cứu được | Thời gian | Solver (min) | Hành động |
|---:|---:|---|---|---|---|---|---|---|---:|---|---|
| 1 | 1 | Easy | không Rival, SALE 0 | CEMT | — | thấp | 100% / 100% | 0% / 0% | 5 s | solvable (1) | giữ nguyên |
| 2 | 2 | Easy | 1× lượt, SALE 0; mới: Rival | CEMT | — | học mechanic | 89% / 72% | 0% / 0% | 14 s | solvable (3) | giữ nguyên |
| 3 | 3 | Easy | 1× lượt, SALE 0 | CEMT | — | thấp | 95% / 81% | 21% / 91% | 5 s | solvable (1) | giữ nguyên |
| 4 | 604 | Easy | không Rival, SALE 1; mới: FLASH SALE | CEMT | — | học mechanic | 93% / 79% | 0% / 12% | 13 s | solvable (2) | giữ nguyên |
| 5 | 605 | Easy | không Rival, SALE 1 | CEMT | — | thấp | 95% / 86% | 0% / 0% | 11 s | solvable (2) | giữ nguyên |
| 6 | 606 | Normal | 1× lượt, SALE 1; mới: Normal đầu | CEMT | — | học mechanic | 60% / 45% | 0% / 72% | 14 s | solvable (3) | giữ nguyên |
| 7 | 607 | Easy | 1× lượt, SALE 1 | CEMT | — | thấp | 94% / 82% | 100% / 94% | 12 s | solvable (2) | giữ nguyên |
| 8 | 608 | Hard | 1× lượt, SALE 1; mới: Hard đầu | CEMT | — | học mechanic | 53% / 17% | 100% / 53% | 13 s | solvable (3) | giữ nguyên |
| 9 | 609 | Easy | không Rival, SALE 1 | CEMT | — | thấp | 99% / 92% | 0% / 0% | 14 s | solvable (2) | giữ nguyên |
| 10 | 610 | Normal | 1× lượt, SALE 1 | CEMT | — | thấp | 79% / 49% | 1% / 86% | 20 s | solvable (3) | giữ nguyên |
| 11 | 611 | Easy | 1× thời gian, SALE 1; mới: Rival thời gian | CEMT | — | học mechanic | 89% / 68% | 1% / 31% | 16 s | solvable (3) | giữ nguyên |
| 12 | 612 | Normal | 1× lượt, SALE 2; mới: 2 đợt SALE | CEMT | — | học mechanic | 58% / 21% | 0% / 0% | 20 s | solvable (3) | giữ nguyên |
| 13 | 613 | Normal | 2× thời gian, SALE 1; mới: 2 Rival | CEMT | — | học mechanic | 65% / 33% | 22% / 89% | 19 s | solvable (4) | giữ nguyên |
| 14 | 614 | Easy | không Rival, SALE 1 | CEMT → CEGT | Nho (lần đầu) | học 1 món | 97% / 90% | 0% / 0% | 11 s | solvable (2) | đổi tên M=G |
| 15 | 615 | Normal | 2× lượt, SALE 1; mới: vùng thích ứng | CEMT | — | học mechanic | 69% / 43% | 31% / 56% | 18 s | solvable (3) | giữ nguyên |
| 16 | 616 | Hard | 1× lượt, SALE 2 | CEMT | — | thấp | 38% / 13% | 100% / 38% | 20 s | solvable (4) | giữ nguyên |
| 17 | 617 | Easy | không Rival, SALE 1 | CEMT → CGMT | Nho (2) | thấp, 1 món đang quen | 92% / 74% | 0% / 17% | 15 s | solvable (3) | đổi tên E=G |
| 18 | 618 | Normal | 2× thời gian, SALE 1 | CEMT → CEGT | Nho (3) | thấp | 58% / 20% | 37% / 89% | 21 s | solvable (4) | đổi tên M=G |
| 19 | 619 | Normal | 1× thời gian, SALE 1 | CEMT | — | thấp | 69% / 42% | 20% / 64% | 14 s | solvable (2) | giữ nguyên |
| 20 | 620 | SuperHard | 2× lượt, SALE 2; mới: SuperHard đầu | CEMT | — | học mechanic | 24% / 5% | 100% / 24% | 19 s | solvable (5) | giữ nguyên |
| 21 | 721 | Easy | không Rival, SALE 1 | CEMT → CGMT | Nho (4) | thấp | 98% / 89% | 0% / 93% | 16 s | solvable (2) | đổi tên E=G |
| 22 | 722 | Normal | 1× lượt, SALE 1 | CEMT | — | thấp | 60% / 22% | 2% / 4% | 12 s | solvable (2) | giữ nguyên |
| 23 | 723 | Normal | 1× lượt, SALE 1 | CEMT | — | thấp | 70% / 38% | 100% / 70% | 17 s | solvable (4) | giữ nguyên |
| 24 | 724 | Hard | 1× lượt, SALE 1 | CEMT → CEGT | Nho (5) | thấp | 49% / 29% | 100% / 49% | 17 s | solvable (4) | đổi tên M=G |
| 25 | 725 | Easy | 1× lượt, SALE 1 | CEMT → CEMR | Cà rốt (lần đầu) | học 1 món | 87% / 56% | 0% / 0% | 16 s | solvable (3) | đổi tên T=R |
| 26 | 726 | Normal | 1× lượt, SALE 2 | CEMT → CEMR | Cà rốt (2) | thấp, 1 món đang quen | 63% / 28% | 2% / 95% | 16 s | solvable (2) | đổi tên T=R |
| 27 | 727 | Normal | 1× thời gian, SALE 1 | CEMT → CGMR | Nho (6), Cà rốt (3) | thấp | 59% / 42% | 100% / 59% | 15 s | solvable (3) | đổi tên E=R,T=G |
| 28 | 728 | Easy | 1× lượt, SALE 2 | CEMT | — | thấp | 95% / 81% | 0% / 0% | 15 s | solvable (2) | giữ nguyên |
| 29 | 729 | Normal | 2× lượt, SALE 1 | CEMT | — | thấp | 74% / 55% | 100% / 74% | 17 s | solvable (3) | giữ nguyên |
| 30 | 730 | Hard | 1× lượt, SALE 2 | CEMT → EGMR | Nho (7), Cà rốt (4) | thấp | 39% / 13% | 8% / 88% | 17 s | solvable (3) | đổi tên C=G,T=R |
| 31 | 731 | Easy | không Rival, SALE 1 | CEMT → CDMT | Đùi gà (lần đầu) | học 1 món | 98% / 94% | 0% / 0% | 11 s | solvable (2) | đổi tên E=D |
| 32 | 732 | Normal | 2× lượt, SALE 1 | CEMT → CDMT | Đùi gà (2) | thấp, 1 món đang quen | 73% / 46% | 0% / 0% | 15 s | solvable (3) | đổi tên E=D |
| 33 | 733 | Normal | 2× thời gian, SALE 1 | CEMT → CDGM | Đùi gà (3), Nho (8) | thấp | 64% / 33% | 25% / 61% | 19 s | solvable (3) | đổi tên E=G,T=D |
| 34 | 734 | Hard | 1× lượt, SALE 2 | CEMT → CEMR | Cà rốt (5) | thấp | 55% / 18% | 2% / 10% | 16 s | solvable (3) | đổi tên T=R |
| 35 | 735 | Easy | 1× lượt, SALE 2 | CEMT → BEMT | Chuối (lần đầu) | học 1 món | 98% / 93% | 0% / 0% | 22 s | solvable (3) | đổi tên C=B |
| 36 | 736 | Normal | 2× lượt, SALE 1 | CEMT → BDMT | Chuối (2), Đùi gà (4) | thấp, 1 món đang quen | 58% / 25% | 5% / 22% | 19 s | solvable (4) | đổi tên C=B,E=D |
| 37 | 737 | Easy | 1× lượt, SALE 1 | CEMT → BEGM | Chuối (3), Nho (9) | thấp | 97% / 90% | 0% / 47% | 15 s | solvable (3) | đổi tên C=B,T=G |
| 38 | 738 | Normal | 1× lượt, SALE 1 | CEMT → CEMR | Cà rốt (6) | thấp | 58% / 25% | 2% / 25% | 18 s | solvable (4) | đổi tên T=R |
| 39 | 739 | SuperHard | 2× lượt, SALE 2 | CEMT → CDMT | Đùi gà (5) | thấp | 24% / 3% | 100% / 24% | 21 s | solvable (4) | đổi tên E=D |
| 40 | 740 | Easy | không Rival, SALE 1 | CEMT → CEFT | Cá (lần đầu) | học 1 món | 98% / 90% | 0% / 0% | 11 s | solvable (2) | đổi tên M=F |
| 41 | 741 | Normal | 1× thời gian, SALE 1 | CEMT → BEFT | Chuối (4), Cá (2) | thấp, 1 món đang quen | 78% / 50% | 100% / 78% | 14 s | solvable (2) | đổi tên C=F,M=B |
| 42 | 742 | Normal | 2× lượt, SALE 2 | CEMT → EFGT | Cá (3), Nho (10) | thấp | 58% / 40% | 3% / 3% | 27 s | solvable (3) | đổi tên C=G,M=F |
| 43 | 743 | Normal | 1× lượt, SALE 1 | CEMT → CDMR | Đùi gà (6), Cà rốt (7) | thấp | 60% / 21% | 100% / 60% | 16 s | solvable (3) | đổi tên E=R,T=D |
| 44 | 744 | Hard | 1× lượt, SALE 1 | CEMT → BEMT | Chuối (5) | thấp | 47% / 17% | 40% / 74% | 23 s | solvable (4) | đổi tên C=B |
| 45 | 745 | Easy | 1× lượt, SALE 1 | CEMT → CEMO | Súp lơ (lần đầu) | học 1 món | 90% / 70% | 4% / 39% | 14 s | solvable (2) | đổi tên T=O |
| 46 | 746 | Normal | 1× lượt, SALE 2 | CEMT → CFOT | Cá (4), Súp lơ (2) | thấp, 1 món đang quen | 61% / 24% | 0% / 6% | 17 s | solvable (3) | đổi tên E=O,M=F |
| 47 | 747 | Easy | 1× thời gian, SALE 1 | CEMT → CGMO | Nho (11), Súp lơ (3) | thấp | 96% / 88% | 2% / 2% | 12 s | solvable (2) | đổi tên E=G,T=O |
| 48 | 748 | Normal | 2× thời gian, SALE 1 | CEMT → CDMR | Đùi gà (7), Cà rốt (8) | thấp | 69% / 45% | 36% / 45% | 16 s | solvable (3) | đổi tên E=D,T=R |
| 49 | 749 | Hard | 1× lượt, SALE 2 | CEMT → BEFT | Chuối (6), Cá (5) | thấp | 37% / 21% | 92% / 40% | 19 s | solvable (4) | đổi tên C=B,M=F |
| 50 | 750 | SuperHard | 2× lượt, SALE 2 | CEMT → CGMO | Nho (12), Súp lơ (4) | thấp | 25% / 4% | 91% / 26% | 19 s | solvable (4) | đổi tên E=O,T=G |

## 8. Trước và sau

**Gameplay (đổi tên món không đổi luật).** Chạy `v5charge` trước và sau trên 70 level của ba catalog, so sánh khoảng 65 chỉ số mỗi level:
- solver và số trạng thái, nước tối thiểu, số nước mở màn;
- difficulty/quality/tension, lớp đo được, gate;
- win rate Random/Casual/Beginner/Experienced/Rescue/Lookahead;
- near-loss, khả năng cứu, comeback, deadlock;
- thời gian ước tính, các chỉ số năng lượng SALE.

Kết quả: **0 khác biệt**, chỉ khác nhãn món và thời gian chạy máy. Turn-based và timed vẫn tách riêng như bản gốc. Không level nào chuyển từ solved sang impossible hay unknown.

**Độ mới (proxy):**

| Chỉ số | Production trước | Production sau | V5.2 trước | V5.2 sau |
|---|---:|---:|---:|---:|
| Món khác nhau người chơi gặp | 4 | 8 | 4 | 10 |
| Level có món mới | 0/20 | 12/20 | 0/50 | 29/50 |
| Chuỗi dài nhất không có gì mới | 6 | 2 | 30 | 5 |
| Nợ độ mới | 11 | 0 | 409 | 25 |
| Jaccard pool liền kề | 1,00 | 0,66 | 1,00 | 0,62 |
| Cặp dễ nhầm tệ nhất trong một level | 0,43 | 0,44 | 0,43 | 0,44 |
| Món đầu tiên xuất hiện | — | #6 (khoảng 48 s chơi proxy) | — | #14 (khoảng 176 s proxy) |
| Khoảng cách lớn nhất giữa hai lần gặp lại | — | 5 | — | 5 |

**Preview (ĐỀ XUẤT, chưa phải ảnh runtime).** Ghép sprite thật `ITEM_xx`, mặt gỗ `BOARD_02` và nền cảnh báo #7F3780 ở ô 46 px:
- [preview_first_exposure.png](fresh_market/preview_first_exposure.png): 4 level ra mắt của Production;
- [preview_rival_and_mixed.png](fresh_market/preview_rival_and_mixed.png): nho ra mắt, chuối ra mắt trong vùng đỏ, Hard #20 với cà rốt và đùi gà, L747 có nho và súp lơ.

Các món đều đọc rõ ở ô nhỏ, trong Shopping List và trên nền vùng đỏ. Hình ảnh trong Unity Play Mode (animation item fly, reaction) CHƯA KIỂM CHỨNG.

## 9. Kiểm thử đã chạy (22/12/2026, nhánh `feature/fresh-market-items`)

- **JS:** core, expanded-reference, bot-reference (75 policy), timed-rival (239), flash-sale (11305), production-v5 (2446), initial-board (873, 108 level đầy lúc bắt đầu), rival-retarget, mobile-layout (200). PASS.
- **Mono (cùng nguồn C# như CI .NET):**
  - Unit 28303 assertion, Generator V5/V5.1/V5.2, Initial board 1294, Rival countdown 88503, Charge 1605: PASS.
  - **Fresh Market item checks (mới):**
    - registry append-only và ID ổn định;
    - bảng cặp dễ nhầm;
    - đổi tên không đổi solver;
    - nước đi đã lưu replay giống hệt;
    - planner deterministic;
    - từng dòng level đúng lịch: ra mắt đúng chỗ, là mục tiêu, có nước ghép, gặp lại ≥ 2 lần trong 4 level, không cặp nhầm, không món lạ trên Hard, nho ra mắt không Rival, level ghim giữ nguyên, SALE không nạp món chưa mở.
  - PASS.
- **Kiểm thử phủ định:** catalog gốc (chưa có món mới) và một catalog cố ý cài nho vào level 9 đều bị `ItemChecks` từ chối.
- **Unity 6000.0.80f1 batchmode Expanded Checks:** 17 khối PASS, kể cả `ItemChecks` (776 check) và "Item sprites PASS: 12 ITEM sprites load at 512x512, 100 PPU". Unity tự sinh `.meta` cho 3 script mới. Importer của ITEM_07–12 giữ giống ITEM_01 sau khi import.
- **Play Mode smoke Production:** FAIL ở bước điều hướng UI ("exit did not return to level 4 Play"), trước khi tới level có món mới. Đây là đúng lỗi đã có trên main trước thay đổi này, ghi trong `FLASH_SALE_CHARGE_BALANCE_REPORT.md`, không do dữ liệu level.
  - Các bước trước đó PASS: migrate progress, 5 giỏ Checkout, L504 có badge Easy.
  - Hình ảnh món mới trong Play Mode vẫn CHƯA KIỂM CHỨNG.

## 10. Thay đổi

**Core:**
- `RuleEngine.Items` nối thêm `GRFDBO`.
- `ItemCatalog` mới: tên, ID visual, tương phản, bảng độ nhầm 66 cặp.
- `GenBoard.Pal` dùng `RuleEngine.Items`.
- `RuleEngine` validate target và hàng SALE theo `Items` (sẵn có).

**Generator và tool:**
- `ItemPlanner` (`Core/Generation`): beat progression, lập pool, đổi tên, tìm lịch, chấm điểm, hai lịch đã chọn `ProductionV5` và `LineV52`.
- `SlotSpec.Items`: Generator V5 đổi tên level được chấp nhận theo món của slot, nên không nhìn danh tính món khi tìm kiếm.
- CLI `v5items compare|apply`, có trong README tool.

**Dữ liệu:**
- `levels/production_v5_levels.json` (12 level đổi tên), `production_v5_2_balanced.json` (3), `v5_2_scale_21_50_experimental.json` (26).
- Mirror `unity/Assets/Resources/ProductionLevels.json`, `CandidateBalancedLevels.json`, `tests/fixtures/v5_2/*`.
- Level 1–3, L505 và các pack cũ không đổi.

**Presentation:** `VisualIds.Grocery` / `SlotIds` thêm ITEM_07–12; nhãn món trong `MobilePrototype.Item`; palette Level Editor.

**Web reference:** `prototype/core.mjs` validate 12 món; `prototype/index.html` thêm icon và tên.

**Tài liệu:** `ART_ASSET_MANIFEST`, `VISUAL_ASSET_ANIMATION_MAP`, `FEEDBACK_V2` (ID mới, không đổi ID cũ), tài liệu này, Decision Log trong `MASTER_CONTEXT`, `CODEX_HANDOFF`, `AGENTS.md`.

## 11. Giới hạn và A/B test đề xuất

**Giới hạn:**
- Độ nhầm và tương phản đo trên PNG, chưa đo trên thiết bị thật.
- Thời gian và win rate là proxy bot.
- Mục tiêu gặp lại ít nhất mỗi 4 level là best-effort: khoảng cách lớn nhất thực tế là 5.
- Xà lách và thịt vẫn chưa được dùng.
- Chưa xem animation trong Play Mode.

**A/B test (ĐỀ XUẤT, không triển khai analytics live; Analytics V1 vẫn chỉ local, opt-in):**
- **Nhóm:** A = chỉ 4 món gốc (catalog trước Fresh Market); B = lịch này. Chia theo install.
- **Chỉ số chính:**
  - giữ chân D1/D7;
  - số level mỗi phiên;
  - tỷ lệ bỏ cuộc tại level ra mắt và level kế tiếp;
  - tỷ lệ chơi lại.
- **Chỉ số nhận diện:**
  - tỷ lệ swap sai và thời gian đến nước đầu ở level ra mắt;
  - tỷ lệ cứu hàng khỏi vùng đỏ khi vùng chứa món mới (đặc biệt nho, chuối #35, súp lơ #45).
- **Guardrail:** win rate từng level. Thiết kế bảo đảm hai nhóm có độ khó giống hệt, nên nếu win rate lệch thì đó là do nhận diện món. Khi lệch quá 3 điểm, xem lại cặp món đó.
- **Biến thể phụ:** lịch thận trọng (độ nhạy §5 cho thấy đây là lựa chọn kế tiếp nếu người chơi bị quá tải).
