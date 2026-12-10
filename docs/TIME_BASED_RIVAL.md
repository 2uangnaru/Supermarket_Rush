# Time-Based Rival — Design Spec, triển khai và kết quả

Nhánh `feature/time-based-rival` (từ main `e953015`). Chưa merge, chờ chủ dự án review. Cập nhật: 10/12/2026 (phase 2, sau review commit `0be4cbb`).

**Mục tiêu:** game hay hơn, không phải thêm mechanic. Timer chỉ được dùng khi tạo ra cuộc đua thật hoặc khoảnh khắc "vừa kịp cứu" mà bản theo lượt không có, và không bất công với người chơi chậm.

## 0. Trạng thái
| Mục | Trạng thái |
|---|---|
| Rule Engine C#: turn / hybrid / true / triggered, floor 0 | ĐÃ TRIỂN KHAI, ĐÃ KIỂM CHỨNG bằng unit check trên Mono (Unity 6000.0.80f1) |
| JS mirror `prototype/core.mjs` + `tests/timed-rival.test.mjs` (thêm floor 0, độ phủ pack) | ĐÃ TRIỂN KHAI; phase 1 pass trên CI; phần phase 2 **chưa chạy** (máy không có Node), CI chạy khi push |
| Bot giới hạn nhận thức (Heuristic) + tách 3 loại cứu | ĐÃ TRIỂN KHAI, ĐÃ KIỂM CHỨNG tính nhất quán; tham số là **giả thuyết**, chưa so với người chơi |
| Designer theo họ timing (gate Hybrid / True / Triggered) | ĐÃ TRIỂN KHAI; ngưỡng là ĐỀ XUẤT |
| Level Generator tái lập (port từ RD sandbox) + Flash Sale motif + CLI `generate` + nút Editor | ĐÃ TRIỂN KHAI; tái lập ĐÃ KIỂM CHỨNG (5 lệnh generate chạy lại cho file giống từng byte) |
| Pack 6 level (105, 102, 106, 107, 108, 109) + progression mới | ĐÃ TRIỂN KHAI, solver verify + Designer gate pass; 101/103/104 rút khỏi pack |
| Unity: Editor + runtime biên dịch với DLL Unity | ĐÃ KIỂM CHỨNG biên dịch độc lập; **chưa import/chạy trong Unity Editor** (batchmode bị chặn license, exit 198) |
| Cảm nhận người chơi, độ dài timer thật | CHƯA KIỂM CHỨNG. Cần playtest |

## 1. Bốn họ timing (ĐỀ XUẤT, đã triển khai)
| Họ | Dữ liệu | Luật | Dùng khi |
|---|---|---|---|
| **Turn-Based** (mặc định) | `mode` trống/`turn` | AI lấy sau đúng `countdown` lượt | Puzzle suy luận sâu, cứu sát nút, mọi level gốc |
| **Hybrid** | `mode: time`, `expiry: nextMove`, `countdown` = floor F ≥ 0 | Hết giờ **và** đã đi ≥ F nước → AI lấy sau nước kế tiếp. Không bao giờ lấy khi người chơi đứng yên | Giới thiệu đồng hồ, level cần bảo đảm số lượt |
| **True** | `mode: time`, `expiry: immediate`, floor F ≥ 0 (cho phép 0) | Hết giờ trên board ổn định (đã đủ F) → AI lấy **ngay**, không cần người chơi đi thêm; không tính là một lượt | Board **có hàng dư, vùng đỏ nhỏ dễ đọc, còn đường thắng sau khi bị lấy** |
| **Triggered** | `mode: triggered` + `activateItem`/`activateCount`, kèm timer Hybrid hoặc True | Mối đe dọa chỉ xuất hiện khi đã gom đủ `activateCount` món `activateItem` (Flash Sale giữa màn) | Biến cố giữa lúc chơi bình thường |

`RuleEngine.Timing(e)` trả về `turn`/`hybrid`/`true`; `RuleEngine.IsTriggered(e)` cho biết có điều kiện kích hoạt. Validate: turn vẫn cần `countdown ≥ 1`; timed cho phép 0.

**Luật chung giữ nguyên từ phase 1:** timer chỉ đếm thời gian hoạt động (dừng khi resolve, modal, pause, nền), 1,5 s công bố, nước nhận trước 0 s là kịp giờ, nước đi luôn resolve hết rồi AI mới hành động và chỉ khi chưa thắng, công bố đủ loại hàng/số lượng/vùng đỏ/thời gian. Mọi level timed phải thắng được với mọi thời điểm hết giờ (`RobustAnyTiming`), không booster.

**Không bỏ floor trên board critical:** Designer chỉ thử True khi board có hàng dư (`TrueSurplusMin`), vùng đỏ ≤ 4 ô, capacity ≤ 2. Không level gốc nào đạt điều kiện này (hầu hết tồn kho vừa khít), nên quét 15 level không đề xuất True cho level nào (§6.2).

## 2. Bot mô phỏng (phase 2)

### 2.1 Bot giới hạn nhận thức
Phase 1 dùng chính sách tối ưu cộng nhiễu ε, nên Beginner vẫn chọn gần tối ưu. Phase 2 thay bằng chính sách **Heuristic** (`PolicyKind.Heuristic`):
- **Nhận thức board** (`SeesGravity`, `SeesCascade`): bot chỉ "thấy" kết quả nước đi đến match đầu tiên, đến hết gravity đầu, hoặc toàn bộ cascade.
- **Nhìn trước** (`PlanDepth`): số nước của chính mình được tính trước (chiết khấu 0,9). Khi nhìn trước, bot giả định AI hành động sớm nhất có thể (thận trọng).
- **Chú ý Red Zone** (`RedZoneAttention`): tỉ lệ quyết định có xét mối đe dọa. Khi xét: +3 cho mỗi món mục tiêu rời vùng, −5 cho mỗi món thiếu nếu AI lấy.
- Điểm một nước = món mục tiêu thu được + 0,05 × ô xóa + 100 nếu thắng; chọn bằng softmax nhiệt độ `Temperature`, cộng ε nước ngẫu nhiên.
- Expert giữ chính sách tối ưu (trần trên). Profile cũ tạo bằng constructor 4 tham số vẫn là Optimal (tương thích).

| Profile | Median (s) | ε | Nhìn trước | Gravity | Cascade | Chú ý vùng đỏ | Nhiệt độ |
|---|---|---|---|---|---|---|---|
| Beginner | 10 | 0,10 | 1 | không | không | 50% | 1,0 |
| Casual | 6,5 | 0,08 | 2 | có | không | 70% | 0,7 |
| Average | 4,5 | 0,05 | 2 | có | có | 85% | 0,5 |
| Experienced | 3,0 | 0,03 | 3 | có | có | 95% | 0,3 |
| Expert | 2,0 | 0,03 | tối ưu | | | | |

Kiểm chứng tính chất (unit check): trên L4 (gravity rescue 2 nước), Beginner thắng 7%, Beginner nhìn thấy gravity nhưng chỉ nhìn 1 nước thắng 8%, nhìn 2 nước + thấy gravity thắng 80%, chính sách tối ưu cùng nhiễu thắng 86%. Tức là giới hạn nằm ở **khả năng lập kế hoạch và nhận thức**, không ở nhiễu.

**Giới hạn:** tham số là giả thuyết. Bot Beginner chủ đích bi quan: thắng L2 theo lượt chỉ 24%, L4 7%, L8 13%. Con số này là cận dưới của người chơi chưa hiểu gravity, **không phải** win rate người thật. Cần analytics để hiệu chỉnh (§9).

### 2.2 Tách khoảnh khắc cứu (loại trừ nhau, không cộng dồn)
| Chỉ số | Định nghĩa | Dùng cho điểm Designer? |
|---|---|---|
| **LastSecond** (True Last-Second Rescue) | Cứu khi timer **còn chạy**, trong 2 s cuối, và ≤ ½ số nước hợp lệ cứu được | Có (giá trị chính của timer) |
| **Overtime** (Overtime Rescue) | Cứu **sau khi đồng hồ đã hết**, nhờ floor hoặc nextMove | **Không**, chỉ báo cáo: đây là khoảnh khắc theo lượt bị dời muộn |
| **LastTurn** (Last-Turn Rescue) | Cứu ở lượt cuối của bản theo lượt (chỉ có trong baseline) | Làm mốc so sánh cho Hybrid |

Thêm: **Activated** (tỉ lệ ván mối đe dọa thực sự xuất hiện, quan trọng cho Triggered), **WinIfSaved** (P thắng | AI không lấy được gì), **TimeoutCost** = WinIfSaved − PTR (cái giá của việc thua cuộc đua). PTR = P(thắng | AI đã lấy).

## 3. Designer theo họ timing
Mỗi ứng viên (activation × T × expiry × F) được so với **chính level đó** ở bản tham chiếu theo lượt (cùng engine, cùng profile). Hybrid thử F từ độ sâu cứu tối thiểu đến countdown gốc; True thử F = 0 (mặc định; generator cho thử 0–1).

| Gate | Intro | Tension | Climax |
|---|---|---|---|
| Thắng được với mọi thời điểm hết giờ | bắt buộc | bắt buộc | bắt buộc |
| Mỗi profile thua bản theo lượt tối đa (Hybrid / True) | 0 / cấm True | 3 / 8 điểm | 8 / 13 điểm |
| Sàn tuyệt đối: Beginner / Average | 70% / 90% | — / 75% | — / 60% |
| Beginner bị lấy hàng tối đa, PTR Beginner tối thiểu | 25%, 30% | — | — |
| Nới khoảng cách Expert − Beginner tối đa | 8 | 15 | 25 điểm |
| Áp lực đồng hồ (Average hết giờ) | 20–85% | 25–85% | 30–95% |
| **Hybrid:** LastSecond Average tối thiểu | 3% | 8% | 12% |
| **Hybrid:** LastSecond + Overtime ≥ LastTurn theo lượt − 2 điểm | có | có | có |
| **True:** hàng dư ≥ 1, vùng ≤ 4 ô, capacity ≤ 2 | — | có | có |
| **True:** Average thua cuộc đua 5–40% (cuộc đua thật) | — | có | có |
| **True:** TimeoutCost Average ≥ 8% (thua đua phải mất gì đó) | — | có | có |
| **True:** PTR Casual ≥ 35% (còn đường phục hồi) | — | có | có |
| **Triggered:** Activated Average ≥ 60% | có | có | có |

Điểm = LastSecond(Average) + 0,5 × LastSecond(Casual) [+ 0,5 × min(0,3; TimeoutCost) cho True] − |áp lực − mục tiêu| − 2 × bất công − 0,5 × nới khoảng cách + 0,002 × T. Overtime không được điểm. Không ứng viên nào pass thì kết luận **GIỮ TURN-BASED** kèm lý do.

Vì sao True không dùng gate "LastSecond" và "LastTurn": bản tham chiếu của True có floor 1, nên gần như mọi lần cứu đều là "lượt cuối" (L106: 96%), không so sánh được. Giá trị của True là cuộc đua, nên được đo bằng tỉ lệ thua đua, TimeoutCost và PTR.

## 4. Level Generator tái lập (port từ RD sandbox)
Thư mục `unity/Assets/Scripts/Core/Generation/` (không phụ thuộc Unity):
- `RescueGraph.cs`: đồ thị trạng thái theo lượt, nhãn cứu (Direct/Swap/Gravity/Cascade) bằng theo dõi danh tính từng món (`IdentityTracker`), tổ hợp nhãn trên đường thắng.
- `LevelGenerator.cs`: `GenRng` (splitmix64, seed), `GenSpec` theo `RescueIntent` (Direct, Swap, Cascade, Gravity, Critical, Sacrifice, Relax, **FlashSale**), motif thiết kế ngược + fill không match, hill-climb theo điểm phạt của `GenEvaluator` (minMoves, opening, silent-fatal, chia sẻ loại cứu theo intent…), `Verify` bằng solver.
- `DesignIntentGenerator.cs`: nhận `GenerateRequest` (intent, timing, timed intent, seed, attempts) → board theo lượt đạt gate → (nếu timed) Designer chọn timer → verify worst-case → xếp hạng.

**Tái lập:** ngân sách tính bằng **số lần thử**, không theo đồng hồ; mọi lựa chọn ngẫu nhiên đi qua `GenRng(seed)`. Cùng tham số → cùng file. Đã kiểm chứng trên 5 lệnh của pack (byte-identical) và bằng unit check.

**Theo Design Intent, không chỉ gắn timer vào board có sẵn:**
- True: board 6×5, hàng dư thử cap..cap+2 (match-3 làm cho dư 1 thường quá chặt, dư cap+2 thường hết giờ chẳng mất gì; gate chọn), vùng 2×2, `RecoverableThreat` (chỉ cần có món trong vùng, không bắt buộc thua theo lượt).
- Intro timed: dư ≥ 1, tối đa 3 nước, opening ≥ 0,7.
- FlashSale: 2 đơn hàng; vùng đỏ ở **đáy** board (gravity không cứu hộ, nên nước cứu hiếm, có khoảnh khắc thật); đơn thứ hai đặt cao hơn dạng gần-match để người chơi gom trong lúc chơi bình thường; gate generator: ≤ 25% nước đầu kích hoạt sale. Bản đầu đặt vùng ở hàng trên: gần như mọi match bên dưới đều kéo hàng ra khỏi vùng → LastSecond 0%.

Cách dùng:
```
mono tools/timed-rival/bin/timed-rival.exe generate <Direct|Swap|Cascade|Gravity|Critical|Sacrifice|Relax|FlashSale> <turn|hybrid|true|auto> <Intro|Tension|Climax> <seed> <attempts> <want> <out.json>
```
Unity: **Supermarket Rush → Level Editor → Generate from Design Intent** (progress bar có Cancel, kết quả "Load as draft"; không ghi vào catalog). Thời gian: theo lượt vài giây; timed 1–4 phút (phân tích thời gian cho từng ứng viên).

## 5. Pack và progression mới
| ID | Tên | Họ | Cấu hình | Nguồn (`tools/timed-rival/sources/`) |
|---|---|---|---|---|
| 105 | First Countdown | Hybrid, Intro | 8 s, F=2, nextMove; dư 1 sữa | `generate Direct hybrid Intro 2 900 3` |
| 102 | Quick Hands | Hybrid, Tension | 8 s, F=2; cascade, dư 1 trứng | giữ từ phase 1 |
| 106 | Real Clock | **True**, Tension | 8 s, **F=0**, immediate; dư 2 cà chua | `generate Direct true Tension 1 600 3` (#2) |
| 107 | Flash Sale | **Triggered + Hybrid** | gom 3 cà chua → sale trứng; 6 s, F=2 | `generate FlashSale hybrid Tension 1 600 3` |
| 108 | Hard Choice | **True**, Climax | 6 s, F=1; sacrifice | `generate Sacrifice true Climax 1 600 3` |
| 109 | Flash Frenzy | **Triggered + True** | gom 3 sữa → sale phô mai; 10 s, F=0 | `generate FlashSale true Tension 2 600 3` (#2) |

Rút khỏi pack (file nguồn giữ nguyên để tra cứu):
- **103 Swap in Time:** tồn kho vừa khít → PTR = 0% do cấu trúc; Average hết giờ 91% nên timer chỉ còn là một bản theo lượt có thêm áp lực. Năm biến thể thêm 1 sữa đều làm puzzle quá dễ (Beginner 98%) hoặc trượt gate. Theo nguyên tắc "không giảm chất lượng puzzle chỉ để thêm timer": giữ ý tưởng này cho Turn-Based.
- **101 Beat the Clock:** trượt gate mới (PTR Beginner 17%, mất khoảnh khắc lượt cuối) → thay bằng 105.
- **104 Rush Hour:** vẫn pass, nhưng trùng ý đồ Sacrifice với 108 (True). Giữ làm level dự phòng.

Progression: `1 2 3 4 5 6 [105] 7 8 [102] 9 10 [106] 11 12 [107] 13 [108] 14 [109] 15` (6/21 timed ≈ 29%, là hệ quả, không phải mục tiêu).
- **Một khái niệm mới mỗi lần, sau khi khái niệm trước đã quen:** Hybrid (105) → Hybrid khó hơn (102) → True (106) → Triggered (107) → True Climax (108) → Triggered + True (109).
- **105 sau L6 (nhịp nghỉ):** người chơi đã học direct, gravity, critical theo lượt ở L2–L5; luật mới đến sau nhịp nghỉ, bằng puzzle dễ (Beginner 93%).
- **106 trước L11 (Easy Basket):** lần đầu AI lấy khi người chơi đứng yên → ngay sau đó là level dễ để hồi lại.
- **107 giữa L12 và L13:** Flash Sale cần người chơi đã quen đọc vùng đỏ và đồng hồ.
- **108 trước L14 (nhịp nhẹ), 109 trước finale L15:** finale vẫn là critical rescue theo lượt, kết thúc bằng USP gốc.
- Không đặt hai level timed liền nhau.

## 6. Kết quả solver/bot (bot là giả thuyết, không phải người chơi)

### 6.1 Pack (Win timed, theo lượt trong ngoặc; Average)
| ID | Beg | Cas | Avg | Exp | Expert | Avg hết giờ | Avg LastSecond / Overtime | Avg thua đua | PTR Beg / Cas / Avg | TimeoutCost Avg | Activated Avg |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 105 | 93 (93) | 97 (97) | 98 (98) | 99 | 100 | 53% | 15% / 26% | 1% | 42 / 79 / 84% | 14% | 100% |
| 102 | 70 (70) | 99 (99) | 100 (100) | 100 | 100 | 53% | 12% / 18% | 0% | 3 / 92 / 94% | 5% | 100% |
| 106 | 91 (94) | 92 (98) | 97 (99) | 100 | 100 | 45% | 10% / 0% | 9% | 86 / 71 / 65% | 35% | 100% |
| 107 | 57 (57) | 77 (77) | 97 (97) | 99 | 100 | 42% | **23%** / 38% | 2% | 19 / 31 / 54% | 44% | 96% |
| 108 | 80 (80) | 94 (94) | 96 (96) | 98 | 99 | 87% | 22% / 23% | 9% | 72 / 90 / 85% | 13% | 100% |
| 109 | 68 (75) | 87 (94) | 96 (97) | 99 | 100 | 59% | 6% / 0% | 8% | 28 / 58 / 76% | 22% | 100% |

Đọc kết quả:
- **True có cuộc đua thật:** ở 106, Beginner thua đua 61% nhưng vẫn thắng 91% (PTR 86%); Average thua đua 9%, và khi thua mất 35 điểm cơ hội thắng. Có hồi hộp, có hậu quả, không phải án tử.
- **Triggered có Flash Sale thật:** 107 kích hoạt ở 96–100% số ván, Average cứu giây cuối 23%, cao nhất pack.
- **Cái giá của True:** 109 Casual thắng 87% so với 94% theo lượt (−7 điểm, trong mức cho phép 8 của True Tension). Đó là chi phí của "AI không chờ", cần playtest xem có bị cảm giác bất công không.
- **TimeoutCost âm:** gặp ở một số ứng viên Flash Sale bị loại (−4% đến −43%). Một phần do chọn mẫu: ván bị lấy là những ván ở trạng thái khác. Một phần do gravity sau khi AI lấy có thể mở match. Gate ≥ 8% loại các trường hợp này.

### 6.2 Quét lại 15 level gốc với bot mới (gợi ý cho GD, không áp dụng)
| Level | Intro | Tension | Climax | Lý do chính khi giữ turn |
|---|---|---|---|---|
| L2 | turn | TIMER hybrid 6 s F=1 | TIMER hybrid 6 s F=1 | Intro: Beginner 24% (bot) < sàn |
| L3 | turn | turn | turn | Đồng hồ hầu như không hết (20%), PTR 0% |
| L4 | turn | turn | turn | Ít cứu giây cuối; gravity rescue sát nút |
| L5 | turn | turn | turn | Average 32% < sàn; mất khoảnh khắc lượt cuối |
| L7 | turn | TIMER hybrid 8 s F=2 | TIMER hybrid 6 s F=2 | |
| L8 | turn | turn | turn | Ít cứu giây cuối |
| L9 | turn | TIMER hybrid 8 s F=2 | TIMER hybrid 8 s F=2 | |
| L10 | TIMER hybrid 6 s F=2 | TIMER hybrid 6 s F=2 | turn | |
| L12 | turn | TIMER hybrid 8 s F=2 | TIMER hybrid 6 s F=2 | |
| L13 | turn | turn | turn | Ít cứu giây cuối |
| L14 | turn | turn | turn | Đồng hồ hầu như không hết |
| L15 | turn | turn | turn | Average 38% < sàn; finale critical |

Thay đổi so với phase 1: L3 và L14 không còn nhận timer (gate tách LastSecond chặt hơn clutch gộp). L2 và L10 nhận Hybrid. Không level gốc nào nhận True (không có hàng dư). 7/12 level giữ Turn-Based ở mọi intent.

## 7. Source code
| File | Nội dung |
|---|---|
| `Core/RuleEngine.cs` | `RivalTiming`, `Timing()`, `IsTriggered()`, validate cho phép floor 0 với timed |
| `Core/TimeAnalysis.cs` | `PolicyKind`, `PlayerProfile.Heuristic`, chính sách Heuristic, LastSecond/Overtime/LastTurn, Activated, WinIfSaved, TimeoutCost |
| `Core/TimedRivalDesigner.cs` | Gate theo họ timing, Precheck True, `Surplus()`, `TriggeredOnly`, `MaxTrueFloor` |
| `Core/Generation/*.cs` | Generator tái lập (§4) |
| `Core/LevelDraft.cs`, `Editor/LevelEditorWindow.cs` | Slider floor 0–64 cho timed ("0 = true timer"), panel Generate from Design Intent |
| `Core/Checks/TimedRivalChecks.cs` | Mục 14–18 mới (§8) |
| `prototype/core.mjs`, `tests/timed-rival.test.mjs` | Validate floor 0, test floor 0 và độ phủ pack |
| `tools/timed-rival/` | CLI thêm `judge`, `generate`; cột pack `lastSecondRescue/overtimeRescue/turnLastTurnRescue/timeoutCost/activated` |

## 8. Benchmark và test
- Mono (Unity 6000.0.80f1): `PASS: 2911 assertions` (342 timed), 10147 BFS state (không đổi), 200 layout case, khoảng 8 s.
- Mục test mới: (14) họ timing, floor 0: True lấy ở lượt 0 khi chưa đi, Hybrid floor 0 vẫn chờ một nước, solver/analysis xử lý được. (15) bot: Beginner có nhận thức giới hạn, xa chính sách tối ưu cùng nhiễu, lập kế hoạch 2 nước + thấy gravity giải được L4. (16) LastSecond/Overtime loại trừ và ≤ Saved, LastTurn chỉ có ở baseline. (17) Designer: Intro cấm True, True cần hàng dư, ứng viên True bắt đầu từ F=0. (18) Generator: deterministic, draft verify được và có nhãn GENERATED-DRAFT, Flash Sale motif (2 đơn, vùng đáy, khởi đầu im lặng), RescueGraph/IdentityTracker.
- Pack: dựng lại cho file giống từng byte; mirror Unity cùng thứ tự key với `tools/sync-unity-fixtures.mjs` (−0 được chuẩn hóa thành 0).
- Biên dịch: runtime + Editor với DLL Unity 6000.0.80f1 OK (một dòng C# 9 có sẵn được ép kiểu trong **bản sao tạm**, không sửa repo).
- Thời gian: analyze 1 level 0,1–1,5 s; quét 15 level × 3 intent khoảng 3 phút; generate timed 1–4 phút/lệnh.

## 9. Rủi ro và giả thuyết
| # | Rủi ro / giả thuyết | Mức tin cậy | Cách kiểm chứng |
|---|---|---|---|
| 1 | Tham số bot (tốc độ, nhận thức, nhìn trước) là giả thuyết; Beginner chủ đích bi quan | Thấp–trung bình | Analytics schema 2: so `decisionMs` và lựa chọn thật với profile; hiệu chỉnh `PlayerProfile.Defaults` |
| 2 | True: AI lấy khi người chơi đang nghĩ có thể bị cảm nhận là bất công (109: Casual −7 điểm) | Trung bình | Playtest 106/109: hỏi cảm nhận; nếu xấu thì chuyển 109 sang Hybrid hoặc tăng T |
| 3 | AGENTS.md ghi "không lấy … khi người chơi đang suy nghĩ" là luật đã duyệt; True cố ý vi phạm điều này theo yêu cầu review | Cần chủ dự án xác nhận | Ghi ở Decision Log; chỉ dùng trong pack thử nghiệm, tắt mặc định |
| 4 | Ngưỡng gate (TimeoutCost 8%, thua đua 5–40%, PTR Casual 35%, sàn Average) là ĐỀ XUẤT | Thấp | Playtest |
| 5 | Phần JS của phase 2 chưa chạy | Cần CI | Push nhánh |
| 6 | Unity runtime chưa chạy thật; nút Generate chạy trên main thread (có Cancel) | Cần Unity | Gate CODEX_HANDOFF; mở Level Editor thử Generate |
| 7 | Evaluator của generator đo nhãn cứu theo cửa sổ turn (`triggerTurn + countdown`); với FlashSale các chỉ số share chỉ để tham khảo (không gate) | Cao (giới hạn đã biết) | Mở rộng RescueGraph theo thời điểm kích hoạt nếu cần |
| 8 | Phân tích chỉ hỗ trợ một timer chạy tại một thời điểm | Cao (giới hạn đã biết) | Designer loại `overlap` |
| 9 | File `.meta` cho `Core/Generation/*.cs` chưa có (không tạo GUID ngoài Unity) | Cao | Unity tạo khi mở project; commit kèm |
