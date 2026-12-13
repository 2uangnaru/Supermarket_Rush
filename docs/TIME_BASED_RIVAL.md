# Time-Based Rival — Design Spec, triển khai và kết quả

Nhánh `feature/time-based-rival` (từ main `e953015`, đã gộp main `4bec684` SOLD OUT). Cập nhật: 11/12/2026. Chủ dự án xác nhận Unity Editor import + Play Mode smoke test pass (§10), nên nhánh đã merge vào main. Turn-Based vẫn là mặc định; pack Time Rival tắt mặc định.

**Mục tiêu:** game hay hơn, không phải thêm mechanic. Timer chỉ được dùng khi tạo ra cuộc đua thật hoặc khoảnh khắc "vừa kịp cứu" mà bản theo lượt không có, và không bất công với người chơi chậm.

## 0. Trạng thái
| Mục | Trạng thái |
|---|---|
| Rule Engine C#: turn / hybrid / true / triggered, floor 0 | ĐÃ TRIỂN KHAI, ĐÃ KIỂM CHỨNG bằng unit check trên Mono (Unity 6000.0.80f1) |
| JS mirror `prototype/core.mjs` + `tests/timed-rival.test.mjs` (thêm floor 0, độ phủ pack) | ĐÃ TRIỂN KHAI; phase 1 pass trên CI; phần phase 2 **chưa chạy** (máy không có Node), CI chạy khi push |
| Bot giới hạn nhận thức (Heuristic) + tách 3 loại cứu | ĐÃ TRIỂN KHAI, ĐÃ KIỂM CHỨNG tính nhất quán; tham số là **giả thuyết**, chưa so với người chơi |
| Designer theo họ timing (gate Hybrid / True / Triggered) | ĐÃ TRIỂN KHAI; ngưỡng là ĐỀ XUẤT |
| Level Generator tái lập (port từ RD sandbox) + Flash Sale motif + CLI `generate` + nút Editor | ĐÃ TRIỂN KHAI; tái lập ĐÃ KIỂM CHỨNG (5 lệnh generate chạy lại cho file giống từng byte) |
| Pack 5 level (105, 102, 106, 107, 108) + progression 20 level | ĐÃ TRIỂN KHAI, solver verify + Designer gate pass; 101/103/104/109 rút khỏi pack (§5). Bản 24 level có thêm 4 level nhiều event: §11.4 |
| Multi-Rival Event: nhiều event mỗi level, chuỗi `after`/`rest`, generator, editor, phân tích, pack 110–113 | ĐÃ TRIỂN KHAI; ĐÃ KIỂM CHỨNG bằng unit check Mono và biên dịch DLL Unity. Unity import + Play Mode smoke test pass theo xác nhận của chủ dự án (11/12/2026, §11.7) |
| Gộp main SOLD OUT (`4bec684`) + test Time-Based × SOLD OUT | ĐÃ TRIỂN KHAI, ĐÃ KIỂM CHỨNG bằng unit check (§10) |
| Runtime: Undo/Resume khôi phục đúng timer, grab khi đứng yên được lưu vào attempt | ĐÃ TRIỂN KHAI; logic ĐÃ KIỂM CHỨNG bằng unit check; smoke test Unity pass theo xác nhận của chủ dự án (11/12/2026) |
| Phân tích toàn màn (`PlaythroughAnalysis`, CLI `quality`) + benchmark generator (CLI `bench`) + dedup màu/gương | ĐÃ TRIỂN KHAI (§4.1, §6.2) |
| Unity: Editor + runtime biên dịch với DLL Unity | ĐÃ KIỂM CHỨNG biên dịch độc lập. Import + Play Mode smoke test: pass, do chủ dự án chạy trong Unity Editor (11/12/2026); agent không chạy được batchmode (license, exit 198) |
| Cảm nhận người chơi, độ dài timer thật | CHƯA KIỂM CHỨNG. Cần playtest |

## 1. Bốn họ timing (ĐỀ XUẤT, đã triển khai)
| Họ | Dữ liệu | Luật | Dùng khi |
|---|---|---|---|
| **Turn-Based** (mặc định) | `mode` trống/`turn` | AI lấy sau đúng `countdown` lượt | Puzzle suy luận sâu, cứu sát nút, mọi level gốc |
| **Hybrid** | `mode: time`, `expiry: nextMove`, `countdown` = floor F ≥ 0 | Hết giờ **và** đã đi ≥ F nước → AI lấy sau nước kế tiếp. Không bao giờ lấy khi người chơi đứng yên | Giới thiệu đồng hồ, level cần bảo đảm số lượt |
| **True** | `mode: time`, `expiry: immediate`, floor F ≥ 0 (cho phép 0) | Hết giờ trên board ổn định (đã đủ F) → AI lấy **ngay**, không cần người chơi đi thêm; không tính là một lượt | Board **có hàng dư, vùng đỏ nhỏ dễ đọc, còn đường thắng sau khi bị lấy** |
| **Triggered** | `mode: triggered` + `activateItem`/`activateCount`, kèm timer Hybrid hoặc True | Mối đe dọa chỉ xuất hiện khi đã gom đủ `activateCount` món `activateItem` (Flash Sale giữa màn) | Biến cố giữa lúc chơi bình thường |

`RuleEngine.Timing(e)` trả về `turn`/`hybrid`/`true`; `RuleEngine.IsTriggered(e)` cho biết có điều kiện kích hoạt. Validate: turn vẫn cần `countdown ≥ 1`; timed cho phép 0.

Timer chỉ đếm thời gian hoạt động (dừng khi resolve, modal, pause, nền), có 1,5 s công bố. Nước nhận trước 0 s là kịp giờ và resolve hết trước khi Rival hành động. Từ 13/12/2026, Rival lấy tất cả món còn trong vùng đỏ khi đến hạn. HUD báo vùng đỏ và thời gian còn lại. Win của người chơi được xét trước Rival. Mọi level timed phải thắng được với mọi thời điểm hết giờ (`RobustAnyTiming`), không cần booster.

**Không bỏ floor trên board critical:** Designer chỉ thử True khi board có hàng dư (`TrueSurplusMin`), vùng đỏ ≤ 4 ô, capacity ≤ 2. Không level gốc nào đạt điều kiện này (hầu hết tồn kho vừa khít), nên quét 15 level không đề xuất True cho level nào (§6.3).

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
| **Hybrid:** PTR Casual ≥ 25% khi Casual hết giờ > 1% (hết giờ mất lợi thế, không thua chắc; thêm khi integration) | có | có | có |
| **True:** hàng dư ≥ 1, vùng ≤ 4 ô, capacity ≤ 2 | — | có | có |
| **True:** Average thua cuộc đua 5–40% (cuộc đua thật) | — | có | có |
| **True:** TimeoutCost Average ≥ 8% (thua đua phải mất gì đó) | — | có | có |
| **True:** PTR Casual ≥ 35% (còn đường phục hồi) | — | có | có |
| **Triggered:** Activated Average ≥ 60% | có | có | có |

Điểm = LastSecond(Average) + 0,5 × LastSecond(Casual) [+ 0,5 × min(0,3; TimeoutCost) cho True] − |áp lực − mục tiêu| − 2 × bất công − 0,5 × nới khoảng cách + 0,002 × T. Overtime không được điểm. Không ứng viên nào pass thì kết luận **GIỮ TURN-BASED** kèm lý do.

Từ 13/12/2026 Rival lấy hết hàng trong vùng đỏ. "Thua đua" (`lostToClock`) và các chỉ số kéo theo (PTR, TimeoutCost, cứu giây cuối) chỉ tính một lượt lấy khi lượt đó lấy ít nhất một món danh sách còn cần. Lấy hàng dư hoặc hàng ngoài danh sách không phải là thua đua. Trước đó chỉ số đếm mọi lần `Stolen` tăng, nên khi Rival lấy cả hàng phụ trong vùng, 102/106/107/108 bị báo trượt dù người chơi không mất gì. Bot "aware" cũng chấm rủi ro theo mọi món còn cần trong vùng, không chỉ `target`. Kiểm tra: TimedRivalChecks §14b.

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

### 4.1 Benchmark, dedup và gate chất lượng (integration)
Kết quả đầy đủ: [GENERATOR_BENCHMARK.md](GENERATOR_BENCHMARK.md) (17 cấu hình × 6 seed, CLI `bench`).
- Theo lượt 42/42 thành công, timed 34/60 (phần lớn bị loại vì Designer nói "giữ Turn-Based"), 17/17 tái lập; không có bản trùng sau khi chuẩn hóa màu/gương.
- Gate mới (ĐỀ XUẤT):
  - Hybrid: Casual PTR ≥ 25%, để hết giờ chỉ mất lợi thế chứ không thua chắc. Generator đặt hàng dư cho Hybrid Tension/Climax.
  - Draft timed có ≥ 2 Hidden Trap trên đường giải khi chậm thì bị loại.
- Mỗi draft timed mang thêm `Playthrough` (chất lượng toàn màn) để GD xem trước khi chọn.

## 5. Pack và progression (integration, 10/12/2026)
| ID | Tên | Họ | Cấu hình | Nguồn (`tools/timed-rival/sources/`) |
|---|---|---|---|---|
| 105 | First Countdown | Hybrid, Intro | 8 s, F=2, nextMove; dư 1 sữa | `generate Direct hybrid Intro 2 900 3` |
| 102 | Quick Hands | Hybrid, Tension | 8 s, F=2; cascade, dư 1 trứng | giữ từ phase 1 |
| 106 | Real Clock | **True**, Tension | 8 s, **F=0**, immediate; dư 2 cà chua | `generate Direct true Tension 1 600 3` (#2) |
| 107 | Flash Sale | **Triggered + Hybrid** | gom 3 cà chua → sale trứng; 6 s, F=2 | `generate FlashSale hybrid Tension 1 600 3` |
| 108 | Hard Choice | **True**, Climax | 6 s, F=1; sacrifice | `generate Sacrifice true Climax 1 600 3` |

Rút khỏi pack (file nguồn giữ nguyên để tra cứu):
- **109 Flash Frenzy (rút ở integration):** review toàn màn (§6.2) cho thấy, khi người chơi chậm, đường giải có 2 Hidden Trap và ở hai lượt cuối gần như mọi lệch hướng đều thua (recovery 5–20%). Casual thắng 87% so với 94% ở bản theo lượt, điểm Designer âm (−0,12, thấp nhất pack). Level này lại lặp ý đồ Flash Sale của 107. Theo nguyên tắc "game hay hơn, không phải mechanic nhiều hơn", rút khỏi pack và giữ làm dự phòng. Nếu cần lại tổ hợp Triggered + True thì sinh bản mới có recovery cuối màn cao hơn.
- **103 Swap in Time:** tồn kho vừa khít, nên PTR = 0% do cấu trúc. Average hết giờ 91%, nên timer chỉ còn là bản theo lượt cộng thêm áp lực. Cả năm biến thể thêm 1 sữa đều làm puzzle quá dễ (Beginner 98%) hoặc trượt gate. Theo nguyên tắc "không giảm chất lượng puzzle chỉ để thêm timer", ý tưởng này giữ cho Turn-Based.
- **101 Beat the Clock:** trượt gate mới (PTR Beginner 17%, mất khoảnh khắc lượt cuối), đã thay bằng 105.
- **104 Rush Hour:** vẫn pass gate nhưng trùng ý đồ Sacrifice với 108 (True). Giữ làm level dự phòng.

Progression: `1 2 3 4 5 6 [105] 7 8 [102] 9 10 [106] 11 12 [107] 13 [108] 14 15`. 5/20 level timed (25%); con số này là hệ quả của sắp xếp, không phải mục tiêu.
- **Một khái niệm mới mỗi lần, khi khái niệm trước đã quen:** Hybrid (105) → Hybrid khó hơn (102) → True (106) → Triggered (107) → True Climax (108).
- **Mật độ cuối game:** bản trước có 3 level timed trong 6 level cuối (107, 108, 109), hai trong số đó là True và hai là Flash Sale. Bản này giữ nhịp khoảng 3 level một lần (vị trí 7, 10, 13, 16, 18). Hai level cuối (L14 nghỉ, L15 finale) theo lượt, để game kết thúc bằng USP gốc: critical rescue bằng gravity.
- **105 sau L6 (nhịp nghỉ):** người chơi đã học direct, gravity, critical theo lượt ở L2–L5. Luật mới đến sau nhịp nghỉ, bằng puzzle dễ (Beginner 93%).
- **106 trước L11 (Easy Basket):** lần đầu AI lấy hàng khi người chơi đang đứng yên, nên ngay sau đó là level dễ để hồi lại.
- **107 giữa L12 và L13:** Flash Sale cần người chơi đã quen đọc vùng đỏ và đồng hồ.
- **108 trước L14 (nhịp nhẹ):** level timed khó nhất đặt ngay trước nhịp nghỉ.
- Không có hai level timed liền nhau.

## 6. Kết quả solver/bot (bot là giả thuyết, không phải người chơi)

### 6.1 Pack (Win timed, theo lượt trong ngoặc; Average)
| ID | Beg | Cas | Avg | Exp | Expert | Avg hết giờ | Avg LastSecond / Overtime | Avg thua đua | PTR Beg / Cas / Avg | TimeoutCost Avg | Activated Avg |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 105 | 93 (93) | 97 (97) | 98 (98) | 99 | 100 | 53% | 15% / 26% | 1% | 42 / 79 / 84% | 14% | 100% |
| 102 | 70 (70) | 99 (99) | 100 (100) | 100 | 100 | 53% | 12% / 18% | 0% | 3 / 92 / 94% | 5% | 100% |
| 106 | 91 (94) | 92 (98) | 97 (99) | 100 | 100 | 45% | 10% / 0% | 9% | 86 / 71 / 65% | 35% | 100% |
| 107 | 57 (57) | 77 (77) | 97 (97) | 99 | 100 | 42% | **23%** / 38% | 2% | 19 / 31 / 54% | 44% | 96% |
| 108 | 80 (80) | 94 (94) | 96 (96) | 98 | 99 | 87% | 22% / 23% | 9% | 72 / 90 / 85% | 13% | 100% |
| 109 (đã rút) | 68 (75) | 87 (94) | 96 (97) | 99 | 100 | 59% | 6% / 0% | 8% | 28 / 58 / 76% | 22% | 100% |

Đọc kết quả:
- **True có cuộc đua thật:** ở 106, Beginner thua đua 61% nhưng vẫn thắng 91% (PTR 86%); Average thua đua 9%, và khi thua mất 35 điểm cơ hội thắng. Có hồi hộp, có hậu quả, không phải án tử.
- **Triggered có Flash Sale thật:** 107 kích hoạt ở 96–100% số ván, Average cứu giây cuối 23%, cao nhất pack.
- **Cái giá của True:** 109 (đã rút) Casual thắng 87% so với 94% theo lượt (−7 điểm, trong mức cho phép 8 của True Tension). Đó là chi phí của "AI không chờ", cần playtest xem có bị cảm giác bất công không.
- **TimeoutCost âm:** gặp ở một số ứng viên Flash Sale bị loại (−4% đến −43%). Một phần do chọn mẫu: ván bị lấy là những ván ở trạng thái khác. Một phần do gravity sau khi AI lấy có thể mở match. Gate ≥ 8% loại các trường hợp này.

### 6.2 Chất lượng toàn màn, không chỉ nước đầu (`PlaythroughAnalysis`, CLI `quality`)
Bài toán đọc từ đồ thị trạng thái chính xác. Không dùng mô hình tốc độ người chơi, nên đây là cấu trúc puzzle, không phải tỉ lệ thắng của người.
- `slow`: người chơi luôn chậm hơn đồng hồ. True lấy hàng ngay trên board đứng yên, Hybrid chạy như theo lượt với floor.
- `onTime`: người chơi luôn kịp giờ.

Các chỉ số:
- **Forgiveness:** tỉ lệ nước còn thắng tại mỗi quyết định, tính trung bình theo đường đi của người không đi nước thua.
- **Trap (Hidden Trap):** có nước gom nhiều hàng nhất ngay lúc đó nhưng dẫn tới thua.
- **Recovery (sửa sai):** trong các nước không tối ưu, tỉ lệ nước vẫn còn thắng.
- **Greedy:** tỉ lệ thắng chính xác của người luôn chọn nước gom nhiều nhất.

| Level | Mode | Forgiveness | Trap | Recovery | Greedy | Trap trên đường giải | Lượt khó nhất |
|---|---|---|---|---|---|---|---|
| 105 | slow / onTime | 75% / 83% | 8% / 11% | 55% / 64% | 100% / 100% | 0 / 0 | T1 (60%) |
| 102 | slow / onTime | 82% / 85% | 17% / 13% | 67% / 73% | **25% / 48%** | 0 / 0 | T1 (68%), trap 44% ở T1 |
| 106 | slow / onTime | 87% / 91% | 16% / 9% | 71% / 83% | 100% / 100% | 0 / 0 | T3 (71%) |
| 107 | slow / onTime | 79% / 84% | 21% / 14% | 59% / 67% | 100% / 100% | 0 / 0 | T3 (62%), trap 39% |
| 108 | slow / onTime | 69% / 65% | 5% / 17% | 47% / 43% | 100% / 100% | 0 / 0 | T0 slow (60%), T4 onTime (43%) |
| 109 (đã rút) | slow / onTime | 78% / 89% | 24% / 9% | 55% / 74% | 100% / 100% | **2** / 0 | T3; recovery cuối màn 5–20% |
| Tham chiếu gốc | slow | L4 43%, L5 61%, L8 48%, L15 63%; L9–L11, L14 ≈ 95% | L2 42%, L5/L15 31–33% | L4 15%, L8 18%; L9–L14 ≈ 85% | L4 7%, L5 3%, L8 13%, L15 11% | L2/L4/L5/L8/L13: 1, L12/L15: 2 | |

Đọc kết quả:
- **102, 107 (đã review theo yêu cầu):** độ khó trải đều qua nhiều lượt, không dồn vào nước đầu (102 khó nhất ở T1–T2, 107 ở T2–T4). Trap tập trung giữa màn; không có trap trên đường giải. Recovery 59–73%, tức sai một nước thường chỉ mất nhịp, chưa thua. Timer không làm cấu trúc xấu đi: khi chậm, forgiveness chỉ giảm 3–5 điểm, và bot timed thắng đúng bằng bản theo lượt (§6.1). PTR Beginner thấp ở 102 (3%) là do Beginner không thấy cascade, đúng intent "cứu bằng cascade", không phải do timer (Beginner 70% ở cả hai bản). Giữ cả hai, không đổi timer.
- **109:** khi chậm, trap tăng từ 9% lên 24%, có 2 trap ngay trên đường giải, và cuối màn gần như không sửa sai được. True làm cấu trúc xấu đi rõ rệt, nên rút khỏi pack (§5).
- **Hạn chế cần GD biết:** Greedy thắng 100% ở 105–108, nghĩa là ngoài 102, độ khó của pack timed đến từ đồng hồ và khả năng nhìn ra gravity/cascade, không đến từ một "Aha" chiến lược kiểu L4/L5/L8/L15. Với 105 (Intro) và 106 (dạy True) thì đây là chủ ý. Với 108 "Hard Choice", Greedy 100% cho thấy lựa chọn hi sinh không khó như tên gọi. Đề xuất: playtest để xem đồng hồ có đủ tạo căng thẳng không. Nếu không đủ, dùng `bench`/`generate` với gate Greedy (§4.1) để tìm bản thay thế. CHƯA CHỐT.

### 6.3 Quét lại 15 level gốc với bot mới (gợi ý cho GD, không áp dụng)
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
| `Core/RuleEngine.cs` | `RivalTiming`, `Timing()`, `IsTriggered()`, validate cho phép floor 0 với timed; `State.IsSoldOut` (từ main) |
| `Core/RivalClock.cs` | `Snapshot()` / `Restore(state, snapshot)`: Undo và Resume khôi phục đúng thời gian đã chạy |
| `Core/AttemptReplay.cs` | Gộp với main: thêm `expiredMasks` (cờ hết giờ lúc nhận nước), `expiries` (grab khi đứng yên), `timerElapsed`. Attempt theo lượt giữ nguyên định dạng cũ |
| `Core/TimeAnalysis.cs` | `PolicyKind`, `PlayerProfile.Heuristic`, chính sách Heuristic, LastSecond/Overtime/LastTurn, Activated, WinIfSaved, TimeoutCost |
| `Core/TimedRivalDesigner.cs` | Gate theo họ timing, Precheck True, `Surplus()`, `TriggeredOnly`, `MaxTrueFloor` |
| `Core/PlaythroughAnalysis.cs` | Chất lượng toàn màn (§6.2) |
| `Core/Generation/*.cs` | Generator tái lập (§4); `CanonicalFingerprint` (dedup màu/gương), hook `Audit` |
| `Core/LevelDraft.cs`, `Editor/LevelEditorWindow.cs` | Slider floor 0–64 cho timed ("0 = true timer"), panel Generate from Design Intent |
| `UI/MobilePrototype.cs` | Gộp với main: SOLD OUT stamp + AttemptReplay + timer HUD; xem §10 |
| `Presentation/FeelPlanner.cs` | `RivalTimer=HUD_17`, `TimerExpire=ANIM_14` (đổi từ ANIM_13 vì main đã gán ANIM_13 cho SOLD OUT), các ID SOLD OUT |
| `Core/Checks/TimedRivalChecks.cs` | Mục 14–22 (§8) |
| `prototype/core.mjs`, `tests/timed-rival.test.mjs` | Validate floor 0; test floor 0, độ phủ pack, Time-Based × SOLD OUT |
| `tools/timed-rival/` | CLI `scan/analyze/design/trigger/judge/generate/pack` + `quality`, `bench` |

## 8. Benchmark và test
- Mono (Unity 6000.0.80f1): `PASS: 3012 assertions` (372 timed, gồm cả check SOLD OUT của main), 10147 BFS state (không đổi), 200 layout case.
- Mục test 14–18: họ timing và floor 0; bot giới hạn nhận thức; LastSecond/Overtime/LastTurn loại trừ nhau; gate Designer theo họ timing; generator tái lập.
- Mục test mới khi integration:
  - (19) Time-Based × SOLD OUT trên board dựng sẵn: hết giờ → grab → gravity → cascade của rival → gravity. SOLD OUT chỉ đánh trên 4 ô không thể fill lại. Lỗ tạm thời của grab/match được gravity lấp, không bị đóng dấu. Tập ô đóng dấu chỉ xác định được sau khi cascade ổn định. Solver bỏ qua ô SOLD OUT, không swap vào được. Grab lúc đứng yên không tốn lượt. Undo trước mốc 0 trả đúng 0,1 s còn lại; Undo đúng mốc 0 cho lại đúng grab đó. Restart chạy timer từ đầu. Resume dựng lại grab, dấu SOLD OUT và nước tiếp theo kèm cờ hết giờ.
  - (20) Attempt Hybrid lưu cờ hết giờ: cùng chuỗi nước nhưng cờ khác là hai ván khác nhau. Attempt không có cờ thì dùng worst case (khớp solver). Danh sách cờ lệch số nước thì bị từ chối. Level theo lượt giữ định dạng cũ.
  - (21) Quét bất biến SOLD OUT trên mọi chuyển trạng thái timed (nước có cờ bật/tắt, grab lúc đứng yên) của L7 Hybrid/True, L12 True và cả pack: 34 779 chuyển trạng thái, 2 524 grab, 88 rival cascade. Dấu cũ luôn còn; không bên nào lấy ô đã đóng dấu; số ô đóng dấu mới bằng số món bị lấy.
  - (22) Dedup coi hoán vị màu và gương ngang là trùng; PlaythroughAnalysis deterministic, L1 forgiveness 100%, L4 Greedy < 20% và có trap trên đường giải.
- JS: thêm bản đối chiếu của mục 19 trong `tests/timed-rival.test.mjs` (CI chạy; máy local không có Node).
- Pack: dựng lại cho file giống từng byte; mirror Unity cùng thứ tự key với `tools/sync-unity-fixtures.mjs`.
- Biên dịch: runtime + Editor với DLL Unity 6000.0.80f1 OK (bản sao tạm ép kiểu một dòng C# 9 có sẵn của main; repo không sửa dòng này).

## 9. Rủi ro và giả thuyết
| # | Rủi ro / giả thuyết | Mức tin cậy | Cách kiểm chứng |
|---|---|---|---|
| 1 | Tham số bot (tốc độ, nhận thức, nhìn trước) là giả thuyết; Beginner chủ đích bi quan | Thấp–trung bình | Analytics schema 2: so `decisionMs` và lựa chọn thật với profile; hiệu chỉnh `PlayerProfile.Defaults` |
| 2 | True: AI lấy khi người chơi đang nghĩ có thể bị cảm nhận là bất công (106 Casual −6, 108 ngang bản theo lượt) | Trung bình | Playtest 106/108: hỏi cảm nhận; nếu xấu thì chuyển sang Hybrid hoặc tăng T |
| 3 | AGENTS.md ghi "không lấy … khi người chơi đang suy nghĩ" là luật đã duyệt; True cố ý vi phạm điều này theo yêu cầu review | Cần chủ dự án xác nhận | Ghi ở Decision Log; chỉ dùng trong pack thử nghiệm, tắt mặc định |
| 4 | Ngưỡng gate (TimeoutCost 8%, thua đua 5–40%, PTR Casual 35%, sàn Average) là ĐỀ XUẤT | Thấp | Playtest |
| 5 | Greedy thắng 100% ở 105–108: độ khó timed đến từ đồng hồ/nhận ra cascade, ít "Aha" chiến lược (§6.2) | Trung bình | Playtest; nếu nhạt, sinh bản thay thế có gate Greedy |
| 6 | Unity runtime: smoke test pass theo chủ dự án (11/12/2026); chưa có Play Mode test tự động cho Undo/Resume timer, grab lúc đứng yên + SOLD OUT stamp | Thấp–trung bình | Chạy lại smoke test §10 khi sửa timer, attempt hoặc SOLD OUT |
| 7 | Evaluator của generator đo nhãn cứu theo cửa sổ turn (`triggerTurn + countdown`); với FlashSale các chỉ số share chỉ để tham khảo (không gate) | Cao (giới hạn đã biết) | Mở rộng RescueGraph theo thời điểm kích hoạt nếu cần |
| 8 | Phân tích chỉ hỗ trợ một timer chạy tại một thời điểm | Cao (giới hạn đã biết) | Designer loại `overlap`; chuỗi `after`/`rest` bảo đảm tuần tự (§11) |
| 11 | Nhiều lần tranh trong một level có thể làm người chơi mệt hoặc thấy bị dồn ép; sàn bot và gate chuỗi là giả thuyết | Thấp–trung bình | Playtest 110–113: hỏi cảm nhận về lần tranh thứ hai/ba; nếu xấu thì tăng `rest` hoặc bỏ event cuối |
| 9 | File `.meta` của script và JSON mới được sinh ngoài Unity (11/12/2026); không script nào là component nên không có tham chiếu GUID | Cao | Không tạo lại; nếu máy đã import trước đó có `.meta` chưa track thì xóa bản local trước khi pull |
| 10 | Hint dùng solver worst case: gợi ý luôn đúng kể cả khi đã hết giờ. Đồng hồ vẫn chạy trong lúc tìm hint (hint không làm đổi state) | Cao (chủ ý) | Playtest: nếu bị coi là bất công thì dừng đồng hồ khi đang tìm hint |

## 10. Tích hợp main SOLD OUT và audit runtime timer
Gộp `origin/main` (`4bec684`) bằng merge commit, kết hợp logic hai bên trong từng file, không ghi đè nguyên file.
- `RuleEngine.State`: giữ cả `Key` có trạng thái timed lẫn `IsSoldOut`.
- `FeelPlanner`/Visual Map: giữ mọi ID SOLD OUT của main. Pulse hết giờ đổi sang **ANIM_14** vì main đã gán ANIM_13 cho SOLD OUT (ID cũ của nhánh chưa từng lên main nên không bị tái dùng). HUD_17 giữ nguyên.
- `MobilePrototype`:
  - Giữ toàn bộ stamp, `PlaySoldOutStamps(previous)` và AttemptReplay của main.
  - Khi hết giờ lúc đứng yên, dùng cùng nhịp trình diễn như cú lấy trong lượt chơi. Ô cạn do Rival lấy hiện dấu khi tay chạm món và gravity bắt đầu. Các dấu do cascade phát sinh hiện khi board ổn định.
  - Attempt và progress dùng vị trí trong catalog (id pack là 101+) và tách key theo campaign (`.timepack`).
- `AttemptReplay`: gộp với định dạng của main, thêm cờ hết giờ, grab lúc đứng yên và thời gian đã chạy. Bản lưu cũ vẫn đọc được.

Audit runtime (logic ĐÃ KIỂM CHỨNG bằng unit check; trong Unity: smoke test pass theo xác nhận của chủ dự án, 11/12/2026):

| Tình huống | Hành vi |
|---|---|
| Hết giờ khi người chơi đứng yên | Hybrid: AI chờ nước kế tiếp. True: AI lấy ngay nếu đã đủ floor, chỉ khi board ổn định và nhận input. |
| Input đúng lúc hết giờ | Cờ hết giờ chụp lúc nhận nước. Nước nhận trước 0 s là kịp giờ và resolve hết trước khi AI lấy. Nếu grab đã bắt đầu thì input bị khóa (`busy`). |
| Swap / Match / Gravity / Cascade | Đồng hồ dừng (`busy`). |
| Swap không hợp lệ | Không tốn lượt, đồng hồ vẫn chạy (người chơi vẫn đang suy nghĩ). |
| Pause / Settings / modal / background / mất focus | Đồng hồ dừng. Khi app vào nền hoặc thoát, thời gian đã chạy được lưu. |
| Restart | Ván mới, xóa attempt, timer chạy từ đầu. |
| Win trước rival | Rule engine: thắng trước thì không có grab/miss. |
| Rival Grab / Miss | Frame `rival`. Nếu lấy được hàng, dấu trên ô cạn do cú lấy hiện cùng nhịp tay và gravity. |
| Triggered | Timer bắt đầu (kèm 1,5 s công bố) khi đơn kích hoạt hoàn thành sau một lượt đã resolve. |
| Undo (GD) | Khôi phục state cùng snapshot đồng hồ của đúng thời điểm đó. Grab lúc đứng yên được undo cùng nước trước nó, để không lấy lại ngay. |
| Resume (mở lại app) | Dựng lại state bằng nước + cờ + grab lúc đứng yên, kèm thời gian đã chạy. Đồng hồ đã về 0 thì grab lại đúng như lúc chơi (theo trạng thái, không theo cạnh). |
| Hint | Dùng solver worst case. Search bị hủy khi có grab lúc đứng yên để tránh hint cũ. |

Smoke test Unity (chủ dự án chạy và xác nhận pass 11/12/2026; agent không chạy được batchmode vì license, exit 198). Chạy lại khi sửa timer, attempt hoặc SOLD OUT:
1. Mở project, chờ import và compile, Console không có lỗi.
2. Play `MobilePrototype` khi pack tắt: chơi L2 tới khi có ô SOLD OUT; thoát app giữa ván rồi mở lại thì Continue khôi phục đúng dấu.
3. Bật Include Time Rival Pack. Chơi 105 (Hybrid), 106 (đứng yên tới khi Rival lấy, quan sát dấu trên ô cạn cùng nhịp tay), 107 (Flash Sale kích hoạt giữa màn). Mở Settings và cho app vào nền để kiểm tra đồng hồ dừng.
4. Debug mode: Undo sau một grab lúc đứng yên thì quay về nước trước với đúng thời gian còn lại.
5. Level Editor → Generate from Design Intent: một intent theo lượt và một intent hybrid.

## 11. Multi-Rival Event — nhiều lần AI tranh hàng trong một level (11/12/2026)
Yêu cầu review `f9ba682`: mỗi level có thể có nhiều Rival Event, mỗi event độc lập về Trigger Mode, điều kiện kích hoạt, countdown lượt, countdown giây, sức chứa, loại hàng, vùng đỏ và khoảng nghỉ; được trộn Turn-Based, Hybrid, True và Triggered trong cùng level. Nhánh `feature/multi-rival-events`.

| Mục | Trạng thái |
|---|---|
| Rule Engine: nhiều event, chuỗi tuần tự `after` + `rest` | ĐÃ TRIỂN KHAI, ĐÃ KIỂM CHỨNG bằng unit check Mono (§11.6) |
| JS mirror (`prototype/core.mjs`) + test chuỗi | ĐÃ TRIỂN KHAI; chạy local bằng Node 12 đi kèm Unity (bản chuyển cú pháp tạm): `timed-rival` PASS 236 assertion. CI Node 22 chạy bản gốc |
| Generator nhiều event (`RivalChainGenerator`), phân tích chuỗi (`RivalSequenceAnalysis`, CLI `sequence`), gate chuỗi | ĐÃ TRIỂN KHAI; ngưỡng là ĐỀ XUẤT |
| Level Editor nhiều event, Difficulty Control, Designer theo từng event, benchmark | ĐÃ TRIỂN KHAI; Editor biên dịch với DLL Unity 6000.0.80f1 |
| Pack: 4 level nhiều event (110, 111, 112, 113) | ĐÃ TRIỂN KHAI, solver verify + gate chuỗi + Designer pass |
| Unity Editor import + Play Mode với level nhiều event | Smoke test §11.7 **pass**, do chủ dự án chạy trong Unity Editor (11/12/2026); agent không chạy được Unity (license, exit 198) |
| Cảm nhận người chơi khi gặp 2–3 lần tranh hàng | CHƯA KIỂM CHỨNG. Cần playtest |

### 11.1 Dữ liệu và luật (ĐỀ XUẤT, đã triển khai)
Mỗi phần tử của `rivalEvents` giữ toàn bộ trường cũ, độc lập với các event khác: `mode`, `activateItem`/`activateCount` (Triggered), `countdown` (lượt, hoặc floor của timer), `timerSeconds`, `expiry`, `capacity`, `target`, `zone`, `triggerTurn`. Thêm hai trường:

| Trường | Ý nghĩa |
|---|---|
| `after` | Số thứ tự (từ 1) của event phải xong trước. 0 = không nối (hành vi cũ). Chỉ được trỏ về event đứng trước. |
| `rest` | Khoảng nghỉ: số nước người chơi đi sau khi event `after` đã xong, rồi event này mới xuất hiện. 0–64; chỉ dùng khi có `after`. |

- **Xong** (resolve) = AI đã lấy hoặc chộp hụt (Grab/Miss), kể cả grab lúc đứng yên của True. Lượt resolve được lưu trong `State.ResolvedTurns`.
- Event nối chuỗi được kích hoạt khi `turn ≥ lượt resolve của event trước + rest`, và (nếu là Triggered) khi điều kiện gom hàng của chính nó cũng đã đạt. Từ lúc kích hoạt:
  - Turn: AI lấy sau đúng `countdown` nước.
  - Hybrid / True: timer riêng của event bắt đầu (kèm 1,5 s công bố), floor = `countdown` của event đó.
- Event không nối chuỗi giữ cửa sổ cố định như trước (`triggerTurn`, `countdown`). Level một event và level cũ có `State.Key` y hệt trước, nên 15 level gốc và 5 level pack cũ không đổi một byte.
- Validate: `after` trong [0, k] (k là vị trí của event, đếm từ 0), `rest` trong [0, 64], `rest > 0` cần `after > 0`.
- **Không giới hạn cứng số event.** Rule engine nhận bao nhiêu event cũng được, kể cả các event không nối chuỗi chạy cùng lúc. Công cụ chỉ cảnh báo: Difficulty Control gắn cờ `TIMERS_OVERLAP` / `TOO_MANY_THREATS_AT_ONCE`, còn phân tích thời gian báo `overlap` vì chỉ mô phỏng một timer tại một thời điểm.
- **Ưu tiên tuần tự:** generator và Level Editor mặc định nối event mới sau event trước (`after` = event trước, `rest` = 1). Nhờ vậy mỗi lúc chỉ có tối đa một vùng đỏ và một đồng hồ. Đây là cách đáp ứng "tránh nhiều timer chồng nhau" mà không cấm cấu hình khác.
- Solver và worst case dùng cùng rule engine. Mỗi event True có thể hết giờ lúc đứng yên (cạnh `Expire(k)`), mỗi event Hybrid lấy ở nước kế tiếp khi hết giờ.

### 11.2 Công cụ
- **Generator** (`GenerateRequest.Events`, CLI `generate … [firstId] [events] [followUps]`, slider "Rival events" trong Editor):
  - `Events = 1` (mặc định) giữ nguyên generator một event.
  - `Events = N` sinh N event nối chuỗi.
  - `Events = 0`: generator tự quyết theo Design Intent. Intro/Relax → 1; Tension → 2; Climax → thử 3, giữ 2 nếu event thứ ba không qua gate.
  - `FollowUpTimings` chọn timing cho event #2 trở đi (`turn`, `hybrid`, `true`, `triggered`, `auto`, lặp vòng).
  - Các bước sinh:
    1. Board theo lượt cho event #1. Dùng motif search và gate như bản một event; countdown đầu là 2 hoặc 3 tùy seed.
    2. Thêm từng event theo lượt, nối vào event trước:
       - Ưu tiên một loại hàng **mới**.
       - Khoảng nghỉ 0–3, countdown 1–4 (tránh trùng event trước, cắt cho vừa phần còn lại của lời giải), sức chứa 1–2.
       - Vùng đỏ đặt trên board mà người chơi **sẽ thấy** lúc event xuất hiện (theo lời giải ngắn nhất).
       - Mỗi ứng viên phải qua gate chuỗi (§11.3) và sàn bot. Giữ 3 ứng viên tốt nhất.
    3. Designer gắn timer cho từng event theo kế hoạch, chấm event k với bản tham chiếu theo lượt của chính event k. Nếu timer trượt trên ứng viên tốt nhất thì thử ứng viên kế tiếp.
    4. Verify lại, gate chuỗi, Hidden Trap trên đường giải khi chơi chậm ≤ 1, loại trùng màu/gương.
  - Tái lập: cùng tham số → cùng file.
- **Level Editor:**
  - Thanh chọn event #1…#n, nút "+ Add" (nối sau event cuối, nghỉ 1 nước) và "Remove" (event phía sau được nối lại hoặc tách chuỗi).
  - Mỗi event có trường riêng: loại hàng, sức chứa, countdown, trigger. Có popup "Starts after", slider "Rest (moves)", timer và Suggest/Apply riêng.
  - Tô vùng đỏ cho event đang chọn: vùng của event đó đỏ đậm, các vùng khác nhạt. Import nhận level nhiều event.
- **Solver / Bot Simulation:** không đổi API; chạy trên state có `ResolvedTurns`. `TimeAnalysis` tách số liệu theo event (`ProfileResult.Events`, `For(k)`). Với một event timed, số tổng bằng số của event đó, nên báo cáo cũ không đổi.
- **Difficulty Control:** level nhiều event chạy thêm `RivalSequenceAnalysis` và gắn cờ:
  - `SEQUENCE_INCOMPLETE`, `TIMERS_OVERLAP`, `TOO_MANY_THREATS_AT_ONCE`, `REPEATED_RIVAL_SITUATION`;
  - `EVENT_n_NOT_FACED_ON_SOLUTION`, `EVENT_n_COSTS_NOTHING`, `EVENT_n_NOT_RESCUABLE`.
- **Playthrough Analysis / Replay / Undo / Resume:** vốn tổng quát theo số event. Attempt lưu chỉ số event của mỗi grab lúc đứng yên; `RivalClock` giữ thời gian đã chạy của từng event.
- **CLI `sequence`:** in từng event: có xuất hiện và bị đối mặt trên lời giải không, lượt kích hoạt/xong, khoảng nghỉ thực tế, cách cứu (Direct/Swap/Gravity/Cascade/None), số grab gây thua / còn gỡ / cứu sạch, biên tồn kho, số timer và threat cùng lúc.
- **CLI `pack`:** cột intent ghi một intent cho mỗi event (`Turn,Tension`). Pack chạy gate chuỗi rồi chấm từng event timed. JSON ghi `timeDesign.events[]` (timing, cách cứu, khoảng nghỉ, grab gây thua/còn gỡ, kết quả Designer).
- **Benchmark:** 7 cấu hình nhiều event (§11.5, `GENERATOR_BENCHMARK.md`).

### 11.3 Gate chuỗi (ĐỀ XUẤT)
Mỗi level nhiều event phải:
- giải được dưới worst case;
- **không** có hai timer chạy cùng lúc, và tối đa 2 threat cùng lúc (`MaxThreatsAtOnce`).

Với **từng** event:
- event có xuất hiện;
- vùng đỏ có hàng lúc xuất hiện;
- người chơi **đối mặt** event trên lời giải, tức không thắng trước khi nó kịp lấy;
- có ít nhất một lần grab gây mất mát;
- có cách cứu;
- event mới phải là threat thật (gây thua hoặc buộc gỡ).

Ngoài ra:
- không lặp tình huống: cùng loại hàng, vùng và countdown với event trước;
- không phải mọi event cùng countdown;
- bot theo lượt không quá khó (sàn Average/Casual theo intent, hiệu chỉnh trên 15 level đã duyệt):

| Intent | Sàn Average | Sàn Casual |
|---|---|---|
| Intro | 90% | 85% |
| Tension | 75% | 60% |
| Climax | 50% | 35% |

  Beginner chủ đích bi quan (3–13% ở level đã duyệt) nên không dùng làm gate.

Pack chạy lại cùng gate, cộng Designer gate cho từng event timed.

### 11.4 Level mẫu và progression
Bốn level mẫu, đều lấy từ generator (lệnh trong `tools/timed-rival/sources/pack.tsv`; chạy lại cho file giống từng byte). Mỗi lần tranh có ý đồ riêng; cách cứu đo trên lời giải bằng `RivalSequenceAnalysis`.

| ID | Tên | Chuỗi event | Ý đồ từng lần tranh | Bot (Casual / Average) | Toàn màn khi chậm |
|---|---|---|---|---|---|
| 110 | Second Wave | #1 Turn, cà chua ×2, 2 nước → #2 Turn, cà chua ×1, **3 nước**, nghỉ 0, vùng khác | #1 cứu bằng cascade. #2 có nhiều thời gian hơn nhưng thiếu hàng: cứu bằng match trực tiếp hoặc gravity | 74% / 86% | forgiveness 61%, trap trên lời giải 0, Greedy thắng 5% |
| 111 | Aftershock | #1 Turn, phô mai ×1, 2 nước → #2 **True** 6 s, F=1, trứng ×1, nghỉ 0 | #1 match trực tiếp. #2 cứu bằng gravity trước khi hết giờ; dư 2 trứng nên thua cuộc đua vẫn còn đường thắng | 76% / 88% (theo lượt 76% / 87%) | forgiveness 56%, trap 1, Greedy 0% |
| 112 | Let It Go | #1 Turn, phô mai ×2, 2 nước → #2 **Hybrid** 6 s, F=1, cà chua ×2, **nghỉ 1** | #1 phải cứu (gravity). #2 nên buông: board dư cà chua, giữ nhịp cho đơn khác | 74% / 77% (theo lượt 76% / 79%) | forgiveness 77%, trap 0, Greedy 0% |
| 113 | Closing Time | 3 × Turn: cà chua ×2, 2 nước → phô mai ×1, 1 nước → phô mai ×1, 1 nước, nghỉ 0 | gravity → swap → chấp nhận mất 1 phô mai dư | 48% / 53% (Climax) | forgiveness 71%, trap 1, Greedy 10% |

Độ đa dạng trong 4 level:
- Countdown 1, 2 và 3 nước; sức chứa 1 và 2; khoảng nghỉ 0 và 1.
- Timing: Turn, Hybrid và True. Hàng bị nhắm: cà chua, phô mai, trứng.
- Cách xử lý: cascade, match trực tiếp, gravity, swap, buông.
- Cả hai timer đều 6 s, do Designer chọn; pack có cả 6 s và 8 s.
- Event #1 do motif search tạo luôn có countdown 2. Đã thử cho countdown đầu là 3 theo seed: 0/4 lần ra level, nên bỏ. Event phụ thường có countdown 1 vì lời giải ngắn (4–6 nước).

Progression 24 level (ĐỀ XUẤT): `1 2 3 4 5 6 [105] 7 8 [102] 9 10 [106] 11 {110} 12 [107] 13 {112} 14 [108] {113} {111} 15`. `[ ]` là level timed một event, `{ }` là level nhiều event.
- **14 level đầu tối đa một mối đe dọa.** Nhiều event chỉ xuất hiện từ vị trí 15, khi người chơi đã gặp Turn, Hybrid và True.
- **110 (vị trí 15):** chuỗi đầu tiên chỉ theo lượt, không timer. Chỉ thêm một khái niệm, "AI quay lại lần hai", ngay sau L11 dễ.
- **112 (vị trí 19):** trộn chuỗi với Hybrid (đã duyệt), sau 107. Hai lần tranh đòi hai quyết định ngược nhau.
- **113 (vị trí 22):** Climax 3 lần tranh, không timer, nên độ khó đến từ puzzle chứ không từ đồng hồ.
- **111 (vị trí 23):** dùng True (CHƯA CHỐT), dễ hơn 113 (Average 88%), làm nhịp thở trước finale L15.
- Không có hai level timed liền nhau. 4/24 level có nhiều event, không phải level nào cũng có.
- So với bản 20 level: L14 không còn đứng ngay trước L15. Hai level cuối là 111 và L15, L15 vẫn là finale theo lượt.

### 11.5 Benchmark nhiều event
`bench` có thêm 7 cấu hình nhiều event (chi tiết trong `GENERATOR_BENCHMARK.md`, 4 seed mỗi cấu hình):

| Cấu hình | Thành công | Trung vị |
|---|---|---|
| Direct, x2 Turn | 3/4 | 33 s |
| Direct, Turn + Triggered | 2/4 | 240 s |
| Gravity, Climax, tự quyết số event | 2/4 | 19 s |
| Gravity, Turn + Hybrid | 2/4 | 48 s |
| Direct, Turn + True | 2/4 | 79 s |
| Cascade, Turn + Hybrid | 0/4 | 29 s |
| Swap, Climax x3 (True, Turn) | 0/4 | 27 s |

- Mọi level ra đều giải được, không trùng nhau, và tái lập đúng.
- Lý do loại nhiều nhất: event phụ làm bot theo lượt rơi dưới sàn độ khó.
- Generator chủ đích từ chối thêm event khi lần tranh thêm không tạo tình huống mới hoặc làm level quá khó.

### 11.6 Kiểm chứng
Chạy trên máy local (Mono của Unity 6000.0.80f1):
- **UnitChecks: PASS 3104 assertion**, trong đó TimedRivalChecks có 464; 10.147 BFS states; 200 ca layout. Section mới 23–28 kiểm:
  - luật chuỗi: kích hoạt = lượt resolve + nghỉ; grab = kích hoạt + countdown; một threat mỗi lúc;
  - validate chuỗi; level gốc không có state mới, key cũ giữ nguyên;
  - grab lúc đứng yên (True) resolve event trước rồi tính nghỉ; chuỗi timed không bao giờ chạy hai timer;
  - `RivalClock` khởi động timer của #2 với đủ thời gian;
  - hai timer không nối chuỗi bị báo `overlap` và bị gate chuỗi loại;
  - replay / undo / resume qua ranh giới hai event;
  - sweep SOLD OUT trên 6 level nhiều event: 9.176 transition, 802 transition có grab, ô SOLD OUT không bao giờ biến mất;
  - số liệu theo event: một event = số tổng; hai event = tổng theo event;
  - API nhiều event của LevelDraft (thêm, sửa độc lập, xóa thì nối lại, undo);
  - generator nhiều event tất định, mọi event đều bị đối mặt, gây mất và cứu được;
  - pack có level 3 event và level trộn lượt + thời gian, mọi level nhiều event qua gate và đứng sau 10 level đầu.
- Sweep Time-Based × SOLD OUT cũ chạy trên toàn pack mới: 41.361 transition.
- **Pack dựng lại:** 4 level mới pass gate chuỗi và Designer. 5 level pack cũ giống từng byte (chỉ dòng progression đổi), 15 level gốc không đổi.
- **Generator tái lập:** chạy lại lệnh của 111, 112, 113 cho file nguồn giống từng byte. Nguồn 110 được sinh bằng code cuối.
- **Biên dịch với DLL Unity 6000.0.80f1:** runtime và Editor (gồm Level Editor nhiều event) đều exit 0.
- **JS** chạy bằng Node 12 đi kèm Unity (WebGL/Emscripten). Node 12 không hiểu `??`, `?.`, `&&=`, `structuredClone`, `node:fs`, nên test chạy trên bản copy tạm đã chuyển cú pháp (không commit):
  - `timed-rival.test.mjs`: PASS 236 assertion, gồm test chuỗi và replay/verify của 110–113. Số state khớp C#, nên JS mirror và C# cùng luật.
  - `bot-reference`: PASS 75 policy.
  - `core.test`: output giống hệt HEAD.
  - `expanded-reference`: lỗi y hệt trên HEAD (giới hạn của Node 12), nên dựa vào CI Node 22.
  - Script `sync-unity-fixtures` cho mirror Unity giống từng byte với output CLI.
- **Unity Editor import + Play Mode:** smoke test §11.7 pass, theo xác nhận của chủ dự án (11/12/2026). Agent không chạy được Unity (license, exit 198). Nhánh đã merge main.

### 11.7 Smoke test Unity cho nhiều event (chủ dự án chạy, pass 11/12/2026; chạy lại khi sửa chuỗi event, timer, attempt hoặc SOLD OUT)
1. Mở project, chờ import và compile, Console không có lỗi (2 script mới có `.meta` đã commit).
2. Supermarket Rush → Run Expanded Unit Checks: pass (gồm section 23–28 của TimedRivalChecks).
3. Bật Include Time Rival Pack, chơi 110 (2 event theo lượt), 112 (lượt + Hybrid) và 111 (lượt + True):
   - vùng đỏ thứ hai chỉ xuất hiện sau khi event trước xong và đủ số nước nghỉ;
   - HUD chỉ báo event đang hoạt động;
   - với event timed: thanh đồng hồ chỉ chạy khi event đó hoạt động, dừng khi cascade/modal/nền.
4. Thoát app giữa ván sau event #1 rồi Continue: event #2 ở đúng trạng thái và đúng thời gian còn lại. Debug Undo qua ranh giới hai event.
5. Ô SOLD OUT sau grab của event #2 hiện đúng sau khi board ổn định.
6. Level Editor: mở level nhiều event, thêm/xóa event, đổi "Starts after"/"Rest", tô vùng cho event #2, Validate, Export; Generate from Design Intent với Rival events = 2.

### 11.8 Giới hạn đã biết
- HUD timer bar hiển thị timer đang chạy đầu tiên. Với chuỗi tuần tự chỉ có một timer nên không mất thông tin. Level tự tay cấu hình hai timer chồng nhau sẽ chỉ hiện một thanh, và Difficulty Control đã cảnh báo trường hợp này.
- `LevelAnalysis` (panel Editor cũ) vẫn chỉ phân tích cảnh báo đầu tiên. Phân tích từng event nằm ở `RivalSequenceAnalysis` và Difficulty Control.
- Hiệu suất generator: event phụ Hybrid hay trượt gate "giữ pha cứu lượt cuối" của Designer, nên tỉ lệ ra level thấp hơn turn/true (§11.5). Đây là gate có chủ đích, không nới.
- Sàn bot và mọi ngưỡng gate chuỗi là giả thuyết, chưa có dữ liệu người chơi.
