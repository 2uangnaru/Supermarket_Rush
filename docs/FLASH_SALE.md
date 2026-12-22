# FLASH SALE, Adaptive Red Zone và Level Experience Generator V2

Nhánh `feature/flash-sale`, 12/12/2026. Trạng thái chung: **ĐÃ DUYỆT, đã kiểm chứng Unity và merge main ngày 13/12/2026**. Turn-Based vẫn là mặc định. 15 level đã duyệt, pack Time-Based Rival và mọi Asset/Animation ID cũ giữ nguyên. Cả FLASH SALE lẫn Adaptive Zone đều bật theo từng level. Không có dữ liệu sale thì engine chạy y hệt main: cùng State.Key, cùng solver, cùng 3.112 assertions cũ.

Mục tiêu là game hay hơn, không phải thêm mechanic. Generator phải giải thích vì sao level dùng SALE, timer hay Adaptive Zone. Nếu không chứng minh được lợi ích, nó giữ bản đơn giản hơn.

**Bản sửa sau review (12/12/2026, ĐỀ XUẤT):**
- Sửa Adaptive Zone: vùng không bao giờ lớn hơn vùng gốc và không còn ô SOLD OUT lúc công bố.
- SALE sớm khi kẹt không còn là luật chung. Nó thành tùy chọn từng level (`saleRescue`) và mặc định tắt (mục 1b).
- Pack 301–314: bỏ 305, 306, 310; thêm 311 Adaptive Intro, 312 Relief SALE, 313 Comeback v2, 314 Competitive v2.
- Progression Director so sánh 4 hướng đặt SALE × giới hạn tần suất. Chọn SALE ở slot 4, tổng 4 level SALE (mục 6).

## 1. Luật FLASH SALE cập nhật ngày 22/12/2026

Ở mỗi bước match, xét Shopping List trước khi xóa bất kỳ ô nào. Nếu còn thiếu một quả cà chua và ghép ba quả cùng lúc, chỉ một quả bay vào danh sách. Hai quả dư trong lần ghép này không tích SALE. Từ lần ghép cà chua kế tiếp, kể cả bước cascade tiếp theo của chính nước đó, cà chua được tính cho SALE.

Một nước hợp lệ tích tối đa một điểm, kể cả khi có nhiều cascade. Chỉ match do người chơi tạo mới tích điểm. Rival và hàng vừa nạp không tự tích tiếp. Nếu cùng lúc có cả hai loại hàng, chỉ ô ngoài danh sách hoặc đã hoàn thành được dùng làm điểm xuất phát của tia vàng. Các ô còn thiếu giữ hiệu ứng Shopping List và thanh tiến trình xanh. HUD và Undo đọc năng lượng từ state. Khi hết đợt nạp, không còn tia vàng.

Các ví dụ theo số lượt trong phần lịch sử bên dưới mô tả luật cũ.

| Mục | Luật |
|---|---|
| Dữ liệu | `saleWaves: [{turn, drops:[{column, items}]}]`, `saleOverflow` (`carry` mặc định \| `discard`), `saleVisibility` (`count` mặc định \| `items`). Deterministic, không random. |
| Kích hoạt | Trường `wave.turn` là ngưỡng năng lượng tích lũy. Ví dụ [2, 5] cần 2 điểm cho đợt đầu và thêm 3 điểm cho đợt sau. Mỗi đợt đặt lại `SaleCharge` về 0. Swap sai không tính. Lượt Rival vẫn đếm theo nước thật. |
| Rơi hàng | Mỗi cột nhận hàng vào vùng trống liền từ đỉnh xuống, món đầu tiên nằm thấp nhất. Hàng rơi vào ô trống còn nguồn nạp, kể cả ô đang hiển thị dấu SOLD OUT, rồi resolve cascade bình thường. Cascade từ hàng SALE được tính cho người chơi (trace source `sale`). |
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
- Limit chỉ giảm. `State.IsSoldOut` xác định ô vĩnh viễn cạn hàng để giữ đúng nguồn nạp và adaptive zone.
- ĐÃ DUYỆT 20/12/2026: gameplay hiển thị dấu SOLD OUT cho mọi ô trống ở trạng thái ổn định. Mỗi gravity đã nén cột bắt đầu đóng dấu cho các ô mới trống ngay, kể cả khi còn cascade, rival hoặc SALE tiếp theo. Dấu tiếp tục chạy trong hiệu ứng tích đầy và quét banner. Khi FLASH SALE nạp hàng, dấu ở ô đích được giữ trong pha rơi và xóa tại lần chạm đầu. Ô trống trở lại sau cascade được đóng dấu mới. Level Editor vẫn phân biệt ô vĩnh viễn cạn và ô còn nguồn nạp.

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
- Vùng được tính tại thời điểm công bố và giữ nguyên suốt từng countdown. Theo quyết định 21/12/2026, khi toàn bộ vùng công bố đã trống, Rival được công bố vùng còn hàng gần nhất tối đa một lần/event và bắt đầu countdown mới.
- Vùng không bao giờ lớn hơn vùng gốc và không tăng capacity.
- Lúc công bố, vùng không chứa ô SOLD OUT. Ô bị SOLD OUT giữa chừng vẫn nằm trong vùng; nếu vùng trống thì AI trượt (Miss).
- Không lấy lại ngay. Vùng mới có countdown đầy đủ và chỉ lấy sau khi người chơi có cơ hội xử lý. Ô SOLD OUT còn nguồn nạp FLASH SALE vẫn được tính là trống tại thời điểm công bố.
- Deterministic; solver và bot mô phỏng được. State key thêm `|z...` chỉ ở level có zone thích ứng.

`ZoneDesigner.Recommend` so sánh 4 chế độ bằng đồ thị trạng thái chính xác và bot. Mặc định nó giữ Fixed, trừ khi một chế độ khác giảm rõ tỉ lệ đe dọa trượt chắc chắn mà level vẫn giải được, vẫn cứu được và Lookahead không tệ hơn.

| Level | Kết quả |
|---|---|
| Second Wave (L110 #2) | Replenish giảm đe dọa trượt chắc chắn 78% → 44% |
| Let It Go (L112 #2) | Replenish giảm 44% → 33% |
| Closing Time (L113 #3) | Giữ Fixed: không chế độ nào cải thiện |
| Aftershock (L111 #2) | Giữ Fixed: Relocate làm Lookahead 100% → 0% |

## 3. Trình diễn và Unity hook (ĐÃ KIỂM CHỨNG trong Unity Play Mode)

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

## 5. Pack thử nghiệm (levels/flash_sale_levels.json, id 301–317, ĐỀ XUẤT)

Đặc tả nằm ở `sources/sale/pack.tsv`; `salepack` dựng lại và kiểm lại mọi level theo luật hiện tại. Ý đồ, lời giải và cảm xúc của từng level có trong `designIntent` và `expectedSolution`. Nguồn:
- **v1** (intro, combo, preparation, comeback-hybrid, last-chance) giữ nguyên file, vì generator mới có gate chặt hơn nên sinh draft khác.
- **v2** tái lập y hệt từng byte bằng `bash tools/timed-rival/sources/sale/regen.sh` (đã kiểm).
- **multi-wave.json** (L317) là nguồn đóng băng: draft sinh tự động rồi chỉnh tay thời điểm đợt và goal. Chi tiết ở `regen.sh` và mục 6.4.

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
| 311 | Adaptive Zone Intro "Next Shelf" | 3 | **Mới.** Retune 20/12/2026 (INITIAL BOARD MUST BE FULL): board đầy hàng từ đầu (R1C4 = M). Mọi nước đầu đều làm kệ (1,4) thành SOLD OUT, vùng đỏ công bố sau nước 1 (countdown 2 như cũ) và luôn dời sang ô còn hàng gần nhất. Lời giải mẫu giữ nguyên; JS: vùng dời ở 100% lối chơi, AI lấy hàng ở 82% (bản cũ 23%) |
| 312 | Relief SALE "Happy Hour" | 3 | **Mới.** Không AI; cascade sau SALE 86%; Greedy 100%, Random 60%. SALE không bắt buộc (không SALE vẫn thắng trong 4 nước) |
| 313 | SALE Comeback v2 "Restock Rescue" | 3 | **Mới.** Hụt kho 21%, gỡ được 90%; stuck 0%; Greedy 67%, Objective và Lookahead 100% |
| 314 | Competitive SALE v2 "First Pick" | 3 | **Mới.** 80% món AI muốn từ SALE rơi vào vùng đỏ; không thắng được trước khi AI ra tay; Random 8%, Greedy 50%, Lookahead 100% |
| 315 | Multi-Rival Intro "Two Shoppers" | 4 | **Mới (review #2).** Hai mối nối tiếp, mỗi lúc một vùng đỏ; proxy 0,32; thay L110 ở slot 17. Mục 6.4 |
| 316 | Adaptive Zone Teach "Shelf Swap" | 4 | **Mới (review #2).** Chu kỳ 1 vùng mất hàng; chu kỳ 2 cùng kệ quay lại và được bù (Replenish); proxy 0,25; ngoài MVP 20. Mục 6.4 |
| 317 | Multi-Wave SALE "Two Waves" | 4 | **Mới (review #2).** Hai đợt ở nước 2 và 4 với một nước yên ở giữa, cần cả hai; ngoài MVP 20. Mục 6.4 |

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

## 6. Progression Director: đường độ khó và vị trí SALE (ĐỀ XUẤT, không ghi đè catalog chính)

Lệnh: `timed-rival progcompare levels/prototype_levels.json levels/time_rival_levels.json levels/flash_sale_levels.json -- <5 beat plan>` (dòng lệnh đầy đủ trong `tools/timed-rival/README.md`). Kết quả đầy đủ, gồm bảng ứng viên, bảng retention và sổ SALE, ở `sources/sale/progression.md`. Độ khó là bot proxy (1 − trung bình tỉ lệ thắng của Random, Greedy, Objective), chưa phải dữ liệu người chơi.

### 6.1 Luật retention mới (review 12/12/2026 #2, ĐỀ XUẤT)

Điểm tổng cao hơn không có nghĩa là giữ chân tốt hơn. Vì vậy Director có thêm luật cứng và một bảng retention in riêng, không cộng vào điểm:
- **Luật cứng:** trong slot 1–10, không có hai level liền nhau cùng ≥ 0,85. Không level nào dạy mechanic mới khi độ khó > 0,6.
- **Bảng retention:** số level khó liền nhau (slot 1–10 / cả chuỗi), max/trung bình/số spike của slot 1–10, level dạy khó nhất, slot SALE đầu, đường cong 10 level đầu.
- Theo luật mới, bản chọn trước (`…,4,5,…,110,…`) **không còn hợp lệ**: L4 (0,94) và L5 (0,90) liền nhau ở slot 5–6, và L110 (0,99) dạy Multi-Rival.

### 6.2 Sửa các đỉnh khó mà review nêu

| Slot (bản trước) | Vấn đề | Cách xử lý |
|---|---|---|
| 5–6 | L4 0,94 rồi L5 0,90 liền nhau | Chen L312 Relief SALE (0,13) vào giữa: `…,302,4,312,5,…` |
| 17 | L110 0,99 dạy Multi-Rival | Thay bằng **L315 "Two Shoppers"** (0,32), level mới. Mục 6.4 |
| 11 | L8 0,90 sau L105 0,38 (+0,51) | Giữ: L8 là level gốc đã duyệt, không sửa. Có L304 (0,50) giải tỏa ngay sau |
| 19 | L112 0,89 sau L14 0,04 (+0,85) | Giữ, ghi là rủi ro. L112 là level duy nhất ôn Multi-Rival ở dạng giàu hơn (timer + 2 mối), nên bỏ nó thì mastery giảm. Phương án thay ở mục 6.5 |

Đỉnh ở slot 5 và 7 (L4, L5) vẫn là spike +0,7 theo proxy. Lý do: đó là hai level Critical Rescue gốc. Luật bảo toàn level gốc không cho hạ độ khó của chúng. Điều làm được là không để hai level này liền nhau.

### 6.3 SALE ở slot 4, 5, 6 hay 8

5 beat plan có cùng phần đuôi (hybrid slot 10, discard slot 12, multi-rival slot 17, finale L15). Mỗi plan chạy với giới hạn số level SALE {3, 4, 5, 6, không giới hạn} × khoảng cách tối thiểu {1, 2, 3}:
- `beats-sale-slot4`: SALE ở slot 4, rồi L4, Relief, L5.
- `beats-sale-slot4-adaptive`: như slot4, nhưng level dạy Adaptive Zone thay đỉnh slot 19.
- `beats-sale-slot5`: L4, rồi SALE làm nhịp thở ở slot 5, rồi L5.
- `beats-sale-slot6`: L4, nghỉ, SALE ở slot 6, rồi L5.
- `beats-sale-slot8`: L4, nghỉ, L5, nghỉ, SALE ở slot 8.

| Ứng viên tốt nhất | Điểm | SALE (số, slot đầu, max/5, kề nhau) | Khó liền nhau (1–10 / tất cả) | Slot 1–10 max / TB / spike | Smooth | Mastery |
|---|---|---|---|---|---|---|
| 15 level cũ | 0,418 (vi phạm) | 0 | 2 / 2 | 0,94 / 0,36 / 2 | 71% | 0% |
| **slot4, tối đa 4** | **0,832** | 4, L4, 2, 0 | **1 / 1** | 0,94 / 0,33 / 2 | 79% | 80% |
| slot5, tối đa 4 | 0,819 | 4, L5, 2, 0 | 1 / 1 | 0,94 / 0,33 / 2 | 79% | 80% |
| slot4-adaptive, tối đa 4 | 0,777 | 4, L4, 2, 0 | 1 / 1 | 0,94 / 0,33 / 2 | 84% | 33% |
| slot6, slot8 | không có thứ tự hợp lệ | – | – | – | – | – |

**Vì sao slot6 và slot8 không xếp được.** Khi tách L4 khỏi L5, slot ở giữa phải là level nghỉ. Level gốc giữ thứ tự, nên L6 không thể đứng trước L5. Level nghỉ còn lại trong pool đều là level SALE (302, 312). Vì thế "SALE sau Critical Rescue" chỉ làm được bằng một trong hai cách: thêm một level nghỉ không SALE mới, hoặc để L4–L5 liền nhau, mà luật retention mới cấm. Theo yêu cầu "không mở rộng phạm vi", tôi không tạo level nghỉ mới.

**Slot 4 hay slot 5.** Hai bản có cùng số liệu retention. Khác nhau ở thứ tự:
- **Slot 4** (`1,2,3,302,4,312,5`): bức tường đầu tiên (L4) đến ở slot 5. Trước đó người chơi đã có 4 level dễ, trong đó có một mechanic mới. Giữa hai đỉnh là Relief SALE, nên SALE đầu tiên gắn với cảm giác dễ chịu. Đổi lại, 2 trong 6 level đầu là SALE, và SALE đến trước khi người chơi học Critical Rescue.
- **Slot 5** (`1,2,3,4,302,5,…,312`): Critical Rescue đến trước (spike +0,70 ngay slot 4), rồi SALE làm nhịp thở. SALE thưa hơn ở đầu game (slot 5 và 9). Đổi lại, bức tường đến sớm hơn một level. Chuỗi 3 level rival liền nhau (L2–L4) làm lặp dài nhất là 3.
- **Đề xuất: slot 4** (0,832). Lý do retention: bức tường đến muộn hơn một level, và hai đỉnh khó luôn có một level SALE dễ ở giữa. Nếu playtest cho thấy SALE xuất hiện dày ở đầu game, slot 5 là phương án dự phòng (0,819) với cùng chỉ số retention.

Tần suất SALE trên plan slot4: 3 SALE cho 0,816; 4 SALE cho 0,832 (5 SALE với khoảng cách 2 cũng 0,832); 5–6 SALE với khoảng cách 1 giảm còn 0,72 (SALE kề nhau, mastery 40%). **Giữ 4 SALE trên 20 level.**

**Chọn:** `1, 2, 3, 302, 4, 312, 5, 6, 7, 105, 8, 304, 102, 10, 313, 12, 315, 14, 112, 15`

Đường cong: 0,00 0,21 0,24 0,22 **0,94** 0,13 **0,90** 0,07 0,21 0,38 **0,90** 0,50 0,50 0,10 0,33 0,64 0,32 0,04 **0,89** 0,58.

| Slot | Level | Vì sao ở đây |
|---|---|---|
| 4 | 302 Intro SALE | Sau 3 level rival dễ, trước đỉnh L4. Độ khó 0,22, không có AI |
| 6 | 312 Relief SALE | Chen giữa L4 (0,94) và L5 (0,90). Không bắt buộc SALE, cascade 86% |
| 12 | 304 SALE Preparation | Giải tỏa sau đỉnh L8, dạy `discard` |
| 15 | 313 SALE Comeback | Lần đầu SALE cùng rival, bị lấy vẫn gỡ được |
| 17 | 315 Multi-Rival Intro | Giới thiệu hai mối đe dọa nối tiếp ở độ khó 0,32, thay L110 (0,99) |

### 6.4 Level mới của vòng này (ĐỀ XUẤT, chờ playtest)

**L315 "Two Shoppers": Multi-Rival Intro.** Nguồn: `generate Direct turn Tension 6 800 3 … 7500 2 turn`, draft 7500. Đây là draft dễ nhất trong 17 chuỗi hai mối đã sinh (proxy 0,32 – 1,00).
- Board 6×5, cần 8 phô mai và 6 sữa. Mối 1 đòi 1 phô mai ở góc trái trên (hàng 1–2, cột 1–2), cảnh báo 2 nước. Kệ có đúng 8 phô mai, nên mối này bắt buộc phải cứu (lời giải cứu bằng Gravity).
- Mối 1 xong thì mối 2 công bố ngay: 2 sữa ở góc phải dưới, cảnh báo 1 nước. Kệ có 8 sữa cho list 6, nên mất 1 sữa vẫn thắng. Mỗi lúc chỉ một vùng đỏ.
- Số liệu: min 4, gate chuỗi PASS (cả hai mối đều xuất hiện trên lời giải), không bao giờ rỗng (sure-miss 0%), Greedy/Objective/Lookahead 100%.
- Bài học: cứu cái bắt buộc, chấp nhận mất cái dư.
- `chainintro` (biến level một mối dễ thành chuỗi) không ra ứng viên trên catalog: 632 biến thể thắng trước khi mối 2 xuất hiện, 136 vô nghiệm. Vì thế L315 lấy từ pool sinh chuỗi.

**L316 "Shelf Swap": dạy Adaptive Zone qua hai chu kỳ.** Nguồn: `generate Cascade turn Tension 4 …`, rồi `zoneteach … 7500 … 316`.
- Chu kỳ 1: AI đòi 1 cà chua ở hàng 1–2, cột 2–3 (Fixed, cảnh báo 2 nước). Người chơi cứu bằng cascade, các ô đó hết cà chua.
- Chu kỳ 2: cùng kệ quay lại ở chế độ Replenish, cảnh báo 1 nước. Lúc công bố, vùng gốc đã mất 100% (Fixed sẽ là mối rỗng 100%). Replenish dời vùng sang các ô còn cà chua (sure-miss còn 19%), người chơi cứu lần hai bằng Direct.
- Số liệu: proxy 0,25, min 4, gate chuỗi PASS. Greedy thấy vùng 1 mất hàng 100% (Random 57%), thấy vùng 2 được bù 100% (Random 61%). AI chu kỳ 2 ra tay 100%. Greedy/Objective/Lookahead thắng 100%.
- Pool một mối không cho được level này: 622 biến thể thắng trước chu kỳ 2. Nên `zoneteach` nhận thêm nguồn là chuỗi hai mối.
- **Không đưa vào MVP 20.** Thay đỉnh slot 19 bằng level dạy Adaptive (plan slot4-adaptive) làm điểm giảm từ 0,832 xuống 0,777 và mastery từ 80% xuống 33%. Lý do: Adaptive không được ôn lại, và L112 (ôn Multi-Rival) bị bỏ. Nếu chủ dự án muốn dạy Adaptive Zone, thứ tự đề xuất là 311 (luật) → 316 (chứng kiến mất ô rồi bù) → 309 (thử thách), đặt sau slot 17.

**L317 "Two Waves": SALE hai đợt có nhịp chuẩn bị.** Nguồn đóng băng `sources/sale/multi-wave.json`: draft L981 của `sale LastChanceSale gen:Direct:6 1 1200 2 … 980`, chỉnh tay hai đợt từ nước 3/4 sang 2/4 và list từ 10 xuống 9 phô mai.
- Đã thử 96 biến thể khoảng cách đợt và goal (`vgap`) trên các draft LastChanceSale/SalePreparation. L317 là bản tốt nhất có một nước yên giữa hai đợt.
- Số liệu: min 4, cần cả 2 đợt (không SALE thì vô nghiệm), stuck trước SALE 1%, post-sale có ý nghĩa 78%, hụt kho 17% và gỡ được 80%, không cờ.
- Bot: Random 42%, Greedy 89%, Objective 0%, Lookahead 100%. Objective 0% vì bot đó gom hàng mục tiêu ngay, làm hỏng chỗ rơi của đợt 2. Đây đúng là sai lầm mà level muốn dạy, nhưng cần playtest xem người chơi có hiểu không.
- So với L307 (3 đợt ở nước 2, 3, 4): các đợt của 307 liền nhau, nên không có nước yên để chuẩn bị. Đã thử dời đợt của 307: bản tốt nhất (đợt ở nước 1, 2, 3) hết kẹt trước SALE nhưng vẫn liền nhau, còn các khoảng cách khác bị cờ `DEADLOCK_BEFORE_SALE`. 307 giữ nguyên trong pack nhưng không vào progression.
- **Không ép vào MVP 20.** Với giới hạn 4 SALE, Director không chọn 317. Gợi ý slot 5 của nó (0,56 trước L4) không tốt cho retention. Đề xuất dùng 317 ở nửa sau (sau 313), khi người chơi đã gặp SALE 3 lần. Cần playtest trước khi chọn.

### 6.5 Rủi ro còn lại của đường cong

- Slot 19 (L112, +0,85). Có hai phương án, cả hai cần playtest: (a) giữ L112 làm đỉnh cuối trước Climax; (b) thay bằng 317 (0,56) và chấp nhận Multi-Rival không được ôn ở dạng giàu hơn.
- Spike ở slot 5, 7 và 11 đến từ level gốc (L4, L5, L8). Mỗi đỉnh đều có một level dễ ngay sau. Sửa tận gốc đòi hỏi chỉnh level đã duyệt, nằm ngoài phạm vi vòng này.

## 7. Kiểm tra

Chạy ngày 12/12/2026 trên máy local, vòng review #2 (commit level `b288b87` trên `feature/flash-sale`):
- **Mono (Unity 6000.0.80f1)**: UnitChecks PASS 13.547 assertions, 10.147 BFS states, 200 ca layout. Trong đó timed rival 464; FlashSaleChecks 10.435 trên 14 level pack và 168 lượt chơi seed cố định.
  - Kiểm tra mới cho pack: có level SALE nhiều đợt với ít nhất một nước yên giữa hai đợt; có chuỗi hai mối theo lượt không SALE (Multi-Rival Intro); có level dạy Adaptive Zone (cùng kệ quay lại, chu kỳ 2 thích ứng). Giới hạn pack 8–15 level.
  - Các test hồi quy của vòng trước (Adaptive Zone, SALE sớm, lượt chơi seed, cổng chất lượng pack) vẫn chạy.
- **Node 12 (đã hạ cấp cú pháp tạm thời)**: flash-sale PASS 9.971 (parity đồ thị C#/JS cho 14 level, 168 lượt), timed-rival PASS 236, bot-reference PASS 75, mobile-layout PASS 200, core.test chạy hết không lỗi. expanded-reference vẫn không chạy được trên Node 12 (lỗi hạ cấp cú pháp, không liên quan thay đổi); CI Node 22 sẽ chạy.
- **Fixture sync**: chạy lại `tools/sync-unity-fixtures.mjs` không đổi nội dung mirror nào.
- **Tái lập nguồn**: `regen.sh` sinh lại các nguồn v2, gồm `multi-rival-intro.json` và `adaptive-teach.json` mới (kết quả ghi ở Decision Log).
- **Biên dịch**: `Assets/Scripts` và `Assets/Editor` biên dịch được bằng Roslyn của Mono với DLL Unity 6 và UnityEngine.UI, trên cả `feature/flash-sale` và nhánh tích hợp. **Đây không phải Unity Editor compile.**
- **Tích hợp với nhánh Codex** (`integration/flash-sale-board-visual`, bản tích hợp trước nghiệm thu): merge `feature/flash-sale` vào `codex/board-visual-rework` tại 49e0cec. 3 file xung đột, giải bằng cách giữ cả hai phía:
  - FeelPlanner: ID `BOARD_SOLD_OUT_01_Imprint` của Codex và HUD_18/ANIM_17/ANIM_18 của SALE.
  - MobilePrototype.Render: `RenderRedZone` chiếu phối cảnh của Codex, cộng `RenderSaleTracker`.
  - MASTER_CONTEXT: giữ cả hai Decision Log.
  - Sửa thêm cho board chiếu phối cảnh: `RenderRedZone` vẽ vùng thật `RuleEngine.Zone` (để vùng Adaptive dời đúng), không vẽ vùng gốc; ANIM_18 cho hàng rơi từ một hàng phía trên ô đỉnh của từng cột theo phép chiếu, thay vì theo khoảng cách hàng đều.
  - Trên nhánh tích hợp: Mono UnitChecks PASS 14.781 (gồm check phép chiếu của Codex), JS flash-sale/timed-rival/core/bot-reference/layout PASS, Roslyn compile PASS.
- Lần chạy trên máy soạn code dừng ở bước cấp phép Unity. Nghiệm thu dưới đây dùng Unity Editor 6000.0.80f1 trên máy đã kích hoạt.

Nghiệm thu trong Unity ngày 13/12/2026 trên bản gộp với sửa đồng bộ SOLD OUT

- Unity import và biên dịch thành công. Expanded Unit Checks pass 14.783 assertion, gồm 465 timed rival, 10.435 Flash Sale, 10.147 trạng thái BFS và 200 ca layout. Cả 6 suite JavaScript và đối chiếu fixture mirror pass.
- Play Mode thắng qua đường mẫu của các level 302, 312, 304, 313, 315, 314, 308, 317, 311, 316, 309 và 303. Level 303 xác nhận dấu SOLD OUT xuất hiện cùng tay Rival và giữ nguyên trong suốt quét và rơi hàng SALE của cùng lượt. Các ô còn nạp được hiển thị đúng trạng thái qua từng lượt.
- HUD_18 nằm ngoài board tại 320×568, 390×844, 412×915 và 768×1024 trong Game View. Vùng đỏ vẽ đúng vùng đã dời ở 309 và 316. Kiểm chứng timer dừng khi resolve ở 308, hai đợt ở 317, hướng quét và vị trí rơi phối cảnh, Reduced Motion, Undo trong chế độ debug và Continue sau khi khởi tạo runtime lại.
- Gọi các thao tác draft Apply SALE với Early, Analyze SALE và Compare zone modes trong Level Editor. Thử tô altZone quá cỡ và nhận lỗi xác thực.
- Khi pack tắt, catalog có 15 level. Loading, Level Map, Win, Next, Settings, Lose, Retry và Continue đã chạy trong Play Mode. Hai pack thử nghiệm vẫn mặc định tắt.

Checklist smoke test Unity để kiểm tra hồi quy
1. Bật `includeFlashSalePack` rồi chơi lần lượt 302, 312, 304, 313, 315, 314, 308, 317, 311, 316, 309. Chạy trên nhánh tích hợp để thấy board chiếu phối cảnh của Codex.
2. Tracker HUD_18 hiện đúng trên phone hẹp, phone dài và tablet; ẩn sau đợt cuối; không che board; màu vàng không lẫn với countdown đỏ của rival.
3. Banner ANIM_17 quét ngang trái → phải khoảng 0,35 s, rồi hàng rơi (ANIM_18) và cascade. Với Reduced Motion, board cập nhật ngay.
4. Mọi ô trống sau khi board ổn định có dấu SOLD OUT. Ô còn nguồn FLASH SALE gỡ dấu khi nhận hàng, các ô vĩnh viễn cạn vẫn giữ dấu. Sau cascade, ô trống được đóng dấu lại.
5. Ở 311 (retune 20/12/2026), board đầy hàng từ đầu. Sau nước đầu, ô (1,4) hiện SOLD OUT, và vùng đỏ công bố không gồm (1,4) mà gồm ô còn hàng gần nhất.
6. Ở 314, vùng đỏ cột 1 xuất hiện ngay; sau nước 1, phô mai mới rơi vào cột đó.
7. Ở 308, timer dừng trong lúc SALE, cascade và animation.
8. Ở 309, vùng đỏ thứ hai dời sang ô còn hàng và giữ nguyên suốt countdown. Ở 316, vùng chu kỳ 1 hết cà chua, rồi vùng chu kỳ 2 hiện ở ô còn cà chua với cảnh báo trước khi lấy. Trên board phối cảnh, vùng đỏ vẽ đúng vùng đã dời chứ không phải vùng gốc.
8b. Ở 315, chỉ có một vùng đỏ mỗi lúc: góc trái trên trước, góc phải dưới ngay sau đó. Ở 317, tracker báo "SALE IN n | 2 WAVES LEFT" rồi "LAST SALE IN n", có một nước yên giữa hai đợt.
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
7. **Adaptive Zone**: đề xuất giữ Fixed cho MVP. Nếu muốn dạy, dùng 311 → 316 → 309, đặt sau slot 17.
8. **SFX_11** mới giữ chỗ.
9. **SALE ở slot 4 hay slot 5**: Director chọn slot 4 (0,832 so với 0,819, cùng chỉ số retention). Slot 6 và 8 không còn hợp lệ khi cấm L4–L5 liền nhau, trừ khi thêm một level nghỉ không SALE. Cần playtest.
9b. **Luật retention mới** (≥ 0,85 không liền nhau trong slot 1–10; level dạy ≤ 0,6) là ngưỡng proxy, cần chốt sau playtest.
9c. **L317 và L316 chưa vào MVP 20**; slot 19 (L112, +0,85) còn là rủi ro (mục 6.5).
10. **Giả thuyết cần người chơi kiểm chứng:**
    - 314 căng thẳng hay khó chịu (Random 8%)?
    - 312 có thật sự "đã mắt" không, hay quá dễ?
    - Tracker "SALE IN n" có bị nhầm với countdown rival khi cả hai cùng hiện (313, 314)?
    - Comeback ở 313 có tạo cảm giác lật ngược không?

## 9. Generator V5: restock thực trên mọi đường thắng (ĐỀ XUẤT 16/12/2026, nhánh `feature/generator-v5`)
- **Audit baseline (main 0d4b208, ĐÃ KIỂM CHỨNG bằng `v5replay`)**: trên expected solution của pack 301–317, số món thực rơi vào board (ô trong frame Sale) là 47/57 món cấu hình (82%). L302 3/4, L303 5/7, L304 7/8, L307 0/2 + 5/3 + 5/8 (wave 1 rỗng mà vẫn thắng), L308 3/3, L312 6/8, L313 3/3, L314 2/3, L317 1/4 + 7/4. Ở progression pack, 13/17 level hiển thị 4–20 không có SALE. NextSaleWave/cấu hình wave không phản ánh lượng hàng thật.
- **Luật V5**: Level 1–3 không SALE; từ Level 4 mọi level có SALE; mọi trạng thái thắng (không chỉ expected solution) đã đi qua ít nhất một wave nhập ≥ 1 món và không đi qua wave đã kích hoạt mà nhập 0 món. Kiểm exhaustive bằng cờ lịch sử trên DAG (C# `ExperienceGraph`, JS `tests/production-v5.test.mjs` độc lập). Level timer kiểm thêm graph không bao giờ hết giờ.
- **Predictive refill** (`RefillDesigner`): dự báo phân phối board ở turn của wave theo hỗn hợp Casual, chọn cột/số lượng theo phân phối ô trống (efficiency 95/88/80/75% theo lớp), chọn món bằng mô phỏng rơi (cascade, goal). Goal = kệ + phần nhập dự kiến, nên thắng cần restock thật mà không khóa đường thắng giả tạo. Luật Rival trước SALE, carry/discard, SOLD OUT, Adaptive Zone giữ nguyên.
- Báo cáo từng wave (planned, landed mean/min/max, space, carry, discard, empty Casual/graph, efficiency, goal, cascade, into-zone): [GENERATOR_V5_REPORT.md](GENERATOR_V5_REPORT.md). Mindset: [LEVEL_DESIGN_MINDSET_V5.md](LEVEL_DESIGN_MINDSET_V5.md).
- Pack 301–317 và `includeFlashSalePack` giữ nguyên để đối chiếu; không bị catalog V5 ghi đè.

## Kiểm tra sau thay đổi ngày 22/12/2026

Dùng catalog Production, hàng và cột tính từ 1. Hai chuỗi sau đã chạy trên core C# và JS. Khi kiểm tra trực tiếp trong Unity, quan sát thêm đường bay, tem, Undo và Reduced Motion.

- Level 5, đổi (3,4) với (3,5) để hoàn tất phô mai. Tem vẫn ở 0%. Đổi (5,5) với (6,5) để tích 50%. Đổi (2,1) với (3,1) để nạp bốn món. Tem về 0, còn thiếu năm hộp sữa. Undo trong chế độ debug phải khôi phục 50%.
- Level 13, chạy lời giải mẫu. Nước đầu chỉ thu hàng trong danh sách. Nước hai và ba lần lượt nạp ba và sáu món. Mỗi đợt đặt lại năng lượng. Nước ba hoàn thành danh sách.
- Bộ thử riêng 301–317 có ba màn 307, 308 và 317 mà phân tích phát hiện đường đi kẹt trước SALE. Các màn này nằm ngoài tiến trình mặc định. Màn 307 được giữ làm ca kiểm tra phát hiện đợt nạp rỗng.

## Cân bằng theo năng lượng (ĐỀ XUẤT 22/12/2026)

Generator đo và cân bằng level theo luật năng lượng ở trên: lựa chọn List–SALE, thiếu năng lượng, nước chỉ để tích, kẹt board và Experience. Level 5 và Level 13 của hai chuỗi kiểm tra trên giữ nguyên. Gate, bảng trước/sau và vấn đề còn lại: [FLASH_SALE_CHARGE_BALANCE_REPORT.md](FLASH_SALE_CHARGE_BALANCE_REPORT.md) và [LEVEL_DESIGN_MINDSET_V5.md](LEVEL_DESIGN_MINDSET_V5.md) §13.
