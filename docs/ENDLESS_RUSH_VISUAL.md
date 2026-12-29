# Endless Rush — Visual & integration handoff (28/12/2026)

Trạng thái: **visual concept đã được chủ dự án duyệt**, mã Unity UI/VFX đã tích hợp với engine thật và đạt Unity Play Mode ngày 28/12/2026 (xem "Pass 3" ở cuối); máy thật và người chơi thật còn chờ. Các mục dưới ghi theo thời điểm viết ở nhánh visual. Base main `013414ffdf3442e7aeb4bbfec89d2409219ca0e5`, contract chung `f88194bb6cc1e52379be4934b88baad505a5fe03`.

## Phân chia nhánh

- `feature/endless-rush-visual`: MobilePrototype.EndlessRush, EndlessRushPointer, 2 hook nhỏ Main/Map, ER sprites/meta, docs, visual checks.
- `feature/endless-rush-logic`: Claude, từ **contract commit**, chỉ engine thuần C# trong Core/EndlessRush + tests và adapter đăng ký factory. Không sửa interface hoặc file visual.
- Nối hai nhánh trên branch tích hợp sau khi test cả hai; không sửa hoặc thay thế campaign RuleEngine, catalog, generator, main level saves.

## Hành trình & visual

1. Main: giữ nút Play trung tâm, Shop trái, Challenge phải; Challenge mở lobby. Shop vẫn là art placeholder của dự án (không xây store).
2. Lobby: ENDLESS RUSH, hero, Best Score, nút Play, Shop–Play–Challenge. Vùng màu teal/orange độc lập campaign. **ĐỀ XUẤT** mở sau khi clear Level 10 (Inspector `endlessUnlockAfterLevel` để tune); không lịch sự kiện hay reset best score; không giả lập người chơi. Nếu engine chưa đăng ký, bản release không cho vào gameplay; Editor/Development có PREVIEW UI không cần unlock, không chơi logic giả hoặc lưu record.
3. Game: 7x7, 4 món T/M/B/O lấy asset Git; register hiển thị score, record-progress, best; tag FLASH SALE + charge x/y. Board square, safe-area + content aspect 9:16; không list, timer, VS, AI standing, boosters hoặc nav trong gameplay. Tap hai ô kề hoặc swipe; chỉ delegate tới engine.
4. Tutorial modal lần đầu: cảnh báo tím 2 nước → đỏ 1 nước; popup SALE khi bắt đầu tích charge. PlayerPrefs độc lập `rush.endless.tutorial.v1` và `rush.endless.sale-tutorial.v1`. Không ghi khi preview.
5. Warning trên đúng tọa độ `RaidCells`, không tự chọn mục tiêu, không di chuyển cảnh báo sau gravity. Badge 2/1 và pulse màu tím/đỏ; reduced-motion hiện tĩnh.
6. Animation thứ tự frame thật: swap, match shrink + spark/COMBO, gravity theo Motions, một tay purple sleeve vào/ra từng món thật bị lấy, FLASH SALE sweep + hàng rơi, dấu SOLD OUT ổn định. Không dùng animation quyết rule. Combo score lấy từ snapshot, không tự tính điểm. Dấu mất khi ô có hàng lại. Input khóa trong resolve, popup hoặc pause; không ép thời gian.
7. Result: No Moves/Sold Out hoặc New Record tùy lý do thực, score, best, progress, Try Again, Home về Challenge. Best score chỉ lưu score thật khi move accepted ổn định, key `rush.endless.best.v1`; không viết save của Journey.

## Contract cần dùng đúng

`Core/EndlessRush/EndlessRushContract.cs`. Board row-major 0..48, top-left = 0; char '.' trống.
`IEndlessRushSession.TrySwap(from,to)` trả `EndlessMove`; `Current` và `Final` là state ổn định. Invalid swap không thay đổi state/RNG và không có frame.
`EndlessFrame.After` là trạng thái SAU frame; `Cells` là tọa độ tác động thật; `Combo` là số wave player (0 nếu nguồn khác). Gravity Motions từ ô trước gravity → ô sau gravity. Raid Cells chỉ những món thực bị lấy; Sale Cells chỉ actual refill. Frame Stable cuối có warning/countdown mới và terminal state. Model bất biến/read-only.

Adapter Claude: tạo file riêng (ví dụ `unity/Assets/Scripts/UI/EndlessRushLogicBinding.cs`), dùng `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]`; đăng ký `EndlessRushProvider.Create = (seed,bestAtStart) => new ...`. Không thêm compile-time dependency vào MobilePrototype. 
Default balance đề xuất: đúng 4 valid moves/SALE, tối đa 20 món/wave, vô hạn wave; raid 4 ô lẻ, cảnh báo đúng 2 valid moves, không retarget, raid trước sale, không auto refill, không timer. Mọi ô trống đều refill được. CLAUDE nghiên cứu balance, score combo, seed và game-over; không rig RNG, bonus từ record chưa chốt (default OFF).

## Danh mục art / stable IDs

| ID mới | Binding |
|---|---|
| ER_BG_01 | sprite nền riêng, cover full canvas |
| ER_HUD_SCORE_01 | register trống, TMP score/best và progress động |
| ER_BOARD_FRAME_01 | viền tray vuông, grid 7x7 |
| ER_CELL_Rxx_Cxx | ID từng ô, 1-based ID hiển thị, engine index 0-based |
| ER_SCORE / ER_BEST / ER_RECORD_TRACK / ER_RECORD_FILL / ER_NEW_RECORD | HUD thực |
| ER_SALE_TAG / ER_SALE_SEG_N / ER_SALE_COUNT | charge thực |
| ER_CELL_EDGE / ER_COUNT_BADGE | cảnh báo, independent tile |
| ER_MATCH_SPARK / ER_GRAVITY_ITEM / ER_RAID_HAND / ER_RAID_CARGO / ER_SALE_DROP / ER_SALE_SWEEP | frame animation |
| ER_NAV_* / ER_LOBBY_* / ER_TUT_* / ER_RESULT_* | flow visual |

Existing art: ITEM_01, ITEM_02, ITEM_11, ITEM_12, HAND_02, BOARD_SOLD_OUT_01, FLASH_SALE_BODY_GOLD, FX_COMBO, VFX_SALE_SPARKLE, MAIN_CHAR_IDLE/LOSE/WIN, MAIN_NAV_01, MAIN_SHOP_01, MAIN_CHALLENGE_01, UI_BUTTON_PRIMARY, MAIN_SETTINGS_01. Existing assets không đổi. SFX reuse campaign swap/invalid/match/grab/combo/soldout; không có soundtrack mới.

## Nghiệm thu

- ĐÃ KIỂM CHỨNG standalone: `node tests/endless-rush-visual.test.mjs` — 8 safe-area case, 392 ánh xạ tâm cell, 4 tọa độ mock cố định, kiểm file sprite/meta; đây chỉ là reference geometry & asset checks, không phải Unity compilation.
- CHƯA KIỂM CHỨNG Unity (môi trường hiện tại không có Unity Editor/.NET compiler): mở project Unity 6000.0.80f1, kiểm compile/import 3 sprites và TMP, không missing reference. Trên Editor: mở Main → Challenge → PREVIEW UI → GOT IT → NEXT VISUAL STATE, rà normal, 2 tím, 1 đỏ, raid, sale, combo, result. Preview là fixture hình ảnh, không có real swap hoặc record persistence.
- Sau adapter: tick `endlessDeveloperUnlock` Inspector (Editor/Development only) để Play ngay. Test tap/swipe invalid, pause/resume/back, overlay, restart, Home/Play tab, stage 2→1 rồi raid đúng 4 ô, Sale cùng lượt raid và refill stamp, record và reduced motion.
- Device QA 320×568, 390×844, 412×915, 768×1024, inset notch/home bar: không clip header/board, 49 ô vuông đúng hit target, thử đổi aspect giữa animation. Cần tune art HUD, motion timing bằng Play Mode và mắt chủ dự án; mockup không phải ảnh capture Unity.
- Chạy Expanded Unit Checks, Play Mode Smoke (Production, V5.0, Balanced), toàn bộ CI core on exact integration HEAD; kiểm Level 1 tutorial, L4 sale, L6, map Play, win/lose/retry/navigation/save không đổi. Chưa merge main khi chưa qua gate.

## Pass 2 — Game Feel & QA (28/12/2026, visual branch)

**ĐỀ XUẤT tuning để Play Mode review**, không thay đổi contract/framework logic. Dựa trên sprite / SFX đã có của Supermarket Rush, không thêm nhạc hay đổi asset Campaign.

| Event | Feedback đã implement |
|---|---|
| Swap / invalid | Swap ease-out 125ms, invalid lắc 160ms, không đổi turn/score/charge; không khóa input vì invalid. |
| Match / combo | Pop + shrink, gold face hit và spark tại đúng các ô match; x2–x7/... caption lấy **wave thật**, tăng pitch/pop/scale theo tier 1–5, cap độ mạnh chứ không cap con số. |
| Score / record | Count-up bằng delta snapshot, tween tối đa 380ms, +điểm thật riêng trên register, best bar theo kỷ lục đầu run; badge New Record kích đúng một lần khi count-up vượt best. Không chặn thao tác để đợi effect. |
| Cảnh báo | Tím 2 lượt / đỏ 1 lượt, viền + tint trong slot, badge rõ, vẫn ưu tiên chỉ báo ô được chọn độc lập. Không retarget từ presentation. |
| Raid | Một tay purple sleeve xuất hiện, quét nhanh qua actual taken cells (~315–630ms cho 1–4 món), mỗi món bay ra khỏi board, không trừ điểm giả; một cue/haptic. Raid frame rỗng (cứu cả 4) hiện NICE SAVE, không có tay/điểm giả. |
| Sale | Charge comet theo snapshot có tăng charge, bar segment đúng số thực (tối đa 8 segment nếu cấu hình lớn); tag nổ glow khi **Sale frame** có thật; sweep, streak và drop từ trên theo cột, hàng thấp chạm trước, stamp chỉ mất khi hàng đến. Sau frame hiện đúng số charge thật; không broken remnant vì wave vô hạn. |
| Sold Out | Stamp mới rơi/nén nhẹ có staggering theo hàng (~280ms), chạy ngoài input lock khi stable; snap effect cũ trước nước tiếp theo, không đóng dấu khoảng trống tạm giữa cascade. |
| Âm thanh / haptic | Reuse SFX_01/02/03/04/05/07/08/09/10 hiện hữu; local 2 audio voices độc lập Campaign, pitch/gain theo event, sound off tắt ngay; rung chuẩn platform chỉ 1 event đáng kể/move nếu bật Vibration. Reduced Motion snap item nhưng giữ thông tin, caption tĩnh và cue gộp. |
| An toàn & performance | Pool sprite VFX (giữ tối đa 96 image rảnh, số đang dùng phụ thuộc frame), effect không raycast; pause / focus ngừng animation/audio; resize cancel gesture và fast-forward về đúng frame snapshot, không resolve lại logic. |

Mã mới: `Presentation/EndlessRushFeel.cs` là tuning pure C#; `UI/MobilePrototype.EndlessRushFeel.cs` là visual frame player. Contract giữ nguyên commit f88194b; engine Claude có thể merge riêng mà không sửa luật. Haptic là standard Handheld.Vibrate, cần đo cảm giác máy thật, không tuyên bố haptic custom mức nhẹ/mạnh.

### Review & kiểm chứng
- PREVIEW UI trong Editor/Development (Inspector `endlessForceVisualPreview` nếu engine đã sẵn sàng). Normal → tím 2 → đỏ 1 → Raid 4 món + gravity → Sale refill → **7x SAMPLE** (board fixture mới, một swap hợp lệ chạy 7 cascade thực sự, test xác nhận union match mỗi wave). Điểm sample 4,380→5,250, charge 0→1; chỉ visual fixture không lưu best, không gọi production engine. Kết thúc là result sample.
- `node tests/endless-rush-visual.test.mjs`: 8 safe-area, 392 center hits, exact 7-wave fixture, target/stamp asset manifest và ranh giới visual/logic.
- `cd tests/endless-feel && dotnet run --project EndlessRush.FeelChecks.csproj --configuration Release -- <absolute-repo-root>`: test actual C# feel math, contract bất biến, Roslyn syntax ở Release/Editor/Development. Workflow **Endless Rush visual checks** chạy độc lập Core CI. Không thay thế compile Unity uGUI.
- Unity **Play Mode**, Main Map hoặc Challenge lobby → menu **Supermarket Rush > Endless Rush > Run visual fixture smoke (Play Mode)**. Giữ Game View focus. Editor smoke check 49 cell, cảnh báo đúng tọa độ, Raid & Sale quantity, cả x2..x7, điểm 5250, record, result, 2 motion mode, không ghi PlayerPrefs. Menu là test script mới chưa chạy Unity trong môi trường hiện tại.
- Chưa có Unity Editor/device thực ở workspace. Cần xem mắt: chữ combo không che hàng, HUD score/record không overlap, rung và timing trên máy nhỏ, SFX nghe đủ rõ, frame rate/pool trên thiết bị. Không tuyên bố Unity build/flow gameplay engine đã pass trước tích hợp.

## Pass 3 — Tích hợp engine thật (28/12/2026, feature/endless-rush-integration)

Không bỏ hay đơn giản hóa hiệu ứng nào của pass 1–2. Chỉ sửa lỗi thấy được khi chơi với engine thật:

| Lỗi | Sửa |
|---|---|
| Khi swap, một món trượt xuống dưới ô bên cạnh và biến mất tới cuối animation | Hai món swap vẽ ở lớp FX (`ER_SWAP_ITEM`), cùng thời lượng và easing |
| Đóng hướng dẫn bằng Back không được ghi nhớ; bài SALE hiện lại sau mỗi nước | Đóng cách nào cũng tính là đã xem |
| Ván đầu tiên (chưa có kỷ lục) treo NEW RECORD từ match đầu | Badge chỉ khi có kỷ lục để phá; ván đầu ăn mừng ở màn kết quả |
| Editor/Development: chế độ đang khóa lại mở bản PREVIEW | PREVIEW chỉ khi thiếu engine hoặc bật `endlessForceVisualPreview` |
| Font không có glyph `▶` ở tab Play | Sprite vẽ một lần (`ER_NAV_PLAY_ICON`) |
| Thanh Shop–Play–Challenge của lobby không chạm đáy trên màn hình dài | Cùng công thức với Map, có phần nền tràn (`ER_NAV_BLEED`) |
| NEW RECORD che điểm cộng; dòng "Clear Level 10" đè bảng BEST và lặp chữ trên nút | Thu badge về bên trái; bỏ dòng lặp |
| Tiếng nạp năng lượng cắt ngang tiếng phá kỷ lục (cùng audio voice) | Nhường khi voice đang phát |
| Ô cảnh báo đã trống vẫn đỏ rực như còn hàng để mất | Viền và số đếm dịu lại, vẫn đọc được; sáng lại nếu SALE nạp hàng vào ô |

Kiểm thử trong Unity (không `-nographics`, không `-quit`):

```
Unity -batchmode -projectPath <unity> -executeMethod SupermarketRush.EditorTools.EndlessRushPlaySmoke.Run [-erPart first|story|screens] [-erShots <thư mục>] -logFile <log>
```

Bài này chơi bằng input qua EventSystem và engine đã đăng ký, so từng ô trên màn hình với engine sau mỗi nước, và chạy luôn visual fixture smoke. Ba phần độc lập nhau. Cũng có trong menu **Supermarket Rush > Endless Rush**.

Đo trên PC, 390x844: 7 cascade 3,2 giây ở 60 fps, khung chậm nhất dưới 19 ms; khóa input trung vị 0,56 giây mỗi nước; không để lại object sau Retry.

Còn mở: máy thật (fps, rung, nghe SFX), người chơi thật. Lobby có thêm một máy tính tiền trống cạnh nhân vật, giữ nguyên vì là bố cục của nhánh visual.


## Pass 4 — Match gameplay reference (visual-only branch)

Chủ dự án gửi screenshot Main (portrait 258 × ~560 visible) và mockup 3 trạng thái đã duyệt, báo không khớp. Không thay engine, contract, tên món/asset cũ, tuning, flow Campaign hoặc Lobby.

- Gameplay content full safe **height**, cap width 9:16 trên tablet; tray square dùng 99.2% content width, neo mép dưới 5.5% safe height. Grid 88% tray thay 83%. Không kéo dãn ô, không còn letterbox trên điện thoại dài. HUD neo theo chiều ngang vật lý để giữ bố cục mockup; feedback nằm giữa HUD và tray.
- Header `ENDLESS RUSH` chữ thật với vòm nông và hai tia vàng, nút Back/Cài đặt cùng cream nổi, icon nâu. HUD register số lớn, crown, BEST, bar vàng nổi; SALE eyelet bù padding trong sprite cũ, 4 segment thật, nền kem dưới count.
- Item scale 110% sprite canvas (ảnh có 20–40% transparent margins), scale đồng nhất giữa stable/swap/gravity/raid/refill; stamp lớn hơn. Nền tray có opaque well do alpha center asset cũ thấp. Cell nền teal gradient nhẹ, neon viền sáng + halo tím (2)/đỏ (1), badge tròn viền kem, red urgency rays chỉ khi không reduced motion. Không đổi target hoặc timing.
- Sprite UI phụ dùng cache runtime một lần, không sửa file sản phẩm/campaign. Giữ raycast thật và **không dùng screenshot làm gameplay**. Tuning điểm/charge vẫn từ snapshot.
- Gate trước merge: Unity capture đúng HEAD ở 390×844 và 360×640, normal / warning 2 / warning 1 / sold out / sale & combo, đối chiếu side-by-side với ảnh **Endless Rush grocery puzzle UI.png**; chạy Play Mode Smoke thật và regression, kiểm text/geometry trên 7 size, warning đúng ô, không clip badge. Chưa kết luận giống mockup pixel-for-pixel khi chưa có capture Unity. Không merge main chỉ dựa vào CI toán/syntax.


## Pass 5 — Actual-device screenshots: layout and lobby fidelity

Chủ dự án gửi hai ảnh simulator sau Pass 4; màn game còn khoảng trống lớn ở giữa và ô hàng che mất mép vàng trên, màn lobby vẫn dùng nền gameplay với máy đăng ký rỗng lần hai.

- Tỉ lệ 9:20: phân bổ phần chiều cao dư đều phía trên HUD và dưới board, giữ khoảng HUD–Board khoảng 5.8% safe height; vẫn tray vuông 99.2% chiều rộng, không ép méo item. Grid bằng 81.6% tray, nằm trong phần lòng của frame art (gold lip ~8–9%), giữ scale sản phẩm và VFX. Dừng overlay top-shade cắt ngang safe area. Four charge slots có màu amber riêng đối lập track, BEST text căn gần crown.
- Lobby: nền riêng `ER_LOBBY_BG_01` (asset mới từ mockup đã duyệt: supermarket teal, quầy thu ngân vàng với keypad, sàn vàng ấm; không bake UI); bỏ hẳn `ER_LOBBY_REGISTER` rỗng. Character thật của game và Best Score động nằm trọn foreground. Title plate teal lớn 2 dòng, tagline nền kem, score plate nâu vàng + crown, nút Play lớn, ba nav tab nổi. Lobby dùng full safe height với width cap 9:16. Cấu trúc Play/Shop/Challenge, saves, unlock, retry, engine, Campaign không đổi.
- Gate: ảnh Unity Normal, Warning2, Warning1, lobby 9:16 + 9:20, không còn dải màu cắt ngang phía trên, không bị cell che gold frame; kiểm khoảng HUD–board theo screen, kiểm 4 segment, label và nav. Test code không thay thế kiểm ảnh thật.


## Pass 6 — Tinh chỉnh simulator Punch Hole Left (1080×2340)

Ảnh gameplay Main của chủ dự án sau Pass 5: viền vàng đã đủ, nhưng board còn hơi nhỏ, khoảng từ title đến HUD lớn và title TMP mỏng hơn mockup. Giữ nguyên Lobby, Campaign, engine, trạng thái cảnh báo, SOLD OUT, Flash Sale, VFX, input và save.

- Thêm sprite title dùng riêng gameplay `ER_GAME_TITLE_01`: chữ kem 3D nổi trên viền teal đậm + tia vàng, transparent, với TMP fallback. Không bake điểm, tag, item hay board.
- Trên màn dài: register lớn hơn (60.2–64% content width), đưa HUD lên; tăng độ rộng danh nghĩa tray vuông lên 99.9–104%, chỉ phần lề alpha được overscan, viền vàng opaque và grid nằm trong safe area. Grid 83% tray, vẫn 49 ô vuông, product scale không đổi. Sale bounds tách biệt register, không chồng chéo.
- Bổ sung hình học safe area 1080×2340 (có/không bottom inset), 540×1260 và smoke Unity ở 1080×2340. CI chỉ kiểm code/toán/manifest; cần chủ dự án playtest và gửi screenshot normal + warning để chốt độ giống mockup.

## Pass 7 — Visual Parity toàn diện (29/12/2026, nhánh `fix/endless-rush-visual-parity`)

Xử lý triệt để các sai khác visual so với 3 bộ ảnh demo duyệt trên simulator Punch Hole Left 1080×2340 và 6 tỉ lệ phụ mà không sửa core engine, contract, save hay Campaign:

- **Gameplay HUD & Board:** nén cụm Header–HUD–Board hài hòa theo tỉ lệ quang học (`Title→HUD` ~12.7 px / `0.012 W`, `HUD→Board` ~136.2 px / `0.126 W`), bù lề trong suốt của `ER_HUD_SCORE_01` và `FLASH_SALE_BODY_GOLD` để căn đối xứng trái/phải và trùng baseline đáy. Chuyển thanh tiến độ sang 9-slice (`ER_SCORE_WELL_01` + `ER_BAR_FILL_GOLD_01`), căn giữa động cụm `ER_CROWN_01` + `BEST`. Thu `ER_BOARD_OPAQUE_WELL` (`ERSkin.BoardWell`) vào trong lòng viền vàng (`0.076..0.924`) triệt tiêu hoàn toàn hai góc teal thừa ở mép trên tray. Nâng tile 256×256 + bóng tiếp xúc mềm `ER_ITEM_SHADOW` dưới từng món. Nút Back/Settings dùng `ER_BTN_ICON_SQ_01` kem bóng 3D.
- **Lobby:** thay thế các mảng phẳng bằng `ER_LOBBY_TITLE_PLAQUE_01`, `ER_BTN_CREAM_01` (`Beat your best!`), `ER_LOBBY_BEST_CARD_01` (nhãn `BEST SCORE` nằm gọn trong vòm nâu trên, không cắt đường viền; crown + số căn giữa an toàn cả 0, 5,000 lẫn 123,456), tab dưới `ER_NAV_TAB_PURPLE_01` / `ER_NAV_TAB_GOLD_01` kèm icon sạch `ER_NAV_SHOP_ICON_01`, `ERPlayIcon`, `ER_NAV_CHALLENGE_ICON_01` và nhãn Title Case (`Shop`, `Play`, `Challenge`) bỏ hẳn vết viền tím thừa trên tab Challenge.
- **Hệ Modal & Full-bleed Dim:** đưa lớp tối `erOverlay` lên root Canvas (phủ kín vùng notch 132 px và home bar, chặn raycast hoàn toàn) với vùng an toàn `*_SAFE` bám `SafeArea` và pop-in ease tuân theo `reducedMotion`. Thống nhất toàn bộ Leave Run, Settings, Watch Out TUT, Flash Sale TUT, Result dùng card 3D 9-slice `ER_MODAL_CARD_01` + ribbon cong đỏ 3D `ER_MODAL_RIBBON_01` (triệt tiêu chữ rỗng `LEAVE RUN?`/`SETTINGS`) + nút phụ kem 3D `ER_BTN_CREAM_01`. Watch Out dựng đúng 2 ô neon tím `2` → mũi tên vàng 3D `ER_ARROW_RIGHT_01` → ô neon đỏ `1` có tia gấp. Result hiển thị `LOSE_PLAYER_ANGRY` + hơi nước `LOSE_PLAYER_STEAM` (hoặc `WIN_PLAYER_CHEER` khi phá kỷ lục) ló trên ribbon, lòng điểm `ER_SCORE_WELL_01`, crown + `BEST SCORE`, thanh tiến độ 9-slice + `%`.
- **VFX:** `FLASH SALE!` hiển thị banner 3D `VFX_SALE_SWEEP_TEXT` + burst sáng sau tag; `COMBO x2..x7+` cong vòm kèm `ER_BANNER_GLOW`; `NEW RECORD!` dùng ribbon vương miện + nguyệt quế `ER_NEW_RECORD_BADGE_01` đặt trên nóc register; Raid bổ sung vệt tím `ERSkin.RaidTrail` sau cổ tay `HAND_02`.
- **ĐÃ KIỂM CHỨNG trên Unity 6000.0.80f1:** biên dịch sạch 0 lỗi; `EndlessRushPlaySmoke` PASS 241 nước thật (2 session, 8 cỡ màn hình, 392 hitbox, 7-wave cascade, Raid+Sale, Revived, All Saved, Reduced Motion, pause/resume, resize giữa nước, Campaign Level 13, `EndlessRushVisualSmoke`); chụp đầy đủ bộ ảnh trước–sau trên Punch Hole Left 1080×2340 (`safeTop=132`), 1080×1920, 320×568, 390×844, 412×915, 768×1024, 834×1194 và Campaign Map + Level 4.
- **CHƯA KIỂM CHỨNG:** máy Android/iOS vật lý và playtest cảm nhận người chơi; Node/dotnet CI sẽ xác nhận thêm khi push PR (máy local không cài Node 20/dotnet SDK ngoài Unity runtime).



## Pass 8 — Challenge Lobby character Option A (29/12/2026)
Chủ dự án gửi screenshot Main: xe đẩy của `MAIN_CHAR_IDLE` đè quầy thanh toán, nhân vật giống Home; duyệt demo A và yêu cầu thay luôn. Thêm sprite độc lập `ER_LOBBY_HERO_SPORT_01` 648×1024 RGBA (nhân vật thể thao teal/cam, băng đô, giơ tay, không trolley), thay binding đúng slot `ER_LOBBY_HERO`. Đặt vùng hero x=.035–.455, y=.382–.742, giữ aspect và bottom pivot; contact shadow dùng sprite cache. Giới hạn hero ở lối đi trái, chừa khoảng cho quầy, subtitle và Best Score. Giữ nguyên background, header, score, CTA, ba tab shared nav, modal, gameplay, balance, save và Home/Campaign.
- CI kiểm sprite nhập và bound theo 12 case safe-area. Khoảng cách quầy kiểm theo vị trí quầy trong background cover, không phải ảnh Unity thật. Cần capture Lobby trên Punch Hole Left 1080×2340, 9:16 và tablet để owner xác nhận phối cảnh, bóng và độ lớn.
