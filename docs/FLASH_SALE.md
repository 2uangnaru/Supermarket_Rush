# FLASH SALE, Adaptive Red Zone và Level Experience Generator V2

Nhánh `feature/flash-sale`, 12/12/2026. Trạng thái chung: **ĐỀ XUẤT, chờ chủ dự án review và smoke test Unity**. Turn-Based vẫn là mặc định. 15 level đã duyệt, pack Time-Based Rival và mọi Asset/Animation ID cũ giữ nguyên. Cả FLASH SALE lẫn Adaptive Zone đều bật theo từng level. Không có dữ liệu sale thì engine chạy y hệt main: cùng State.Key, cùng solver, cùng 3.112 assertions cũ.

Mục tiêu là game hay hơn, không phải thêm mechanic. Generator phải giải thích vì sao level dùng SALE, timer hay Adaptive Zone. Nếu không chứng minh được lợi ích, nó giữ bản đơn giản hơn.

## 1. Luật FLASH SALE (ĐÃ TRIỂN KHAI, ĐỀ XUẤT về thiết kế)

| Mục | Luật |
|---|---|
| Dữ liệu | `saleWaves: [{turn, drops:[{column, items}]}]`, `saleOverflow` (`carry` mặc định \| `discard`), `saleVisibility` (`count` mặc định \| `items`). Deterministic, không random. |
| Kích hoạt | Đợt k nổ sau nước hợp lệ làm `turn ≥ wave.turn`. Swap không hợp lệ không tính. Số đợt hữu hạn, không có refill vô hạn. |
| Rơi hàng | Mỗi cột nhận hàng vào vùng trống liền từ đỉnh xuống, món đầu tiên nằm thấp nhất. Hàng không bao giờ rơi lên ô có hàng hoặc ô SOLD OUT, rồi resolve cascade bình thường. Cascade từ hàng SALE được tính cho người chơi (trace source `sale`). |
| Thừa hàng | `carry`: phần không vừa được dồn vào đợt sau, ưu tiên trước hàng của đợt đó. Đợt cuối luôn bỏ phần thừa. `discard`: bỏ ngay. Không đợt nào lấp đầy board cưỡng bức. |
| Board kẹt | Nếu không còn nước hợp lệ mà vẫn còn đợt, đợt kế tiếp đến sớm (source `sale-early`), lặp lại đến khi có nước hoặc hết đợt. Hết đợt mà vẫn kẹt thì thua như cũ. |
| Thua vì thiếu hàng | Đếm cả hàng trên board lẫn nguồn hàng tương lai (`SaleSupply`, cận trên). Đủ tổng kho không có nghĩa là thắng được; solver vẫn kiểm tra khả năng chạm tới. |
| Validate | turn 1..64 tăng dần; mỗi đợt có ít nhất một drop; mỗi cột một drop; item thuộc TMCELS và tối đa 16 món; trường sale phải đi kèm waves; level sale phải có nước đầu hợp lệ. |

**Thứ tự xử lý (ĐÃ TRIỂN KHAI, lệch có chủ đích so với đề xuất 1–11):**

1. Swap và cascade của người chơi, tăng lượt.
2. Nếu đã thắng thì dừng; không có AI hay SALE sau chiến thắng.
3. Rival tới hạn lấy hàng, rồi cascade.
4. Các đợt SALE tới hạn, rồi cascade.
5. Kích hoạt event mới (resolve vùng đỏ thích ứng tại đây) và vòng SALE sớm khi kẹt.
6. Kết luận thắng/thua, gồm cả kiểm tra thiếu hàng có tính nguồn tương lai.
7. SOLD OUT và HUD được tính từ state.

Kiểm tra thua chỉ chạy **sau** SALE, vì nếu chạy trước thì có thể kết luận thua trong khi hàng sắp tới. Rival luôn đi trước SALE cùng lượt, nên AI không bao giờ lấy hàng vừa nạp trong cùng nước. Hàng mới chỉ vào vùng đỏ cho chu kỳ sau. Các test C# và JS đều kiểm tra thứ tự này.

**SOLD OUT × SALE.** Mỗi ô ở một trong bốn trạng thái: Có hàng, Trống tạm, Có thể nạp, SOLD OUT vĩnh viễn.
- `Limit[col] = min(rows, hàng trên cột + carry + hàng các đợt còn lại của cột)`.
- Ô trống ở độ sâu d (tính từ đáy) là SOLD OUT khi d > Limit.
- Limit chỉ giảm, nên dấu SOLD OUT không bao giờ bị gỡ và ô đã đóng dấu không được nạp lại.
- Ô trống còn nạp được hiển thị khác ô SOLD OUT. Level Editor đánh dấu ✕.

## 2. Adaptive Red Zone (ĐÃ TRIỂN KHAI, ĐỀ XUẤT)

`rivalEvents[k].zoneMode`: `fixed` (mặc định), `shrink`, `replenish`, `relocate` (cần thêm `altZone`).

- **Fixed**: hành vi cũ.
- **Shrink**: vùng hiển thị bỏ các ô SOLD OUT; lượt lấy giống hệt fixed.
- **Replenish**: khi công bố, mỗi ô SOLD OUT được thay bằng ô còn hàng gần nhất chưa thuộc vùng.
  - Khoảng cách Manhattan ≤ 2. Thứ tự ưu tiên: khoảng cách, |Δcột|, hàng, cột.
  - Không nhìn loại hàng, nên AI không cố chọn chỗ tệ nhất cho người chơi.
- **Relocate**: nếu ít nhất nửa vùng đã SOLD OUT, dùng `altZone` trừ các ô SOLD OUT; nếu không còn ô nào thì giữ vùng gốc.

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
  - Nội dung `SALE IN 3 | 2 WAVES LEFT`; ở đợt cuối là `LAST SALE IN n`. Visibility `items` thêm loại hàng.
  - Màu vàng chứ không đỏ, để không lẫn với countdown của rival.
  - Không thêm hàng HUD, không thu nhỏ board. Ẩn ở level không có sale và sau đợt cuối.
  - Vị trí là placeholder; vị trí và art cuối thuộc Art Pipeline.
- **ANIM_17**: chữ FLASH SALE quét trái → phải trên hàng đầu của board trong 350 ms (`saleSweep`). Không rơi, không đóng dấu, không popup.
- **ANIM_18**: hàng rơi từ trên board xuống trong 300 ms với độ nảy nhẹ (`saleDrop`), sau đó cascade.
- **Reduced Motion**: cả hai animation có thời lượng 0; board cập nhật ngay.
- **Reaction**: Win/Lose/Grab/Miss vẫn được ưu tiên. Lượt có SALE: người chơi Excited, rival Surprised, không caption để tránh trùng banner.
- **Footer**: `FLASH SALE! +n items`, hoặc `No moves left - FLASH SALE early!`.
- **Vùng đỏ**: MobilePrototype, Level Editor và tay miss đều vẽ theo `RuleEngine.Zone`, nên vùng thích ứng hiển thị đúng.
- **Analytics** (opt-in, local): thêm event `sale_wave` (quantity, source).
- **Pack thử nghiệm**: bật `includeFlashSalePack` trên MobilePrototype. Pack được ghép trên pack thời gian, có save slot riêng `.salepack`.
- **Level Editor**:
  - Chỉnh zone mode, tô `altZone` (xanh dương), so sánh zone mode.
  - Chỉnh SALE dạng text `T2 c4:EEEE | T4 c3:TT`, chọn overflow và visibility.
  - Phân tích SALE so với bản không SALE, xem gợi ý slot progression.
  - Khi mô phỏng: hiện tracker, nguồn hàng, ✕ cho SOLD OUT và vùng sẽ công bố nếu kích hoạt ngay.

## 4. Generator, Solver, Bot, Quality (ĐÃ TRIỂN KHAI)

Kiến trúc:
- Progression Director → Intent → Mechanic Selection → Generation → Solver → Quality Eval → Progression Eval → Catalog.
- Solver dùng `RescueGraph`/BFS đầy đủ. State gồm board, goal, turn, stolen, timer status, chain, con trỏ đợt SALE, carry và zone đã resolve.

| Thành phần | Vai trò |
|---|---|
| `SaleDesigner` | Thiết kế ngược từ intent: IntroSale, ComboSale, SalePreparation, SaleComeback, LastChanceSale, CompetitiveSale. Hill-climb trên waves; gate cứng theo đồ thị và bot; ghi lý do loại và giải thích bằng câu. CompetitiveSale tự thêm một threat công bố đúng cột vừa nạp, sau khi threat trước đã xong (mỗi lúc một vùng đỏ). |
| `SaleAnalysis` | Báo cáo chất lượng và bản không SALE công bằng (`EquivalentWithoutSale`: cùng board và rival, goal giới hạn bằng kho trên kệ). |
| `ZoneDesigner` | So sánh zone mode như mục 2. |
| `ProgressionDirector` | Profile level, sắp xếp theo beat plan, chấm cả chuỗi, gợi ý slot. |
| CLI `timed-rival` | `sale`, `salereport`, `salecompare`, `zone`, `salepack`, `profile`, `progression` (xem tools/timed-rival/README.md). |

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
| Deadlock Before Sale | Đợt đến sớm vì kẹt / mọi lần đến | Tránh SALE chỉ để gỡ kẹt |
| Refill Cascade Potential | Đợt nạp tạo match ngay; `CascadeMoveShare`: nước có từ 2 đợt match | Cảm giác bùng nổ |
| Zone Pressure / Rescue Margin | Vẫn dùng TimeAnalysis, RivalSequenceAnalysis; `IntoZoneRate`: hàng nạp rơi vào vùng đỏ | Tranh hàng mới |
| Mechanic Complexity | Thang tác giả: số event, +1 timer, +0,5 chain, +1 zone thích ứng, +1 SALE, +0,5 mỗi đợt thêm, +0,5 discard | Tải nhận thức |
| Bots | Random, Greedy, Objective, Rescue, Lookahead (exact, tie-break đều) | Độ khó proxy |
| Progression | Novelty Interval, Learning Load, Repetition, Similarity, Difficulty Curve, Tension & Release, Comeback Frequency, Mastery (định nghĩa trong `ProgressionDirector.cs`) | Chấm chuỗi |

**Gate cứng**: giải được; nếu SALE thì không thắng được khi không có SALE; tỉ lệ đến sớm vì kẹt ≤ 15%; Greedy đi tới SALE ≥ 80%; level 1 không rival; mỗi level giới thiệu tối đa một mechanic. **Điểm mềm**: các ngưỡng còn lại theo intent. Đây là ĐỀ XUẤT, chưa kiểm chứng bằng người chơi.

## 5. Pack thử nghiệm (levels/flash_sale_levels.json, id 301–310, ĐỀ XUẤT)

Nguồn tái lập bằng `bash tools/timed-rival/sources/sale/regen.sh`: deterministic, đã kiểm board trùng từng ô. Đặc tả nằm ở `sources/sale/pack.tsv`. Ý đồ, lời giải và cảm xúc của từng level có trong `designIntent` và `expectedSolution`.

| L | Archetype | Min | Ghi chú |
|---|---|---|---|
| 301 | Baseline (no SALE) | 2 | Bản đối chứng của 302, không vào progression |
| 302 | Intro SALE | 2 | Không AI. Không SALE thì không thể thắng; Greedy 100% |
| 303 | Combo SALE | 2 | Cascade trên đồ thị 5% → 14% |
| 304 | SALE Preparation | 3 | `discard`; stakes 69% |
| 305 | SALE Comeback | 4 | Hụt kho 28%, vẫn gỡ 68% |
| 306 | Competitive SALE | 3 | 65% hàng nạp rơi vào vùng đỏ |
| 307 | Last Chance SALE | 4 | Cần cả 3 đợt |
| 308 | SALE + Rival Timer | 3 | Hybrid 8 s + 2 nước |
| 309 | Adaptive Zone (Replenish) | 6 | Second Wave với vùng thích ứng |
| 310 | Mixed Challenge | 3 | Chuỗi 2 threat + 2 đợt SALE |

So với bản không SALE công bằng (`timed-rival salecompare levels/flash_sale_levels.json`). Mỗi ô ghi "có SALE / không SALE":

| L | Nước mở đầu thắng | Nước có cascade | Random | Greedy | Objective | Lookahead |
|---|---|---|---|---|---|---|
| 302 | 100/89% | 17/16% | 35/55% | 100/100% | 100/100% | 100/100% |
| 303 | 100/42% | 14/5% | 48/1% | 100/0% | 100/0% | 100/50% |
| 304 | 82/82% | 16/14% | 28/5% | 25/13% | 100/100% | 100/100% |
| 305 | 100/64% | 19/9% | 33/19% | 33/0% | 100/0% | 0/100% |
| 306 | 100/88% | 12/2% | 12/19% | 100/0% | 100/0% | 100/100% |
| 307 | 82/0% | 26/14% | 25/0% | 50/0% | 100/0% | 0/0% |
| 308 | 100/40% | 22/13% | 30/0% | 50/0% | 50/0% | 100/0% |
| 310 | 92/58% | 21/5% | 31/7% | 42/0% | 100/100% | 100/100% |

Đọc kết quả:
- SALE tăng tỉ lệ nước có cascade và mở thêm đường gỡ ở mọi level có tranh hàng. Comeback frequency của chuỗi 20 level là 35%; 15 level cũ là 0%.
- Bot Lookahead (độ sâu hữu hạn) thua 305 và 307 vì không nhìn tới đợt SALE. Đây là đặc tính của bot, không phải bằng chứng người chơi sẽ thua.
- 302 khó hơn với Random vì danh sách dài hơn. Nhịp dạy SALE là "Greedy 100%, Random 35%".

## 6. Đề xuất progression 20 level (ĐỀ XUẤT, không ghi đè catalog chính)

Beat plan nằm ở `sources/sale/beats.tsv`. Kết quả đầy đủ ở `sources/sale/progression.md`.

`1, 2, 3, 4, 5, 302, 6, 7, 306, 105, 8, 304, 305, 10, 307, 102, 310, 11, 308, 15`

- Không vi phạm gate cứng.
- Learning load tối đa là 1. Novelty interval 3,8.
- Độ mượt đường khó: 84%, so với 71% của 15 level cũ.
- Tension–release 100%. Comeback frequency 35%, so với 0%. Mastery 60%.

**Chỗ đặt SALE:**
- **L6 = 302 Intro SALE: hợp lý.** Năm level đầu đã chứng minh core với rival. SALE được dạy trên board không có AI, ngay sau đỉnh khó L4–L5. Nó vừa là nhịp nghỉ vừa là mechanic mới.
- SALE trở lại cùng rival ở slot 9 (306). Timer xuất hiện ở slot 10 (105), cách xa SALE.
- Discard ở slot 12 (304), Comeback ở slot 13 (305), Last Chance ở slot 15 (307).
- Multi-rival lần đầu ở slot 17 (310), trên nền SALE đã quen. SALE + timer ở slot 19 (308).
- Finale giữ L15 đã duyệt.

**Cảnh báo cần review:**
- Đỉnh khó ở slot 4, 11 và 19 (L4, L8, 308) theo bot proxy; L4 và L8 vốn có từ 15 level cũ.
- Multi-rival chưa được lặp lại ở level giàu hơn: các level chain của pack thời gian quá khó với bot.
- 303 Combo SALE và 309 Adaptive Zone không được Director chọn. Chúng vẫn chơi được sau slot 20 trong pack.
- Adaptive Zone không vào MVP 20: L309 có độ khó bot 0,99; Fixed vẫn đủ cho level đầu game.

## 7. Kiểm tra

Chạy ngày 12/12/2026 trên máy local:
- **Mono (Unity 6000.0.80f1)**: UnitChecks PASS 10.757 assertions. Gồm 3.112 assertions cũ (không đổi), 464 timed và 7.645 FlashSaleChecks: 10 level pack, 120 lượt chơi seed cố định.
- **Node 12 (đã hạ cấp cú pháp tạm thời)**:
  - flash-sale PASS 7.152, gồm parity đồ thị C#/JS cho cả 10 level (states, winning ends, min moves, openings, steal counts).
  - timed-rival PASS 236; bot-reference PASS 75; mobile-layout PASS 200.
  - Đầu ra core.test không đổi.
  - expanded-reference không chạy được trên Node 12 (đã như vậy trên HEAD); CI Node 22 sẽ chạy.
- **Fixture sync**: mirror Unity do C# sinh trùng từng byte với `tools/sync-unity-fixtures.mjs`.
- **Biên dịch**: toàn bộ `Assets/Scripts` và `Assets/Editor` biên dịch được bằng Roslyn của Mono với DLL Unity 6 và UnityEngine.UI. Đây là bản sao tạm, có vá một dòng cũ chỉ vì compiler Mono không hiểu target-typed conditional. **Đây không phải Unity Editor compile.**
- **CHƯA chạy**: Unity Editor import/compile, Play Mode, dotnet local (máy không có SDK; CI chạy).

Smoke test đề nghị cho chủ dự án (Unity):
1. Bật `includeFlashSalePack` rồi chơi lần lượt 302, 304, 306, 308, 309.
2. Tracker HUD_18 hiện đúng, ẩn sau đợt cuối và không che board.
3. Banner ANIM_17 quét trái → phải khoảng 0,35 s, rồi hàng rơi (ANIM_18). Với Reduced Motion, board cập nhật ngay.
4. Ô SOLD OUT không bao giờ nhận hàng; ô trống còn nạp được không bị đóng dấu.
5. Ở 308, timer dừng trong lúc SALE và cascade.
6. Ở 309, vùng đỏ thứ hai dời sang ô còn hàng và giữ nguyên suốt countdown.
7. Continue sau khi khởi động lại app giữ đúng đợt SALE và carry. Debug Undo hoạt động.
8. Level Editor: Apply SALE, Analyze SALE, Compare zone modes.

## 8. Rủi ro và quyết định cho chủ dự án (CHƯA CHỐT)

1. **Trùng tên**: L107 "Flash Sale" và `RescueIntent.FlashSale` đang là rival kích hoạt. Mechanic mới dùng tên người chơi "FLASH SALE", trong code là `sale`. Đề xuất đổi tên L107, ví dụ "Rush Hour", khi pack mới được duyệt.
2. **SALE sớm khi board kẹt**: tránh game đứng, nhưng có thể bị khai thác; tỉ lệ kẹt đang bị giới hạn ≤ 15%. Phương án khác là xáo board.
3. **Overflow mặc định `carry`**. Có thể đổi sang `discard` cho dễ đọc.
4. **Kiểm tra thua sau SALE** thay vì trước như đề xuất 1–11.
5. **Ngưỡng gate, beat plan và độ khó** đều là bot proxy, chưa có dữ liệu người chơi.
6. **Vị trí HUD_18** là placeholder; cần Art/Codex chốt.
7. **Adaptive Zone**: đề xuất giữ Fixed cho MVP, chỉ dùng Replenish khi level chain cho thấy lợi ích như L110.
8. **SFX_11** mới giữ chỗ.
