# FLASH SALE, Adaptive Red Zone và Level Experience Generator V2

Nhánh `feature/flash-sale`, 12/12/2026. Trạng thái chung: **ĐỀ XUẤT, chờ chủ dự án review và smoke test Unity**. Turn-Based vẫn là mặc định. 15 level đã duyệt, pack Time-Based Rival và mọi Asset/Animation ID cũ giữ nguyên. Cả FLASH SALE lẫn Adaptive Zone đều bật theo từng level. Không có dữ liệu sale thì engine chạy y hệt main: cùng State.Key, cùng solver, cùng 3.112 assertions cũ.

Mục tiêu là game hay hơn, không phải thêm mechanic. Generator phải giải thích vì sao level dùng SALE, timer hay Adaptive Zone. Nếu không chứng minh được lợi ích, nó giữ bản đơn giản hơn.

**Bản sửa sau review (12/12/2026, ĐỀ XUẤT):**
- Sửa Adaptive Zone: vùng không bao giờ lớn hơn vùng gốc và không còn ô SOLD OUT lúc công bố.
- SALE sớm khi kẹt không còn là luật chung. Nó thành tùy chọn từng level (`saleRescue`) và mặc định tắt (mục 1b).
- Pack 301–314: bỏ 305, 306, 310; thêm 311 Adaptive Intro, 312 Relief SALE, 313 Comeback v2, 314 Competitive v2.
- Progression Director so sánh 4 hướng đặt SALE × giới hạn tần suất. Chọn SALE ở slot 4, tổng 4 level SALE (mục 6).

## 1. Luật FLASH SALE (ĐÃ TRIỂN KHAI, ĐỀ XUẤT về thiết kế)

| Mục | Luật |
|---|---|
| Dữ liệu | `saleWaves: [{turn, drops:[{column, items}]}]`, `saleOverflow` (`carry` mặc định \| `discard`), `saleVisibility` (`count` mặc định \| `items`). Deterministic, không random. |
| Kích hoạt | Đợt k nổ sau nước hợp lệ làm `turn ≥ wave.turn`. Swap không hợp lệ không tính. Số đợt hữu hạn, không có refill vô hạn. |
| Rơi hàng | Mỗi cột nhận hàng vào vùng trống liền từ đỉnh xuống, món đầu tiên nằm thấp nhất. Hàng không bao giờ rơi lên ô có hàng hoặc ô SOLD OUT, rồi resolve cascade bình thường. Cascade từ hàng SALE được tính cho người chơi (trace source `sale`). |
| Thừa hàng | `carry`: phần không vừa được dồn vào đợt sau, ưu tiên trước hàng của đợt đó. Đợt cuối luôn bỏ phần thừa. `discard`: bỏ ngay. Không đợt nào lấp đầy board cưỡng bức. |
| Board kẹt | Mặc định (`saleRescue` trống): không còn nước hợp lệ thì thua như mọi level khác, kể cả khi còn đợt SALE. Tùy chọn GD `saleRescue: "early"`: đợt kế tiếp đến sớm (source `sale-early`), lặp lại đến khi có nước hoặc hết đợt; tracker thêm ` \| SOONER IF STUCK`. Xem mục 1b. |
| Thua vì thiếu hàng | Đếm cả hàng trên board lẫn nguồn hàng tương lai (`SaleSupply`, cận trên). Đủ tổng kho không có nghĩa là thắng được; solver vẫn kiểm tra khả năng chạm tới. |
| Validate | turn 1..64 tăng dần; mỗi đợt có ít nhất một drop; mỗi cột một drop; item thuộc TMCELS và tối đa 16 món; trường sale (kể cả `saleRescue`, chỉ nhận `early`) phải đi kèm waves; level sale phải có nước đầu hợp lệ. |

**Thứ tự xử lý (ĐÃ TRIỂN KHAI, lệch có chủ đích so với đề xuất 1–11):**

1. Swap và cascade của người chơi, tăng lượt.
2. Nếu đã thắng thì dừng; không có AI hay SALE sau chiến thắng.
3. Rival tới hạn lấy hàng, rồi cascade.
4. Các đợt SALE tới hạn, rồi cascade.
5. Kích hoạt event mới (resolve vùng đỏ thích ứng tại đây), và vòng SALE sớm khi kẹt nếu level bật `saleRescue: "early"`.
6. Kết luận thắng/thua, gồm cả kiểm tra thiếu hàng có tính nguồn tương lai.
7. SOLD OUT và HUD được tính từ state.

Kiểm tra thua chỉ chạy **sau** SALE, vì nếu chạy trước thì có thể kết luận thua trong khi hàng sắp tới. Rival luôn đi trước SALE cùng lượt, nên AI không bao giờ lấy hàng vừa nạp trong cùng nước. Hàng mới chỉ vào vùng đỏ cho chu kỳ sau. Các test C# và JS đều kiểm tra thứ tự này.

**SOLD OUT × SALE.** Mỗi ô ở một trong bốn trạng thái: Có hàng, Trống tạm, Có thể nạp, SOLD OUT vĩnh viễn.
- `Limit[col] = min(rows, hàng trên cột + carry + hàng các đợt còn lại của cột)`.
- Ô trống ở độ sâu d (tính từ đáy) là SOLD OUT khi d > Limit.
- Limit chỉ giảm, nên dấu SOLD OUT không bao giờ bị gỡ và ô đã đóng dấu không được nạp lại.
- Ô trống còn nạp được hiển thị khác ô SOLD OUT. Level Editor đánh dấu ✕.

## 1b. Nghiên cứu: SALE sớm khi board kẹt (review 12/12/2026)

Ở bản trước, SALE sớm là luật chung. Cách đo: chạy `salereport` trên pack cũ hai lần, một lần bật SALE sớm cho mọi level và một lần tắt.

| Câu hỏi | Kết quả đo |
|---|---|
| Lợi ích | Không bao giờ đứng game vì kẹt trước SALE. Khi tắt, tỉ lệ nước dẫn tới kẹt trước SALE: 304 ≈0%, 305 7%, 306 1%, 307 2%, 308 1%, 310 3%. |
| Khai thác | **Có thật.** Ở L306, với SALE sớm thì min là 3 nước, không có thì 4 nước (cờ `DEADLOCK_SHORTCUT`). Người chơi có thể cố tình làm kẹt board để kéo SALE về sớm. |
| Bẫy | **Đây là nguyên nhân Lookahead thắng 0% ở L305/L307.** Bot 2-ply cố tình làm kẹt board vì đợt sớm cho tiến độ ngay, tiêu hết đợt sớm rồi thua. Tắt SALE sớm thì Lookahead thắng 305 50% và 307 100%. Người chơi có kinh nghiệm cũng có thể rơi vào bẫy này. |
| Countdown | Tracker `SALE IN 3` nói dối khi đợt đến sớm hơn số đếm. Người chơi không đoán được nhịp; khi có rival thì có hai đồng hồ cùng lệch. |

**Quyết định (ĐỀ XUẤT):**
- Mặc định tắt. Board kẹt thì thua như mọi level (luật quen thuộc, countdown luôn đúng).
- Generator thiết kế để không kẹt trước SALE. Gate cứng là tỉ lệ nước dẫn tới kẹt trước SALE ≤ 2% (`SaleAnalysis.DeadlockBeforeFlag`); trên ngưỡng thì cờ `DEADLOCK_BEFORE_SALE`.
- GD có thể bật `saleRescue: "early"` cho từng level làm cứu trợ (Level Editor: "If no move before SALE"). Khi bật:
  - Tracker báo trước bằng `SOONER IF STUCK`, footer `No moves left - FLASH SALE early!`.
  - Báo cáo kiểm tra công bằng bằng cờ `WIN_NEEDS_DEADLOCK` (chỉ thắng được nhờ kẹt) và `DEADLOCK_SHORTCUT` (kẹt cho đường thắng ngắn hơn). Level có một trong hai cờ thì không được bật rescue. Generator không tự bật rescue và luôn loại `win-needs-deadlock`.
- Pack hiện tại không level nào bật `saleRescue`. Cơ chế giữ cho tương lai và đã có test cả hai chế độ.

## 2. Adaptive Red Zone (ĐÃ TRIỂN KHAI, ĐỀ XUẤT)

`rivalEvents[k].zoneMode`: `fixed` (mặc định), `shrink`, `replenish`, `relocate` (cần thêm `altZone`).

- **Fixed**: hành vi cũ.
- **Shrink**: vùng hiển thị bỏ các ô SOLD OUT; lượt lấy giống hệt fixed.
- **Replenish**: khi công bố, mỗi ô SOLD OUT được thay bằng một ô không SOLD OUT gần nhất chưa thuộc vùng, trong khoảng Manhattan ≤ 2.
  - Thứ tự ưu tiên: ô đang có hàng trước ô trống còn nạp được, rồi khoảng cách, |Δcột|, hàng, cột.
  - Không có ô thay thế thì ô đó bị bỏ, nên vùng chỉ có thể nhỏ đi.
  - Không nhìn loại hàng, nên AI không cố chọn chỗ tệ nhất cho người chơi.
- **Relocate**: nếu ít nhất nửa vùng đã SOLD OUT, dùng `altZone` trừ các ô SOLD OUT, cắt còn tối đa bằng số ô của vùng gốc. Nếu không đủ điều kiện dời, hoặc `altZone` không còn ô sống, thì giữ các ô chưa SOLD OUT của vùng gốc; vùng có thể rỗng và AI trượt.
  - Validate từ chối `altZone` lớn hơn vùng gốc.

**Lỗi đã sửa sau review:** bản trước có thể dời vùng 1 ô sang `altZone` 3 ô, và có thể giữ nguyên vùng gốc còn ô SOLD OUT khi `altZone` đã chết. Đã sửa cả C# lẫn JS mirror. Test hồi quy gồm vùng 1 ô với altZone 3 ô, vùng 1/4 SOLD OUT, altZone chết và Replenish chọn ô có hàng trước ô trống.

Luật công bằng:
- Vùng chỉ được tính tại thời điểm công bố và giữ nguyên suốt countdown.
- Vùng không bao giờ lớn hơn vùng gốc và không tăng capacity.
- Lúc công bố, vùng không chứa ô SOLD OUT. Ô bị SOLD OUT giữa chừng vẫn nằm trong vùng; nếu vùng trống thì AI trượt (Miss).
- Không lấy lại ngay. Vùng mới chỉ áp dụng cho chu kỳ sau và có countdown đầy đủ.
- Deterministic; solver và bot mô phỏng được. State key thêm `|z...` chỉ ở level có zone thích ứng.

`ZoneDesigner.Recommend` so sánh 4 chế độ bằng đồ thị trạng thái chính xác và bot. Mặc định nó giữ Fixed, trừ khi một chế độ khác giảm rõ tỉ lệ đe dọa trượt chắc chắn mà level vẫn giải được, vẫn cứu được và Lookahead không tệ hơn.

| Level | Kết quả |
|---|---|
| Second Wave (L110 #2) | Replenish giảm đe dọa trượt chắc chắn 78% → 44% |
| Let It Go (L112 #2) | Replenish giảm 44% → 33% |
| Closing Time (L113 #3) | Giữ Fixed: không chế độ nào cải thiện |
| Aftershock (L111 #2) | Giữ Fixed: Relocate làm Lookahead 100% → 0% |

## 3. Trình diễn và Unity hook (ĐÃ TRIỂN KHAI trong code, CHƯA kiểm chứng Play Mode)

ID mới (không đổi ID cũ):
- `HUD_18`: tracker SALE.
- `ANIM_17`: banner quét.
- `ANIM_18`: hàng SALE rơi xuống.
- `SFX_11`: giữ chỗ, chưa có âm thanh.

ID cũ cần tránh: ANIM_13 (SOLD OUT), ANIM_14 (timer), ANIM_15/16 (map), HUD_17 (timer), SFX_10 (SOLD OUT).

- **HUD_18**: viên vàng nhỏ ở dải trống dưới logo, trên avatar người chơi.
  - Nội dung `SALE IN 3 | 2 WAVES LEFT`; ở đợt cuối là `LAST SALE IN n`. Visibility `items` thêm loại hàng. Level bật `saleRescue` thêm ` | SOONER IF STUCK`.
  - Màu vàng chứ không đỏ, để không lẫn với countdown của rival.
  - Không thêm hàng HUD, không thu nhỏ board. Ẩn ở level không có sale và sau đợt cuối.
  - Vị trí là placeholder; vị trí và art cuối thuộc Art Pipeline.
- **ANIM_17**: chữ FLASH SALE quét ngang trái → phải trên hàng đầu của board trong 350 ms (`saleSweep`). Không rơi, không đóng dấu, không popup. Đã kiểm trong code: chỉ nội suy trục x, y giữ ở hàng đầu.
  - Nhánh `codex/board-visual-rework` của Codex đang chiếu board theo phối cảnh (chưa có trên main). Khi merge cần kiểm banner vẫn nằm trên hàng đầu của board đã chiếu.
- **ANIM_18**: hàng rơi từ trên board xuống trong 300 ms với độ nảy nhẹ (`saleDrop`), sau đó cascade.
- **Reduced Motion**: cả hai animation có thời lượng 0; board cập nhật ngay.
- **Reaction**: Win/Lose/Grab/Miss vẫn được ưu tiên. Lượt có SALE: người chơi Excited, rival Surprised, không caption để tránh trùng banner.
- **Footer**: `FLASH SALE! +n items`, hoặc `No moves left - FLASH SALE early!`.
- **Vùng đỏ**: MobilePrototype, Level Editor và tay miss đều vẽ theo `RuleEngine.Zone`, nên vùng thích ứng hiển thị đúng.
- **Analytics** (opt-in, local): thêm event `sale_wave` (quantity, source).
- **Pack thử nghiệm**: bật `includeFlashSalePack` trên MobilePrototype. Pack được ghép trên pack thời gian, có save slot riêng `.salepack`.
- **Level Editor**:
  - Chỉnh zone mode, tô `altZone` (xanh dương), so sánh zone mode.
  - Chỉnh SALE dạng text `T2 c4:EEEE | T4 c3:TT`, chọn overflow, visibility và "If no move before SALE" (`lose (default)` hoặc `SALE arrives early (rescue)`).
  - Tô `altZone` không cho vượt quá số ô của vùng gốc (báo lỗi, không ghi undo).
  - Phân tích SALE so với bản không SALE, xem gợi ý slot progression.
  - Khi mô phỏng: hiện tracker, nguồn hàng, ✕ cho SOLD OUT và vùng sẽ công bố nếu kích hoạt ngay.

## 4. Generator, Solver, Bot, Quality (ĐÃ TRIỂN KHAI)

Kiến trúc:
- Progression Director → Intent → Mechanic Selection → Generation → Solver → Quality Eval → Progression Eval → Catalog.
- Solver dùng `RescueGraph`/BFS đầy đủ. State gồm board, goal, turn, stolen, timer status, chain, con trỏ đợt SALE, carry và zone đã resolve.

| Thành phần | Vai trò |
|---|---|
| `SaleDesigner` | Thiết kế ngược từ intent: IntroSale, ComboSale, SalePreparation, SaleComeback, LastChanceSale, CompetitiveSale, ReliefSale (mới). Hill-climb trên waves; gate cứng theo đồ thị và bot; ghi lý do loại và giải thích bằng câu. |
| CompetitiveSale (sửa sau review) | "Đua lấy hàng mới": rival công bố **một nước trước** đợt 1 trên đúng cột đợt đó nạp, đợt nạp thêm 2 món rival muốn lên đầu cột. Hàng mới rơi vào vùng đỏ; người chơi phải dùng trước khi AI lấy. Gate mới: không thể thắng trước khi rival ra tay (`win-before-rival`), và ≥ 25% món rival muốn từ SALE rơi vào vùng đỏ (`fresh-target-not-contested`). |
| ReliefSale | Không AI, 1 đợt sớm (lượt 1–2), 3–4 cột. Gate: cascade sau SALE ≥ 60%, Greedy ≥ 80%, Random ≥ 50%. SALE không bắt buộc để thắng; nó là phần thưởng. |
| `SaleAnalysis` | Báo cáo chất lượng và bản không SALE công bằng (`EquivalentWithoutSale`: cùng board và rival, goal giới hạn bằng kho trên kệ). |
| `ZoneDesigner` | So sánh zone mode như mục 2. `IntroCandidates` tìm biến thể dễ nhất mà vùng thích ứng hiện ra rõ để dạy luật (ô trống sẵn trong vùng, trigger, goal, countdown). |
| `ProgressionDirector` | Profile level, sắp xếp theo beat plan, chấm cả chuỗi, gợi ý slot. `Explore` so sánh nhiều beat plan × giới hạn tần suất SALE. `SaleLedger` trả lời 7 câu hỏi của GD cho từng level SALE. |
| CLI `timed-rival` | `sale`, `salereport`, `salecompare`, `zone`, `zoneintro`, `salepack`, `profile`, `progression`, `progcompare` (xem tools/timed-rival/README.md). |

Định nghĩa chỉ số. Tất cả lấy từ đồ thị trạng thái chính xác hoặc phân phối bot chính xác; không chỉ số nào là tỉ lệ thắng của người hay retention.

| Chỉ số | Định nghĩa | Dùng để |
|---|---|---|
| Solvability / Min moves | BFS đầy đủ, mọi timer coi như đã hết (worst case) | Gate cứng |
| Winning First Move Ratio | Nước mở đầu còn thắng được / mọi nước mở đầu | Công bằng khi vào level |
| Meaningful Choice | Trạng thái còn thắng mà có ít nhất một nước làm mất thắng | Có quyết định thật |
| Pre-Sale Solvability | Có đường thắng trước đợt 1 không (`PreSaleWin`); `SolvableWithoutSale` | SALE có cần thiết không |
| Reach Sale Rate | Xác suất chính xác bot đi tới đợt 1 trước khi hết ván | SALE có thật sự xuất hiện |
| Post-Sale Solvability | Trạng thái ngay sau đợt 1 còn thắng được | SALE đến kịp |
| Preparation Stakes | 1 − Post-Sale | Phần chơi trước SALE có quan trọng |
| Sale Impact | Bot với SALE so với bot không SALE; `WavesNeeded` | SALE đổi kết quả |
| Comeback Potential | Trạng thái bị hụt kho (cần nguồn tương lai) vẫn thắng được; `BehindShare` | Thua một pha chưa phải thua cả ván |
| Deadlock Sale | Đợt đến sớm vì kẹt / mọi lần đến (chỉ khi bật `saleRescue`) | Tránh SALE chỉ để gỡ kẹt |
| Stuck Before Sale (`DeadlockBeforeSaleRate`) | Nước chạm tới được dẫn vào board kẹt khi còn đợt SALE / mọi nước | Board không kẹt trước SALE |
| Rescue Only / Min Moves Without Rescue | Chỉ thắng được nhờ kẹt; min khi tắt rescue | Phát hiện khai thác SALE sớm |
| Win Before Rival | Có đường thắng khi một rival event chưa ra tay | Rival không bị bỏ qua |
| Fresh Target Into Zone | Món rival muốn, đến từ SALE, rơi vào vùng đỏ đang công bố / mọi món rival muốn từ SALE | Competitive SALE có tranh thật |
| Refill Cascade Potential | Đợt nạp tạo match ngay; `CascadeMoveShare`: nước có từ 2 đợt match | Cảm giác bùng nổ |
| Zone Pressure / Rescue Margin | Vẫn dùng TimeAnalysis, RivalSequenceAnalysis; `IntoZoneRate`: hàng nạp rơi vào vùng đỏ | Tranh hàng mới |
| Mechanic Complexity | Thang tác giả: số event, +1 timer, +0,5 chain, +1 zone thích ứng, +1 SALE, +0,5 mỗi đợt thêm, +0,5 discard | Tải nhận thức |
| Bots | Random, Greedy, Objective, Rescue, Lookahead (exact, tie-break đều) | Độ khó proxy |
| Progression | Novelty Interval, Learning Load, Repetition, Similarity, Difficulty Curve, Tension & Release, Comeback Frequency, Mastery (định nghĩa trong `ProgressionDirector.cs`) | Chấm chuỗi |

**Gate cứng**: giải được; nếu SALE thì không thắng được khi không có SALE (trừ ComboSale và ReliefSale, nơi SALE là phần thưởng); stuck before sale ≤ 2%; không có lối thắng chỉ nhờ kẹt; Greedy đi tới SALE ≥ 80%; level 1 không rival; mỗi level giới thiệu tối đa một mechanic. Competitive thêm `win-before-rival` và `fresh-target-not-contested`. **Điểm mềm**: các ngưỡng còn lại theo intent. Đây là ĐỀ XUẤT, chưa kiểm chứng bằng người chơi.

## 5. Pack thử nghiệm (levels/flash_sale_levels.json, id 301–314, ĐỀ XUẤT)

Đặc tả nằm ở `sources/sale/pack.tsv`; `salepack` dựng lại và kiểm lại mọi level theo luật hiện tại. Ý đồ, lời giải và cảm xúc của từng level có trong `designIntent` và `expectedSolution`. Nguồn:
- **v1** (intro, combo, preparation, comeback-hybrid, last-chance) giữ nguyên file, vì generator mới có gate chặt hơn nên sinh draft khác.
- **v2** tái lập y hệt từng byte bằng `bash tools/timed-rival/sources/sale/regen.sh` (đã kiểm).

| L | Archetype | Min | Trạng thái sau review |
|---|---|---|---|
| 301 | Baseline (no SALE) | 2 | Giữ. Bản đối chứng của 302 |
| 302 | Intro SALE | 2 | Giữ. Không AI; Greedy 100%, Random 35% |
| 303 | Combo SALE | 2 | Giữ. Level giải tỏa: 73% đợt nạp tạo cascade; mọi bot trừ Random thắng 100% |
| 304 | SALE Preparation | 3 | Giữ. `discard`; stakes 69% |
| ~~305~~ | SALE Comeback | – | **Bỏ**, thay bằng 313. Lookahead 0% do bẫy SALE sớm; có 7% nước dẫn tới kẹt trước SALE |
| ~~306~~ | Competitive SALE | – | **Bỏ**, thay bằng 314. Thắng được trước khi AI ra tay (review đúng) |
| 307 | Last Chance SALE | 4 | Giữ trong pack, **không vào progression**: stuck-before-sale trên 2% (cờ `DEADLOCK_BEFORE_SALE`) |
| 308 | SALE + Rival Timer | 3 | Giữ. Cờ `SALE_RARELY_REACHED` (Greedy tới SALE 50%) |
| 309 | Adaptive Zone (Replenish) | 6 | Giữ. Bot 0–3%: quá khó cho level dạy luật |
| ~~310~~ | Mixed Challenge | – | **Bỏ**. Thắng được trước rival thứ hai; 18 biến thể trigger/countdown/goal đều không vừa hết bỏ qua vừa có tranh thật |
| 311 | Adaptive Zone Intro "Next Shelf" | 3 | **Mới.** Ô (1,4) trong vùng đỏ trống từ đầu, AI chuyển sang kệ bên cạnh (1,3). Greedy và Random đều thấy vùng dời 100%, AI ra tay 100%, không bỏ qua được |
| 312 | Relief SALE "Happy Hour" | 3 | **Mới.** Không AI; cascade sau SALE 86%; Greedy 100%, Random 60%. SALE không bắt buộc (không SALE vẫn thắng trong 4 nước) |
| 313 | SALE Comeback v2 "Restock Rescue" | 3 | **Mới.** Hụt kho 21%, gỡ được 90%; stuck 0%; Greedy 67%, Objective và Lookahead 100% |
| 314 | Competitive SALE v2 "First Pick" | 3 | **Mới.** 80% món AI muốn từ SALE rơi vào vùng đỏ; không thắng được trước khi AI ra tay; Random 8%, Greedy 50%, Lookahead 100% |

**Phân tích theo review:**
- **L305/L307, vì sao Lookahead 0%:** không phải bẫy ẩn trong board mà là bẫy SALE sớm (mục 1b). Tắt luật chung thì Lookahead thắng 307 100%. Độ sâu quyết định vẫn còn: 307 có meaningful choice 60%, Greedy 50%.
- **L306, Competitive có tạo cạnh tranh thật không:** không. Lời giải mẫu thắng trước khi AI lấy (`win-before-rival True`). Thử lùi hoặc dời trigger/countdown và tăng goal (24 biến thể): bản không bỏ qua được AI thì gần như 0% hàng AI muốn rơi vào vùng đỏ. Tức là "cạnh tranh" của 306 chỉ có khi người chơi có thể bỏ qua nó. Phải đổi thiết kế CompetitiveSale (bảng mục 4); 314 là kết quả.
- **Generator v2 cho Competitive:** chạy 8 lần (4 base × 2 seed), chỉ 1 lần (Relax seed 2) qua mọi gate, sinh 2 draft. Chọn L975 (80% tranh thật). L976 có 45% tranh thật nhưng Greedy chỉ 20%.
- **L303 làm Relief:** đạt (cascade 73%, bot 100%, không có AI). Director chọn 312 cho slot nghỉ vì 312 không bắt buộc SALE. Gợi ý slot của 303 là slot 9, có thể thay 312 khi playtest.
- **L309/L311:** 311 là bài dạy Adaptive Zone dễ hơn hẳn 309. Director không đưa Adaptive Zone vào MVP 20 (xem mục 6).
- **Không ép SALE bắt buộc:** 303 và 312 thắng được không cần SALE; ở đó SALE là phần thưởng.

So với bản không SALE công bằng (`timed-rival salecompare levels/flash_sale_levels.json`). Mỗi ô ghi "có SALE / không SALE":

| L | Nước mở đầu thắng | Nước có cascade | Random | Greedy | Objective | Lookahead |
|---|---|---|---|---|---|---|
| 302 | 100/89% | 17/16% | 35/55% | 100/100% | 100/100% | 100/100% |
| 303 | 100/42% | 14/5% | 48/1% | 100/0% | 100/0% | 100/50% |
| 304 | 82/82% | 16/14% | 25/5% | 25/13% | 100/100% | 100/100% |
| 307 | 82/0% | 26/14% | 24/0% | 50/0% | 100/0% | 100/0% |
| 308 | 100/40% | 22/13% | 30/0% | 50/0% | 100/0% | 100/0% |
| 312 | 100/56% | 20/16% | 60/6% | 100/0% | 100/0% | 100/50% |
| 313 | 91/64% | 21/9% | 34/19% | 67/0% | 100/0% | 100/100% |
| 314 | 60/100% | 11/12% | 8/25% | 50/0% | 50/0% | 100/100% |

314 là level duy nhất mà SALE làm nước mở đầu khó hơn (60% so với 100%). Đó là chủ ý: hàng mới vào vùng đỏ, nên đi sai nhịp là mất. Đây là giả thuyết cần playtest: căng thẳng hay khó chịu?

## 6. Progression Director: so sánh hướng đặt SALE (ĐỀ XUẤT, không ghi đè catalog chính)

Lệnh: `timed-rival progcompare levels/prototype_levels.json levels/time_rival_levels.json levels/flash_sale_levels.json -- <4 beat plan>`. Kết quả đầy đủ, gồm bảng 60 ứng viên và sổ SALE, ở `sources/sale/progression.md`.
- 4 beat plan có cùng phần đuôi (hybrid slot 10, discard slot 12, multi-rival slot 17, finale L15), chỉ khác chỗ dạy SALE:
  - `beats-sale-early4`: SALE ở slot 4, sau L3, trước đỉnh L4–L5.
  - `beats-sale-early5`: slot 5, giữa L4 và L5.
  - `beats-sale-mid6`: slot 6, sau Critical Rescue L5 (vị trí của bản trước).
  - `beats-sale-late8`: slot 8.
- Mỗi plan chạy với giới hạn số level SALE {3, 4, 5, 6, không giới hạn} × khoảng cách tối thiểu {1, 2, 3}.
- Không đặt tỉ lệ SALE cố định. Điểm mới `SaleFreshness` phạt khi SALE dày (nhiều SALE trong 5 slot, SALE kề nhau, lặp archetype).
- Director dành riêng level được ghim cho đúng beat của nó (lỗi trước: beat Peak lấy mất L15 của Climax).

| Ứng viên tốt nhất | Điểm | SALE (số, slot đầu, max/5, kề nhau) | Smooth | Tension | Comeback | Mastery |
|---|---|---|---|---|---|---|
| 15 level cũ | 0,418 | 0 | 71% | 100% | 0% | 0% |
| Bản trước (mid6, 7 SALE dồn L12–19) | – | 7 | 84% | 100% | 35% | 60% |
| **early4, tối đa 4** | **0,832** | 4, L4, 2, 0 | 79% | 100% | 11% | 80% |
| early5, tối đa 4 | 0,809 | 4, L5, 2, 0 | 74% | 100% | 11% | 80% |
| mid6, tối đa 4 | 0,807 | 4, L6, 2, 0 | 79% | 100% | 11% | 80% |
| late8, tối đa 5 | 0,777 | 5, L8, 3, 2 | 79% | 100% | 11% | 80% |

Tần suất trên plan early4: 3 SALE cho 0,816; giới hạn 4 hoặc 5 cùng cho 0,832; 6 SALE giảm còn 0,711 (có SALE kề nhau, freshness 0,86, mastery 40%). **Chọn 4 SALE trên 20 level.**

**Chọn `early4`:**

`1, 2, 3, 302, 4, 5, 6, 7, 312, 105, 8, 304, 102, 10, 313, 12, 110, 14, 112, 15`

| Slot | Level | Vì sao ở đây | Mới so với level trước | Sẵn sàng? |
|---|---|---|---|---|
| 4 | 302 Intro SALE | Sau 3 level rival dễ, trước đỉnh L4–L5. Độ khó 0,22: một nhịp thở có mechanic mới. Không có AI | Lần đầu gặp SALE | Có: chỉ một mechanic, complexity 1,0 |
| 9 | 312 Relief SALE | Sau L6–L7, trước timer đầu tiên (105). Nhịp nghỉ | SALE như phần thưởng, cascade 86% | Có: đã gặp SALE 1 lần |
| 12 | 304 SALE Preparation | Giải tỏa sau đỉnh L8. Dạy `discard` | Phải chuẩn bị board cho đợt nạp | Có: đã gặp SALE 2 lần |
| 15 | 313 SALE Comeback | Twist sau slot nghỉ L10. Lần đầu SALE cùng rival | Bị AI lấy vẫn gỡ được nhờ SALE | Có: đã gặp SALE 3 lần, rival 9 lần |

Trả lời GD:
- **Level nào cần SALE?** 302, 304, 313 cần SALE để thắng. 312 không cần; SALE ở đó là phần thưởng.
- **Vì sao early4 thắng mid6?** Ít lặp hơn (lặp dài nhất 2 so với 4), vì SALE chen giữa chuỗi rival L1–L3 → L4–L5. Đổi lại, SALE đến trước Critical Rescue.
  - Nếu chủ dự án muốn người chơi trải qua Critical Rescue trước khi gặp mechanic mới, mid6 chỉ kém 0,025 điểm và hợp lệ.
  - Đây là quyết định CHƯA CHỐT, cần playtest.
- **Late8 kém nhất:** SALE dồn về sau (3 SALE trong 5 slot, 2 cặp kề nhau) và không đủ level cho beat discard đúng chỗ.
- **Khi nào giải tỏa:** slot 7 (L6), 9 (312), 14 (L10), 18 (L14).
- **Khi nào giữ đơn giản:** 302 và 304 là level dạy, giữ 1–2 mechanic.
- **Level nào tốt hơn khi không có SALE?** Sổ SALE so mỗi level với bản không SALE: cả 4 đều giữ SALE. 303, 307, 308, 309, 311, 314 không vào chuỗi; Director gợi ý slot cho từng level trong `progression.md`.
- **Comeback frequency giảm từ 35% xuống 11%** vì bớt 3 level SALE có rival. Đây là đánh đổi có chủ ý để SALE giữ cảm giác đặc biệt. Muốn thêm comeback thì có thể đặt 314 ở slot 11 (Director gợi ý) và thử bằng playtest.

**Cảnh báo cần review:**
- Đỉnh khó ở slot 5, 11, 17, 19 (L4, L8, 110, 112) theo bot proxy; đều là level cũ.
- Adaptive Zone không vào MVP 20. 311 nếu dùng thì Director gợi ý slot 10. Fixed vẫn đủ cho level đầu game.

## 7. Kiểm tra

Chạy ngày 12/12/2026 trên máy local, sau các sửa đổi theo review:
- **Mono (Unity 6000.0.80f1)**: UnitChecks PASS 10.884 assertions (timed 464; FlashSaleChecks 7.772 trên 11 level pack và 132 lượt chơi seed cố định). Gồm:
  - Test hồi quy Adaptive Zone: vùng 1 ô với altZone 3 ô bị Validate từ chối và vùng không lớn lên; relocate 1 → 1; 1/4 vùng SOLD OUT; altZone chết; Replenish chọn ô có hàng trước ô trống. Mọi ca đều kiểm vùng không lớn lên và capacity giữ nguyên.
  - SALE sớm ở cả hai chế độ: mặc định thua khi kẹt, tracker không có STUCK; `early` thì đợt đến sớm và tracker báo trước. `saleRescue` sai giá trị hoặc không có waves thì bị từ chối.
  - Lượt chơi seed: vùng công bố ở turn 0 cũng được kiểm. Lỗi kiểm tra trước đây bỏ sót trạng thái Start; L311 lộ ra lỗi này.
  - Cổng chất lượng pack: mọi level SALE trong progression không kẹt trước SALE và không bỏ qua được rival; pack có ít nhất một Competitive SALE tranh thật (≥ 25%).
- **Node 12 (đã hạ cấp cú pháp tạm thời)**:
  - flash-sale PASS 7.383, gồm parity đồ thị C#/JS cho 11 level và cùng bộ test hồi quy.
  - timed-rival PASS 236; bot-reference PASS 75; mobile-layout PASS 200. core.test chạy hết, không lỗi.
  - expanded-reference không chạy được trên Node 12 (lỗi y hệt trên commit 13d6325 chưa sửa); CI Node 22 sẽ chạy.
- **Fixture sync**: chạy lại `tools/sync-unity-fixtures.mjs` không tạo khác biệt nào ở cả 3 mirror.
- **Tái lập nguồn**: `regen.sh` sinh lại 5 nguồn v2 trùng từng byte.
- **Biên dịch**: toàn bộ `Assets/Scripts` và `Assets/Editor` biên dịch được bằng Roslyn của Mono với DLL Unity 6 và UnityEngine.UI. Đây là bản sao tạm, có vá một dòng cũ chỉ vì compiler Mono không hiểu target-typed conditional. **Đây không phải Unity Editor compile.**
- **CHƯA chạy**: Unity Editor import/compile, Play Mode, dotnet local (máy không có SDK; CI chạy). Unity Editor đang mở project nên không chạy được batchmode.

Smoke test đề nghị cho chủ dự án (Unity):
1. Bật `includeFlashSalePack` rồi chơi lần lượt 302, 312, 304, 313, 314, 308, 311, 309.
2. Tracker HUD_18 hiện đúng trên phone hẹp, phone dài và tablet; ẩn sau đợt cuối; không che board; màu vàng không lẫn với countdown đỏ của rival.
3. Banner ANIM_17 quét ngang trái → phải khoảng 0,35 s, rồi hàng rơi (ANIM_18) và cascade. Với Reduced Motion, board cập nhật ngay.
4. Ô SOLD OUT không bao giờ nhận hàng hay sống lại; ô trống còn nạp được không bị đóng dấu.
5. Ở 311, ô (1,4) trống từ đầu hiện SOLD OUT, và vùng đỏ công bố gồm (1,3) chứ không gồm (1,4).
6. Ở 314, vùng đỏ cột 1 xuất hiện ngay; sau nước 1, phô mai mới rơi vào cột đó.
7. Ở 308, timer dừng trong lúc SALE, cascade và animation.
8. Ở 309, vùng đỏ thứ hai dời sang ô còn hàng và giữ nguyên suốt countdown.
9. Undo, Retry, Continue sau khi khởi động lại app, Save/Load: giữ đúng đợt SALE, carry và vùng đã resolve.
10. Level Editor: Apply SALE với "If no move before SALE", Analyze SALE, Compare zone modes, tô altZone quá cỡ bị từ chối.
11. Loading Screen, Level Map và Gameplay Art của main vẫn chạy với pack bật/tắt.

## 8. Rủi ro và quyết định cho chủ dự án (CHƯA CHỐT)

1. **Trùng tên**: L107 "Flash Sale" và `RescueIntent.FlashSale` đang là rival kích hoạt. Mechanic mới dùng tên người chơi "FLASH SALE", trong code là `sale`. Đề xuất đổi tên L107, ví dụ "Rush Hour", khi pack mới được duyệt.
2. **SALE sớm khi board kẹt**: đã đổi thành tùy chọn từng level, mặc định tắt (mục 1b). Cần chốt: giữ mặc định "kẹt thì thua", hay dùng xáo board cho mọi level.
3. **Overflow mặc định `carry`**. Có thể đổi sang `discard` cho dễ đọc.
4. **Kiểm tra thua sau SALE** thay vì trước như đề xuất 1–11.
5. **Ngưỡng gate, beat plan và độ khó** đều là bot proxy, chưa có dữ liệu người chơi.
6. **Vị trí HUD_18** là placeholder; cần Art/Codex chốt.
7. **Adaptive Zone**: đề xuất giữ Fixed cho MVP. Nếu muốn dạy, dùng 311 trước 309.
8. **SFX_11** mới giữ chỗ.
9. **SALE ở slot 4 hay slot 6**: Director chọn slot 4 (điểm 0,832 so với 0,807). Slot 6 cho người chơi trải qua Critical Rescue trước. Cần playtest.
10. **Giả thuyết cần người chơi kiểm chứng:**
    - 314 căng thẳng hay khó chịu (Random 8%)?
    - 312 có thật sự "đã mắt" không, hay quá dễ?
    - Tracker "SALE IN n" có bị nhầm với countdown rival khi cả hai cùng hiện (313, 314)?
    - Comeback ở 313 có tạo cảm giác lật ngược không?
