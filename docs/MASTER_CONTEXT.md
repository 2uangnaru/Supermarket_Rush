# Supermarket Rush — Master Context (V3.0 handoff)

## Product
Hybrid-casual Competitive Match Puzzle về hai bà nội trợ tranh hàng sale. Tầm nhìn Relaxing Puzzle with Playful Rivalry: dễ hiểu, snappy, satisfying, vui, có chiến thuật và công bằng. MVP 10–20 level (ưu tiên 15), kiểm chứng 5 level đầu trước. CPI, D1 và khả năng chơi tiếp là mục tiêu kiểm chứng, không phải kết quả đã đạt.

## Quyết định thiết kế
- Core đã chọn: swap hai ô liền kề 4 hướng, match ngang/dọc 3+ hoặc vuông 2×2, thu thập, gravity thẳng xuống, cascade. Invalid swap đảo lại không mất lượt. Match chồng lấp chỉ tính mỗi ô một lần. Chưa cần special power-up từ match 4/5.
- Red Zone là vùng tọa độ cố định trong mỗi đợt cảnh báo. Sau khi swap, gravity và cascade của người chơi kết thúc, Rival đến hạn lấy tất cả món còn trong vùng đỏ. Người chơi thắng trước Rival nếu đã đủ Shopping List. Timer, điều kiện kích hoạt và thứ tự các đợt được cấu hình theo level.
- USP: Threat & Rescue. Dùng Match bên dưới để hàng cần thiết rơi khỏi vùng đỏ, hoặc direct match, swap rescue, cascade rescue, sacrifice, double threat. Mỗi vùng đỏ có design intent, lời giải, số lượt cứu tối thiểu, hậu quả rõ, không AI lấy ngẫu nhiên hoặc sửa kết quả bí mật.
- AI mặc định có cảnh báo và hành vi theo lượt, không lấy khi player suy nghĩ; ưu tiên event/script deterministic do GD thiết kế trong MVP.
- Hàng dư = stock còn lại (board + refill hữu hạn nếu có) − nhu cầu còn thiếu. Threat = expected steal − hàng dư. Rescue margin = countdown − số nước cứu tối thiểu. Đây là chỉ số thiết kế, không đảm bảo có lời giải.
- Thiết kế ngược từ lời giải: chọn bài học, đặt hàng cần cứu, threat/countdown, nước cứu, trạng thái match tiếp theo, lựa chọn gây phân tâm hợp lý, fill board, solver và playtest. Không bắt buộc booster để thắng.

## 5 level đầu đã được duyệt về mục đích
1. Swap và match 3, AI hiện diện nhưng chưa lấy hàng. Thỏa mãn.
2. Square 2×2, AI bắt đầu chộp hàng dư; đề xuất board 5×5, 4 loại hàng, mục tiêu sữa và cà chua; sau hai nước hợp lệ cảnh báo sữa trong 2 lượt; vẫn đủ stock và có đường thắng sau khi bị lấy. Bất ngờ, không phạt nặng.
3. Direct Rescue: học lấy hàng trước AI. Cạnh tranh.
4. Gravity Rescue: hàng cần nằm trong vùng đỏ, chưa thể match trực tiếp; match phía dưới cho hàng rơi ra khỏi zone rồi collect. Aha moment.
5. Critical Rescue: có nguy cơ mất hàng thiết yếu, vẫn có lời giải công bằng, người chơi suýt thua rồi thắng nhờ hiểu luật.
5 board prototype đã được kiểm tra logic BFS/replay (xem levels/prototype_levels.json và Sprint 0 spec); chưa human playtest, không phải production-ready. Không sử dụng storyboard cũ làm chứng cứ.
L6–15 đề xuất: luyện gravity, swap rescue, cascade, đánh đổi, critical threat; xen level giải tỏa và tổng hợp. Chỉ chốt sau playtest.

## Art và UI
Đã duyệt hướng polished 3D stylized casual: item to, bo tròn, bóng sạch, không noise, không outline đen cứng; khay gỗ nâu ấm, nền siêu thị tím hồng làm mờ, UI hồng/xanh/vàng bo góc. Hai nhân vật: player mũm mĩm tóc cuốn lô áo hồng tạp dề vàng, rival khăn tím áo tím; biểu cảm hài hước, không chế giễu ngoại hình. Sáu grocery: cà chua đỏ, phô mai vàng, hộp/chai sữa xanh, rau xanh, thịt hồng, khay trứng.
Màn dọc: Shopping List, turn indicator, VS progress và avatar phía trên, board lớn giữa, booster đáy. Board lớn 7x8 là đề xuất, không mặc định khó hơn. Giữ tất cả ô nhìn thấy, không để nhân vật che board. Ảnh gốc đã duyệt ở chat, chưa được nhập vào repo tại thời điểm handoff; không coi mô tả chữ là asset final.

## Game feel: Adaptive Dual Character Feedback
Hai phía đều phản ứng, cường độ tùy sự kiện, không bắt cả hai bật lớn mỗi lượt.
- Idle: avatar nhẹ; match thường: micro reaction 200–350ms; combo 3/AI hụt/giải cứu: dynamic pop-in 450–700ms; combo lớn hoặc tranh sát nút: signature 700–1000ms. Timing đề xuất cần tune.
- Match 3 pop + collect trail; square 2x2 gom bốn món đồng bộ; gravity nhanh, bounce nhẹ. Player match và cascade dùng FX cùng hàng bay vào Shopping List. AI chộp bằng tay áo tím, vật bị chộp thực sự rời board rồi gravity. Khi Player cứu sát nút, Rival hụt và hai nhân vật phản ứng theo kết quả.
- Combo = số wave match trong cùng một lượt; micro feedback cho combo 2, pop-in cả hai cho 3+, Shopping Fever là cảm xúc, chưa phải buff.
- Một major reaction/lượt, cooldown thử 2–3 lượt; gộp event, không chặn input riêng để diễn. Không lặp voice, không camera rung/zoom thường xuyên. Chỉ khóa input khi board chưa ổn định; art, HUD, board cố định trong animation.
- Player vui / rival tiếc khi player có lợi; rival đắc ý / player ngạc nhiên khi AI có lợi. Không quá mức gây stress.

## Chưa chốt / cần quyết định kỹ thuật
Refill hữu hạn theo cột hay không refill; dead-board (lose/shuffle); move limit; AI cascade credit; AI hoàn thành list có kết thúc level không; booster reserve/swap và unlock; inventory visibility; engine/version. Đề xuất prototype dùng dữ liệu deterministic, stock hữu hạn, không timer realtime; mọi giả định ghi rõ trước khi code. Không dùng refill ngẫu nhiên vô hạn. Các booster và shop sau khi core ổn.

## Prototype acceptance
- Tách rule engine và rendering; có level JSON/config, replay và solver dùng cùng luật.
- 5 level thật với đường thắng, nhánh sai, design intent, số nước tối thiểu và chứng minh stock đủ. L2 cần thắng được dù AI lấy hàng dư; L4 có đường Gravity Rescue; L5 threat có thể tránh.
- Unit test match 3/4/5, square, union overlapping, invalid swap, gravity, cascade, countdown, zone fixed, target type, cap, win precedence, stock conservation và dead board.
- Solver và bot Random/Greedy/Objective/Rescue/Lookahead để phân tích. Kiểm tra tất cả level có lời giải không booster; báo số trạng thái tìm kiếm hoặc giới hạn.
- Vertical slice với HUD, 2 nhân vật, red-zone, grab, reaction, win/lose; art placeholder phải ghi rõ. Chưa build được không được báo build pass.
- Tracking: level start/end/quit, valid/invalid move, cascade depth, threat warning/rescue/steal, stock deficit, next move time, input during lock, quit after steal, retry, D1, reach L5/L10. A/B reaction intensity giữ nguyên level và AI. Mục tiêu tham khảo D1 40–45%+, L1 completion 90%+, reach L5 65%+, L10 40%+, CPI so benchmark studio; chưa có data.

## Decision log
- 29/12/2026 — ĐÃ TRIỂN KHAI, CHỜ DUYỆT HÌNH ẢNH. Cân lại gameplay Option 1 theo yêu cầu tăng nhẹ đồng đều. Tăng chiều cao HUD 5% bằng cách thu gọn mặt trước quầy sau khi tính kích thước board. Level, Settings, Shopping List, FLASH SALE, VS và Booster cùng tăng theo không gian khả dụng. Giữ kích thước ô và khoảng cách hai phía board.
  - Đối chiếu hình học 350 tổ hợp màn hình và board, biên dịch hai assembly bằng Unity Roslyn thành công. Chưa kiểm tra Play Mode. Windows chặn thực thi bộ test C#.
- 29/12/2026 — ĐÃ DUYỆT VÀ TRIỂN KHAI bố cục Gameplay Option 1 (bỏ thanh Warning ngang `HUD_04` ở gameplay thường + viền board dày ngang Challenge):
  - Ẩn `rivalCountdownRoot` (`HUD_04`) trong gameplay thường (giữ trong Debug mode và giữ nguyên `BOARD_03_COUNT` đếm ngược trực tiếp trên từng ô vùng đỏ). Level 2 Tutorial chiếu sáng trực tiếp vùng đỏ & số ô thay vì vẽ vòng tròn quanh pill đã ẩn.
  - Thu gọn chiều cao Header (`baseHeader` `0.24 → 0.226`, `desiredHeader` `0.332 → 0.296`) để dải `VS` nằm gọn ngay trên board; mở rộng chiều rộng tối đa của board (`0.94 → 0.968`).
  - Nâng độ dày viền board Campaign `BoardLook.frameThickness` (`0.026 → 0.052`, `InnerWall` `0.23 → 0.16`) và tăng nhẹ tương phản dải viền `PastelPinkTray` để dày đầm ngang Challenge (`BoardTray3D`).
  - **Kiểm chứng:** `Assembly-CSharp` & `Assembly-CSharp-Editor` biên dịch 0 lỗi qua Unity Roslyn; kiểm tra 350 ca layout (`14 màn hình × 25 cỡ board`) 0 overlap. CHƯA KIỂM CHỨNG Play Mode trên thiết bị vật lý.
- 29/12/2026 — ĐÃ DUYỆT VÀ TRIỂN KHAI chuẩn hóa bố cục 4 popup (Win, 2-popup Lose/Revive, Buy Booster, Settings):
  - **Win (`WIN_01`)**: giữ nguyên nhân vật, hào quang, bảng kết quả và nhịp animation; bỏ khung coin treo rời và chữ streak; đưa thẳng `+Coin` vào nút xanh chính (`WIN_03`/`WIN_05`/`WIN_04`), đổi nút x2 AD (`WIN_06`) sang màu hổ phách (`UI_BUTTON_AMBER`) gắn pill xanh dương `AD` + `+2x Coin`.
  - **Lose 2-popup (`REVIVE_01` → `LOSE_01`)**: khi có board đáng bán revive, mở popup 1 `Continue?` (`REVIVE_01`, `SET_01_PANEL` + thẻ kem `UI_MODAL_INNER_CARD`, icon món còn thiếu nổi sạch trên nền kem không đóng khung trắng/không gắn số `xN`, nút xanh `Play On` 150 coin `LOSE_06`, nút đóng `REVIVE_02`). Bấm `X`/Back sang popup 2 `YOU LOSE!` (`LOSE_01`) giữ nguyên nhân vật + bảng kết quả + dấu `RESULT_BADGE_MISS`, **bỏ nút Undo (`LOSE_05`) khỏi màn thua** (Undo chỉ dùng trong ván), chỉ còn 1 hàng nút `Try Again` + `Map`.
  - **Buy Booster (`BUY_01`)**: áp dụng bố cục chuẩn với thẻ kem `UI_MODAL_INNER_CARD`, nhãn `x1` ở góc dưới phải icon, mô tả luôn hiện (`BUY_01_TEXT`), cảnh báo thiếu coin tách riêng (`BUY_01_SHORT`), nút xanh chỉ ghi giá coin (`BUY_02`).
  - **Settings (`SET_01`)**: bọc 3 dòng tùy chọn vào thẻ kem `UI_MODAL_INNER_CARD`, thêm badge tròn cho `Reduced Motion` để thẳng hàng 3 chữ, phân cấp màu nút trong ván: xanh lá `Resume` (`SET_08`) ở trên, 2 cột dưới hổ phách `Restart` (`SET_06`) + xanh dương `Home` (`SET_07`).
  - **Kiểm chứng:** ĐÃ KIỂM CHỨNG biên dịch trên Unity `6000.0.80f1` (`Assembly-CSharp.dll` và `Assembly-CSharp-Editor.dll` 0 lỗi). CHƯA KIỂM CHỨNG tự động `CoinSmoke` / `BoosterSmoke` trong batchmode do Unity Editor đang mở khóa project; chủ dự án chạy trực tiếp từ menu `Supermarket Rush > Run Play Mode Smoke (coins)` và `(boosters)` trong Editor.
- 20/12/2026 — ĐÃ TRIỂN KHAI rà timing SOLD OUT/FLASH SALE: bắt đầu đóng dấu từ từng snapshot gravity đã nén cột, bao gồm lượt Player, cascade và Rival; không đợi toàn bộ chuỗi resolve. Mỗi nhóm ô mới dùng timeline riêng, các nhóm có thể chạy đồng thời và gộp tiếng dập nếu trùng frame. Reduced Motion hiện dấu tĩnh và chỉ phát một tiếng dập cho mỗi lượt resolve. Bỏ tween gravity 280 ms khi không có món di chuyển. Giữ dấu khi SALE rơi và xóa tại lần chạm, giữ timing các hiệu ứng SALE, core và solver.
  - ĐÃ KIỂM CHỨNG Unity 6000.0.80f1 trên `main` e88beac cùng patch: Play Mode Smoke Level 5 và Level 6 pass. Audit replay animation 84 tình huống (78 level catalog Reduced Motion, một ca SALE sớm hai wave Reduced Motion và năm ca normal), 241 lượt resolve, 464 snapshot đã nén cột, 60 wave SALE gồm hai wave nhập 0 món, hai lượt có nhiều wave, Rival lấy theo thời gian và cascade không SALE. Dấu xuất hiện chậm nhất một frame sau checkpoint ổn định đã đo; tối đa hai nhóm chạy đồng thời và một yêu cầu SFX/lượt Reduced Motion. Mô phỏng trước sửa: 2.656 lượt trên 78 level, có ca ô cạn chờ khoảng 1,99 s theo timing cấu hình. FLASH SALE JS 9.564 và Timed Rival JS 236 assertion PASS. Chưa đo trên thiết bị vật lý.
- 20/12/2026 — ĐÃ TRIỂN KHAI tinh chỉnh SOLD OUT × FLASH SALE theo clip Level 5: sau gravity và cascade trước đợt nạp, các ô mới trống bắt đầu ANIM_13 cùng lúc SALE tích đầy và quét banner. Giữ dấu trên ô đích trong lúc hàng mới rơi, xóa riêng từng dấu tại lần chạm đầu tiên. Sau cascade tiếp tục đóng dấu các ô mới trống. Nhịp SALE và quy tắc nguồn hàng giữ nguyên.
  - ĐÃ KIỂM CHỨNG Unity 6000.0.80f1 trên `main` 0236457 và patch: Play Mode Smoke chạy đúng hai nước R03C04 ↔ R03C05, R05C05 ↔ R06C05 của clip Level 5, kiểm tra dấu trong ANIM_17, giữ/xóa đúng trong ANIM_18, cascade và hitbox cuối lượt. Level 4 thắng qua SALE; FLASH SALE JS 9.564 và Timed Rival JS 236 assertion PASS.
- 20/12/2026 — ĐÃ DUYỆT: mọi ô trống sau khi board ổn định đều hiển thị dấu SOLD OUT, kể cả ô còn nguồn FLASH SALE. Khi SALE nạp hàng vào ô đã đóng dấu, renderer xóa dấu theo snapshot có hàng. Nếu ô trống lại sau cascade, đóng dấu lại. Giữ phân loại cạn hàng vĩnh viễn `State.IsSoldOut` để phân tích nguồn hàng, adaptive zone và solver.
  - ĐÃ KIỂM CHỨNG trong Unity 6000.0.80f1, bản QA từ `main` 760ae82 cùng patch: Play Mode Smoke PASS, Level 5 kiểm tra đúng thao tác trong clip, dấu trên ba ô chờ SALE, bỏ dấu khi nạp, đóng lại sau cascade và hitbox theo trạng thái ô. FLASH SALE JS 9.564 assertion và Timed Rival JS 236 assertion PASS.
- 18/12/2026 — ĐÃ DUYỆT: bỏ Continue cho ván đang chơi dở. Khi rời level về Main hoặc mở lại game sau khi thoát ứng dụng, Play bắt đầu level hiện tại từ lượt 0 với board, mục tiêu, Rival và FLASH SALE ban đầu. Tiến độ level đã thắng, Win Streak và Settings vẫn được lưu theo catalog. App tạm vào nền vẫn pause ván đang mở. Save attempt cũ được dọn khi mở catalog.
  - ĐÃ KIỂM CHỨNG trong Unity 6000.0.80f1 trên bản sao QA từ source `main`: Production Level 4 dọn save cũ lúc boot, thoát qua Settings/Map, vào lại từ lượt 0 và thắng qua FLASH SALE; Balanced Level 2 thoát qua Back, chơi lại từ đầu và thắng, Level 3 thua không tăng progression. Cả hai Play Mode smoke test pass.
- 18/12/2026 — ĐÃ DUYỆT: bỏ cả hai bàn tay Player (`HAND_01`, `HAND_03`) khi match, bao gồm cascade sau FLASH SALE. Giữ hiệu ứng match và hàng bay vào Shopping List. `HAND_02` chỉ xuất hiện khi Rival thực sự lấy hàng, countdown vẫn theo Rival Event.
- V1: concept Supermarket Showdown, Shopping List Battle + Supermarket Rush, tap collect/group, Cart Clash dự phòng.
- V2: bỏ tap group/drag connect làm core; chọn swap match + square, gravity, cascade và Red Zone.
- V3: chọn art gameplay đã duyệt, Dynamic Character option C, feedback hai phía; threat/rescue có chủ đích; AI bắt đầu lấy ở L2, L3 direct, L4 gravity, L5 critical. Chưa khóa parameter và chưa xác minh 5 board.
- 09/12/2026: chuyển giao repo GitHub. Tài liệu này là bản tổng hợp ngữ cảnh chat, chưa thay thế file Word GDD đầy đủ hoặc art gốc. Không có code game tại thời điểm viết.

## Next task
Đọc AGENTS.md và tài liệu này; kiểm tra repo, chọn hoặc xác nhận engine; lập spec state machine và các quy tắc chưa chốt dưới dạng giả định; làm logic và solver, 5 level kiểm chứng, sau đó vertical slice. Commit nhỏ, test trước push, không force push. Báo chính xác phần hoàn thành và blocker.

## Mobile-first update
Chủ dự án xác nhận game mobile, Android/iOS portrait; Unity/C# là hướng sản xuất, HTML chỉ để kiểm chứng. Bắt buộc responsive phone/tablet, Safe Area, board fit vuông, UI/touch thích ứng, avatar-only khi không đủ reaction room. Xem MOBILE_RESPONSIVE_SPEC.md. Đã đưa C# layout scaffold lên Git và kiểm tra 200 trường hợp bằng JS reference. Đã thêm Unity starter tối thiểu (pin tạm 6000.0.80f1), C# RuleEngine/Solver, 5 fixture tương thích JsonUtility, MobilePrototype, scene builder và editor test menu. Chưa compile/import bằng Unity, chưa scene/device QA, chưa build APK. Giữ luật prototype và art direction. Xem unity/README.md.

## Development handoff — Unity starter
Nguồn code và data đã commit. Next gate: mở Unity Hub, chạy Core and Layout Checks (1851 BFS states, min 1/5/1/3/7, 200 layout cases là kỳ vọng đối chiếu), tạo scene và playtest 5 level trên phone/tablet. Sau khi pass mới hoàn thiện Level Editor, asset/animation theo ảnh đã duyệt. Không coi C# code chưa compile là gameplay đã chạy.

## Level 2 rebalance (user approved)
New authoritative fixture in levels/prototype_levels.json; replaces previous L2 parameters only. Board 5x5, goal 3 tomato + 4 milk; AI warning after valid turn 1, countdown 1, takes at most one milk at turn 2. Winning replay starts with square tomato, AI takes a milk after cascade, remaining stock sufficient, win on turn 3. 6/8 winning first moves (old 1/7); some winning routes avoid theft. Other four boards unchanged. BFS 80 states, 16 winning terminal states, min 3 moves. Random bot 36.33%, Greedy/Objective/Lookahead 100%, Rescue 66.67%; not human win rates.

## Level 5 balance update
Authoritative fixture: levels/prototype_levels.json. Changed three non-milk cells only (board 6x6), kept 6 milk demand and exact stock, 2x3 red zone and countdown 2. No first move collects milk or removes all milk from zone. Two moves necessary for rescue (margin 0). Sample replay wins on turn 5 after AI misses on turn 2. Winning openings 3/13 -> 9/13, winning terminal states 36 -> 105, BFS states 1530 -> 3068. Bot Random 2.92%, Greedy 5.67%, Objective 21.67%, Rescue 35%, Lookahead 100%; not human rates. L1–4 unchanged. L3 is acceptable as teaching fixture; L4 candidate search did not find a sufficiently improved board preserving its constraints; retain and review after playtest. L5 still needs human usability test and post-rescue dead-board review. Next: progression 6–15 drafts, not release levels.

## 15-level prototype progression
L1–5 unchanged; L6–15 added to canonical JSON and synced Unity Resources. 15 sample replay wins; 10,147 BFS states; 75 exact bot policies. Read PROGRESSION_15.md for current rhythm, metrics, limitations. L8/L15 deliberately mirrored variants; L4/L8 and L12/L13 still need playtest. Prototype only; no new mechanics or release acceptance. Next Game Feel/analytics/visual integration.

## Game Feel V1 / visual slot contract
Presentation planner, configurable timings, item swap/gravity motion mapping, removal tween, optional hand overlays, paired grouped reactions, cooldown and reduced motion are in source. The 15 level fixtures and gameplay logic are unchanged. Read VISUAL_ASSET_ANIMATION_MAP.md for stable IDs and exact locations. Asset folder Resources/Visuals; original production art not yet imported. Fly-to-goal, final hand clips, audio, real character animation and Unity device QA remain open. Standalone C# planner checks passed CI #55; Unity runtime integration not compiled here.

## Analytics V1
Opt-in local JSONL playtest events, no network or SDK. See ANALYTICS_TRACKING.md for schema, metrics and limitations. Runtime hooks and pure tracker tests are included; no change to board data or visual IDs. Actual Unity/device logging remains to be checked.

## Game Feel V2
Goal-specific item flights, optional hand approach/retreat, audio slot routing and optional mobile vibration source integrated. See FEEDBACK_V2.md. No level data changes. Standalone tests extended; Unity/device QA and actual production assets pending.

## Mobile flow V1
Home, sequential local progress, Settings, Win/Lose flow and separate debug mode source added. See MOBILE_FLOW.md and CODEX_HANDOFF.md. No gameplay or level changes. Unity runtime validation remains pending.

## Decision Log — kiểm tra Unity và hoàn thiện scene
- 09/12/2026 — ĐÃ TRIỂN KHAI: bổ sung module Audio và AudioListener cho scene UI khi chưa có listener. Scene MobilePrototype được lưu cùng GUID và đăng ký trong danh sách scene chung của Build Profiles. Menu tạo scene cũng đăng ký được scene đã có.
- 09/12/2026 — ĐÃ TRIỂN KHAI: swipe dùng tọa độ local và ngưỡng theo kích thước ô. Gesture đang giữ bị hủy khi rời board, có thêm ngón tay hoặc layout đổi. Tình huống kiểm thử và các gate còn mở được ghi trong CODEX_HANDOFF.md.
- 09/12/2026 — ĐÃ TRIỂN KHAI: trên board ổn định, kiểm tra swap ở hai ô thay đổi. Solver tìm nước thắng và solver báo cáo dùng chung luật, với BFS đầy đủ cho báo cáo Level Editor. Hint xác minh replay hoặc tìm đường thắng đầu tiên và chia phần tìm kiếm qua nhiều frame trong Unity. Giữ luật, thứ tự duyệt nước đi, 15 fixture và các ID.
- 09/12/2026 — ĐÃ TRIỂN KHAI: nút Settings trong gameplay normal nằm ở header theo Mobile Responsive Spec. Bản placeholder đặt nút bên phải, cạnh vùng tiêu đề và Shopping List.
- 09/12/2026 — ĐÃ TRIỂN KHAI: bố cục gameplay Unity bám ảnh ở chương 15 của GDD V3. Logo, Mục tiêu, Lượt và Settings có vị trí riêng. Dải VS nằm trên board, footer giữ ba ô booster placeholder. Home/Restart trong gameplay normal nằm trong Settings. Hai thanh VS chỉ hiển thị dữ liệu của lượt chơi. Lượt là số swap hợp lệ đã chơi.
- 10/12/2026 — ĐÃ DUYỆT VÀ TRIỂN KHAI: SOLD OUT đánh dấu ô trống vĩnh viễn trên board đã ổn định, sau cả cascade của người chơi và lượt rival. Bản Unity hiện dùng gravity theo cột, không refill và chỉ swap hai ô có hàng, nên ô trống trong trạng thái ổn định luôn là ô SOLD OUT. Dấu mực suy ra từ board, còn game lưu chuỗi swap hợp lệ để khôi phục lượt chơi và dấu sau khi mở lại. Xem Visual Asset & Animation Map và Mobile Flow.

## Decision Log — Time-Based Rival (nhánh feature/time-based-rival)
- 10/12/2026 — ĐÃ DUYỆT (chủ dự án): thêm Time-Based Rival với 3 chế độ Turn-Based, Time-Based, Triggered Time-Based. Turn-Based là mặc định; 15 level và dữ liệu gốc giữ nguyên.
- 10/12/2026 — ĐÃ TRIỂN KHAI: luật Hybrid. `countdown` là sàn nước bảo đảm tính từ lúc kích hoạt. Timer chỉ đếm thời gian hoạt động, có 1,5 s công bố. Nước nhận trước 0 s là kịp giờ và resolve hết trước khi AI lấy. Mặc định hết giờ là `nextMove`; `immediate` chỉ dành cho Tension/Climax. Người chậm hơn đồng hồ nhận đúng ván theo lượt.
- 10/12/2026 — ĐÃ TRIỂN KHAI: TimeAnalysis (DP chính xác, 5 profile giả thuyết) và TimedRivalDesigner. Designer so với chính level chạy theo lượt và chỉ đề xuất timer khi tăng khoảnh khắc "vừa kịp" mà không bất công. Ngưỡng gate là ĐỀ XUẤT, chưa kiểm chứng bằng người chơi.
- 10/12/2026 — ĐỀ XUẤT: pack thử nghiệm 101–104 chèn theo progression `1–7, 101, 8, 9, 102, 10, 11, 103, 12, 13, 104, 14, 15`, bật bằng toggle Include Time Rival Pack (mặc định tắt). Chi tiết và rủi ro: TIME_BASED_RIVAL.md.
- 10/12/2026 — ĐÃ KIỂM CHỨNG (bot, không phải người): timer không giúp level cứu sát nút (L4, L5, L8, L15). F=1 bất công. Intro cần hàng dư. Triggered không ghép vào level cũ được. CHƯA KIỂM CHỨNG: Unity Editor runtime (license batchmode chặn), JS mirror (không có Node), cảm nhận người chơi.
- 10/12/2026 — ĐÃ DUYỆT (review commit 0be4cbb): tách 4 họ timing: Turn-Based, Hybrid (bảo đảm số lượt), True (AI lấy ngay khi hết giờ trên board ổn định, floor có thể bằng 0), Triggered (kích hoạt theo tình huống, dùng Hybrid hoặc True). Tự do về thời điểm, tần suất, thời lượng; không bắt buộc giữ 4 level timed hay vị trí cũ.
- 10/12/2026 — CHƯA CHỐT (cần chủ dự án xác nhận): True timing cố ý đi ngược luật "AI không lấy khi người chơi đang suy nghĩ" ở AGENTS.md. Chỉ dùng trong pack thử nghiệm (tắt mặc định), và chỉ trên board có hàng dư, vùng đỏ ≤ 4 ô, còn đường phục hồi (PTR Casual ≥ 35%).
- 10/12/2026 — ĐÃ TRIỂN KHAI: bot giới hạn nhận thức (nhìn trước, thấy gravity/cascade, chú ý vùng đỏ, softmax) thay cho tối ưu + nhiễu; Expert vẫn tối ưu. Tách cứu thành LastSecond (timer còn chạy, có điểm), Overtime (sau khi hết giờ, chỉ báo cáo) và LastTurn (chỉ bản theo lượt); thêm Activated, WinIfSaved, TimeoutCost. Gate Designer theo họ timing (TIME_BASED_RIVAL.md §3). Tham số bot và ngưỡng là ĐỀ XUẤT.
- 10/12/2026 — ĐÃ TRIỂN KHAI: generator RD sandbox được port vào `Core/Generation` (seed, ngân sách theo số lần thử, tái lập byte-identical), thêm intent FlashSale (vùng đỏ ở đáy, đơn thứ hai kích hoạt giữa màn), CLI `generate`, panel Generate from Design Intent trong Level Editor.
- 10/12/2026 — ĐỀ XUẤT: pack mới 105, 102, 106, 107, 108, 109; progression `1–6, 105, 7, 8, 102, 9, 10, 106, 11, 12, 107, 13, 108, 14, 109, 15`. Rút 103 (tồn kho vừa khít → PTR 0% do cấu trúc; thêm hàng làm hỏng puzzle → giữ cho Turn-Based), 101 (trượt gate mới, thay bằng 105), 104 (pass nhưng trùng ý đồ với 108, giữ dự phòng). ĐÃ KIỂM CHỨNG: 2911 assertion Mono, 15 level gốc không đổi byte. CHƯA KIỂM CHỨNG: JS phase 2 (CI), Unity Editor runtime, cảm nhận người chơi.
- 10/12/2026 — ĐÃ TRIỂN KHAI (FINAL APPROVAL, integration): gộp main `4bec684` (SOLD OUT) vào nhánh bằng merge commit, kết hợp logic từng file. SOLD OUT, stamp, asset, SFX, AttemptReplay và mọi Visual ID của main được giữ. Pulse hết giờ đổi từ ANIM_13 sang ANIM_14, vì main đã gán ANIM_13 cho SOLD OUT. AttemptReplay lưu thêm cờ hết giờ, grab lúc đứng yên và thời gian đã chạy; attempt và progress của pack dùng vị trí catalog, key riêng `.timepack`. Undo và Resume khôi phục đúng đồng hồ. Có test Time-Based × SOLD OUT (C# mục 19–21, JS). Chi tiết: TIME_BASED_RIVAL.md §10.
- 10/12/2026 — ĐÃ TRIỂN KHAI: `PlaythroughAnalysis` (chất lượng toàn màn: forgiveness theo lượt, Hidden Trap, Recovery, Greedy win; CLI `quality`) và CLI `bench` (benchmark generator). Generator loại trùng theo hoán vị màu và gương ngang. Gate mới ĐỀ XUẤT: Hybrid phải còn đường phục hồi sau khi hết giờ (Casual PTR ≥ 25%). Generator đặt hàng dư cho Hybrid Tension/Climax, trừ Critical và FlashSale.
- 10/12/2026 — ĐỀ XUẤT: rút 109 Flash Frenzy khỏi pack (2 Hidden Trap trên đường giải khi chậm, recovery cuối màn 5–20%, trùng ý đồ Flash Sale với 107). Progression 20 level `1–6, 105, 7, 8, 102, 9, 10, 106, 11, 12, 107, 13, 108, 14, 15`; hai level cuối theo lượt. Giữ 102 và 107 sau review toàn màn. Lưu ý cho GD: Greedy thắng 100% ở 105–108, nên ngoài 102, độ khó timed đến từ đồng hồ, không từ "Aha" chiến lược; cần playtest. 15 level gốc không đổi byte.
- 10/12/2026 — CHƯA KIỂM CHỨNG / BLOCKER: Unity Editor import + Play Mode smoke test chưa chạy được (batchmode exit 198, không có license). Vì vậy nhánh **chưa merge vào main**, theo điều kiện nghiệm thu bắt buộc. Đã kiểm chứng: Mono 3012 assertion, biên dịch Runtime và Editor với DLL Unity 6000.0.80f1.
- 11/12/2026 — ĐÃ KIỂM CHỨNG (chủ dự án): Unity Editor import + Play Mode smoke test pass. Blocker ở mục trên được gỡ; nhánh `feature/time-based-rival` merge vào main (không force push). Turn-Based vẫn là mặc định, pack Time Rival tắt mặc định. Bổ sung `.meta` cho các script và JSON mới (GUID sinh ngoài Unity, không script nào là component nên không có tham chiếu GUID). CHƯA KIỂM CHỨNG: cảm nhận người chơi và độ dài timer thật (cần playtest).

## Decision Log — Multi-Rival Event (nhánh feature/multi-rival-events)
- 11/12/2026 — ĐÃ DUYỆT (chủ dự án, review `f9ba682`): một level có thể có nhiều Rival Event. Mỗi event độc lập về Trigger Mode, điều kiện kích hoạt, countdown lượt, countdown giây, sức chứa, loại hàng, vùng đỏ và khoảng nghỉ. Được trộn Turn-Based, Hybrid, True và Triggered trong một level. Ưu tiên event tuần tự, tránh nhiều timer chồng nhau. Không tạo giới hạn cứng không cần thiết. Level đầu game giữ đơn giản.
- 11/12/2026 — ĐÃ TRIỂN KHAI (ĐỀ XUẤT về luật): thêm hai trường `after` (event phải xong trước) và `rest` (số nước nghỉ sau khi event đó xong). Event không nối chuỗi giữ hành vi cũ; level một event có state và key y hệt trước, nên 15 level gốc và 5 level pack cũ không đổi. Rule engine không giới hạn số event; công cụ chỉ cảnh báo khi timer hoặc threat chồng nhau. Chi tiết: TIME_BASED_RIVAL.md §11.
- 11/12/2026 — ĐÃ TRIỂN KHAI: Generator nhiều event (`RivalChainGenerator`; `Events` = N hoặc 0 = tự quyết theo intent), `RivalSequenceAnalysis` + CLI `sequence`, Designer chấm từng event với bản tham chiếu theo lượt của chính nó, Difficulty Control gắn cờ chuỗi, Level Editor nhiều event, benchmark 7 cấu hình nhiều event. Gate chuỗi và sàn bot (Average/Casual theo intent) là ĐỀ XUẤT.
- 11/12/2026 — ĐỀ XUẤT: thêm 4 level mẫu nhiều event vào pack: 110 Second Wave (2 × Turn), 111 Aftershock (Turn + True), 112 Let It Go (Turn + Hybrid), 113 Closing Time (3 × Turn, Climax). Progression 24 level `1–6, 105, 7, 8, 102, 9, 10, 106, 11, 110, 12, 107, 13, 112, 14, 108, 113, 111, 15`. Không có level nhiều event trong 14 level đầu, không có hai level timed liền nhau.
- 11/12/2026 — ĐÃ KIỂM CHỨNG / CHƯA KIỂM CHỨNG: đã kiểm chứng UnitChecks Mono 3104 assertion (section 23–28 mới), pack dựng lại, generator tái lập, biên dịch Runtime + Editor với DLL Unity. CHƯA KIỂM CHỨNG: Unity Editor import + Play Mode với level nhiều event (agent không chạy được Unity: license, exit 198). Theo điều kiện nghiệm thu, nhánh chỉ merge main sau khi chủ dự án chạy smoke test TIME_BASED_RIVAL.md §11.7.
- 11/12/2026 — ĐÃ KIỂM CHỨNG (chủ dự án): Unity Editor import + Play Mode smoke test TIME_BASED_RIVAL.md §11.7 cho level nhiều event pass. Nhánh `feature/multi-rival-events` merge vào main (fast-forward, không force push). Turn-Based vẫn là mặc định, pack Time Rival tắt mặc định.

## Decision Log — Tích hợp art theo demo

- 11/12/2026 — ĐÃ TRIỂN KHAI TRONG SOURCE. Ghép asset từ các gói đã cung cấp vào Gameplay, Home, Settings, Win/Lose. Dùng composite 2.5D từ sheet biểu cảm cho CHAR_01/02. Cả lượt người chơi và grab khi đứng yên dùng ReactionPlan hiện có. Reduced Motion giữ biểu cảm tĩnh trong ván. Các overlay có chuyển động tiếp tục tuân theo tùy chọn Reduced Motion.
- 11/12/2026 — GIỮ QUYẾT ĐỊNH ĐÃ DUYỆT. HUD_10 đếm lượt hợp lệ đã chơi. Hai thanh VS giữ tỷ lệ và hướng hiện tại. Ba booster chỉ có hình ở trạng thái inactive. Dữ liệu level, progression, save, cấu hình pack và SOLD OUT giữ nguyên. Xem [manifest và giới hạn asset](ART_ASSET_MANIFEST.md).
- 11/12/2026 — ĐÃ KIỂM CHỨNG trên Unity Personal 6000.0.80f1 sau khi cập nhật main đến `c184fd2`. Editor biên dịch, Core and Layout Checks và Expanded Unit Checks pass (3.104 assertions, gồm 464 timed rival). Play Mode pass cho Level 1, 2, 4, board 8×8, bốn họ Rival, pause/resume, Continue với timer, SOLD OUT, biểu cảm 2.5D, Win/Lose/Retry và Settings/Reduced Motion. Đã chụp Game View ở 320×568, 390×844, 412×915 và 768×1024. Kiểm tra trên thiết bị thật còn pending.

## Decision Log — Loading và Level Map chính thức

- 11/12/2026 — ĐÃ DUYỆT. Luồng chính là **Loading → Level Map → Gameplay → Win/Lose**. Level Map thay Home có nút Play. Loading dùng các bước khởi tạo thật. Map cuộn dọc, tạo đường và node từ catalog đang active và phản ánh ProgressFlow.
- 11/12/2026 — ĐÃ TRIỂN KHAI. Node Completed có dấu tích và replay, Current được highlight, Locked không bắt đầu màn. Hộp xác nhận hiện khi chọn level khác với attempt đã lưu. Giữ nguyên các key save, thứ tự catalog và toàn bộ trạng thái có thể replay. Animation dùng unlock gần nhất trong phiên, dừng khi kéo map và bỏ chuyển động với Reduced Motion. [Luồng mobile](MOBILE_FLOW.md)
- 12/12/2026 — ĐÃ KIỂM CHỨNG bằng Unity Personal 6000.0.80f1. Core and Layout Checks và Expanded Unit Checks pass, tổng 3.112 assertions, gồm 464 timed rival. Play Mode kiểm tra mở khóa, replay, cuộn, Back từ Settings, xác nhận khi đổi level, khôi phục ván có SOLD OUT và timer, level cuối, debug và Reduced Motion. Đã chụp Game View ở 320×568, 390×844, 412×915 và 768×1024. Device Simulator Punch Hole Left xác nhận nền map phủ toàn màn hình, còn header và Settings nằm trong Safe Area. Chưa kiểm tra thiết bị thật.
- 12/12/2026 — ĐÃ TRIỂN KHAI. Theo phản hồi Loading biến mất quá nhanh, hiển thị thanh và số phần trăm từ 0% đến 100% khi mở app hoặc vào level từ map, gồm Continue ván đã lưu. 100% chỉ hiện sau khi màn kế tiếp đã dựng xong và Rival Timer đợi hết Loading. [Luồng mobile](MOBILE_FLOW.md)
- 12/12/2026 — ĐÃ TRIỂN KHAI theo phản hồi chủ dự án. Level đã thắng mới dùng node vàng. Level đang mở và level khóa có màu xám. Map chỉ hiện các level đã thắng, level đang mở và tối đa một level khóa kế tiếp trong catalog. [Luồng mobile](MOBILE_FLOW.md)
- 12/12/2026 — ĐÃ TRIỂN KHAI theo phản hồi chủ dự án. Cửa hàng dùng mặt tiền nguyên vẹn và có vùng riêng phía trên đường. Khi map mới mở có ít level, đường và đạo cụ giãn theo chiều cao màn hình. [Quy tắc responsive](MOBILE_RESPONSIVE_SPEC.md)
- 12/12/2026 — ĐÃ TRIỂN KHAI theo phản hồi chủ dự án. Map mở đầu hiện đủ Level 1–6 cùng cửa hàng. Từ đó map hiện tối đa năm level khóa sau level đang mở và giữ các level đã thắng trong đường cuộn. [Luồng mobile](MOBILE_FLOW.md)

## Decision Log — Board Visual Rework và SOLD OUT V2

- 12/12/2026 — ĐÃ DUYỆT về thiết kế. Board dùng phối cảnh đối xứng, cạnh trên bằng 93% cạnh dưới mặc định. Dùng khay và ô gỗ theo ảnh board 6×6 duyệt, Red Zone liền vùng theo Gameplay Showcase, dấu tròn SOLD OUT hai sao và băng chữ chéo.
- 12/12/2026 — ĐÃ TRIỂN KHAI trên nhánh `codex/board-visual-rework`. Logical grid vẫn vuông. Phép chiếu dùng chung cho render, vị trí animation và hit test ngược. Red Zone hợp nhất theo cạnh, giữ phạm vi do engine trả về. SOLD OUT V2 dùng mặt BOARD_02, thêm imprint và tia impact, giữ trigger, lưu lượt và 450 ms animation. Chờ Owner duyệt hình trước khi merge. [ID và binding](VISUAL_ASSET_ANIMATION_MAP.md)
- 12/12/2026 — ĐÃ KIỂM CHỨNG bằng Unity Play Mode 6000.0.80f1. Bắt lại Level 2 ở 390×844 để so ảnh trước/sau. uGUI replay qua swap, cascade, rival lấy hàng, hoàn thành, Undo, restore và Restart. Ca timed idle của test cũ đã chạy qua runtime đến bốn dấu, kể cả Reduced Motion. Expanded Unit Checks pass 4.338 assertions trên cả pack timed. Chưa đo trên thiết bị Android/iOS.
- 12/12/2026 — ĐÃ TRIỂN KHAI theo feedback màu của Owner. BOARD_02 dùng shader gỗ để làm dịu vân và đặt màu riêng cho vùng tối, mặt gỗ và highlight. Palette đồng bộ với mesh BOARD_01/04. Bóng tiếp xúc dùng nâu ấm ở mức 0,32. Red Zone dùng opacity 0,31 để hàng trong vùng vẫn dễ đọc.
- 12/12/2026 — ĐỀ XUẤT chọn A Warm Caramel. B Honey Wood sáng và vàng hơn, C Peach Caramel thiên cam hồng. Cả ba có thể chọn trong Inspector tại Board Look → Wood Palette. Chờ Owner duyệt màu trước khi merge.
- 12/12/2026 — ĐÃ KIỂM CHỨNG trong Unity 6000.0.80f1. Chụp A/B/C trên cùng Level 2 ở 390×844 cho các trạng thái ban đầu, Red Zone và SOLD OUT. Bàn QA 6×6 đối chiếu đủ sáu loại hàng. Play Mode pass raycast, tap/swipe, replay, Undo và Restart, kiểm thêm 320×568 và 768×1024. Expanded Unit Checks pass 4.338 assertions và 10.147 trạng thái BFS.

## Decision Log — FLASH SALE, Adaptive Red Zone, Level Experience Generator V2 (nhánh feature/flash-sale)
- 12/12/2026 — ĐỀ XUẤT, chờ chủ dự án review. Thêm FLASH SALE: các đợt nạp hàng hữu hạn, deterministic, kích hoạt theo số nước hợp lệ. Hàng chỉ rơi vào ô trống còn nạp được, sau đó cascade. Phần thừa `carry` (mặc định) hoặc `discard`. Level không có sale chạy y hệt main. Chi tiết: [FLASH_SALE.md](FLASH_SALE.md).
- 12/12/2026 — ĐÃ TRIỂN KHAI (ĐỀ XUẤT về luật). Thứ tự trong một nước:
  - Người chơi, rồi kiểm tra thắng.
  - Rival tới hạn, rồi SALE tới hạn.
  - Kích hoạt event và resolve zone; SALE đến sớm nếu board kẹt.
  - Cuối cùng kiểm tra thua, có tính nguồn hàng tương lai. Kiểm tra thua chạy sau SALE (lệch đề xuất 1–11) để không kết luận thua khi hàng sắp tới.
- 12/12/2026 — ĐÃ TRIỂN KHAI. SOLD OUT có tính nguồn hàng: `Limit[col] = min(rows, kho cột + carry + các đợt còn lại)`. Limit chỉ giảm, nên ô đã đóng dấu không bao giờ nhận hàng. Ô trống còn nạp được hiển thị khác ô SOLD OUT.
- 12/12/2026 — ĐỀ XUẤT. Adaptive Red Zone gồm Fixed (mặc định), Shrink, Replenish và Relocate.
  - Vùng chỉ resolve lúc công bố và cố định suốt countdown. Nó không lớn hơn vùng gốc, không chứa ô SOLD OUT lúc công bố và không nhìn loại hàng.
  - ZoneDesigner giữ Fixed nếu không chứng minh được lợi ích. Kết quả: L110 nên dùng Replenish (đe dọa trượt chắc chắn 78% → 44%); L111 và L113 giữ Fixed.
- 12/12/2026 — ĐỀ XUẤT. ID mới HUD_18 (tracker), ANIM_17 (quét), ANIM_18 (rơi), SFX_11 (giữ chỗ). Không đổi ID cũ.
- 12/12/2026 — ĐÃ TRIỂN KHAI. Phần authoring gồm SaleAnalysis, SaleDesigner (6 intent SALE), ZoneDesigner và ProgressionDirector; CLI có `sale`, `salereport`, `salecompare`, `zone`, `salepack`, `profile`, `progression`. Level Editor chỉnh được SALE và zone mode, phân tích SALE so với bản không SALE và gợi ý slot.
- 12/12/2026 — ĐỀ XUẤT. Pack thử nghiệm `levels/flash_sale_levels.json` có id 301–310: 1 baseline không SALE, 8 level SALE và 1 Adaptive Zone. Pack không ghi đè catalog chính. Đề xuất progression 20 level: `1,2,3,4,5,302,6,7,306,105,8,304,305,10,307,102,310,11,308,15`; L6 là Intro SALE.
- 12/12/2026 — ĐÃ KIỂM CHỨNG local:
  - Mono UnitChecks 10.757 assertions, trong đó 3.112 cũ không đổi và 7.645 FlashSale.
  - JS flash-sale 7.152, với parity đồ thị C#/JS cho cả 10 level.
  - timed-rival 236, bot-reference 75, layout 200.
  - Script game và Editor biên dịch được với DLL Unity 6 qua Roslyn của Mono.
  - CHƯA kiểm chứng: Unity Editor import, Play Mode và dotnet local.
- CHƯA CHỐT:
  - Đổi tên L107 "Flash Sale" (trùng tên mechanic mới).
  - Luật SALE sớm khi kẹt.
  - Overflow mặc định.
  - Ngưỡng gate và beat plan, hiện là bot proxy.
  - Vị trí HUD_18.
  - Có đưa Adaptive Zone vào MVP hay không.
- 12/12/2026 (sau review) — ĐÃ TRIỂN KHAI, sửa lỗi Adaptive Zone (C# và JS):
  - Relocate không còn tạo vùng lớn hơn vùng gốc: altZone bị cắt theo số ô gốc, và Validate từ chối altZone lớn hơn vùng gốc.
  - Khi không dời được, vùng giữ các ô chưa SOLD OUT chứ không giữ nguyên vùng gốc.
  - Replenish ưu tiên ô đang có hàng hơn ô trống còn nạp được.
  - Đã có test hồi quy, gồm ca vùng 1 ô với altZone 3 ô.
- 12/12/2026 (sau review) — ĐỀ XUẤT, SALE sớm khi kẹt thành tùy chọn từng level `saleRescue: "early"`, mặc định tắt (kẹt thì thua).
  - Lý do đo được: ở L306, cố tình kẹt cho đường thắng ngắn hơn (khai thác); bẫy SALE sớm làm Lookahead thua L305/L307; countdown sai khi đợt đến sớm.
  - Generator mới chặn kẹt trước SALE (≤ 2% nước) và loại level chỉ thắng được nhờ kẹt.
  - Khi bật, tracker báo trước `SOONER IF STUCK`.
- 12/12/2026 (sau review) — ĐỀ XUẤT, pack 301–314:
  - Bỏ 305 (bẫy SALE sớm), 306 và 310 (thắng được trước khi AI ra tay).
  - Thêm 311 Adaptive Zone Intro, 312 Relief SALE (intent mới ReliefSale), 313 Comeback v2 và 314 Competitive v2. 314 dùng thiết kế "đua lấy hàng mới": rival công bố một nước trước đợt nạp trên đúng cột đó; 80% món AI muốn từ SALE rơi vào vùng đỏ.
  - Nguồn v2 tái lập byte-identical bằng regen.sh; nguồn v1 giữ nguyên file.
- 12/12/2026 (sau review) — ĐỀ XUẤT, Progression Director so sánh 4 beat plan (SALE ở slot 4, 5, 6, 8) × giới hạn số SALE × khoảng cách, có điểm SaleFreshness và sổ trả lời GD.
  - Chọn `1,2,3,302,4,5,6,7,312,105,8,304,102,10,313,12,110,14,112,15`: 4 level SALE, SALE đầu ở slot 4, không có SALE kề nhau; điểm 0,832.
  - Slot 6 (sau Critical Rescue) đạt 0,807 và vẫn hợp lệ. CHƯA CHỐT, cần playtest.
- 12/12/2026 (sau review) — ĐÃ KIỂM CHỨNG local: Mono UnitChecks 10.884 (FlashSale 7.772, 11 level), JS flash-sale 7.383, timed-rival 236, bot-reference 75, layout 200, fixture sync không đổi, biên dịch scratch Game + Editor với DLL Unity 6. CHƯA kiểm chứng: Unity Editor, Play Mode, dotnet local.
- 12/12/2026 (review #2) — ĐỀ XUẤT, sửa đường độ khó và retention. Director có thêm luật cứng: trong slot 1–10 không có hai level ≥ 0,85 liền nhau; không dạy mechanic mới ở level > 0,6. Bảng retention in riêng, không cộng vào điểm.
  - Thứ tự chọn: `1,2,3,302,4,312,5,6,7,105,8,304,102,10,313,12,315,14,112,15` (0,832). L312 Relief SALE chen giữa L4 và L5; L315 thay L110 (0,99) để giới thiệu Multi-Rival.
  - SALE slot 4 (0,832) và slot 5 (0,819) có cùng chỉ số retention. Slot 6/8 không còn thứ tự hợp lệ vì giữa L4 và L5 chỉ có level nghỉ là level SALE. CHƯA CHỐT, cần playtest.
  - Đỉnh còn lại: slot 5, 7, 11 (level gốc L4, L5, L8, không sửa) và slot 19 (L112, +0,85). Đều có level dễ ngay sau.
- 12/12/2026 (review #2) — ĐỀ XUẤT, 3 level mới trong pack (301–317, 14 level):
  - 315 "Two Shoppers" (Multi-Rival Intro, proxy 0,32): hai mối nối tiếp, mỗi lúc một vùng đỏ.
  - 316 "Shelf Swap" (Adaptive Zone Teach, proxy 0,25): chu kỳ 1 vùng hết hàng, chu kỳ 2 cùng kệ quay lại ở Replenish và được bù, có cảnh báo. Không vào MVP 20; thứ tự dạy đề xuất 311 → 316 → 309.
  - 317 "Two Waves" (SALE hai đợt ở nước 2 và 4, cần cả hai; nguồn đóng băng chỉnh tay). Không vào MVP 20.
  - Công cụ mới `zoneteach`, `chainintro`. Chi tiết ở docs/FLASH_SALE.md mục 6.
- 12/12/2026 (review #2) — ĐÃ KIỂM CHỨNG local: Mono UnitChecks 13.547 (FlashSale 10.435, 14 level, 168 lượt), JS flash-sale 9.971, timed-rival 236, bot-reference 75, layout 200, fixture sync không đổi, Roslyn compile Game + Editor.
- 12/12/2026 (review #2) — TÍCH HỢP với `codex/board-visual-rework` (49e0cec) trên nhánh local `integration/flash-sale-board-visual`, không sửa nhánh Codex. Giữ cả hai phía ở FeelPlanner (ID), MobilePrototype.Render và Decision Log. Thêm: vùng đỏ chiếu phối cảnh vẽ `RuleEngine.Zone`; ANIM_18 rơi theo phép chiếu. Mono 14.781, JS và Roslyn compile PASS trên nhánh tích hợp.
- 12/12/2026 (review #2) — BLOCKER: Unity batchmode thoát mã 198 "No valid Unity Editor license found". CHƯA kiểm chứng Unity Editor import, Expanded Checks trong Editor, Play Mode, Save/Load, Undo/Retry/Continue, timer pause, Reduced Motion, HUD nhiều màn hình, pack bật/tắt. Vì vậy **không merge main**.
- 13/12/2026 — ĐÃ DUYỆT bởi chủ dự án: Core Logic, FLASH SALE, Adaptive Zone và Level Generator V2 ở trạng thái hiện tại. Không nghiên cứu hay phát triển thêm trong vòng này. Các mục CHƯA CHỐT về thiết kế và playtest ở docs/FLASH_SALE.md mục 8 vẫn mở.
- 13/12/2026 — BÀN GIAO nghiệm thu Unity của nhánh `integration/flash-sale-board-visual` (a939cda) cho Codex hoặc owner. Blocker duy nhất là Unity license trên máy agent soạn code. Merge main chỉ sau khi Unity compile và Play Mode smoke test PASS thật. Quy trình ở docs/CODEX_HANDOFF.md, mục "Nghiệm thu Unity".
- 13/12/2026 — ĐÃ KIỂM CHỨNG và MERGE MAIN bản tích hợp Flash Sale cùng sửa SOLD OUT. Unity 6000.0.80f1 pass 14.783 assertion và các ca Play Mode trong FLASH_SALE.md mục 7. Level 303 xác nhận tay Rival và SOLD OUT cùng khung hình, dấu giữ nguyên khi hàng SALE rơi tiếp trong lượt đó. Mặc định chơi 15 level gốc, hai pack thử nghiệm bật riêng.

## Decision Log — Đồng bộ màn hình và mép sprite

- 12/12/2026 — ĐÃ TRIỂN KHAI theo phản hồi chủ dự án. Các màn dùng tiếng Anh, gồm Goals và Turns. Win/Lose căn theo cùng tỷ lệ, đặt hình nhân vật sau ribbon và dùng cùng vùng thông tin, nút chơi tiếp và nút về map. Settings dùng panel sắc nét hơn, giữ hàng công tắc và các thao tác đang có. Các panel dài dùng 9-slice và co đồng đều phần bo góc khi kích thước đổi. [Luồng mobile](MOBILE_FLOW.md)
- 12/12/2026 — ĐÃ TRIỂN KHAI. Tái tạo và làm sạch alpha cho Player Loading, Player thắng/thua, Rival quay lưng và panel Settings. Ba sao vàng trên Win là phần trang trí cố định. [Manifest asset](ART_ASSET_MANIFEST.md)
- 12/12/2026 — ĐÃ KIỂM CHỨNG trên Unity 6000.0.80f1 ở 320×568, 390×844, 412×915 và 768×1024. Đã chụp Loading, Map, Settings, HUD, Win và Lose. Play Mode pass Next Level, Retry, cả ba công tắc Settings, Keep Save, Continue và Replay màn cuối. Expanded Unit Checks pass 4.346 assertions, gồm 464 timed rival, và 5 bộ test JavaScript pass. Kiểm tra trên thiết bị thật còn pending.

## Decision Log — Nhịp lấy hàng và dấu SOLD OUT

- 13/12/2026 — ĐÃ TRIỂN KHAI theo phản hồi chủ dự án. Tay Rival, món bị lấy, gravity và dấu trên ô cạn phát cùng nhịp. Dùng trace để nhận diện vị trí cạn vĩnh viễn sau khi cột dồn. Các dấu phát sinh do cascade tiếp tục xuất hiện khi board ổn định. Vùng đỏ vẫn là phạm vi tìm hàng. Level 2 tìm Milk trong 4 ô và lấy tối đa 1 món. [ID và timing](VISUAL_ASSET_ANIMATION_MAP.md)
- 13/12/2026 — ĐÃ KIỂM CHỨNG trong Unity 6000.0.80f1. Play Mode thấy tay và mực cùng hiện trong một frame ở Level 2 và ca timed Rival lấy hàng lúc đứng yên. Continue, Reduced Motion, rival cascade và Undo pass. Expanded Unit Checks pass 4.348 kiểm tra, gồm 465 timed rival. Cả 5 bộ test JavaScript pass.
- 13/12/2026 — ĐÃ TRIỂN KHAI. Khi Rival lấy hụt, ANIM_08 dùng phản hồi Nice Save, âm thanh và biểu cảm hiện có. HAND_02 chỉ xuất hiện tại cú lấy được hàng. Ca Level 3 có ô đã SOLD OUT trước lúc Rival lấy hụt vẫn giữ dấu và giữ nguyên số món Rival đã lấy.
- 13/12/2026 — ĐÃ KIỂM CHỨNG trên Unity 6000.0.80f1. Play Mode pass ca lấy hụt ở Level 3 và timed Rival khi đứng yên. Level 2 và ca timed lấy thành công vẫn hiện tay cùng dấu SOLD OUT. Expanded Unit Checks pass 14.783 kiểm tra và cả 6 bộ test JavaScript pass.
- 13/12/2026 — ĐÃ TRIỂN KHAI. ANIM_07 dùng một tay cho mỗi món Rival lấy và căn điểm nắm theo tâm sprite món trên board phối cảnh. Tay mang món rút về phía đã đi vào, dùng hai phía khi lấy nhiều món. Trong ca ghi hình của Level 3, người chơi gom ba chai ở cột 3 rồi Rival lấy một chai ở hàng 2 cột 2 theo giới hạn của event.
- 13/12/2026 — ĐÃ KIỂM CHỨNG trong Unity 6000.0.80f1. Phát lại ca Level 3 ở 390×844 và ca hai chai ở Level 4 tại 320×568, có ảnh lúc tay mang món. Kiểm tra Reduced Motion, lượt AI lấy hụt và lượt AI lấy khi người chơi đứng yên. Expanded Unit Checks pass 14.783 kiểm tra và 6 bộ test JavaScript pass.

## Decision Log — Rival lấy hết hàng trong vùng đỏ

- 13/12/2026 — ĐÃ DUYỆT và TRIỂN KHAI cho 15 level gốc, Time Rival và Flash Sale. Mỗi đợt Rival lấy toàn bộ món còn trong vùng đỏ của đợt đó, sau khi board ổn định. HUD_04 báo luật và thời gian còn lại. ANIM_07 theo đúng từng món đã lấy. Ván lưu cũ dựng lại các bước cũ bằng luật cũ, các bước mới dùng luật mới. Giữ các khóa lưu và thứ tự level.
- 13/12/2026 — ĐÃ KIỂM CHỨNG solver C# và JavaScript. Cả 38 level có đường thắng. Cập nhật replay của L9, L113, L313 và L315. Thu vùng đỏ đợt 1 của L112 từ bốn ô còn ba ô để có nước cứu hàng mục tiêu, và đợt 2 của L113 từ hai ô còn một ô để có đường thắng. Lưu vùng cũ của hai đợt trong dữ liệu tương thích với ván lưu. Trong ca ghi hình của L4, Rival lấy sữa và phô mai còn trong vùng đỏ, chai đã rơi xuống hàng 5 được giữ lại.
- Time Rival vẫn mặc định tắt. Kết quả kiểm tra đường thắng với các thời điểm hết giờ khác nhau được giữ trong regression suite. Kết quả đánh giá lại các ngưỡng mô phỏng về trải nghiệm đồng hồ nằm trong `timeDesign`.
- 13/12/2026 — ĐÃ KIỂM CHỨNG trong Unity 6000.0.80f1. Expanded Unit Checks pass 14.881 kiểm tra. Play Mode thắng qua replay của cả 38 level, xác nhận hai tay mang sữa và phô mai ở L4, nhịp đóng dấu SOLD OUT, True Rival khi đứng yên, Undo và Continue ván cũ. Cả 6 bộ test JavaScript pass.
- 13/12/2026 — ĐÃ TRIỂN KHAI bản tinh chỉnh hình ảnh SOLD OUT V2 trên nhánh `codex/sold-out-stamp-polish`. Thân dấu lớn hơn khoảng 30%, dùng chân sprite làm pivot để chạm mặt gỗ. Nhịp mặc định 600 ms, giữ 120 ms, nén 7% và lệch nhóm 55 ms. Dấu rival lao xuống từ nhịp tay lấy hàng và lộ mực khi nhấc. Mực có một vòng dày, chữ đậm hẹp và vết hằn rõ hơn. Chờ Owner duyệt trước khi merge. [ID và timing](VISUAL_ASSET_ANIMATION_MAP.md)
- 13/12/2026 — ĐÃ KIỂM CHỨNG bằng Unity Play Mode 6000.0.80f1. Quay cùng replay Level 3 trước/sau ở 390×844. Nước 1 đóng ba dấu, nước 2 rival lấy một sữa và kết thúc với bảy dấu, thua vì thiếu hàng. Đã kiểm swipe kế tiếp trong lúc dấu còn chạy, Reduced Motion, Undo và raycast ở 320×568 và 768×1024.
- 13/12/2026 — ĐÃ KIỂM CHỨNG thêm timed rival lấy hàng lúc người chơi đứng yên, khôi phục bốn dấu tĩnh từ attempt, và replay thắng Level 303 sau nạp hàng Flash Sale. Expanded Unit Checks pass 14.783 assertions trên cả pack, giữ 10.147 trạng thái BFS. Sáu suite JavaScript pass.
- 13/12/2026 — ĐỀ XUẤT trên nhánh `feature/rival-take-all-review`, chờ chủ dự án duyệt. Review tác động của luật lấy hết bằng solver C#/JS và bot. Số liệu bot là mô phỏng, không phải dữ liệu người chơi. Chỉ chỉnh vùng đỏ, riêng L111 tăng thêm timer. Không đổi board, mục tiêu, countdown, `after` hay `rest`. Mỗi đợt được chỉnh giữ vùng cũ ở `previousZone`. Bảng dưới so luật cũ (0acbb1c), main 1ed8a63 và bản chỉnh.

  | Level | Thay đổi | Nước mở thắng (cũ / main / chỉnh) | Forgiveness · Trap · Recovery (cũ / main / chỉnh) | Bot R/G/O/Res/Look (main → chỉnh) |
  |---|---|---|---|---|
  | L9 | vùng bỏ R05C03 (4 → 3 ô) | 8/8 · 4/8 · 8/8 | 96·0·86 / 63·51·17 / 93·2·80 | 18/0/0/0/67 → 78/100/100/100/100 |
  | L107 | vùng đáy 4 ô → R06C04 | 10/10 · 9/10 · 10/10 | 79·21·59 / 74·15·49 / 82·16·63 | 26/63/100/100/100 → 37/63/100/100/100 |
  | L111 | đợt 1 → R01C03, R02C03; đợt 2 True 6 → 8 giây | 6/8 · 1/8 · 5/8 | 56·41·27 / 40·32·19 / 55·28·19 | 0/0/0/0/100 → 2/0/0/0/100 |
  | L113 | đợt 1 → R01C01, R01C02 | 7/8 · 4/8 · 6/8 | 71·23·37 / 64·50·16 / 61·40·25 | 5/0/0/50/50 → 4/0/0/0/75 |
  | L313 | bỏ R01C01 (4 → 3 ô) | 10/11 · 9/11 · 11/11 | 77·0·10 / 69·0·12 / 74·0·12 | 32/0/100/50/100 → 32/67/100/50/100 |
  | L315 | đợt 1 bỏ R02C02 (4 → 3 ô) | 8/13 · 2/13 · 7/13 | 53·45·23 / 38·41·10 / 57·37·25 | 0/0/0/25/50 → 3/100/100/100/100 |

  - L9: proxy độ khó 0,94 → 0,07 (luật cũ 0,04). Bản main tạo cặp khó L8–L9 trong 10 level đầu, bản chỉnh hết cặp này. Đường mẫu mới là R02C01 ↔ R02C02, R03C05 ↔ R04C05, R04C04 ↔ R05C04. AI lấy hết vùng đỏ gồm 1 trứng và 2 cà chua, người chơi vẫn thắng nhờ trứng dư.
  - L107: gate Designer pass. Win Beginner/Casual/Average 52/76/97%, PTR Casual 31%. Đo theo cách mới trên vùng cũ, PTR Casual chỉ còn 2%, tức hết giờ gần như thua chắc.
  - L111 đợt 2: Average thắng 26% → 78% (bản theo lượt 76%), PTR Casual 40%. Ở 6 giây không có tổ hợp vùng nào pass. Intent ghi 8 giây.
  - L313: proxy 0,56 → 0,34, đường mẫu nước 3 đổi sang R02C01 ↔ R03C01. L315: proxy 1,00 → 0,32, đường mẫu đổi thứ tự hai nước giữa, intent ghi AI thứ hai lấy hết vùng.
- 13/12/2026 — ĐỀ XUẤT sửa cách đo Time Rival theo luật lấy hết. "Thua đua" chỉ tính khi lượt lấy có món danh sách còn cần. Bot "aware" chấm rủi ro trên mọi món còn cần trong vùng. `LevelAnalysis` tính thiếu hụt trên mọi món còn cần thay vì chỉ `target`. Không đổi dữ liệu nào nữa, nhưng 102, 106 và 108 pass gate và bỏ cờ `review`. Nguyên nhân: cách đo cũ coi việc lấy hàng phụ là thua. 105 vẫn pass, nhưng PTR Average giảm 78% → 27%, cần playtest.
- 13/12/2026 — CHƯA CHỐT: L112 giữ nguyên, ghi `zoneGrabDesignGate: review` qua cột `review` mới của `pack.tsv`. Đợt 2 Average thắng 64%, dưới sàn 75%. PTR Casual 0%, cứu giây cuối 5%. Đã thử mọi tổ hợp vùng con liên thông của hai đợt với timer 5, 6, 8 và 10 giây nhưng không tổ hợp nào pass. Bản tốt nhất (đợt 2 chỉ R05C01) vẫn trượt 2 gate, Average 72–73%, nên không đổi. Cần GD chọn một trong ba hướng: đổi countdown/rest (phải thêm hỗ trợ Continue cho countdown), rút L112 khỏi progression Time, hoặc chấp nhận sau playtest.
- 13/12/2026 — ĐỀ XUẤT tương thích Continue có ba thời kỳ. Thêm `RivalEvent.previousZone` và `AttemptReplay.firstZoneRetuneStep`.
  - Bước trước `firstZoneGrabStep`, hoặc ván không có trường này, dùng luật target/capacity trên `legacyZone ?? previousZone ?? zone`.
  - Bước tạo trên 1ed8a63 (`firstZoneRetuneStep` = 0 hoặc lớn hơn bước đó) dùng luật lấy hết trên `previousZone ?? zone`.
  - Nước mới dùng vùng hiện tại. Restore từ chối retune step âm, vượt số bước, hoặc nhỏ hơn `firstZoneGrabStep`.
  - LevelDraft xóa `previousZone` khi resize ra ngoài board hoặc khi đổi sang Adaptive Zone. TimedJson và `sync-unity-fixtures.mjs` mang trường này theo. `regen.sh` ghi chú rằng hai nguồn L313 và L315 đã chỉnh tay.
- 13/12/2026 — Sửa hai lỗi Codex phát hiện khi review commit `5f3230e`. Cả hai đã tái hiện bằng test.
  - **Continue L111 sau khi đổi timer.** Ván lưu chỉ giữ số giây đã trôi. Khi đổi 6 → 8 giây, đồng hồ đã hết lúc chờ nước bảo đảm lại hiện còn 2 giây và không ở trạng thái hết giờ nữa. Bản sửa thêm `RivalEvent.previousTimerSeconds` (L111 đợt 2 = 6) và `AttemptReplay.timerLimits` ghi timer lúc lưu. Khi Continue, đồng hồ đã hết theo timer lúc lưu thì vẫn hết (0 giây). Đồng hồ còn chạy thì tiếp tục theo timer mới. Kiểm tra: TimedRivalChecks phần L111.
  - **Chỉ số thua vì đồng hồ gán nhầm đợt.** Khi hai đợt song song cùng lấy trong một nước, món cần thiết do đợt theo lượt lấy bị tính là thua của đợt có đồng hồ. Mỗi frame Grab/Miss giờ ghi `Event`, và `TookNeeded` chỉ xét lượt lấy của đợt đang được đo. Mọi level nhiều đợt hiện có đều nối tiếp bằng `after`, nên số liệu pack không đổi. Kiểm tra: TimedRivalChecks §14b.
- 13/12/2026 — Sửa check nhanh "Run Core and Layout Checks" còn sót từ 1ed8a63: replay L2 lấy 4 ô, không phải 1. Bản cũ ném lỗi `L2 grab` trong Unity.
- 13/12/2026 — Flash Sale và Adaptive Zone. Rival vẫn xử lý trước SALE cùng lượt (FlashSaleChecks). L307 `DEADLOCK_BEFORE_SALE` có từ trước: level không có Rival, số liệu luật cũ và mới trùng nhau (kẹt trước SALE 2%). L309, L311 và L316 có số liệu giống main, và vùng thích ứng chọn đúng ô lúc công bố, giữ nguyên suốt countdown (check của pack pass).
- Còn cần playtest:
  - L4–L5 là cặp khó 0,94/0,99, có từ luật cũ (0,94/0,90). Đây là level gốc đã duyệt nên không đổi.
  - L5 và L15: Greedy 0%. L313: bot Rescue 50%. L102 và L108: bot Rescue 67% và 0% ở bản theo lượt.
  - L107: vùng một ô, cần xem người chơi có thấy rõ mối đe dọa không.
  - L113 và L111 có proxy 0,99 liền nhau ở vị trí 22–23 của progression Time, ngoài 10 level đầu.
- 13/12/2026 — ĐÃ KIỂM CHỨNG trên nhánh review (chưa commit lúc chạy):
  - Unity 6000.0.80f1 batchmode, hai menu pass. "Run Core and Layout Checks" chạy 7.074 BFS states và 200 ca layout. "Run Expanded Unit Checks" pass 14.930 assertion (sau bản sửa review Codex; trước đó 14.921), gồm 478 timed rival và 10.567 FlashSale (14 level, 168 lượt chơi).
  - Mono chạy cùng UnitChecks với kết quả trùng.
  - Cả 6 suite JavaScript pass trên Node 12 kèm bản hạ cú pháp tạm (CI dùng Node 22). `sync-unity-fixtures.mjs` chạy lại không đổi byte nào.
  - Cả 38 level giải được và đường mẫu thắng.
  - Ca L4 R01C01 ↔ R02C01 rồi R03C03 ↔ R03C04: Rival lấy đúng sữa và phô mai trong vùng, chai sữa ở hàng 5 còn lại (UnitChecks và expanded-reference).
  - Continue ba thời kỳ trên L9: ván trước luật mới, ván tạo trên 1ed8a63, nước thêm sau Continue và ván mới.
- 13/12/2026 — GỘP `feature/rival-take-all-review` vào main theo yêu cầu chủ dự án, sau khi gộp main `e740ec4` (SOLD OUT stamp cycle) vào nhánh. Trên bản gộp, Unity 6000.0.80f1 batchmode pass hai menu: Expanded 14.998 assertion, Core and Layout 7.074 BFS states. Mono cho kết quả trùng. Sáu suite JavaScript và fixture sync pass. L112 vẫn ở trạng thái `review`.
- CHƯA KIỂM CHỨNG: Play Mode chưa chạy, vì cần Editor UI. Cần chạy smoke test ở 320×568, 390×844 và 768×1024 trên L4, L9, L107, L111, L113, L313 và L315:
  - HUD_04 hiện "Rival takes all red items".
  - Mỗi tay ANIM_07 mang đúng món.
  - Lấy hụt hiện "Nice Save!".
  - Nhịp dấu SOLD OUT theo hàng.
  - Reduced Motion hoạt động.
  - True Rival ở L111 lấy hàng lúc đứng yên sau 8 giây.
  - Continue một ván L9 lưu trên main 1ed8a63.
  - Continue một ván L111 lưu trên main khi đồng hồ đợt 2 đã hết lúc chờ nước bảo đảm: đồng hồ phải hiện 0 giây.

- 13/12/2026 — ĐÃ TRIỂN KHAI bản polish ANIM_13 trên nhánh `codex/sold-out-stamp-polish`. Một mô hình đỏ/vàng cấp 11 tư thế RGBA với tâm đế nhất quán. Mặt dưới mang họa tiết V2, mực đỏ và vết hằn lộ từ lúc nhấc. Giữ tham số 600 ms, nén gỗ 7%, lệch nhóm 55 ms. Chờ Owner duyệt visual trước khi merge.
- 13/12/2026 — ĐÃ KIỂM CHỨNG trên Unity 6000.0.80f1. Level 3 dùng hai lượt R02C04 ↔ R02C05 và R02C02 ↔ R02C03, khớp bản quay Owner kết thúc thắng. Play Mode pass ở 320×568, 390×844 và 768×1024, gồm nhập lượt kế khi dấu đang chạy, Undo, Restart, Continue, Reduced Motion, cascade sau lượt timed rival và replay FLASH SALE L303/L309/L316. Expanded Checks pass 14.783 assertion, 10.147 BFS states và 200 ca layout. Chưa đo hiệu năng trên thiết bị thật.

- 13/12/2026 — ĐÃ TRIỂN KHAI Micro Polish trên `codex/sold-out-stamp-polish`. Giữ 11 tư thế và nhịp 600 ms / 55 ms. Thân dấu lớn thêm khoảng 11%, giữ opacity trong chuyển động chính và giới hạn độ cao theo đỉnh khay. Nhấn điểm chạm bằng tia kem, bóng tiếp xúc và nén gỗ 7%. Tăng độ tương phản chữ kem và làm rõ vết hằn. Chờ Owner duyệt visual trước khi merge.
- 13/12/2026 — ĐÃ KIỂM CHỨNG Micro Polish trong Unity 6000.0.80f1. Hai nước thắng Level 3 chạy ở 320×568, 390×844 và 768×1024. Ca 1/3/5/9/12 dấu không chặn lượt tiếp theo, SFX 10 gọi một lần ở contact, chữ đọc được trên board kiểm thử 8×8. Play Mode pass Undo, Restart, Continue, Reduced Motion và các ca FLASH SALE 303/309/316. Chưa đo FPS trên máy thật.

- 13/12/2026 — GỘP `codex/sold-out-stamp-polish` vào main theo yêu cầu chủ dự án. Tay Rival bắt đầu mang món, gravity và pha lao xuống của dấu cùng lúc. Tiếng dập phát khi thân dấu chạm gỗ. Pha lấy hụt dùng Nice Save, âm thanh và biểu cảm của ANIM_08.

- 13/12/2026 — ĐÃ TRIỂN KHAI điều phối ANIM_13 theo hàng trên `codex/sold-out-batch-polish`. Gom ô mới sau khi board ổn định, dùng một timeline unscaled, bỏ hàng không có ô mới, cách mặc định 70 ms và giới hạn khung lệch 250 ms. Mỗi hàng dùng một tiếng SFX_10 ở frame chạm. Snapshots có hàng hủy hiệu ứng đang chạy tại ô đó. Giữ asset và chuyển động của từng con dấu. Chờ Owner duyệt clip Unity trước khi merge.
- 13/12/2026 — ĐÃ KIỂM CHỨNG batch trong Unity 6000.0.80f1 trên bàn 4×4, 6×6 và 8×8. Hai nước Level 4 khớp clip Owner, có lịch 600 ms và 810 ms. Ca 20 dấu trên tám hàng đạt giới hạn lịch 850 ms. Qua kiểm tra nhịp chạm, nhập lượt mới, hủy dấu khi nạp lại, FLASH SALE, timed rival, Multi-Rival, Adaptive Zone, Restart, Undo, Continue và Reduced Motion. Expanded Checks pass 14.783 assertions, 10.147 BFS states và 200 ca layout.

- 13/12/2026 — ĐÃ TRIỂN KHAI VÀ KIỂM CHỨNG cân quãng lao xuống của ANIM_13 trong đợt nhiều hàng. Mỗi đợt lấy một quãng chung theo giới hạn an toàn của ô có ít khoảng trống nhất, tính lại khi đổi phép chiếu. Giữ 70 ms lệch hàng, điểm chạm và pha nhấc. Unity 6000.0.80f1 tại 390×844 tái hiện Level 4 lượt hai của clip theo luật replay cũ và thử lại bằng luật Rival hiện tại. Quãng rơi đo trước khi cân là 16,23–36,40 px, sau khi cân là 16,23 px cho cả hai hàng.

- 13/12/2026 — ĐÃ TRIỂN KHAI VÀ KIỂM CHỨNG nhịp ANIM_13 theo số khung và quãng lao/nhấc chung cho đợt nhiều hàng. Unity 6000.0.80f1 tái hiện hai chuỗi Level 4 trong clip Owner. Đợt bốn hàng rút pha nhấc tối đa từ khoảng 42 px xuống 16,2 px. Đợt ba hàng cuối cột dùng chung 17,2 px. Lấy mẫu timeline ở 30 và 60 fps cho 4 và 8 hàng, các mốc chạm cách đều theo khung. Play Mode pass lượt Rival, lượt cứu hàng, thao tác trong đợt trước và FLASH SALE 303.

- 13/12/2026 — ĐÃ TRIỂN KHAI VÀ KIỂM CHỨNG chu kỳ chung của ANIM_13. Cả đợt cùng hạ đến sát ô và cùng nhấc sau cú chạm cuối. Từng hàng đi nốt đoạn ngắn để chạm theo nhịp. Lượt mới chốt đợt cũ thành mực trước khung swap/gravity đầu tiên. Unity 6000.0.80f1 tái hiện đúng ba lượt Level 4 trong clip Owner. Lấy mẫu timeline 30/60 fps với 4/8 hàng và 6/20 ô. FLASH SALE 303 và input trong lúc dấu cũ đang chạy đều qua.

## Decision Log — Pot-Free Main Screen

- 14/12/2026 — ĐÃ DUYỆT theo Master Implementation. Pot-Free Playfield (Ảnh 1) là bản chuẩn Main Screen. Phố chợ, nhân vật và xe hàng đứng yên, chỉ đường và node cuộn. Bố cục 5 node ưu tiên 3 Locked / Current / 1 Completed; palette Locked xám, Current vàng, Completed xanh. Nút Play cố định trỏ vào Current. Hai chậu cây tiền cảnh cạnh Shop và Challenge đã bỏ. Map không có mũi tên cuộn.
- 14/12/2026 — ĐÃ TRIỂN KHAI trên nhánh codex/main-screen-master. Dùng đúng bốn pose hàng đầu Character Expression Sheet ở mức visual 5.5. Win Streak từ 3 thắng progression liên tiếp, lưu theo từng catalog. Dùng preview riêng cho các slot chưa có hệ thống. Tấm nền được phục hồi từ ảnh phẳng nên cần duyệt mức tương đồng với master. [Chi tiết Main](MAIN_SCREEN.md)
- 14/12/2026 — ĐÃ KIỂM CHỨNG trên Unity 6000.0.80f1 với commit a312a8d. Expanded Unit Checks pass 28.509 kiểm tra, 7.074 trạng thái BFS và 200 ca layout. Sáu bộ JavaScript pass, fixture khớp. Play Mode pass thắng/thua, Win Streak, Continue bằng board đã lưu, cuộn hai chiều, hủy auto-return, Settings, Reduced Motion và resize giữ focus. Đã quay năm MP4 và chụp Game View portrait, tablet và Safe Area mô phỏng notch. Còn nghiệm thu art của chủ dự án và thiết bị thật.

## Decision Log — Fixed Progression Map

- 14/12/2026 — ĐÃ DUYỆT theo brief Visual Rework. Bỏ manual scroll và auto-return. Current cố định ở vị trí thứ hai từ dưới lên. Nền, đường, nhân vật và UI đứng yên. Khi thắng progression, các node chuyển vị trí theo spline; Completed xanh, Current vàng, Locked xám. Giữ bốn pose, visual size 5.5 và Win Streak từ 3 trận thắng liên tiếp.
- 14/12/2026 — ĐÃ TRIỂN KHAI trên codex/main-screen-master. Dùng đường cream tách lớp với node có tỷ lệ phối cảnh, chất liệu nổi và bóng. Giữ tranh nền Pot-Free. Căn lại khung để phục hồi chậu lệch trái phía trên nhân vật và phần chậu lớn phải bị Cover xén. Hai chậu tiền cảnh gần thanh dưới tiếp tục được bỏ. Chờ duyệt đối chiếu art trước khi merge.
- 14/12/2026 — ĐÃ KIỂM CHỨNG với Unity 6000.0.80f1. Play Mode pass unlock Level 2 → 3, path và UI cố định, swipe hai chiều, Level 1/2/10 và cuối catalog. Play trong unlock, Reduced Motion, replay, Lose, Win Streak và Continue pass. Expanded Unit Checks pass 16.064 kiểm tra. Sáu bộ JavaScript và sync fixture pass. Đã đối chiếu 941×1672, 19.5:9, 20:9, compact, tablet và notch mô phỏng. Khoảng hở bánh xe tối thiểu 6 px ở ảnh chuẩn. Chờ duyệt visual và kiểm thêm trên thiết bị thật.

## Decision Log — Asset Sheet Level Path và Level Nodes

- 14/12/2026 — ĐÃ TRIỂN KHAI trên nhánh codex/main-screen-master theo yêu cầu dùng hai sheet mới. Giữ Pot-Free Playfield làm chuẩn bố cục, giữ nguyên nền, cảnh vật và bộ MAIN_CHAR đã duyệt. Thay sprite đường, mặt ba node, hai huy hiệu, halo, tia và bóng. Năm vị trí, hành vi không cuộn và đường spline cố định tiếp tục áp dụng. Level 1 giữ Current ở Slot 4 với Slot 5 trống. Chờ chủ dự án duyệt ảnh và video trước khi merge.
- 14/12/2026 — ĐÃ KIỂM CHỨNG bằng Unity 6000.0.80f1. Đã chụp Level 1, 2, 3, 10, level cuối, catalog hoàn tất và preview ở 941×1672. Clip thắng Level 1 → 2 và Level 2 → 3 xác nhận đường, nền, nhân vật và Play cố định. Swipe, Continue, replay, Lose, Win Streak, Reduced Motion, notch mô phỏng và tablet đều đã kiểm. Expanded Unit Checks pass 16.064 kiểm tra, sáu bộ JavaScript và fixture mirror pass. Khoảng hở bánh xe tối thiểu 5 px ở ảnh chuẩn. Chờ duyệt art.

## Decision Log — Global Typography & Premium UI Polish

- 15/12/2026 — ĐÃ TRIỂN KHAI trên nhánh `codex/typography-ui-polish` (nhánh tạo từ `main` `0d4b208`). Nâng cấp toàn bộ text UI runtime từ `UnityEngine.UI.Text` + `LegacyRuntime.ttf` sang hệ thống TextMeshPro SDF tập trung (`TypographyConfig`, `TypographySystem`, `TypographyShowcase`, `TypographyTools`).
  - Font chính: `Lilita One` (display/CTA/counter/ribbon/combo/map number) và `Nunito` static weights (`Bold 700`, `ExtraBold 800`, `Black 900` — không fake bold, không Light/Thin). Fallback tiếng Việt: `Baloo 2 ExtraBold` + `Nunito ExtraBold` (đã xác minh 0 ký tự tiếng Việt bị thiếu trên cả 4 font fallback/body bằng `GlyphTypeface`). Lưu đủ 3 giấy phép SIL OFL 1.1 tại `unity/Assets/Resources/Fonts/Licenses/`.
  - Áp dụng đồng bộ 20 preset, bảng màu chuẩn Art Direction, SDF Outline theo tông nền, Underlay Shadow 2.5D chọn lọc, Vertex Gradient chọn lọc (`YOU WIN!`, `FLASH SALE!`, `COMBO!`, `RewardNumber`), shared SDF Material cache (không clone material theo từng text).
  - Bảo toàn 100% gameplay, `RuleEngine`, `RivalClock`, `Solver`, level data, save key, artwork đã duyệt và toàn bộ **SOLD OUT** (`SoldOutStamp`, `SoldOutWave`, `BOARD_SOLD_OUT_*`). Xem chi tiết tại [Hệ thống Typography](TYPOGRAPHY_SYSTEM.md).
- 15/12/2026 — ĐÃ KIỂM CHỨNG biên dịch C# bằng Roslyn Unity `6000.0.80f1` (`csc.dll`): cả `Assembly-CSharp` (Runtime) và `Assembly-CSharp-Editor` (Editor) compile **0 errors, 0 warnings** với `UnityEngine.UI.dll`, `Unity.TextMeshPro.dll` và `Unity.TextMeshPro.Editor.dll`.
- 16/12/2026 — ĐÃ TRIỂN KHAI vòng sửa P0 Typography trên `codex/typography-ui-polish` (sau commit `2ed73c9`):
  - Chuẩn hóa chính sách kích thước chữ (hết nhảy size): khóa trần `maxSize == fontSize` cho CTA/counter/quantity và chuyển `MapLevelNumber` sang `autoSize = false` tính cố định theo đường kính node & nhóm chữ số (`1..99` cùng tỷ lệ `0.42`, `100..999` `0.34`, `1000+` `0.28`).
  - Sửa lỗi stroke không render: thêm 2 preset riêng `LoadingTip` (viền tím `0.13f`) và `BadgeLabel` (`Saved`, viền đỏ `0.13f`), đồng thời thêm guard chống silent no-op trong `TypographySystem.Apply()`.
  - Sửa contrast fallback: mặc định `ShoppingListTitle` về nâu đậm sạch cho nền kem fallback (chỉ chuyển trắng kem + viền đỏ khi có sprite tab hồng `HUD_03`), kiểm tra sprite tương tự cho tiêu đề Settings & Confirm Discard.
  - Gia cố vòng đời TMP (`RuntimeFontPool` + kiểm tra sống `IsFontAlive` + đổi generation khi slot `MaterialReferenceManager` bị cũ/hủy), an toàn với Domain Reload OFF và nhiều instance đồng thời (`MobilePrototype` + `TypographyShowcase`).
  - Localization tiếng Việt: tiêu đề display có ký tự ngoài glyph gốc `LilitaOne` tự động chuyển trọn nhãn sang `Baloo 2 ExtraBold` với cùng stroke/shadow/gradient (không trộn 2 font trong cùng một từ).
  - Nâng cấp `TypographyTools` pre-populate ASCII + 134 ký tự tiếng Việt khi bake (giữ GUID & `Dynamic` fallback) và thêm menu `Validate Typography System (Edit Mode)`. Đồng bộ 1:1 [TYPOGRAPHY_SYSTEM.md](TYPOGRAPHY_SYSTEM.md).
- CHƯA KIỂM CHỨNG: Bake `Assets/Resources/Typography/*.asset` trong Unity Editor, Unity Play Mode tương tác, chụp Before/After + video gameplay, `TypographyShowcase` ở `320×568 / 360×640 / 390×844 / 412×915 / 1080×1920 / 768×1024 / Notch`, và Expanded Unit Checks / JS regression chạy trực tiếp (Unity Editor đang mở trên máy Owner; batchmode CLI trả license exit `198`, máy không có `node` trên `PATH` và Windows Application Control chặn thực thi binary `.dll` chưa ký). Chờ Owner chạy 3 bước QA trong Unity Editor và duyệt trước khi merge `main`.

## Decision Log — Final Gameplay UI Redesign

- 16/12/2026 — ĐÃ TRIỂN KHAI trên nhánh `codex/gameplay-ui-redesign` (xây từ `codex/typography-ui-polish` trên nền `main` `0d4b208`).
  - Bố cục Gameplay HUD căn thẳng trục giữa `x = 0.50`: `HUD_LEVEL_BADGE` (giữa trên cùng) + `HUD_09` Settings (góc trên phải) → `SHOPPING_LIST_PANEL` (giữa, 1–4+ goal icon trên / số dưới) + tem treo `HUD_18` FLASH SALE bên phải → `HUD_11` Player/VS/Rival + `RIVAL_COUNTDOWN_BG` đỏ gọn dưới Rival Avatar → Gameplay Board (giữ nguyên kích thước & phối cảnh) → Footer kệ gỗ `BOOSTER_SHELF_WOOD` + `BOOSTER_CONTACT_SHADOW` + `HUD_14/15/16`.
  - Loại bỏ khỏi gameplay HUD (giữ nguyên logic): Game Logo `HUD_08` (giữ ở Home/Loading), Turns Counter `HUD_10`, câu Rival Warning dài, nhãn cố định `PLAYER:/RIVAL:`, dòng kết quả cố định ở footer, và text hướng dẫn cố định sau khi qua mechanic intro (giữ tutorial ở các level giới thiệu mechanic & Hint).
  - `LevelDifficultyResolver` phân loại `Easy / Normal / Hard / SuperHard` từ metadata thực tế của level (ưu tiên trường `difficulty`/`difficultyClass` nếu JSON Generator V4 có, ngược lại tính từ `verification` và độ phức tạp mechanic; không hardcode theo số level; không hiện chữ `EASY/HARD`).
  - `MobilePrototype.SaleVfx.cs` triển khai đầy đủ tem giá treo FLASH SALE (năng lượng tích vàng từ đáy lên đỉnh thân tem qua `FLASH_SALE_BODY_GRAY` / `GOLD` / `MASK` / `FILL_EDGE`, chỉ hiện số động `2/1/0`, ẩn ở level không có SALE, giữ `0` xám tối khi hết SALE) và chuỗi 6 pha (Charging 185 ms → Full Charge bounce/glow → Energy Trail bay cong từ tem xuống board → `FLASH SALE!` sweep → Refill drop + column streaks → Reset).
  - Bảo toàn 100% Core Logic, Solver, AI, SALE rules, Board perspective, Characters/Expressions, Save/Load, Analytics và toàn bộ SOLD OUT.
- 16/12/2026 — ĐÃ KIỂM CHỨNG biên dịch C# Unity `6000.0.80f1` (`csc.dll`): cả `Assembly-CSharp` và `Assembly-CSharp-Editor` **0 errors, 0 warnings**.
- 16/12/2026 — ĐÃ TRIỂN KHAI vòng Final Size & Layout Polish trên `codex/gameplay-ui-redesign` (sau `5804341`):
  - Chuẩn hóa hệ tọa độ rendered-sprite qua `GameplayHudLayout.cs` dùng chung giữa runtime và bộ kiểm thử hồi quy `PrototypeChecks.cs` (350 tổ hợp 14 độ phân giải × bàn 4×4..8×8).
  - Khắc phục triệt để tràn chữ Rival Countdown: bọc `RIVAL_COUNTDOWN_BG`, icon, text và `HUD_17` trong cùng `CountdownAspect` (`AspectRatioFitter 430/195`) — không còn lệch giữa sprite và khung chữ.
  - Phóng to và cân bằng kích thước hiển thị thực tế đạt chuẩn mục tiêu 390×844: Level Badge chuẩn hóa 4 độ khó (`Easy/Normal/Hard/SuperHard` ~130–145 px, text gọn trong lõi không chạm lửa), Shopping List aspect-locked (~239 px, icon ~38–42 px, counter ~18 px, hỗ trợ 1/2/3/4/5+ goals), Avatar 2.5D (~49–50 px) đè gọn lên đầu thanh progress + VS (~44 px), FLASH SALE (~72 px) xử lý đúng cả ca kích hoạt nhiều wave trong cùng một lượt, Booster Shelf (~339 px) + 3 booster (~65 px) khóa chung một cụm `BoosterClusterAspect`.
  - Tinh chỉnh `MobileGeometry.Fit` sử dụng phần chiều cao dư trên màn hình dài cho Header và rút gọn khoảng trống board–footer mà không bao giờ thu nhỏ board hay làm mất vùng Character Reaction.
  - Ghi chú fallback độ khó: `LevelDifficultyResolver` ưu tiên metadata `difficulty`/`difficultyClass` từ Generator V4; khi catalog cũ chưa có trường này, dùng phân loại fallback từ `verification` + mechanic complexity (không phải difficulty production cuối cùng).
- 16/12/2026 — ĐÃ TRIỂN KHAI Round 2 Visual Polish & Fix CI Blocker trên `codex/gameplay-ui-redesign` (sau `d53236d`):
  - **Sửa lỗi CI P0 (`UnitChecks.cs` exit 134):** thay điều kiện khoảng cách cứng `== 2%` bằng các invariant đầy đủ (board nằm trong Safe Area, cách Header `>= MinVerticalGapRatio`, trên Footer/Reaction, không thu nhỏ cell dưới baseline) và đưa toàn bộ kiểm tra `GameplayHudLayout` (350 tổ hợp 14 độ phân giải × 4×4..8×8) vào `UnitChecks.cs` + `SupermarketRush.Checks.csproj`.
  - **Polish HUD Round 2 (390×844):** Level Badge +8–10% (khóa `Y1 <= 0.996` trong Safe Area, chữ `maxSize 52`), Shopping List rộng `~255 px` (+13%) với Goal Icon cao `~49 px` khung / `~42–45 px` thực tế và `ItemQuantity` `48pt` (+20%), Avatar `~63 px` (+20%), VS `~55 px` (+20%), Progress Bar dày `~40 px` (+25%), Rival Countdown `~116 × 53 px` tách text bắt đầu từ `x = 0.378` (rõ sau viền đồng hồ `0.337`) với số vàng `#FFE46B` + chữ `MOVES` trắng, Tutorial rút gọn copy hiển thị + padding 4 phía + `Ellipsis` hết tràn dòng 2, và 3 Booster `+12%` (`~74.6 px`) giữ nguyên kệ gỗ.
- 16/12/2026 — ĐÃ TRIỂN KHAI hai chỉnh sửa phạm vi hẹp trên `codex/gameplay-ui-redesign` (sau `9bb1ee0`):
  - **FLASH SALE Visibility (`MobilePrototype.SaleVfx.cs`):** tách riêng `showSaleTag` (theo Display Level progression `levelIndex + 1 >= 4`, ẩn hoàn toàn ở Display Level 1–3, không dùng `level.id` nội bộ) và `hasSale` (`RuleEngine.HasSale(level)`). Level từ Display Level 4 chưa có SALE hoặc đã hết SALE hiển thị tem xám số `0`, `fill = 0`, không glow/charge/VFX, không truy cập `saleWaves` khi `!hasSale`, đồng thời dọn sạch coroutine/trạng thái khi Restart, Continue, Undo hoặc chuyển level.
  - **Shopping List Pink Border (`SHOPPING_LIST_PANEL.png`, 577×315):** recolor riêng viền ngoài và tab tiêu đề `SHOPPING LIST` sang hồng glossy đồng bộ `HUD_03.png`, giữ nguyên 100% nền kem bên trong, shape, độ dày viền, kích thước/tỷ lệ và tăng tương phản icon giỏ hàng + chữ `SHOPPING LIST` trắng kem trên nền hồng.
  - ĐÃ KIỂM CHỨNG biên dịch C# Unity `6000.0.80f1` (`csc.dll`): `Assembly-CSharp`, `Assembly-CSharp-Editor`, `SupermarketRush.Checks` đều **0 errors, 0 warnings**.
- 17/12/2026 — ĐÃ TRIỂN KHAI đồng bộ màu Board `PeachCream` + Quầy Booster + 3 nút Booster trên `codex/gameplay-ui-redesign` (theo duyệt trực quan Owner):
  - **Board (`BoardWoodPalette.PeachCream = 0`):** giữ nguyên 100% hình khối 2.5D nghiêng dọc (`BoardProjection`), `BOARD_02.png` và `BoardWood.shader`; khóa khung đào-hồng (`#E69982 → #F8C9B8`) và lòng ô kem đào caro 2 tông nhẹ (`#F0D2BD` / `#E3BEA5`) về cùng 1 họ màu liền khối.
  - **Quầy Booster (`BOOSTER_SHELF_WOOD.png`, `952×176`):** recolor mặt trên kem bóng + cạnh 3D đào-hồng khớp 1:1 khung Board `PeachCream`.
  - **3 nút Booster (`HUD_14.png`, `HUD_15.png`, `HUD_16.png`):** recolor riêng nền nút sang hồng pastel dịu hơn B1 (`#F986AA → #B8446C`), bảo toàn 100% viền trắng ngọc và 3 icon 3D (không lem xanh/hồng quanh tia lửa bom).
  - **Versus Row V1 Fiery Clash, Shopping List & Pill S2 rộng thoáng (`x = 0.50`):** nâng cấp `HUD_11_BADGE.png` (chữ `VS` 3D nghiêng lửa vàng–cam viền đỏ lớn nổi bật) kèm lớp `HUD_11_CLASH_FX.png` (quầng xung đột cố định không xoay **Hồng trái Player ↔ Tím phải AI** + tia lửa nhịp thở và bùng Clash Pop mỗi khi gom hàng/AI chộp/chuyển `1 MOVE`, tôn trọng Reduced Motion); đồng bộ viền ngoài thanh tiến trình AI `HUD_13.png` sang tím glossy khớp 1:1 vòng Avatar AI `CHAR_02`; phóng to vòng Avatar (`~2.45×` thanh tiến trình) nối liền đầu ngoài thanh và lộ rõ 2 đầu bo tròn cạnh `VS`; bỏ thanh Tutorial `HUD_05` ở normal gameplay; thu gọn icon & số Shopping List nằm trọn trong lòng kem (`0.155..0.678`); đổi `RIVAL_COUNTDOWN_BG` sang pill **S2** hồng pastel viền trắng ngọc rộng thoáng (`640×176`, `X = 0.300..0.700`, đồng bộ 3 nút Booster, `RIVAL_COUNTDOWN_BG_URGENT.png` viền vàng khi gấp) với icon cảnh báo vàng (Turn-Based) và đồng hồ (Timed).
  - **FLASH SALE inactive count:** giảm sáng/đổi viền xám đá cho số `0` trên tem FLASH SALE xám.
  - ĐÃ KIỂM CHỨNG biên dịch C# Unity `6000.0.80f1` (`csc.dll`): `Assembly-CSharp`, `Assembly-CSharp-Editor`, `SupermarketRush.Checks` đều **0 errors, 0 warnings**; 0 thay đổi vào Core / Generator / Level Catalog.
- 17/12/2026 — ĐÃ CHỐT VÀ TRIỂN KHAI **Hướng B (Hồng Dâu Pastel đồng bộ toàn game)** + kéo dài & làm dịu Shopping List trên `codex/gameplay-ui-redesign`:
  - **Board (`BoardWoodPalette.PastelPinkTray = 0`):** khung hồng dâu pastel (`#F38CB2 → #FFC7DC`, gờ 3D `#B83268 → #DF5B8E`) + ô kem-hồng caro 2 tông nhẹ (`#F9E6EC` / `#EDE0E5`), giữ nguyên 100% dáng khay 2.5D nghiêng dọc.
  - **Shopping List (`SHOPPING_LIST_PANEL.png`, `710×315`, aspect `2.254`):** kéo dài liền mạch hai cánh ngang (+23% giống tỷ lệ demo duyệt, không kéo méo tab `SHOPPING LIST` hay 4 góc bo) và làm dịu viền/tab hồng pastel khớp đồng bộ bên dưới; mở rộng `ShoppingListBox` (`0.140..0.860`, `280.8×124.6 px` trên `390×844`).
  - **Quầy Booster Option 1 (`BOOSTER_SHELF_WOOD.png`, `1024×400`, aspect `2.56`):** nâng cấp thành quầy thu ngân 2.5D hình thang cao có 2 đầu bo tròn 3D khớp phối cảnh nghiêng với Board `PastelPinkTray`, `MobileGeometry.Fit` neo `footerY = 0` và đầu tư phần dư màn hình dài (`footerGrow <= 4.8% H`, không thu nhỏ Board) để tạo thân tủ hồng đủ cao (~54–60dp an toàn dưới viền hồng cho Ad Banner sau này); khóa cụm 3 nút Booster (`HUD_14/15/16`) & bóng tiếp xúc (`BOOSTER_CONTACT_SHADOW`) theo chiều cao mặt kem (`BoosterClusterBox = 0.04..0.96 × 0.42..1.00`, `BoosterClusterAspect = 3.55`) để đáy nút ngồi sâu trên mặt kem, xa hẳn viền hồng trước trên mọi tỷ lệ màn hình.
  - ĐÃ KIỂM CHỨNG: 350 tổ hợp layout CI (`14` độ phân giải × `5` cỡ bàn × `5` số cột) đều **PASS (0 overlap, không thu nhỏ Board)** và biên dịch 3 assembly **0 errors, 0 warnings**; 0 thay đổi vào Core / Generator / Level Catalog.
- 18/12/2026 — ĐÃ DUYỆT VÀ MERGE `codex/gameplay-ui-redesign` (`dd8578b`) vào `main`:
  - **Viền Shopping List (`SHOPPING_LIST_PANEL.png`, chọn phương án `B1`):** giảm nhẹ ~10% độ chói neon và nâng sáng nhẹ (+3.2%) để giữ nguyên chất hồng dâu sáng bóng, không bị tối hay bợt; giữ nguyên lòng kem & chữ/giỏ trắng.
  - **FX sau `VS` (`HUD_11_CLASH_FX.png`, chọn phương án `F1`):** quầng xung đột gọn và trong quanh `VS` (**Hồng trái — Player ↔ Tím phải — Rival AI**, cố định không xoay, tia năng lượng mảnh + 4 hạt tia nhỏ viền trắng, không che đầu 2 thanh tiến trình).
  - ĐÃ KIỂM CHỨNG trên `main` sau merge: biên dịch Roslyn Unity `6000.0.80f1` cả 3 cấu hình (`Assembly-CSharp` Editor, `Assembly-CSharp` Player không `UNITY_EDITOR`, `Assembly-CSharp-Editor`) và `SupermarketRush.Checks` đều **0 errors**; chờ GitHub Actions CI (`core-checks.yml`) và Unity Play Mode QA thực tế.
- 20/12/2026 — ĐÃ DUYỆT VÀ TRIỂN KHAI **FLASH SALE T2 (đinh ghim 3D + năng lượng đến đâu lên màu đến đó)** trên `main`:
  - **Bỏ dây thừng lơ lửng → Đinh ghim tròn 3D (`T2`):** cập nhật trọn bộ `FLASH_SALE_BODY_GOLD.png`, `FLASH_SALE_BODY_GRAY.png`, `FLASH_SALE_MASK.png` (`316×447`, giữ nguyên `.meta` GUID và `SaleTagAspect`/`SaleTagBox`), bỏ dây treo trống phía trên và thay bằng đỉnh vòm liền mạch kèm đinh ghim tròn 3D bóng (vàng trên bản Gold, bạc trên bản Gray).
  - **Năng lượng đến đâu lên màu đến đó:** chuyển toàn bộ `FLASH_SALE_BODY_GRAY.png` (gồm thân tem, chữ `FLASH SALE` và đinh ghim) sang đơn sắc xám bạc/chì sạch sẽ; cập nhật `MobilePrototype.SaleVfx.cs` (`SaleMaskBottomV = 0.0537`, `SaleMaskTopV = 0.7987`) tách số đếm `saleTagCount` (xám bạc khi chưa nạp) + `saleTagCountGold` (trắng viền đỏ cắt bởi `Mask` `Image.Type.Filled` khóa đồng bộ 1:1 với `saleTagGold.fillAmount`) để từ 0% → 100% cả thân tem, con số, chữ `FLASH SALE` và đinh ghim đều bật màu đúng theo ranh giới mực năng lượng.
  - ĐÃ KIỂM CHỨNG: biên dịch Roslyn Unity `6000.0.80f1` cả 3 cấu hình (`Assembly-CSharp` Editor, `Assembly-CSharp` Player, `Assembly-CSharp-Editor`) và `SupermarketRush.Checks` đều **0 errors**; kiểm tra ảnh ghép 5 mốc (`0% / 25% / 50% / 75% / 100%`) trên `BG_01.png`.
- 20/12/2026 — ĐÃ DUYỆT VÀ TRIỂN KHAI **Game Feel, FLASH SALE Timing (`2.00s`), Collect VFX Option 1 (Vào N → Ra 1) & Red Zone LED Option B** trên `main`:
  - **FLASH SALE Timing (`2.00s`):** `SaleChargeDuration = 0.24s`, `SaleFullChargeDuration = 0.36s`, `SaleTrailDuration = 0.38s`, `saleSweep = 0.80s` (có đường cong khựng đọc giữa board `0.28..0.72`), `saleDrop = 0.46s` (stagger nhẹ hàng dưới rơi trước).
  - **Collect VFX Option 1 (`MobilePrototype.CollectVfx.cs`):** món trong Shopping List bay cong có stagger lên đúng ô mục tiêu → ô nảy và bắn **1 luồng năng lượng xanh dương duy nhất** đánh vào đầu thanh Player Progress làm thanh trượt mượt; món ngoài Shopping List pop sao pastel tại ô (+ 1 tia vàng mảnh sạc tem FLASH SALE khi có wave đang tích); Rival Grab bắn **1 luồng tím-hồng duy nhất** vào đầu thanh Rival Progress.
  - **Game Feel toàn cục (`FeelPlanner.cs`, `MobilePrototype.unity`, `MobilePrototype.cs`, `UnitChecks.cs`):** đồng bộ bảng `feel` giữa C# và `.unity` (`swap 0.18s`, `invalid 0.26s`, `match 0.24s`, `square 0.28s`, `gravity 0.28s`, `grab 0.56s`, `miss 0.34s`, `collect 0.40s`); vật lý Gravity rơi tăng tốc + squash/bounce chạm đáy; Invalid Swap đúng trục kéo; micro-beats chuyển nhịp (`0.045s` / `0.055s` / `0.18s`), micro-shake nhẹ, và tăng `pitch` SFX theo tầng Cascade.
  - **Red Zone Option B (`ProjectedBoardGraphics.cs`):** thay tấm phủ đỏ đục 31% + viền nét đứt nâu bằng **viền đèn LED chân ô kệ** (tâm ô trong suốt 100% giữ nguyên màu món hàng; tím hoa lan khi còn 2+ lượt, vàng cam ấm nhịp thở nhanh hơn khi còn 1 lượt / sắp hết giờ; không hạt sáng).
  - ĐÃ KIỂM CHỨNG: biên dịch Roslyn Unity `6000.0.80f1` cả `Assembly-CSharp`, `Assembly-CSharp-Editor`, `SupermarketRush.Checks` đều **0 errors, 0 warnings**; 0 thay đổi vào Core / Generator / Level Catalog.
- 20/12/2026 — ĐÃ DUYỆT VÀ TRIỂN KHAI **căn khớp lại 2 thanh tiến trình (`HUD_12`/`HUD_13`) + Xe đẩy siêu thị 3D `M1` đầy dần theo tiến trình**:
  - **Sửa lệch khung tiến trình Player & AI (`MobilePrototype.cs` `AddProgress`):** đo chính xác rãnh tối của `HUD_12.png`/`HUD_13.png` (`440×119`, rãnh tối `Y = 28..84` → `V = 0.296..0.758`), chỉnh lại `TrackInterior` đối xứng tuyệt đối (Player `0.255..0.942`, Rival `0.058..0.745`, `Y = 0.296..0.758`) để fill hết lấn xuống viền kem đáy, xóa khe tối giữa Avatar AI và điểm bắt đầu fill, đồng thời chuyển `HUD_12_FILL`/`HUD_13_FILL` sang `Image.Type.Filled` (`Horizontal` Left/Right) để sọc chéo & đầu bo không bị bóp méo khi `%` thấp.
  - **Nút tròn giỏ tối giản `P2` + Dải lụa năng lượng `V1` + Căn đa màn hình (`HUD_12_CART_0..3.png` & `HUD_13_CART_0..3.png`, `256×256`, cập nhật 21/12/2026):** thay xe đẩy nhiều chi tiết bằng huy hiệu tròn 3D bóng viền trắng ngọc mang 1 icon giỏ trắng tối giản (Player xanh dương hướng phải, Rival AI tím hướng trái, chuyển vàng rực ở nấc `≥ 85%`); ẩn hoàn toàn ở `0%`. `TrackInterior` giấu đầu sau viền Avatar (`Player 0.085..0.930`, `Rival 0.070..0.915`, `Y = 0.286..0.765`) kết hợp tính toán động theo tỷ lệ khung `VersusRow` thực tế (`ComputePlayerProgressBounds` + `VisualFillAmount` + `RefreshProgressVisualsForLayout`) cho mọi màn hình (`9:22`, `9:20`, `9:16`, iPad `3:4`, Fold `4:5`): không hở khe tối sát Avatar, đầu thanh fill khớp tâm badge từ `1% → 100%`, không tụt/lòi màu ở `100%`, không chạm `VS`, khóa đơn điệu không giật lùi khi cascade/SALE. Nâng cấp VFX truyền năng lượng Shopping List/Rival → thanh tiến trình lên dải lụa nhọn tương phản cao `V1` (`SaleRibbonGraphic`) + sao 4 cánh xoay + nổ sao bám badge + ánh lướt `BarSheen`.
  - ĐÃ KIỂM CHỨNG: biên dịch Roslyn Unity `6000.0.80f1` cả 4 mục tiêu (`Assembly-CSharp` Editor/Player, `Assembly-CSharp-Editor`, `SupermarketRush.Checks`) đều **0 errors**; ảnh ghép 1:1 3 trạng thái (`0%`, `35%/65%`, `100%`) trên `BG_01.png` khớp mép khung và vị trí xe đẩy.
- 22/12/2026 — ĐÃ DUYỆT VÀ TRIỂN KHAI **màn WIN / LOSE kiểu Open-Stage 3D Pop-Out + bảng kết quả 3D + con dấu `PAID` / `SOLD OUT` / `NO MOVES` + nhịp bắn lên 5 bước**:
  - Thêm bộ 7 sprite 3D trong suốt mới (giữ nguyên các Visual ID cũ, không sửa `WIN_01_PANEL`/`LOSE_01_PANEL`): `RESULT_PLAQUE_WIN.png` & `RESULT_PLAQUE_LOSE.png` (`840×460`, 9-slice), `RESULT_SEAL_PAID.png`, `RESULT_STAMP_SOLD_OUT.png`, `RESULT_STAMP_NO_MOVES.png` (`256×256`), `RESULT_BADGE_OK.png` & `RESULT_BADGE_MISS.png` (`128×128`).
  - Bỏ khung chữ nhật tối lớn, bỏ `WIN_STARS`, bỏ ruy-băng chật và bỏ text phụ thừa; giữ nguyên toàn bộ nhân vật chính (`WIN_PLAYER_CHEER`, `LOSE_PLAYER_ANGRY` căn chính giữa `0.500`), khói tai (`LOSE_PLAYER_STEAM`) và Rival AI đẩy xe chạy trốn góc trên phải (`LOSE_RIVAL_CART_AWAY`) nổi tự do trên nền gameplay mờ + hào quang tỏa sáng xoay nhẹ.
  - Shopping List Recap gọn chuẩn S3 trong bảng 3D mảnh (`RectMask2D` hard clip): bỏ chữ số thừa, ngăn trái hiện trực tiếp icon món ăn + badge 3D `✓`/`✕` (1–3 món 1 hàng, 4–6+ món lưới 2 hàng căn giữa chống spill-out tuyệt đối), ngăn phải dành riêng cho con dấu `PAID`/`SOLD OUT`/`NO MOVES` (con dấu `NO MOVES` đồng bộ 100% khung tròn + lõi đỏ + kiểu chữ đậm với `SOLD OUT`) trên nền kem sáng; chữ `YOU LOSE!` dùng màu **T3 Tím Hồng Oải Hương (Rose-Orchid)** (`#FFE2F8 → #E470D8` + viền `#5E145C`) đồng bộ nhân vật AI và tông game.
  - Nhịp bắn lên 5 bước (~0.84s, tôn trọng `reducedMotion`): phủ mờ + bung hào quang → Rival phóng chéo (LOSE) / Hero bật vọt + confetti (WIN) → bảng 3D & chữ `YOU WIN!`/`YOU LOSE!` trồi lên → đập con dấu `PAID`/`SOLD OUT` kèm rung micro bảng → bật nút `CONTINUE`/`RETRY` + `Home`.
  - ĐÃ KIỂM CHỨNG: biên dịch Roslyn Unity `6000.0.80f1` 3 target (`Assembly-CSharp` Editor/Player, `Assembly-CSharp-Editor`) đều **0 errors**; ảnh dựng 1:1 kiểm chứng 1, 3 và 6 món; chưa chạy Unity Play Mode runtime QA.
- CHƯA KIỂM CHỨNG: Unity Play Mode smoke test & chụp ảnh thực tế trên bản `main` mới nhất (L3 ẩn tem, L4+ FLASH SALE `T2` tích năng lượng từ 0% → 100%, thanh tiến trình + xe đẩy `M1`, Shopping List `B1`, VS `F1`, Restart/Continue/chuyển level) trên các tỷ lệ 320×568..tablet/notch.

## Decision Log — Master Level Generator V5

- 16/12/2026 — ĐÃ KIỂM CHỨNG (audit main 0d4b208): trên expected solution của pack FLASH SALE, món thực rơi xuống board là 47/57 món cấu hình (82%). L307 thắng sau một wave nhập 0 món. Trong progression pack, 13/17 level hiển thị 4–20 không có SALE. Khi chấm theo V5, chỉ 4/20 level của progression đó qua gate.
- 16/12/2026 — ĐỀ XUẤT (nhánh feature/generator-v5): Level Generator V5.
  - Ba trục độc lập: Difficulty (4 lớp: Easy 0–29, Normal 30–54, Hard 55–79, Super Hard 80–100; Target, Measured và Confidence tách riêng), Quality và Tension.
  - Phân tích Near-Loss, Rescue, Comeback, Clutch và Hidden Trap trên state graph chính xác, với hỗn hợp bot Beginner/Casual/Skilled.
  - Predictive FLASH SALE: dự báo board tại turn của wave rồi chọn cột, số lượng và món.
  - Gate exhaustive: từ Level 4, mọi trạng thái thắng phải đi qua ít nhất một wave thực nhập ≥ 1 món, và không trạng thái thắng nào đi qua wave nhập 0 món. Thêm gate `refill-waste` cho efficiency ≥ 60%.
  - Progression Director V5 so sánh ba phương án A/B/C.
  - Có Level Tool V5 và analytics schema 3.
  - Không thêm luật chơi, UI, art hay badge độ khó. Trọng số và ngưỡng là giả thuyết; bot win không phải human win. Xem LEVEL_DESIGN_MINDSET_V5.md và GENERATOR_V5_REPORT.md.
- 16/12/2026 — ĐỀ XUẤT: run mặc định chơi `ProductionLevels.json`.
  - Phương án A — Forgiving: 20 level, Level 1–3 là level đã duyệt và giữ nguyên, 17 level SALE, cả 20 level qua mọi gate. B và C thiếu slot 20 vì Super Hard không tìm được.
  - Save slot riêng `.production`, migrate số level đã qua; key cũ và các cờ pack giữ nguyên.
  - Pack Scale 21–50 chỉ là thử nghiệm, không nằm trong run mặc định.
- 16/12/2026 — CHƯA CHỐT: hiệu chỉnh band hoặc trọng số Super Hard; A có quá nhẹ không (11 Easy); tên hiển thị level. Tất cả chờ human playtest dùng analytics schema 3.

## Decision Log — Generator V5.1

- 17/12/2026 — ĐÃ KIỂM CHỨNG (benchmark 2.832 level, 438 level công bằng): với công thức V5.0, Super Hard ≥ 80 gần như không đạt được nếu giữ gate công bằng (điểm cao nhất 74,1; trần p99 80,0). Practical và Depth tương quan 0,82. Band V5.0 chỉ khớp anchor 46%.
- 17/12/2026 — ĐỀ XUẤT (nhánh feature/generator-v5.1): classifier V5.1.
  - Thành phần chuẩn hoá theo trần khả thi. Depth = độ dài lời giải + skill gap.
  - Lớp = lớp thấp hơn của band cấu trúc 48/62/76 và band hành vi theo Casual win (80/55/30%).
  - Super Hard cần gate chiều sâu. Gate công bằng giữ nguyên, không hạ.
  - V5.0 vẫn chạy được bằng `classifier=v5.0`.
- 17/12/2026 — ĐỀ XUẤT: metric V5.1 có kiểm chứng bằng frame: rescue, stakes/critical, gravity/cascade, relocation, miss→relocate, contested restock sau cascade, sale comeback, strategy clusters, empty wave trên đường thua. Thêm intent gate `rescue-low-stakes`, `comeback-without-sale`, `adaptive-zone-static`, `adaptive-story-rare`.
- 17/12/2026 — ĐỀ XUẤT: catalog ứng viên `levels/production_v5_1_balanced.json` (1–20, E10 N7 H2 S1, 0 vi phạm cứng theo V5.1) và `levels/v5_1_scale_21_50_experimental.json` (21–50, đủ 30 slot). Liền mạch 1–50: 0 vi phạm cứng. Hai catalog chỉ được mirror vào `tests/fixtures/v5_1`, không vào Resources. **Run mặc định vẫn là production Forgiving (V5.0)** đến khi human playtest.
- 17/12/2026 — ĐỀ XUẤT: mirror `ProductionLevels.json` có `difficultyClass` = lớp V5 đo được. Badge của Codex đọc trường này qua nhánh `integration/v5.1-difficulty-badge`; nhánh của Codex không bị push đè.
- CHƯA CHỐT: trọng số và ngưỡng V5.1; gate stakes cho GravityRescue; có chuyển run mặc định sang Balanced V5.1 hay không. Xem GENERATOR_V5_1_REPORT.md.

## Decision Log — Main Screen Visual Polish và Persistent Character State

- 15/12/2026 — ĐÃ TRIỂN KHAI trên codex/main-screen-master theo brief polish. Hạ cụm node, giữ Current ở slot hai từ dưới, kết thúc đường sát Completed và dùng bản đường ngắn cho Level 1. Bỏ tia trên Current, giữ glow và dùng một lớp contact shadow mềm. Nền, Play, xe hàng và bốn pose giữ đúng art đã duyệt.
- 15/12/2026 — State được lưu theo kết quả gameplay hợp lệ trong cùng profile progression. Giữ WIN, LOSE hoặc WIN_STREAK đến kết quả mới, kể cả khi mở lại ứng dụng. Hồ sơ cũ chưa có khóa pose bắt đầu ở IDLE đến kết quả tiếp theo. Chờ chủ dự án duyệt ảnh và video trước khi merge.
- 15/12/2026 — ĐÃ KIỂM CHỨNG trên Unity 6000.0.80f1. WIN giữ 15,5 giây trong clip, WIN_STREAK và LOSE vượt thời lượng cũ. Settings, pause/resume, Quit, replay, Next Level, Continue và resize pass. Mở một tiến trình Unity mới với cùng save xác nhận khôi phục WIN, progression và streak. Expanded Unit Checks pass 16.064, sáu bộ JavaScript và fixture mirror pass. Đã chụp 9:16, 19.5:9, 20:9 và 1080×2340. Chờ chủ dự án duyệt visual.

## Decision Log — Checkout Conveyor Final V2

- 15/12/2026 — ĐÃ DUYỆT thiết kế Checkout Conveyor Final V2 thay Level Map đường kem. ĐÃ TRIỂN KHAI trên codex/main-screen-master bằng nguyên PNG của ZIP FinalPolish. Current ở thấp nhất, tối đa ba giỏ khóa ở phía trên, giỏ xanh chỉ xuất hiện trong nhịp hoàn thành rồi rời bên phải. Giữ luồng save, bốn pose nhân vật và chức năng Replay cuối catalog. Bản runtime chờ chủ dự án duyệt ảnh và video trước khi merge. [Chi tiết Main Screen](MAIN_SCREEN.md)

### FIVE VISIBLE LEVEL BASKETS

- 15/12/2026 — ĐÃ DUYỆT hiển thị một Current ở vị trí thấp nhất và tối đa bốn giỏ Locked phía trên. Giỏ xanh chỉ xuất hiện lúc thắng. Level 4 → 5 đưa giỏ 4 ra ngoài, giỏ 5–8 trượt một vị trí và giỏ 9 đi vào nếu còn trong catalog. Quyết định này thay cửa sổ bốn giỏ ban đầu.
- ĐÃ TRIỂN KHAI trên codex/main-screen-master. Căn lại cụm xe và nhân vật cùng một transform cho cả bốn pose. Số level dùng Lilita One, glow hai lớp từ PNG Final Polish, bóng bám giỏ và mặt slat chỉ dịch khi hàng giỏ tiến. Chờ duyệt ảnh và video trước khi merge. [Chi tiết Main Screen](MAIN_SCREEN.md)
- 17/12/2026 — Chủ dự án duyệt đưa Checkout Conveyor năm giỏ vào main cùng Generator V5.1. Giữ metadata catalog cho analytics khi vào level và kiểm tra luồng thắng Level 4 trên catalog production.

## Decision Log — Generator V5.2

- 17/12/2026 — ĐỀ XUẤT (nhánh feature/generator-v5.2): classifier `v5.2` = V5.1 + gate theo ý đồ.
  - Rescue: choice / stakes / readability.
  - CriticalRescue: choice / decisive.
  - GravityRescue: moments / stakes / choice / readability / planned.
  - Không dùng một ngưỡng chung. V5.0 và V5.1 vẫn tái lập được.
- 17/12/2026 — ĐÃ KIỂM CHỨNG: `TimingPolicy.AnyTiming` đi mọi tổ hợp timer hết/chưa hết. Gate cứng cho SALE có timer: không có đường thắng thiếu refill hay có empty wave dưới bất kỳ timing nào. Test chính thức: C# GeneratorV5Checks §11 và JS production-v5.
- 17/12/2026 — ĐÃ KIỂM CHỨNG (ghi nhận, không sửa): production V5.0 có L506, L508 và L517 trượt gate V5.2.
- 17/12/2026 — ĐỀ XUẤT: Balanced V5.2 (`levels/production_v5_2_balanced.json`, phương án B), lớp E10 N7 H2 S1.
  - Giữ L1–3.
  - Tìm lại #6, #7, #8, #13, #19; Hard đầu (#8) Casual 47% thay vì 31%.
  - #6 GravityRescue có stakes 98%.
  - Turn/Time xen kẽ: time từ #11; trộn turn + time ở #13 và #18.
  - SALE từ L4.
- 17/12/2026 — ĐỀ XUẤT: Scale V5.2 (`levels/v5_2_scale_21_50_experimental.json`): chỉ tìm lại #23 và #24. Liền mạch 1–50 không có vi phạm cứng.
- 17/12/2026 — ĐỀ XUẤT: owner chọn catalog chơi thử qua menu `Supermarket Rush > Playtest Catalog` (EditorPrefs) hoặc trường `playtestCatalog`.
  - Catalog ứng viên dùng `Resources/CandidateBalancedLevels.json` và save slot riêng `.candidate.<catalogVersion>`.
  - Production giữ slot và migration cũ.
  - `Level.difficultyClass` là nguồn độ khó duy nhất cho badge. Analytics vẫn ghi lớp planned như schema 3.
- CHƯA CHỐT:
  - có thay production Forgiving bằng Balanced V5.2 hay không (chờ human playtest);
  - ngưỡng gate V5.2;
  - empty wave trên đường thua của #15 (adaptive).

## Decision Log — Checkout Difficulty Add-on V1

- 17/12/2026 — ĐÃ DUYỆT thiết kế ba Level Type Normal, Hard và Super Hard cho Checkout. Level Tool dùng lại `difficultyClass`. Level thiếu class và class đo Easy hiển thị Normal. Class đã được đánh giá trong catalog cung cấp dữ liệu cho UI. Board, mục tiêu, Rival và luật thắng dùng dữ liệu gameplay hiện hành.
- ĐÃ TRIỂN KHAI trên nhánh `codex/checkout-difficulty-addon` với mười PNG tách sẵn, một sprite Completed xanh dùng chung và nhãn riêng theo loại. [Chi tiết Main Screen](MAIN_SCREEN.md)

## Decision Log — Difficulty Badge V5.2 (nhánh integration/difficulty-badge-v52)

- 17/12/2026 — ĐÃ TRIỂN KHAI trên nhánh mới `integration/difficulty-badge-v52`, tách từ `codex/gameplay-ui-redesign` 8425840 (không dùng nhánh `integration/v5.1-difficulty-badge` cũ) và merge `main` (Generator V5.2, Checkout Conveyor, Difficulty Add-on).
  - `LevelDifficultyResolver` ưu tiên `level.difficultyClass` của level đang chơi (`DifficultyContract`). Lookup theo id (metadata V4) và heuristic chỉ dùng khi level không có lớp. Production V5.0 và Balanced V5.2 dùng chung id 1–3: Level 3 là Normal ở V5.0 và Easy ở V5.2, nên lookup theo id sẽ hiện sai badge.
  - Gameplay Badge và giỏ Checkout đọc cùng một trường. Giỏ Checkout = lớp badge, riêng Easy hiển thị Normal (Checkout Difficulty Add-on V1).
  - Merge giữ nguyên Checkout Conveyor của main (số Lilita One dùng `Text` như trên main) và typography TMP của nhánh UI cho nút và modal trên map. Không đổi asset, palette hay layout của hai bên.
- 17/12/2026 — ĐÃ KIỂM CHỨNG:
  - `DifficultyBadgeChecks` (CI .NET và Unity): 40 level của hai catalog.
  - Unity Expanded Checks: `LevelDifficultyResolver` trên 40 level.
  - Play Mode smoke: badge thật và giỏ Checkout trên map. Production Level 3 hiện badge Normal / giỏ Normal; Balanced Level 3 hiện badge Easy / giỏ Normal.
- CHƯA KIỂM CHỨNG: nhìn bằng mắt trên thiết bị. Chưa merge vào `main`, vì merge nhánh này sẽ đưa toàn bộ Gameplay UI Redesign (typography, HUD, palette) vào `main` và cần owner duyệt.

## Decision Log — Gameplay Level Badge A2

- 18/12/2026 — ĐÃ DUYỆT: Capsule A2 nền kem, viền glossy hồng dâu cho Easy và Normal, không icon. Hard dùng viền đỏ và ngọn lửa vàng. Super Hard dùng viền tím toàn bộ và vương miện vàng. Hai icon lấy ngôn ngữ hình ảnh từ Checkout Conveyor. Các lớp dùng cùng tỷ lệ, chữ `LEVEL N` theo màu lớp và căn giữa vùng kem, có chỗ cho icon và số nhiều chữ số.
- ĐÃ TRIỂN KHAI: thay bốn sprite trong Resources với kích thước 980×352, giữ Visual ID/GUID và lớp đo hiện tại. Typography căn theo hình học glyph. Layout và kiểm tra rendered bounds dùng chung kích thước badge mới.

## Decision Log — INITIAL BOARD MUST BE FULL

- 20/12/2026 — ĐÃ DUYỆT (owner):
  - Khi level bắt đầu, 100% ô có item. Không ô trống, không SOLD OUT, không match sẵn, có nước hợp lệ.
  - SOLD OUT chỉ sinh ra trong lúc chơi.
  - Generator bỏ headroom.
  - Hard gate trên mọi catalog đang dùng; giữ nguyên mọi fairness gate và FLASH SALE gate.
- 20/12/2026 — ĐÃ TRIỂN KHAI trên nhánh `feature/full-initial-board`:
  - `InitialBoard` (audit, fill) và `InitialBoardChecks`, chạy trên CI .NET và Unity, cùng `tests/initial-board.test.mjs`.
  - Generator không mở lỗ.
  - Sửa 30 level: Production #5, 7, 15, 17, 18, 19; Balanced V5.2 #5, 6, 7, 8, 9, 12, 15, 16, 19, 20; Scale V5.2 #21, 22, 28, 29, 30, 31, 33, 34, 36, 38, 40, 46, 47; pack L311.
  - L505 dùng board owner chỉ định `ETEEMC`, giữ lời giải cũ và wave 6/6.
  - L515, L730, L733 regenerate riêng. L311 retune: công bố vùng đỏ sau nước 1.
  - Chi tiết: `docs/INITIAL_BOARD_FULL_REPORT.md`.
- 20/12/2026 — ĐÃ KIỂM CHỨNG: JS 8 bộ, Mono UnitChecks/fixture/progression, Unity Expanded Checks và hai Play Mode smoke.
- CHƯA KIỂM CHỨNG: chơi các level đã sửa trong Play Mode hoặc trên thiết bị; human playtest.
- Catalog lưu trữ V5.1 và V5 Scale cũ giữ nguyên board có lỗ làm lịch sử, không dùng làm catalog chơi.

## Decision Log — Rival Threat Zone H2-T4 & Visual Focus Polish

- 20/12/2026 — ĐÃ DUYỆT & ĐÃ TRIỂN KHAI trên `main` (UI-only, không đổi Core/RuleEngine/AI/catalog):
  - **H2-T4 Mận Berry Ấm (dịu mắt, không lóa):** tô nền ô bị đe dọa phía sau món hàng (`MobilePrototype.Board.cs`) và vẽ viền bo tròn khép kín ôm gọn chu vi ngoài cụm ô theo đúng bán kính góc `BOARD_02.png` (`0.142 * Cell`), căn hoàn toàn vào mép trong để không tràn khung board hồng và không vẽ vạch cắt bên trong (`ProjectedBoardGraphics.cs`).
  - **Nhịp thở B êm mắt:** `2+ MOVES` thở chậm `1.95 rad/s` (~3.2s/nhịp, viền mận trầm `#58195A` + lõi hồng-tím phấn `#F0CCE8`); `1 MOVE` / gấp tăng nhịp `3.4 rad/s` (~1.85s/nhịp) cùng lõi kem hồng ngọc `#FFEBF5` (bỏ viền vàng do lệch tông T4) và đồng bộ tốc độ pulse của `rivalCountdownRoot` về `3.4f`.
  - **Tập trung thị giác lúc `1 MOVE`:** tắt nhịp nháy nền/aura của `VS` (`TickVsClashFx` trong `MobilePrototype.cs`) khi `rivalUrgent || activeThreatImminent` đang kích hoạt để tránh hai cụm nháy nổi cạnh tranh mắt cùng lúc.
  - **ĐÃ KIỂM CHỨNG:** Roslyn Unity `6000.0.80f1` compile sạch `0 errors, 0 warnings` trên cả 3 cấu hình (`Assembly-CSharp` Editor, `Assembly-CSharp` Player, `Assembly-CSharp-Editor`). CHƯA KIỂM CHỨNG bằng Unity Play Mode batchmode (Editor đang mở, CLI license exit 198) và CI tự động sau khi push.

## Decision Log — Rival chuyển vùng khi SOLD OUT

- 21/12/2026 — ĐÃ DUYỆT: Rival được cảnh báo lại ở vùng còn hàng khi toàn bộ vùng cũ trống. Áp dụng toàn bộ level có Rival.
- Quyết định tuning trên nhánh `codex/rival-retarget-empty-zone`: tối đa một lần/event, giữ footprint bằng phép tịnh tiến gần nhất (ưu tiên nhiều ô còn hàng khi bằng khoảng cách), lọc ô trống, dự phòng một ô còn hàng gần nhất. Tất cả tie-break xác định theo hình học, không xét item/goal.
- Cảnh báo mới có đủ countdown và reset timer, tối thiểu một nước kể cả True floor = 0. Chỉ xét trên board đã cascade, không lấy ngay tại lần chuyển vùng. Nếu vùng mới tiếp tục cạn, event kết thúc bằng miss theo luật hiện tại.
- Lưu bước chuyển phiên bản luật trong replay; trạng thái vùng mới và countdown là một phần của state key solver. UI sử dụng lại cảnh báo từ RuleEngine. Catalog lưu trữ V5.1 và scale V5.0 tiếp tục được kiểm tra theo luật lịch sử; catalog đang chơi dùng luật mới.
- ĐÃ KIỂM CHỨNG ngoài Editor: 108 level thuộc sáu catalog đang dùng đều bắt đầu đầy, có lời giải và verification khớp C#/JS. Production 20 level và V5.2 Balanced + Scale 50 level đạt toàn bộ gate theo classifier tương ứng, không đổi difficulty class hoặc thứ tự progression.
- Cân bằng board ở 15 level: Prototype L5, FLASH SALE L313, Production L506/L517/L520, Balanced L606/L615/L618, Scale L727/L729/L730/L732/L736/L739/L742. Các slot L517/L736/L739/L742 cần ứng viên generator mới; L739/L742 dùng intent trong plan fallback đã có. Time Rival L110/L111/L113 cập nhật lời giải mẫu đi qua mọi event, giữ nguyên board và timing. L5 giữ hai nước cứu ban đầu; Lookahead 100%, 10/13 nước đầu có đường thắng.
- Regression C# Mono UnitChecks 27.588 assertion, gồm 484 timed, 10.769 FLASH SALE, 496 Generator V5; 756 assertion fixture V5.1/V5.2 và progression 1–50 pass. Chín suite JS pass. Unity Play Mode CHƯA KIỂM CHỨNG do license exit 198. Human playtest vẫn cần thiết để đánh giá mức độ khó thực tế.

## Decision Log — Rival Countdown liên tục

- 21/12/2026 — ĐÃ DUYỆT: HUD Rival Countdown hiện từ lượt 0 và trong suốt gameplay. Hiển thị số nước hợp lệ tới lần lấy hàng sớm nhất khi lịch kích hoạt xác định được, `WAIT` nếu điều kiện chưa xác định, `SAFE` khi không còn event chờ. Timer chỉ hiển thị giây khi event thực sự active; giữ pulse cảnh báo theo warning thực sự.
- `RivalCountdownDisplay` đọc State/Clock để tính text riêng. Red Zone, activation, turn floor, timer, expiry, retarget và dữ liệu catalog tiếp tục do RuleEngine quyết định. Dùng lại HUD và typography hiện có.
- ĐÃ KIỂM CHỨNG ngoài Editor: 143.103 assertion countdown trên 108 level và 44.271 trạng thái production, bao gồm Level 2/3/5/6/11, timer pending/expired, retarget, chain rest, replay, Undo và restart. Chín suite JS và 27.588 assertion C# core pass. Compile Roslyn với Unity 6000.0.80f1 cho Player, runtime Editor và Editor scripts thành công.
- QA attempt cũ: đối chiếu prefix lời giải trước commit e5b5d6b. L506 có 2/2 prefix hợp lệ trên board mới nhưng khác state; L517 từ chối 4/4; L520 có 1/3 hợp lệ nhưng khác state, từ chối 2/3. Theo quyết định 18/12, runtime dọn attempt cũ khi mở catalog và giữ progression/Win Streak, Play bắt đầu lại lượt 0. Đã bổ sung smoke cho ba ID này; chưa xác nhận trực tiếp PlayerPrefs/UI trong Play Mode.
- Unity Expanded Checks và Play Mode Smoke batchmode bị chặn bởi license exit 198; chưa nghiệm thu Unity runtime.

## Decision Log — FLASH SALE Charge Comet, V1 Burst & Broken Remnant + Borderless H2-T4

- 21/12/2026 — ĐÃ DUYỆT & ĐÃ TRIỂN KHAI trên `main` (UI/VFX-only, không đổi Core/RuleEngine/AI/catalog):
  - **Match → FLASH SALE Charge Comet & Immediate Fill (`MobilePrototype.CollectVfx.cs`, `MobilePrototype.cs`, `MobilePrototype.SaleVfx.cs`):** bắn tia Comet vàng-trắng 8 chấm (`1.18×`) trên mọi lượt nạp SALE hợp lệ (kể cả lượt làm đầy 100%). Khi tia chạm tem, lập tức phát Impact Flash + 6 sparkle + nảy/lắc chốt treo + dâng mực vàng ngay thời điểm chạm thay vì chờ cuối lượt.
  - **Active Charging Idle (`TickSaleTagIdle`):** khi `0% < fill < 100%`, mặt mực `FLASH_SALE_FILL_EDGE` gợn sáng nhấp nhô mượt + hào quang vàng ấm thở nhẹ (tăng rõ nhẹ khi còn 1 nước tới 100%); tắt sạch ở `0%`, hết SALE và `Reduced Motion`.
  - **100% Activation tách 2 trạng thái tự nhiên:**
    - Còn lượt sau (`wavesRemainingAfter > 0`, ví dụ `2 → 1`): tem phồng `1.34×` + rung áp suất → xả 2 vòng shockwave + 12 sao 360° + giật nảy đàn hồi (**tem giữ nguyên vẹn tại chỗ, không biến mất giả**) → phóng Comet xuống board + flash mở `FLASH SALE!` → rút về `0%` xám với số đợt mới.
    - Đợt cuối cùng (`wavesRemainingAfter == 0`, `1 → 0`): **V1 phồng to `1.42×` + rung dồn → vỡ bùng 10 mảnh vàng rơi trọng lực + 2 vòng sóng + 14 sao** → chuyển ngay sang sprite mới `FLASH_SALE_BODY_BROKEN.png` (Kiểu 2: mẻ góc đáy + vết nứt xám tối, giữ số `0` mờ, Visual ID `FLASH_SALE_BODY_BROKEN`) lắc lư tự nhiên trên đinh ghim. Undo / Restart / qua màn tự khôi phục bản nguyên vẹn.
  - **H2-T4 Threat Zone Borderless (`ProjectedBoardGraphics.cs`):** vòng thử trước khi nghiệm thu A/B bỏ khung viền ngoài trên `BoardZoneGraphic`, giữ slot `BOARD_03` và nền ô T4 Mận Berry Ấm. Quyết định cuối dùng video B có viền ở mục bên dưới.
  - **Gộp Board Warning Animation (`codex/board-warning-animation` → `main`):** đưa `BoardWarningMotion.cs`, `BOARD_03_OUTGOING`, `WarningReviewCapture.cs` và test `CheckBoardWarningMotion` trong `UnitChecks.cs` vào `main` (fade-in 200 ms, fade-out 160 ms, retarget crossfade 100 ms, chuyển nhịp 1,95→3,4 rad/s trong 280 ms, highlight 320 ms một lần khi vào urgent, đồng bộ HUD+Board và Reduced Motion).
  - **ĐÃ KIỂM CHỨNG:** Roslyn Unity `6000.0.80f1` compile sạch `0 errors, 0 warnings` trên cả 4 cấu hình (`Assembly-CSharp` Editor, `Assembly-CSharp` Player, `Assembly-CSharp-Editor`, `SupermarketRush.Checks`). CHƯA KIỂM CHỨNG Unity Play Mode CLI (license exit 198) và GitHub Actions CI sau push.

## Decision Log — Board Warning Animation H2-T4 (Video B)

- 21/12/2026 — ĐÃ DUYỆT video B và merge nhánh `codex/board-warning-animation` (`db889ae`): giữ viền bo tròn cùng nền Mận Berry Ấm từ baseline `9623cd7` của main `9b88792`. Renderer H2-T4 trong `ProjectedBoardGraphics.cs` dùng đúng bản B đã quay. Các thay đổi FLASH SALE cập nhật trên `main` tiếp tục được tích hợp.
- ĐÃ TRIỂN KHAI: fade-in 200 ms, fade-out 160 ms, retarget chuyển vùng mới ngay và viền cũ fade trong 100 ms. Nhịp thở chuyển mượt từ 1,95 sang 3,4 rad/s trong 280 ms, highlight nhẹ 320 ms một lần khi vào trạng thái khẩn cấp. HUD và Board dùng chung urgency/phase. Reduced Motion chuyển ngay, `BOARD_03_OUTGOING` không nhận input.
- ĐÃ KIỂM CHỨNG trên branch `db889ae`: CI run `50809268877` PASS với 27.605 assertions C#, 350 trường hợp layout, chín suite JS; Unity 6000.0.80f1 compile và quay A/B Level 2, 15 ở 390×844, 30 fps. Owner duyệt merge và yêu cầu bỏ qua vòng test lại.

## Decision Log — Main Current Basket Focus

- 21/12/2026 — ĐÃ DUYỆT: Current Basket to hơn nhẹ, viền vàng trắng rõ và glow mềm quanh giỏ; Locked Basket giảm độ tương phản để lùi về thị giác. Giữ bố cục checkout và chữ Play.
- ĐÃ TRIỂN KHAI trên `codex/main-current-focus`: slot Current 26,5% → 27,9% chiều rộng hiển thị (+5,3%), điểm tiếp xúc và bốn slot Locked giữ nguyên. Material rim/halo dùng đúng `MAP_CURRENT_GLOW`; shader Locked giảm contrast thân/bảng số, nhãn và số được làm dịu và trở về màu Current theo crossfade unlock.
- ĐÃ KIỂM CHỨNG: compile Player/runtime Editor/Editor scripts, C# 27.609 assertions (350 layout), countdown 143.103 assertions, chín suite JS. Chụp Unity 6000.0.80f1 runtime thật ở 450×800 cho production Level 1/15/17 và Balanced Level 20 (Super Hard); giữ khoảng hở xe đẩy, ray và giỏ Locked. Play Mode smoke production và Balanced V5.2 đều PASS.

## Decision Log — Năng lượng FLASH SALE theo Shopping List

- 22/12/2026 — ĐÃ DUYỆT thay luật cộng mọi nước. Chỉ match của người chơi với hàng ngoài danh sách hoặc loại đã đủ trước bước match mới tích SALE. Tối đa một điểm cho cả nước. Xem [luật và ví dụ](FLASH_SALE.md).
- Giữ nguyên bố cục và asset. Ô còn thiếu đi tới Shopping List. Tia vàng chỉ chạy từ các ô được core ghi nhận. Bỏ hiệu ứng cộng hưởng SALE từ Shopping List.
- Level 1–3 giữ nguyên. Từ Level 4, kiểm tra lại đường thắng, lượng hàng thực nạp, độ khó và nhịp Rival. Các fixture lịch sử trước cơ chế chuyển vùng vẫn dùng luật theo lượt cũ để đối chiếu. Chưa kiểm chứng cảm giác chơi trên thiết bị.
- ĐÃ TRIỂN KHAI ngày 22/12/2026 trên `codex/flash-sale-charge-check`. Production giữ nguyên Level 1–3, thứ tự và lớp độ khó. Thay ô trên board ở Level 4, 8, 9, 10, 13, 16, 18. Điều chỉnh mục tiêu ở 6 và 13. Level 13 giữ hai đợt nạp, điều chỉnh vùng và lịch Rival theo board mới. Các màn khác giữ cấu hình Rival. Generator dự báo khoảng trống theo ngưỡng năng lượng và đo nhịp bằng lượt thực tế khi nạp.
- ĐÃ KIỂM CHỨNG ngoài Unity. Chín bộ JS và .NET 8 qua kiểm tra với 28.303 assertion core, 350 ca layout, 108 level đầy hàng khi mở và 92.837 assertion Rival Countdown. Đã kiểm tra 28.960 trạng thái Production. Mọi đường thắng từ Level 4–20 có nạp hàng và không qua đợt nạp rỗng. V5.2 Balanced và Scale qua kiểm tra progression 1–50. Chưa chạy Unity Play Mode hoặc thử trên thiết bị ở lần thay đổi này.

## Decision Log — Cân bằng Generator và level theo năng lượng FLASH SALE

- 22/12/2026 — Owner chọn "Theo runtime main": simulator, generator và bot dùng đúng luật của `RuleEngine.Resolve`. Phần dư của lần ghép hoàn thành một loại không tích; tối đa một điểm mỗi nước. Không sửa runtime.
- ĐỀ XUẤT 22/12/2026, nhánh `feature/flash-sale-charge-balance`:
  - `ChargeAnalysis` đo năng lượng trên đồ thị trạng thái đầy đủ;
  - 4 hard gate từ Level 4 (`charge-starved`, `forced-charge-moves`, `charge-grind`, `no-list-sale-choice` từ Level 5);
  - điểm Experience; CLI `v5charge` và `v5tune`.
- Cân bằng lại 47 level trong 3 catalog: Production 10, Balanced 12, Scale 25. Trước có 17 level có SALE trượt gate, sau còn 0. Experience trung bình 64 → 83; lựa chọn List–SALE 50 → 72%; kẹt board 18 → 10%; Casual win giữ 74%.
- Không đổi lớp đo được, chế độ Rival hay thứ tự. Giữ nguyên Level 1–3; L505 và L513 (ví dụ luật); L511 (khóa định dạng đồng hồ hybrid); pack 301–317.
- ĐÃ KIỂM CHỨNG ngoài Unity và trong Unity Expanded Checks, xem [báo cáo](FLASH_SALE_CHARGE_BALANCE_REPORT.md) §6.
- CHƯA KIỂM CHỨNG: Play Mode smoke. Smoke trượt cả trên main `1eb1651` ở bước thoát về Map (điều hướng UI), không do thay đổi này. Chưa playtest người thật.

## Decision Log — Fresh Market: 6 món mới và lịch giới thiệu

- ĐỀ XUẤT 22/12/2026, nhánh `feature/fresh-market-items`, chờ duyệt. Chưa push, chưa merge.
- Import `ITEM_07`–`ITEM_12` (nho, cà rốt, cá, đùi gà, chuối, súp lơ xanh):
  - importer giống ITEM_01, GUID mới, không đụng 6 sprite cũ;
  - ký tự logic nối thêm `GRFDBO` sau `TMCELS`, không đánh số lại; save chỉ lưu id level và nước đi.
- Món mới vào level bằng cách đổi tên một món cũ, nhất quán trên board, Shopping List, Rival target/activateItem và hàng SALE. Mỗi level giữ đúng 4 loại món. Luật không nhìn danh tính món, nên solver và mọi chỉ số giữ nguyên (đo 70 level, 0 khác biệt).
- Lịch chọn sau khi so sánh baseline, giả thuyết trong brief và ba triết lý (thận trọng, cân bằng, chủ động; tìm kiếm có seed):
  - Production: súp lơ #6, cá #9, đùi gà #14, cà rốt #18.
  - Dòng V5.2: nho #14, cà rốt #25, đùi gà #31, chuối #35, cá #40, súp lơ #45.
- Luật lịch:
  - ra mắt ở level Easy yên, không trùng luật mới, không trên Hard;
  - món mới là mục tiêu, có nước ghép mở màn, gặp lại ≥ 2 lần trong 4 level;
  - không ghép cặp dễ nhầm (chuối/phô mai 0,88, đùi gà/trứng 0,71, cá/sữa 0,70, súp lơ/xà lách 0,56, cà rốt/cà chua 0,53);
  - nho (cùng màu nền vùng đỏ) ra mắt và củng cố ở level không Rival.
- Giữ Level 1–3, L505 và các pack.
- Tool: `ItemPlanner`, `SlotSpec.Items`, CLI `v5items`. Check: `ItemChecks`.
- ĐÃ KIỂM CHỨNG: JS, Mono và Unity Expanded Checks.
- CHƯA KIỂM CHỨNG: hình ảnh Play Mode, playtest người thật.
- Xem [báo cáo](FRESH_MARKET_ITEM_SCHEDULE.md).
- 23/12/2026 — 30 level đầu và Generator hành trình (ĐỀ XUẤT, nhánh `feature/first-30-levels`):
  - Run mặc định đổi sang `levels/production_journey_levels.json` (30 level, L904–L930). Level 1–3 giữ nguyên. Brief yêu cầu nằm trong catalog chơi được; việc thay run mặc định là giả định của người thực hiện, chờ chủ dự án xác nhận.
  - V5.0 (20 level) vẫn chơi được: Playtest Catalog > Previous default. Tiến độ `.production` giữ theo số level đã qua; V5.0 có save slot riêng, bắt đầu từ đầu.
  - Generator lập nhịp cảm xúc, lớp độ khó, kiểu Rival và sản phẩm cho cả dải level; dùng chung cho Level 31+.
  - Super Hard luôn có ít nhất hai đợt tranh hàng: một đợt không đủ chiều sâu theo gate V5.2.
  - Không hạ gate, không đổi luật chơi, UI, animation hay asset.
  - ĐÃ KIỂM CHỨNG: JS, Mono, biên dịch Roslyn. CHƯA KIỂM CHỨNG: Unity Expanded Checks và Play Mode (máy thiếu license, exit 198), playtest người thật.
  - Xem [báo cáo](FIRST_30_LEVELS_REPORT.md).
- 23/12/2026 — Item Director: tự chọn sản phẩm cho level tương lai (ĐỀ XUẤT, nhánh `feature/auto-item-planner`):
  - Từ Level 31, thời điểm ra mắt món mới, luân phiên và phối màu do `ItemDirector` quyết định; không còn lịch viết tay. Level đã duyệt chỉ được đọc làm lịch sử.
  - Không đổi luật chơi, solver, gate, UI, asset hay mã sản phẩm. Mã mới luôn nối vào cuối.
  - ĐÃ DUYỆT 23/12/2026: đưa Level 31–50 (L931–L950) vào run mặc định, run dài 50 level (`levels/production_journey_levels.json`, `v5.3-journey-50`). Level 1–30 không đổi, tiến độ cũ giữ nguyên.
  - Khi còn món khó thấy trên nền đỏ chưa ra mắt, kế hoạch bỏ Rival ở một level Easy. Kế hoạch 4–30 không đổi.
  - ĐÃ KIỂM CHỨNG: JS, Mono, Unity Expanded Checks và Play Mode (cả run mặc định 50 level). CHƯA KIỂM CHỨNG: playtest người thật.
  - Xem [Item Director](ITEM_DIRECTOR.md).

## Decision Log — Intro video lần mở đầu (nhánh feature/intro-video)

- 24/12/2026 — ĐÃ ĐƯA LÊN MAIN theo yêu cầu chủ dự án để chơi thử, chờ xác nhận sau khi thử. Người chơi mới xem intro (chữ Skip hiện từ giữa video, theo yêu cầu chủ dự án) rồi biển SALE tách đôi (SA | LE) mở ra thẳng Level 1. Kiểu tách đôi do chủ dự án chọn, thay cho bản lật lên; chủ dự án đã duyệt độ mượt của chuyển cảnh qua clip ngày 24/12/2026. Âm thanh trong game và thiết bị thật vẫn chờ kiểm tra. Người đã có tiến độ vẫn vào Level Map như luồng đã duyệt 11/12/2026.
- Không đổi luật chơi, level, solver, save, nhân vật hay art hiện có. Thêm ID mới `INTRO_VIDEO_01`, `INTRO_SIGN_01`, `INTRO_SKIP_01`, `ANIM_INTRO_SIGN`, `SFX_INTRO_SIGN` và module Unity Video.
- 24/12/2026 — theo góp ý của chủ dự án sau khi thử: bỏ đoạn chạy đến quầy SALE cuối (video còn 23,9 giây); lần đầu vào game không có màn Loading, video là hình đầu tiên; Skip đổi thành nhãn hồng của game; màu video chỉnh sáng và tươi hơn cho khớp game. Đưa lên main theo yêu cầu chủ dự án để chơi thử.
- 28/12/2026 — ĐÃ DUYỆT qua demo: rút video còn 13,9 giây, mở đầu từ cảnh nhân vật chính nhặt quả cà chua (nhánh `feature/intro-short`). Skip vẫn hiện từ giữa video (khoảng 7 giây). Luật, level và chuyển cảnh không đổi.
- CHƯA CHỐT: dấu ✦ của Google Flow và quyền thương mại của video trước khi phát hành.
- 28/12/2026 — ĐÃ DUYỆT, chủ dự án xem clip và yêu cầu đưa lên main (nhánh `feature/intro-loading`). Theo yêu cầu chủ dự án: lần đầu vào game có lại màn Loading, tan dần sang video và tiếng tăng dần để không bất ngờ; bỏ chữ "LOADING... %" trên mọi màn Loading. Thay quyết định 24/12/2026 về việc không có Loading ở lần đầu. [Intro video](INTRO_VIDEO.md)
- Xem [Intro video](INTRO_VIDEO.md).

## Decision Log — Endless Rush: logic (nhánh feature/endless-rush-logic)

- 28/12/2026 — ĐỀ XUẤT: engine Endless Rush theo contract `f88194b`. Dùng lại match, gravity và nước hợp lệ của `RuleEngine`; không đổi Campaign, catalog, generator, UI hay asset.
- Theo yêu cầu chủ dự án: 7x7, T/M/B/O, không tự refill, 4 năng lượng mỗi SALE, tối đa 20 món, raid tối đa 4 ô lẻ báo trước đúng 2 nước, raid trước SALE, hỗ trợ từ kỷ lục OFF.
- ĐỀ XUẤT từ mô phỏng: SALE 20 → 14 món, hàng nạp không tự tạo match, raid đầu ở nước 10 với nhịp 6 → 5 → 4, điểm nhân theo số wave.
- CHƯA KIỂM CHỨNG: playtest người thật. Tích hợp và trạng thái trên main: xem mục "Endless Rush: tích hợp" bên dưới.
- Xem [báo cáo](ENDLESS_RUSH_LOGIC_REPORT.md).

## Decision Log — TUT Level 1 và FLASH SALE (nhánh feature/tutorial)

- 24/12/2026 — ĐƯA LÊN MAIN theo yêu cầu chủ dự án để chơi thử, chờ xác nhận sau khi thử: TUT lần đầu ở Level 1 (cách chơi) và Level 4 (FLASH SALE, level đầu tiên có SALE). Chủ dự án chọn dạy SALE ở nơi SALE xuất hiện, không đổi thứ tự level. Đã xem demo và cho ghép vào game.
- 28/12/2026 — ĐƯA LÊN MAIN theo yêu cầu chủ dự án sau khi xem demo (nhánh `feature/tutorial-rival`). Chủ dự án hỏi vì sao Level 2 có AI lấy đồ mà không có TUT. Thêm bài học ở level đầu tiên có AI: AI báo trước, bàn tay chỉ nước lấy món cần trước, rồi báo AI đã lấy gì. Không đổi luật, board hay lượt.
- Bàn tay `HAND_04` lấy từ Microsoft Fluent Emoji 3D (MIT) theo yêu cầu chủ dự án, thu bề ngang mu bàn tay, giữ ngón trỏ gốc. Các bản tay tự vẽ đã bị loại.
- Làm tối màn hình chỉ dùng cho các bài lần đầu; không khóa thao tác, không đổi luật, board, solver hay save. Shopping List hai món: mỗi món nằm giữa nửa ô của mình.
- CHƯA KIỂM CHỨNG: máy thật và người chơi mới.
- Xem [Tutorial](TUTORIAL_SYSTEM.md).

## Decision Log — Endless Rush (28/12/2026, nhánh feature/endless-rush-visual)
- ĐÃ DUYỆT visual concept: mode Challenge solo high-score, palette teal–orange riêng, register điểm, Flash Sale, board 7×7, warning AI tím 2 / đỏ 1 ngay trên 4 ô riêng lẻ; không nhân vật AI đứng thường trực. Shop–Play–Challenge ở lobby/main; gameplay fullscreen.
- ĐỀ XUẤT unlock khi clear Level 10 (config), best score local lifetime, không giới hạn entry hoặc SALE wave, không timer. Bonus từ kỷ lục trước chưa chốt, không rig RNG.
- Tách UI/VFX và engine thuần C# song song qua contract `Core/EndlessRush/EndlessRushContract.cs` (commit f88194b); giữ nguyên rules/campaign generator. Runtime preview chỉ Editor/Development, không ghi record.
- ĐÃ KIỂM CHỨNG reference 8 safe areas, 392 cell center cases, asset/meta checks; CHƯA KIỂM CHỨNG Unity/engine. Chờ branch logic của Claude và Unity integration QA trước merge. Xem [Endless Rush handoff](ENDLESS_RUSH_VISUAL.md).


### Decision Log — Endless Rush game feel pass 2 (28/12/2026)
- ĐỀ XUẤT: nâng cảm giác combo theo wave thật x2–x7+ (cường độ cap 5), count-up/real score delta/best progress/New Record một lần, charge comet/tag burst/restock theo cột, raid một tay ~0.315–0.630s, stamp hạ có trọng lượng ngoài input-lock. Reuse SFX approved với 2 voice riêng và haptic standard một lần/move nếu bật. Không thêm điểm/charge/timer/AI target/logic từ animation.
- Tách pure feel tuning và frame visual playback; fixture Editor 7 cascade từ một legal swap, không gọi engine/no PlayerPrefs. Visual-only workflow và Unity smoke menu riêng; không sửa Campaign, catalog, generator, shared contract hoặc test core.
- ĐÃ KIỂM CHỨNG Node reference geometry/fixture; C# math/syntax cần workflow mới (xem run đúng head). Unity import và Play Mode đã đạt khi tích hợp (mục dưới); device QA còn pending.

## Decision Log — Endless Rush: tích hợp (28/12/2026, nhánh feature/endless-rush-integration)

- HOÀN THÀNH tích hợp logic (`53102d0`) và visual (`348d4f5`) trên main `013414f`. Chủ dự án yêu cầu đưa lên main khi mọi gate đạt. Contract `f88194b`, luật Campaign, catalog, generator, asset và economy không đổi. Tuning giữ nguyên, `HeadStartPercent` = 0, không ép thời gian.
- ĐÃ KIỂM CHỨNG trong Unity Play Mode bằng `EndlessRushPlaySmoke`: engine thật, chạm qua EventSystem, nhiều ván đến Game Over, 7 cascade thật, raid và SALE cùng lượt, SALE cứu board hết nước, cứu trọn 4 ô, kỷ lục, Retry, thoát game vào lại, pause, đổi kích thước giữa nước, 7 cỡ màn hình, rồi một nước Campaign khớp engine Campaign.
- Sửa khi tích hợp: món đang đổi chỗ bị ô bên cạnh che; bài hướng dẫn đóng bằng Back bị lặp lại (bài SALE lặp sau mỗi nước); ván đầu tiên treo NEW RECORD từ điểm đầu; chế độ đang khóa vẫn mở PREVIEW trong Editor; icon Play của lobby thiếu glyph; thanh Shop–Play–Challenge lơ lửng trên màn hình dài; NEW RECORD che điểm cộng; chữ khóa đè bảng BEST; tiếng nạp năng lượng cắt tiếng phá kỷ lục; ô cảnh báo đã trống được làm dịu lại.
- Trong Editor/Development, `endlessDeveloperUnlock` bật sẵn để chơi thử ngay. Bản release vẫn mở sau khi qua Level 10 (ĐỀ XUẤT).
- CHƯA KIỂM CHỨNG: máy thật (fps, rung, nghe SFX) và cảm giác của người chơi thật. Tuning vẫn là ĐỀ XUẤT cho tới khi playtest.
- Xem [visual và tích hợp](ENDLESS_RUSH_VISUAL.md), [logic và cân bằng](ENDLESS_RUSH_LOGIC_REPORT.md).

## Decision Log — Cảnh báo từng ô kiểu Challenge cho Campaign (28/12/2026, nhánh feature/campaign-cell-warning)

- ĐÃ DUYỆT hướng hình (chủ dự án chọn bản B và gửi hình concept Endless Rush làm chuẩn): mỗi ô Rival sắp lấy có khung neon riêng và số nước còn lại, tím chuyển đỏ khi còn 1 nước. Thay viền liền vùng H2-T4 (video B, 21/12/2026). Chủ dự án duyệt bản dựng sau khi xem clip và yêu cầu đưa lên main ngày 28/12/2026.
- Chỉ đổi trình bày. Vùng cảnh báo, countdown, timer, retarget, cách Rival lấy hàng, catalog và generator không đổi. `RivalCountdownDisplay` quyết định ô nào, số mấy và khi nào gấp; tag HUD_04, khuôn mặt và ô cùng dùng một phép tính.
- Đợt có đồng hồ: số trên ô là số nước còn được bảo đảm, giây vẫn ở HUD_04, ô đổi đỏ cùng lúc với HUD_04 (≤ 3 giây hoặc đã hết giờ). True timer không còn nước bảo đảm hiện `!`, không bịa số.
- Ô trong vùng đã SOLD OUT mờ đi ngay khi dấu đóng xuống và sáng lại khi SALE lấp hàng. Nhịp thở theo Endless Rush (4,5 → 8 rad/s), HUD_04 cùng nhịp; Reduced Motion đứng yên.
- Bài hướng dẫn Level 2: lớp tối chừa cả con số trên góc ô.
- ĐÃ KIỂM CHỨNG: Expanded Checks (175.023 kiểm tra countdown trên 158 level và 27.427 trạng thái Production), Play Mode smoke của ba catalog Campaign (thêm bước so số trên ô với engine), smoke TUT, smoke Endless Rush trên bản đã ghép main `4b1b8f5`, ảnh thật ở 390×844, 320×568 và 768×1024.
- CHƯA KIỂM CHỨNG: máy thật và người chơi thật.

## Decision Log — Icon booster (28/12/2026, nhánh feature/booster-icons)
- ĐÃ DUYỆT (chủ dự án): bỏ Bom, thay bằng Quay lại 1 nước (Undo). Icon Undo dùng phương án A, mũi tên quay đầu. Đảo hàng giữ nguyên icon hai mũi tên vòng ban đầu (chủ dự án chọn, không dùng bản mũi tên bắt chéo). Thứ tự trái sang phải: **Quay lại (`HUD_14`), Đảo hàng (`HUD_15`), Búa (`HUD_16`)**.
- ĐÃ TRIỂN KHAI: chỉ đổi `HUD_14` và `HUD_16`, `HUD_15` giữ nguyên file. ID vẫn là vị trí ô, giữ GUID, import settings, layout và code. Hình Búa giữ nguyên file, chỉ đổi ô.
- CHƯA LÀM: cả ba nút vẫn inactive, chưa có logic, số lượt dùng, unlock hay analytics. Luật của từng booster là ĐỀ XUẤT, chưa chốt. Mọi level vẫn phải thắng được không cần booster.
- ĐÃ KIỂM CHỨNG: Unity 6000.0.80f1 Play Mode, Level 5 ở 390×844 và 768×1024, ba sprite load đúng ô và không có lỗi console (chụp khi `HUD_15` còn là bản mũi tên bắt chéo; sau đó trả về đúng file gốc). Các bộ test JS đạt. Chưa xem trên máy thật.

## Decision Log — Logic booster và mở khóa (28/12/2026, nhánh feature/boosters)
- ĐÃ DUYỆT (chủ dự án): mở khóa lần lượt từ trái qua phải, Quay lại ở Level 6, Đảo hàng ở Level 12, Búa ở Level 21. Mỗi loại tặng 2 lượt, một cho TUT và một để dùng thật. Ba level này không trùng TUT, món mới, cơ chế mới hay level Hard.
- ĐỀ XUẤT, đã code chờ chơi thử: luật chi tiết của từng booster, dùng Quay lại ở màn thua (giữ Win Streak), hoàn lượt khi quay lại qua một booster khác, Búa từ chối nếu làm hết nước đi, Đảo hàng luôn còn đường thắng.
- CHƯA CHỐT: nguồn lượt sau khi hết 2 lượt tặng. TUT ba booster: xem mục dưới.
- ĐÃ KIỂM CHỨNG: core checks, Expanded Checks và Play Mode smoke trong Unity 6000.0.80f1. CHƯA KIỂM CHỨNG: máy thật và người chơi thật.
- Không đổi level, catalog, generator, solver hay luật nước đi. Xem [Booster](BOOSTERS.md).

## Decision Log — TUT ba booster (28/12/2026, nhánh feature/boosters)
- ĐÃ DUYỆT (chủ dự án): mỗi booster có TUT và một lượt dùng thử ở level mở. Riêng Undo đi trước một nước theo bàn tay, rồi bàn tay mới chỉ vào nút Undo.
- ĐỀ XUẤT, đã code chờ chơi thử: chữ của từng bước, thêm bước giới thiệu nút mới, bàn tay thôi nhắc sau ba nước không dùng, Level 21 chỉ vào món cần lấy được nhiều nhất và còn đường thắng.
- ĐÃ KIỂM CHỨNG: core checks và Play Mode smoke ba bài học trong Unity 6000.0.80f1. CHƯA KIỂM CHỨNG: máy thật và người chơi mới.
- Không đổi luật, board, level, catalog hay thứ tự level. Xem [Tutorial](TUTORIAL_SYSTEM.md).
- 28/12/2026: ĐƯA LÊN MAIN theo yêu cầu chủ dự án để chơi thử: icon, logic, trạng thái khóa và TUT ba booster. Luật chi tiết và chữ TUT vẫn là ĐỀ XUẤT cho tới khi chủ dự án xác nhận.

## Decision Log — Endless Rush visual parity (29/12/2026, nhánh `fix/endless-rush-visual-parity`, chờ review PR)
- ĐÃ TRIỂN KHAI: fix toàn diện visual Endless Rush theo 3 bộ ảnh demo duyệt trên simulator Punch Hole Left 1080×2340 mà không sửa core logic, contract, save, unlock hay bất kỳ màn hình/asset nào của Campaign.
- Bổ sung 15 sprite 3D riêng mang tiền tố `ER_` (plaque lobby, card BEST SCORE có vòm trên, card modal 9-slice, ribbon modal đỏ-cam, ribbon NEW RECORD có vương miện/nguyệt quế, nút kem 9-slice, nút vuông icon, lòng score/track 9-slice, fill vàng 9-slice, crown, mũi tên tutorial, tab/icon nav sạch) và nâng cấp skin 256×256 + bóng tiếp xúc item + vệt tím Raid + banner 3D `VFX_SALE_SWEEP_TEXT`.
- Sửa các lỗi P0: triệt tiêu góc teal thừa ở mép trên board frame (`ER_BOARD_OPAQUE_WELL` thu vào `0.076..0.924`), gom chặt cụm Header–HUD–Board và cân đối xứng Register–Flash Sale theo opaque bounds, đưa dim modal ra toàn Canvas phủ kín notch/home bar, thay chữ rỗng `LEAVE RUN?`/`SETTINGS` bằng ribbon 3D đồng nhất toàn hệ modal, chuẩn hóa Lobby BEST SCORE (không cắt border, vừa cả 6 chữ số) và tab Challenge không còn vết tím thừa.
- ĐÃ KIỂM CHỨNG trên Unity 6000.0.80f1: `EndlessRushPlaySmoke` PASS (241 nước thật, 2 session, 8 cỡ màn hình, 392 hitbox, 7-wave cascade, Campaign Level 13, `EndlessRushVisualSmoke`); chụp đối chiếu trước–sau đủ trạng thái ở 1080×2340 Punch Hole Left + 6 cỡ màn phụ + Campaign Map/Level 4.
- CHƯA KIỂM CHỨNG: thiết bị vật lý Android/iOS và GitHub Actions CI Node/dotnet (chạy khi mở PR). Chờ chủ dự án duyệt PR trước khi merge `main`. Xem [ENDLESS_RUSH_VISUAL.md](ENDLESS_RUSH_VISUAL.md).


## Decision Log — Coin và Challenge (29/12/2026)
- ĐÃ DUYỆT (chủ dự án): làm phần Campaign trước, gồm ví, thưởng thắng, revive, mua booster và nút x2 bằng quảng cáo; chưa gắn SDK. Bộ số Campaign dưới đây dùng để chơi thử, chỉnh lại sau nếu cần.
- ĐÃ TRIỂN KHAI, chờ chơi thử: một loại coin, bắt đầu 150; thắng lần đầu 10/15/30/50 theo độ khó, +5 khi chuỗi thắng từ 3; revive 150, Quay lại 60, Đảo hàng 100, Búa 100.
- Chủ dự án yêu cầu tính quảng cáo x2 coin khi thắng (29/12/2026). ĐÃ TRIỂN KHAI: nút x2 từ Level 5, chạy quảng cáo giả trong Editor và development build, ẩn ở bản release tới khi có SDK. Chưa có revive bằng quảng cáo. Thưởng thắng đã giảm từ 10/20/40/70 để bù cho x2.
- ĐÃ TRIỂN KHAI, chờ chơi thử: revive trả về board gần nhất còn thắng được và chỉ một nước đúng, một lần mỗi ván, giữ Win Streak, đồng hồ Rival bắt đầu lại. Không bán revive khi chỉ còn cách về đầu level, vì Retry free cho đúng board đó. Undo ở màn thua mờ đi khi lùi một nước vẫn thua, trừ khi còn lượt Đảo hàng.
- Coin chỉ dùng ở run mặc định. Không đổi level, catalog, generator, solver hay luật nước đi; mọi level vẫn thắng được không cần coin hay booster.
- ĐỀ XUẤT, chưa code: Challenge có 3 ván free mỗi ngày, sau đó 20 coin một ván. Điểm mọi ván trong ngày cộng dồn vào thanh thưởng tối đa 320 coin. Không đặt cược, không thưởng ngẫu nhiên, coin không đổi ra ngoài game.
- ĐÃ KIỂM CHỨNG: Unity 6000.0.80f1, trên bản ghép với `535acd7`: Expanded Checks (gồm 1.255 kiểm tra coin), `CoinSmoke` ở 390×844, 768×1024 và 360×640 (Reduced Motion), smoke của ba catalog Campaign, booster, TUT và Endless Rush. Các bộ test JS và bộ .NET chính đạt trên máy; `tests/endless-feel` chờ CI. Bot trên engine thật (`tools/coin-economy`): đạt 8 trong 9 mục tiêu cân bằng. Mục trượt: người xem hết quảng cáo đủ tiền cho 96% số lần revive chỉ với Campaign, mục tiêu tối đa 95%.
- CHƯA KIỂM CHỨNG: máy thật, quảng cáo thật, người chơi thật, và policy với bộ phận phát hành hoặc pháp chế.
- CHƯA CHỐT: thanh thưởng và vé Challenge, chỗ tiêu coin sau Level 50, SDK quảng cáo, quảng cáo trong Challenge, bán coin. Xem [Coin](COIN_ECONOMY.md).
- 29/12/2026: ĐƯA LÊN MAIN theo yêu cầu chủ dự án để chơi thử. Bộ số và các luật ở trên vẫn chờ nhận xét sau khi chơi.

## Decision Log — Shared Bottom Navigation Redesign (29/12/2026)
- ĐÃ DUYỆT VÀ TRIỂN KHAI (chủ dự án chốt từ demo): thống nhất thanh Footer dùng chung **Basic 1 (Clean Divider Bar) • P5 Adaptive Theme** cho cả Home (`MobilePrototype.LevelMap.cs`) và Challenge (`MobilePrototype.EndlessRush.cs`) qua `MobilePrototype.BottomNav.cs` (`SharedNavHeightRatio = 0.182f`).
- Ba tab bằng nhau **Shop — Home — Challenge** (đổi nhãn tab giữa từ `Play` thành `Home`, tách nút CTA `MAP_PLAY` lên trên thanh footer để hết nhảy layout và không trùng 2 chữ `PLAY` ở Endless Rush). Màu sắc thích ứng theo màn hình: Home tím mận hồng ấm (`#733282 → #411652`, viền `#FFC8DE`), Challenge xanh teal đậm (`#0D8280 → #05474A`, viền `#FFE28A`).
- Bổ sung 3 sprite icon 512×512 RGBA trong suốt mới (3D Clay không viền 2D, không bake chữ, giữ toàn bộ ID cũ và smoke test IDs — cập nhật bộ chủ dự án chốt 29/12/2026): `NAV_ICON_SHOP_01` (Hộp quà hồng dâu nơ vàng + xu vàng 3D), `NAV_ICON_HOME_01` (Nhà mái vàng mật ong 3D), `NAV_ICON_CHALLENGE_01` (Vương miện vàng 3D gắn ngọc ruby/teal).
- CHƯA KIỂM CHỨNG: Unity Play Mode smoke (`EndlessRushPlaySmoke`) và kiểm tra mắt thực tế trong Unity Editor / thiết bị thật.



## Decision Log — Endless Rush Lobby nhân vật A (29/12/2026)
- ĐÃ DUYỆT: chủ dự án chọn option A (nữ chính phiên bản thể thao teal–cam, bỏ xe đẩy, giơ tay sẵn sàng phá kỷ lục), nhằm tránh cart đè quầy và tạo nét riêng với Home. Chỉ thay foreground Lobby Endless Rush bằng `ER_LOBBY_HERO_SPORT_01`; giữ nguyên mọi phần UI khác, nav shared hiện hành, core và Campaign. Xem [visual handoff](ENDLESS_RUSH_VISUAL.md).
- CHƯA KIỂM CHỨNG mắt trong Unity: cần capture đúng HEAD ở Punch Hole Left và tỉ lệ phụ để kiểm chân/scale/chừa quầy.

## Decision Log — Endless Rush Lobby (29/12/2026)
- Chủ dự án yêu cầu đưa nhân vật A lại gần và đặt chân trên sàn. Tăng khung ngang từ 42% lên 48,3%, hạ chân 3,4% chiều cao an toàn, gắn bóng sàn và bóng từng giày vào cùng khung giữ tỉ lệ. Giữ nguyên quầy, điểm, Home và gameplay. Chờ xem ảnh Unity thực tế.

## Decision Log — Lobby Endless Rush, 29/12/2026
- Quy đổi bóng giày phải từ Inspector Play Mode (Punch Hole Left 1080×2340) sang anchor theo sprite. Nâng cụm nhân vật và bóng 1,4% chiều cao content để mũi giày tránh vòm Best Score. Chờ đối chiếu ảnh Unity.

## Decision Log — Endless Rush HUD (29/12/2026)
- Thử thu cụm điểm và Flash Sale còn 85% trên điện thoại dài, chuyển dần tới 89% cho 9:16 để giữ chữ dễ đọc. Giữ nguyên board, thanh thông tin, kích thước title và logic. Chờ đánh giá ảnh Unity.

## Decision Log — Endless Rush, 29/12/2026
- Nâng đồng bộ title, HUD, thanh thông tin, FX và board tối đa 3,2% chiều cao an toàn theo chỗ trống dưới Settings sau khi thu HUD. Giữ kích thước, khoảng cách nội bộ và logic. Cần xác nhận trên Unity.

## Decision Log — Endless Rush Inspector (29/12/2026)
- Theo 5 ảnh chủ dự án chỉnh Play Mode, nâng header, register, sale, board, footer pill thêm 59 đơn vị Canvas tại 1080×2340, tương đương 2,94992% chiều cao an toàn. FX bám theo board. Settings đứng yên. Giảm phần nâng thêm về 0 trên màn 9:16. Chờ kiểm tra Unity.

## Decision Log — Rà soát toàn bộ art cắt nền & tinh chỉnh Footer (31/12/2026)
- ĐÃ TRIỂN KHAI theo yêu cầu rà soát toàn bộ art bị cắt vát, dính viền nền, răng cưa và lỗi viền trắng footer (giữ nguyên toàn bộ Stable Visual ID, `.meta` GUID, `BOARD_SOLD_OUT_*`, biểu cảm nhân vật và các asset gốc đã sạch như `HUD_09`, `UI_BUTTON_HOME`, `UI_BUTTON_CLOSE`, `BOOSTER_COUNT_01`, `ITEM_01..12`):
  - **Footer (`MobilePrototype.BottomNav.cs` + `NAV_ICON_SHOP_01`, `NAV_ICON_HOME_01`, `NAV_ICON_CHALLENGE_01`):** bỏ viền trắng sticker gây vỡ khi thu nhỏ, tăng tỷ lệ icon, bật MipMap + Trilinear; đổi `NAV_TOP_RIM` sang viền dịu đồng tông nền (bỏ dải hồng sáng gây xung đột với `ACTIVE_LINE`), bo tròn thanh `ACTIVE_LINE`.
  - **Home UI (`MAIN_PLAY_01`, `MAIN_SETTINGS_01`, `UI_COIN_01`, `MAIN_LOGO_01`, `HUD_08` + `MobilePrototype.LevelMap.cs`):** dựng lại `MAIN_PLAY_01` (840×360, hết cắt đỉnh và hết viền tím thừa), `MAIN_SETTINGS_01` (512×512, hết vỡ và hết viền xanh lệch), `UI_COIN_01` (512×512 xu vàng 3D Clay); tẩy sạch vết mờ dưới tia vàng trên `HUD_08` và dùng bản logo 3D sạch đồng nhất cho `MAIN_LOGO_01` (hết viền bụi cây/nền trời) kèm cân lại chiều cao `mapLogo` (`0.210f * mapWidth`).
  - **14 Avatar thi đấu (`CHAR_01`, `CHAR_01_P02..P07`, `CHAR_02`, `CHAR_02_R02..R07`):** nâng lên 512×512 đồng bộ đường kính hai bên VS, giữ nguyên 100% khuôn mặt/biểu cảm/bàn tay/lô cuốn tóc, thay vòng viền hồng/tím 3D mượt hết răng cưa 1-bit và hết cắt đỉnh, xóa mảng tím thừa giữa hai tia vàng trên `CHAR_01_P06`.
  - **4 Pose nhân vật Home (`MAIN_CHAR_IDLE`, `MAIN_CHAR_LOSE`, `MAIN_CHAR_WIN`, `MAIN_CHAR_WIN_STREAK`):** khử răng cưa và tẩy màu nền chỉ ở biên silhouette (giữ nguyên kích thước 360×425 và chi tiết bên trong).
- ĐÃ KIỂM CHỨNG: kiểm tra tự động PNG/alpha/biên ảnh + 0 trùng/đổi GUID `.meta` trên 26 asset sửa đổi, kiểm tra mắt toàn bộ bảng đối chiếu Before/After, và biên dịch Roslyn Unity `6000.0.80f1` (`csc.dll`) đạt 0 lỗi cho `Assembly-CSharp` (Player & Editor+Dev) và `Assembly-CSharp-Editor`.
- CHƯA KIỂM CHỨNG: Unity Editor Play Mode trực quan, thiết bị vật lý Android/iOS và các bộ test JS/Play Mode smoke. Chờ chủ dự án kiểm tra mắt trong Unity trước khi chốt.
