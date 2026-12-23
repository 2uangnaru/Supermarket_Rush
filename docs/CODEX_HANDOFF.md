# Codex handoff — open repository, not an assumed live session

Rival Countdown (21/12/2026): `RivalCountdownChecks.Run` được gọi từ Expanded Checks và CI .NET trên sáu catalog đang dùng. HUD hiện MOVES/WAIT/SAFE ngay cả khi warning trống; timer, urgency và Red Zone vẫn lấy trạng thái thật. Play Mode Smoke kiểm tra HUD Level 2 (2 → 1 → SAFE), Level 3, 5, 6 và dọn legacy attempt ở L506/L517/L520; Unity batchmode hiện lỗi license 198. Khi quay về Main và Play lại, bộ đếm bắt đầu từ state lượt 0 theo quyết định 18/12. Debug Undo/Pause/Resume đọc lại state/clock của phiên đang chơi.

Rival retarget (21/12/2026, `codex/rival-retarget-empty-zone`): kiểm tra `node tests/rival-retarget.test.mjs`, `node tests/initial-board.test.mjs`, các suite timed/FLASH SALE/V5 và Expanded Unit Checks. Trong Play Mode, làm trống vùng Rival trước khi hết countdown; xác nhận HUD chuyển vùng còn hàng và countdown đầy đủ, lấy hàng đúng vùng mới khi tới lượt, Continue/Undo giữ cảnh báo. Không sửa style Red Zone đang được Antigravity xử lý. Unity batchmode của worktree này bị chặn bởi license exit 198.

Repository: 2uangnaru/Supermarket_Rush, branch main. Before changing anything: git status, check for local edits, git pull --ff-only origin main if clean; do not reset/overwrite user changes. Read AGENTS.md, docs/MASTER_CONTEXT.md, unity/README.md, docs/VISUAL_ASSET_ANIMATION_MAP.md, docs/MOBILE_FLOW.md. Git is the shared source of truth, not automatic transfer of conversation context. Use latest actual HEAD, not a historical hash.

## Local acceptance gates
Từ quyết định 18/12/2026, các checklist Continue lịch sử bên dưới được thay bằng ca kiểm thử restart level: chơi một nước hợp lệ, thoát về Map hoặc thoát hẳn ứng dụng, mở lại bằng Play và đối chiếu lượt 0, board, Shopping List, Rival Timer, SOLD OUT và FLASH SALE với đầu level. Kiểm tra save attempt cũ bị dọn khi boot, progression đã thắng và Win Streak vẫn lưu, debug Undo vẫn khôi phục trạng thái trong phiên. Settings và app tạm vào nền tiếp tục pause/resume ván đang mở.
1. Run node tests/core.test.mjs, node tests/expanded-reference.test.mjs, node tests/bot-reference.test.mjs, node tests/mobile-layout-reference.mjs; dotnet run --project tests/dotnet/SupermarketRush.Checks.csproj --configuration Release. Check exact commit CI.
2. Open unity/ in Unity Hub with pinned editor (see ProjectVersion.txt); import and compile all Unity scripts, fix compile errors first, preserve .meta GUIDs. Run Supermarket Rush > Run Expanded Unit Checks and Create Mobile Prototype Scene. Save generated scene/settings/metas deliberately; no Library/cache.
3. Normal mode: Loading, Level Map, chọn node, Win, Continue, Retry, Settings, lưu khi khởi động lại và level cuối. Debug vào board trực tiếp. Confirm debug does not unlock normal progress. Enable local tracking only with opt-in.
4. Device Simulator compact/tall/notch/tablet, tap/swipe, red zone, no input or visual overlap, animation flights/hands, actual Android build. Check mobile safe area, pause and resume. If Unity unavailable, report blocked, do not claim success.
5. Keep stable asset and animation IDs. Use atomic commits, all regression tests. Do not add mechanics/shop/meta without approved design.
6. Time-Based Rival branch: also run node tests/timed-rival.test.mjs; Expanded Unit Checks now include TimedRivalChecks and the TimeRivalLevels pack. The .meta files for RivalClock.cs, TimeAnalysis.cs, TimedRivalDesigner.cs, LevelPacks.cs, Checks/TimedRivalChecks.cs, PlaythroughAnalysis.cs, Core/Generation/*.cs and Resources/TimeRivalLevels.json are committed; do not regenerate them. Try Level Editor → Generate from Design Intent (Cancel must work). Play with Include Time Rival Pack on: timer pauses during cascade, Settings, app background; HUD_17 never covers the board. After the SOLD OUT merge also run the smoke test in TIME_BASED_RIVAL.md §10 (idle true grab → cascade → SOLD OUT stamp, Continue after app restart restores stamps and remaining time, debug Undo after an idle grab, expiry pulse is ANIM_14). The owner reported this Unity import + Play Mode smoke test as passed on 11/12/2026, and the branch is merged to main; rerun it after any change to timer, attempt or SOLD OUT code.
7. Multi-Rival Event branch (feature/multi-rival-events): new scripts RivalSequenceAnalysis.cs and Generation/RivalChainGenerator.cs have committed .meta files; do not regenerate them. Expanded Unit Checks include TimedRivalChecks sections 23–28 (chains, multi-event replay/undo/resume, SOLD OUT sweep, generator, pack). Run the smoke test in TIME_BASED_RIVAL.md §11.7: play 110, 112 and 111 with Include Time Rival Pack on (second red zone only after the first resolved plus rest, one timer bar, Continue and debug Undo across the event boundary, SOLD OUT after the second grab), then Level Editor with several events (add/remove, Starts after, Rest, zone painting per event, Generate with Rival events = 2). Agent verified Mono checks and a standalone compile against Unity DLLs only; The owner reported this multi-event Unity import + Play Mode smoke test as passed on 11/12/2026, and the branch is merged to main; rerun it after any change to event chains, timer, attempt or SOLD OUT code.
8. Với FLASH SALE và Adaptive Zone, chạy thêm node tests/flash-sale.test.mjs và FlashSaleChecks trong Expanded Unit Checks. Giữ GUID của các script và fixture đã commit. Chỉ tái tạo pack bằng tools/timed-rival/sources/sale/regen.sh và salepack, giữ verification block được sinh tự động. Duy trì luật SALE sớm theo từng level và giới hạn kích thước altZone. Giữ RenderRedZone theo vùng thật của RuleEngine.Zone, ANIM_17 quét theo hàng trên và ANIM_18 rơi theo cột chiếu phối cảnh. Xem kết quả Unity cùng checklist hồi quy ở FLASH_SALE.md mục 7.

8. Với Loading và Map, mở mới thấy đủ Level 1–6 trong khung. Level 1 xám sáng có thể chơi và Level 2–6 xám có ổ khóa. Thắng 1–2 thì từng node đã thắng chuyển vàng và map lần lượt hiện thêm Level 7–8 ở trạng thái khóa. Kiểm tra replay, node khóa không chạy, đường nối và scroll dừng ở node cuối đang hiển thị. Kiểm tra auto-scroll trên map dài, vuốt để ngắt và giới hạn cuối catalog 15/24. Continue khôi phục timer/SOLD OUT. Hộp xác nhận bảo vệ attempt khi chọn màn khác. Dùng portrait phone ngắn/dài, tablet và Device Simulator có notch. Xem [luồng và ID](MOBILE_FLOW.md).
9. Generator V5 (nhánh feature/generator-v5, ĐỀ XUẤT): chạy thêm `node tests/production-v5.test.mjs`; Expanded Unit Checks đã gồm GeneratorV5Checks và catalog production. Chạy `Supermarket Rush > Run Play Mode Smoke (V5 default run)` (batchmode: `-executeMethod SupermarketRush.EditorTools.PlayModeSmoke.Run`, không kèm `-quit`, thoát 0 = PASS); test sao lưu và khôi phục PlayerPrefs `rush.progress.v1*` và `rush.attempt.v1*`. Nghiệm thu tay ở normal mode, **không** bật pack: map giờ có 20 level (production), Level 1–3 như cũ, Level 4 là SALE đầu tiên. Người chơi có save cũ giữ số level đã qua. Continue khôi phục được attempt của catalog production. Bật pack cũ thì vẫn dùng slot riêng như trước. Level Editor có panel "Level Tool V5" (Evaluate V5, timeline, generate slot). Giữ GUID của các `.meta` mới. Chỉ tạo lại catalog bằng `v5build` (xem LEVEL_DESIGN_MINDSET_V5.md mục 8); không sửa tay `ProductionLevels.json` mà phải chạy `node tools/sync-unity-fixtures.mjs`. Badge độ khó trên nhánh `codex/gameplay-ui-redesign` nên lấy lớp từ `meta[].measured` của `ProductionLevels.json` (lớp V5 đo được) thay vì heuristic.
10. Generator V5.1 (nhánh feature/generator-v5.1, ĐỀ XUẤT): run mặc định **không đổi** (production Forgiving). Expanded Unit Checks thêm `Generator V5.1 balanced/scale` và `progression 1-50`, đọc `tests/fixtures/v5_1` (mirror của `levels/production_v5_1_balanced.json` và `levels/v5_1_scale_21_50_experimental.json`, tạo bằng `node tools/sync-unity-fixtures.mjs`; CI so sánh thư mục này). Mỗi level trong `ProductionLevels.json` có `difficultyClass` = lớp V5 đo được. Badge: merge nhánh `integration/v5.1-difficulty-badge` (1 commit trên HEAD Codex, `LevelDifficultyResolver` parse `ProductionLevels` sau cùng); kiểm tra map hiển thị badge L1–20 khớp `meta[].measured`. Xem GENERATOR_V5_1_REPORT.md.
11. Generator V5.2 (nhánh feature/generator-v5.2, ĐỀ XUẤT): run mặc định **không đổi**. Expanded Unit Checks đọc `tests/fixtures/v5_1` và `tests/fixtures/v5_2` (mỗi bộ với classifier của nó). Muốn chơi thử Balanced V5.2: chọn `Supermarket Rush > Playtest Catalog > Balanced candidate (V5.2)` rồi Play; save tách riêng `.candidate.v5.2-balanced`, chọn lại `Production (default)` khi xong. Smoke: `Supermarket Rush > Run Play Mode Smoke (Balanced candidate)` (batchmode `-executeMethod SupermarketRush.EditorTools.PlayModeSmokeCandidate.Run`, không kèm `-quit`, thoát 0 = PASS). Badge: UI phải đọc `level.difficultyClass` trước, không tra theo id.
12. INITIAL BOARD MUST BE FULL (nhánh feature/full-initial-board, ĐÃ DUYỆT 20/12/2026): chạy thêm `node tests/initial-board.test.mjs`. Expanded Unit Checks và CI .NET gọi `InitialBoardChecks` trên Prototype, Time Rival, FLASH SALE pack, Production V5.0, Balanced V5.2 và Scale V5.2. Script mới `Generation/InitialBoard.cs` và `Checks/InitialBoardChecks.cs` có `.meta` do Unity sinh, đã commit; không tạo lại. Khi chơi thử, mọi level phải mở với board đầy; ô SOLD OUT chỉ hiện sau khi match hoặc Rival lấy hàng.
13. Cân bằng năng lượng FLASH SALE (nhánh `feature/flash-sale-charge-balance`, ĐỀ XUẤT 22/12/2026): Expanded Unit Checks và CI .NET gọi `ChargeChecks` trên Production V5.0, Balanced V5.2 và Scale V5.2. Check đối chiếu dấu tích của simulator với `SaleCharge` của runtime trên mọi nước, và kiểm 4 gate năng lượng. Script mới `Generation/ChargeAnalysis.cs` và `Checks/ChargeChecks.cs` có `.meta` do Unity sinh, đã commit; không tạo lại. Không đổi L505, L511 và L513, vì check và tài liệu khóa đường chơi và đồng hồ của chúng. Báo cáo: [FLASH_SALE_CHARGE_BALANCE_REPORT.md](FLASH_SALE_CHARGE_BALANCE_REPORT.md).
14. Fresh Market (nhánh `feature/fresh-market-items`, ĐỀ XUẤT 22/12/2026): Unity import 6 sprite `ITEM_07`–`ITEM_12` (meta có sẵn, GUID mới) và 3 script mới (`Core/ItemCatalog.cs`, `Core/Generation/ItemPlanner.cs`, `Core/Checks/ItemChecks.cs`; `.meta` đã commit). Expanded Unit Checks và CI .NET gọi `ItemChecks`; Expanded Checks còn kiểm 12 sprite load đúng 512×512, 100 PPU. Nghiệm thu bằng mắt: mở Level 6, 9, 14, 18 Production và Level 14 Candidate Balanced, kiểm món mới trên board, Shopping List, item fly và vùng đỏ. Xem docs/FRESH_MARKET_ITEM_SCHEDULE.md.
15. 30 level đầu (nhánh `feature/first-30-levels`, ĐỀ XUẤT 23/12/2026): `ProductionLevels.json` giờ là 30 level mới, V5.0 chuyển sang `ProductionV50Levels.json`. Unity đã chạy và đạt ngày 23/12/2026 trên nhánh của mục 16 (lúc làm mục này máy chưa có license). Các bước:
    - Expanded Unit Checks (thêm `JourneyChecks`).
    - `PlayModeSmoke.Run` (run mặc định, chơi vài level của hành trình) và `PlayModeSmoke.RunPreviousV50` (V5.0, giữ các bước Level 5 và 6 cũ), `PlayModeSmokeCandidate.Run`. Lỗi cũ "exit did not return to level 4 Play" là do bài kiểm không chờ màn Loading khi thoát level, đã sửa ở mục 16; UI không đổi.
    - Nghiệm thu bằng mắt: Level 11 và 19 (board 7×5), Level 13, 16, 20 (ba dòng Shopping List), Level 7, 9, 15, 20, 23, 27 (món mới).
    - Bốn file `.meta` mới do Claude viết tay (`JourneyPlanner`, `JourneyItems`, `JourneyChecks`, `ProductionV50Levels.json`); nếu Unity bổ sung trường mặc định thì commit bản Unity ghi, giữ nguyên GUID.
16. Item Director (nhánh `feature/auto-item-planner`, ĐỀ XUẤT 23/12/2026): tự chọn sản phẩm cho level sau Level 30.
    - ĐÃ KIỂM CHỨNG Unity 23/12/2026: Expanded Unit Checks, `PlayModeSmoke.Run`, `PlayModeSmoke.RunPreviousV50`, `PlayModeSmokeCandidate.Run` đều đạt trên nhánh này (gồm cả 30 level của mục 15).
    - Cần xem bằng mắt: Level Editor > mục Item Director (chọn món cho draft và cho cả file catalog), ô Products ở Generate V5.
    - Hai file `.meta` mới do Claude viết tay (`ItemDirector`, `ItemDirectorChecks`); giữ nguyên GUID nếu Unity bổ sung trường mặc định.
17. Run mặc định 50 level (nhánh `feature/journey-50-levels`, chủ dự án duyệt đưa Level 31–50 vào 23/12/2026): `ProductionLevels.json` có thêm L931–L950, Level 1–30 không đổi.
    - ĐÃ KIỂM CHỨNG Unity 23/12/2026: Expanded Unit Checks và cả ba bài Play Mode đạt; Play Mode chơi thắng Level 38, 49, 50 và mở Level 31 từ tiến độ đã xong Level 30.
    - Cần xem bằng mắt: map ở Level 31 và 50, Level 38 (nho ra mắt), Level 46 (board 7×5), Level 40 và 49 (Super Hard).

Standalone CI kiểm tra rules, fixture, progression và geometry, còn MonoBehaviours và EditorWindow được kiểm tra trong Unity Editor.

## Nghiệm thu Unity bản tích hợp Flash Sale ngày 13/12/2026

Trạng thái:
- Chủ dự án ĐÃ DUYỆT (13/12/2026) phần Core Logic, FLASH SALE, Adaptive Zone và Level Generator V2 hiện tại. Không nghiên cứu hay phát triển thêm trong vòng này.
- ĐÃ KIỂM CHỨNG Unity 6000.0.80f1 trên bản gộp và đã merge main. Expanded Unit Checks pass 14.783 assertion, gồm 465 timed rival và 10.435 Flash Sale. Cả 6 suite JavaScript và fixture mirror pass.
- Play Mode kiểm tra các màn mặc định, hai luồng Rival lấy hàng, đồng bộ dấu SOLD OUT với tay Rival và với SALE ở L303, 12 level pack, Continue qua khởi tạo runtime lại, Undo, timer, Reduced Motion và HUD_18 tại bốn kích thước Game View. Các thao tác draft của Level Editor đã chạy trong Editor. Xem chi tiết ở FLASH_SALE.md mục 7.
- Nhánh: `integration/flash-sale-board-visual`, tip `a939cda` khi bàn giao. Gồm `main` (2bcf373), toàn bộ `codex/board-visual-rework` (49e0cec) và `feature/flash-sale` (ef329f7). CI "Core unit checks" pass trên a939cda.
- Đã chạy ngoài Unity trên nhánh này: Mono UnitChecks 14.781, JS (flash-sale, timed-rival, core, bot-reference, layout), Roslyn compile Game và Editor với DLL Unity 6. **Chưa chạy trong Unity Editor.**

Checklist để kiểm tra hồi quy trên các bản tích hợp sau
1. Mở `unity/` bằng Unity 6000.0.80f1. Import và compile không lỗi. Giữ GUID trong `.meta`.
2. Chạy Supermarket Rush > Run Expanded Unit Checks. Kỳ vọng FlashSale PASS với 14 level pack, timed rival 464 assertion, 200 layout case, kèm các projection check của Board Visual Rework.
3. Play Mode, chưa bật pack: Loading, Level Map, Win, Continue, Retry, Undo, Settings, lưu khi khởi động lại; Level 2 projection checkpoint như mục Board Visual Rework bên dưới. Các tính năng có sẵn phải chạy như trên `codex/board-visual-rework`.
4. Play Mode, bật `includeFlashSalePack`: chạy smoke test ở docs/FLASH_SALE.md mục 7. Kiểm thêm:
   - Vùng đỏ chiếu phối cảnh vẽ vùng thật: ở 309 và 316, vùng chu kỳ 2 hiện ở ô đã dời, không ở vùng gốc.
   - ANIM_17 quét theo hàng trên của board phối cảnh. Hàng của đợt SALE (ANIM_18) rơi đúng cột, đúng phối cảnh.
   - Ô SOLD OUT có dấu V2. Ô trống còn được SALE nạp lại không bị đóng dấu.
   - Timer dừng khi có SALE, cascade hoặc animation (308). Reduced Motion bỏ qua quét và rơi.
   - Save/Load, Undo, Retry, Continue giữ đúng đợt SALE, carry và vùng đã resolve.
   - HUD_18 hiện ở 320×568, 390×844, 412×915 và 768×1024, không che board.
5. Tắt pack và chạy lại bước 3 một lần.

Khi bước 1–5 pass:
1. `git fetch`. Kiểm HEAD mới nhất của `main` và `codex/board-visual-rework`.
2. Nếu có commit mới, merge chúng vào nhánh tích hợp (không rebase, không force push), chạy lại test, rồi mới merge.
3. Merge `integration/flash-sale-board-visual` vào `main` bằng `--no-ff`. Kiểm CI trên đúng HEAD của main.
4. Ghi kết quả Unity, có số assertion và màn hình đã chạy, vào Decision Log ở MASTER_CONTEXT, vào docs/FLASH_SALE.md mục 7 và vào file này. Đổi nhãn FLASH SALE trong AGENTS.md thành "đã merge main".

Nếu có bước fail, giữ nhánh và ghi lỗi. Lỗi thuộc phần FLASH SALE thì báo lại cho agent soạn code. Không merge từng phần.

## Board Visual Rework và SOLD OUT V2

- Kiểm ba pha chung theo bản quay Level 4 mới. Đổi R01C01 ↔ R02C01, rồi R03C04 ↔ R04C04 để Rival lấy một Cheese. Khi đợt dấu đang nhấc, đổi R04C05 ↔ R05C05. Dấu cũ phải chốt thành mực ngay cùng frame với lượt hợp lệ, trước swap, match và gravity. Đợt sáu dấu mới cùng hạ, chạm theo ba hàng, rồi cùng nhấc.

- Kiểm nhịp SOLD OUT từ bản Rival lấy mọi món trong vùng đỏ ở Level 4. R01C01 ↔ R02C01 rồi R03C03 ↔ R03C04 tạo đợt bốn hàng khi Rival lấy hai món. Sau Retry, R03C04 ↔ R04C04, R03C05 ↔ R04C05, rồi R05C04 ↔ R05C05 tạo ba dấu ở cuối cột phải. Quãng lao và nhấc theo từng đợt giữ đều. Đợt bốn hàng chạm cách đúng 2 khung ở 30 fps và 4 khung ở 60 fps trên timeline lấy mẫu đều.

- Batch polish dùng cùng hai lượt như clip Owner ở Level 4. Đổi R01C01 ↔ R02C01 tạo ba dấu cùng hàng. Đổi R03C03 ↔ R03C04 để Rival lấy một sữa, cascade và tạo thêm bảy dấu trên bốn hàng trước khi thua. Xác nhận dấu chỉ bắt đầu sau resolution, cùng hàng cùng frame, khoảng cách mặc định 70 ms và 20 dấu trên tám hàng có lịch tối đa 850 ms. Thử nạp lại ô đang có hiệu ứng, thao tác liên tiếp, Restart, Undo, Continue và Reduced Motion.

- Tinh chỉnh SOLD OUT V2 ngày 13/12 tái hiện bản quay Owner bằng Level 3. Đổi R02C04 ↔ R02C05 rồi R01C03 ↔ R02C03. Sau nước đầu có ba dấu ở cột 4. Sau nước hai, Rival lấy một sữa, tổng bảy dấu và ván thua vì thiếu hàng. Kiểm ở Game View 390×844 và xem cận cảnh chậm 1/3. Dùng swipe nước thứ hai ngay khi board ổn định để kiểm input trong lúc dấu trước còn chạy.

- Ở Unity 6000.0.80f1, dùng Level 2 cho ảnh cùng màn trước/sau. Replay nước đầu để có năm dấu và Red Zone, rồi chạy nước thứ hai để kiểm cascade và rival grab. Dùng Undo, Restart và Continue để đối chiếu dấu với board đã ổn định.
- Kiểm tap và swipe ở hàng trên, dưới, sát cạnh. Ở 320×568, 390×844 và 768×1024, đối chiếu tâm sprite, đường biên hit test, Safe Area và kích thước hàng hóa. Projection checks bao phủ board 4–8 hàng và cột, kiểm inverse hit test, giới hạn khay và cạnh chung của Red Zone.
- Bật pack Time Rival và chạy lại case idle True grab ở TIME_BASED_RIVAL.md §10. Kiểm Reduced Motion hiện thẳng dấu, hiệu ứng không nhận raycast, tiếng dập chỉ phát một lần cho nhóm, và dấu vẫn hiện sau restore. Các thay đổi visual tiếp theo cần chủ dự án duyệt ảnh và video trước khi merge.
- Kết quả 12/12/2026 trên Editor 6000.0.80f1. Expanded Unit Checks pass 4.338 assertions, 10.147 BFS states, 200 layout cases, gồm 464 assertion timed rival. Play Mode pass các checkpoint Level 2, 320×568, 390×844 và 768×1024. Raycast đã kiểm đủ 25 tổ hợp board từ 4×4 đến 8×8 trong Game View, cùng import sprite và audio clip. Ca timed 4×4 từ C# regression được dựng trong Play Mode và đưa đồng hồ tới mốc hết giờ để kiểm tra grab lúc đứng yên, cascade, dấu tĩnh và Reduced Motion.

## Kết quả kiểm tra ngày 09/12/2026

- Source đầu phiên là `3bd1b709434eea9a4d3b2f38d685759eea7b5373`, đã đồng bộ với `origin/main`. [Core unit checks #64](https://github.com/2uangnaru/Supermarket_Rush/actions/runs/48308607999) pass trên đúng SHA này, gồm .NET 8. Chạy lại local pass cả bốn bài JavaScript và kiểm tra fixture sync. Local .NET 8 build pass, nhưng Windows Application Control chặn chạy chương trình kiểm tra.
- Unity `6000.0.80f1` import và compile các script Runtime và Editor sau khi thêm module Audio. Hai menu kiểm tra đều pass, gồm 2.288 assertion, 10.147 BFS states và 200 ca responsive geometry. Scene `Assets/Scenes/MobilePrototype.unity` đã có metadata và nằm trong danh sách scene chung của Build Profiles.
- Smoke test Play Mode pass qua đường thắng của 15 level, thua và Retry ở level 2, nạp lại Settings và tiến độ khi khởi tạo lại runtime, cùng Next, Hint và Undo trong debug. Thao tác được mô phỏng qua uGUI, gồm tap, swipe, kéo ra khỏi board và pointer thứ hai. Level Editor đã mở được trong Editor. Kiểm thử Play Mode dùng một Game view 640×480.
- APK QA build thành công trên đúng bản pin, dùng Android ARM64/IL2CPP và package ID `com.supermarketrush.prototypeqa`. `apksigner verify` pass. Gradle cần đường dẫn project ngắn trên máy Windows này để chạy script Prefab. ADB chưa thấy thiết bị kết nối nên còn gate cài APK, safe area, touch thật và pause/resume trên mobile.

## Tối ưu runtime và solver ngày 09/12/2026

- Đo trước/sau trên Unity Editor `6000.0.80f1` chạy Mono trên PC. Xử lý lượt p95 giảm từ 0,052 xuống 0,023 ms. Tìm nước hợp lệ p95 giảm từ 0,050 xuống 0,009 ms. Ca Hint chậm nhất trên 485 trạng thái thực giảm từ 32,5 xuống 8,3 ms. Bàn 8×8 thử tải dùng 175 ms CPU trung vị so với 979 ms trước đây, khi đo tìm kiếm đến khi hoàn tất. Runtime phân bổ công việc Hint qua nhiều frame. Đây là số đo thuật toán trong Editor.
- Bốn suite JavaScript, fixture mirror và hai menu Unity checks pass. Unity Expanded Checks chạy 2.569 assertion, đối chiếu 10.147 BFS states, 75 kết quả bot và 200 ca layout. Play Mode pass đường thắng của 15 level, Retry, lưu tiến độ, cache Hint và hủy hint khi rời board. .NET 8 build pass. Windows Application Control chặn chạy tập tin test .NET local.
- Play Mode chạy thêm bàn 8×8 thử tải. Tìm Hint trải qua 100 frame trong lần đo và board vẫn nhận tap khi đang tìm. APK QA tối ưu build bằng bản pin và pass xác minh chữ ký. ADB chưa có thiết bị để đo FPS/GC hoặc kiểm tra touch thật.

## Bố cục gameplay theo GDD V3 chương 15

- Đã kiểm tra ảnh Play Mode trên Unity `6000.0.80f1` ở 320×568, 390×844, 412×915 và 768×1024. HUD và khung ngoài giữ khoảng cách với board, các ô vẫn vuông, footer có ba vị trí booster placeholder. Các kích thước có inset nằm trong 200 ca geometry reference.
- Play Mode pass replay của 15 level, lượt thắng/thua và Retry, thanh VS cập nhật theo hàng đã gom/chộp, cùng Settings, Back, Restart và Home. Unity Expanded Checks pass 2.569 assertion. Bố cục dùng placeholder và hỗ trợ sprite qua Visual ID. Cần thiết bị thật để kiểm tra thao tác và Safe Area ở cấp hệ điều hành.

## Nghiệm thu Main Screen Pot-Free (lịch sử)

Checkout nhánh codex/main-screen-master để mở Unity 6000.0.80f1. Dùng scene MobilePrototype ở chế độ normal. Bật Main Visual Preview trong Inspector để đối chiếu đủ slot với Pot-Free. Tắt cờ cho ảnh Production. Kiểm tra ảnh cùng 9:16, thêm 19.5:9, 20:9, notch và tablet. Kiểm tra các phiên tách biệt cho Fresh, lưu/restore cùng timer và SOLD OUT, Win, Lose, replay, debug và cả hai pack. Dùng một bộ save QA tách riêng nếu cần seed progression. Chạy Expanded Unit Checks và sáu bộ JS. Owner duyệt asset, bố cục và video trước khi merge.

## Kiểm lại Fixed Progression Map (lịch sử)

Dùng Level 1, 2, 3, 10 và cuối catalog. Khi quay về sau Win, đối chiếu vị trí nền, đường, nhân vật và Play trước/sau. Node mới phải đi đúng spline, tăng kích thước theo phối cảnh, đổi từ xám sang vàng và bỏ khóa ở slot Current. Vuốt và kéo trên map giữ nguyên bố cục. Thử Play trong unlock, Reduced Motion, replay, thua, Win Streak và Continue. Capture thêm preview 941×1672, 19.5:9, 20:9 và notch. Art phải giữ hai chậu cần thấy ở mép trái/phải. Dùng nhánh Main Screen riêng cho đến khi chủ dự án duyệt.

## Nghiệm thu Checkout Conveyor Final V2

Master Checkout Final V2 và GIF trong ZIP là chuẩn review của nhánh codex/main-screen-master. Mở scene MobilePrototype trong Unity 6000.0.80f1. Bật Main Visual Preview để so cùng khung 941×1672 và tắt cờ khi chụp Production.

Kiểm tra Level 1, 4 → 5, 10 và màn cuối. Sau thắng, xác nhận đã lưu progression, giỏ xanh rời hẳn rồi hàng giỏ mới tiến xuống. Nền, ray, nhân vật và Play cố định. Thử vuốt, Play giữa chuyển cảnh, Settings, Reduced Motion, replay, thua và save/resume. Mở lại Editor để xác nhận pose và Replay cuối catalog khôi phục đúng. Kiểm tra thêm 19.5:9, 20:9, notch và tablet dọc. Chờ chủ dự án duyệt trước khi merge.

### FIVE VISIBLE LEVEL BASKETS

Level 1 hiển thị giỏ 1–5. Video Level 4 → 5 bắt đủ giỏ 4 rời về bên phải, giỏ 5–8 đổi vị trí và giỏ 9 vào từ xa. Kiểm tra mặt slat đứng yên khi chờ hoặc thua, chuyển đúng chiều khi bốn giỏ tiến, rồi dừng khi giỏ 5 mở khóa. So khoảng hở giữa xe và ray ở Idle, Win, Lose và Win Streak trên cùng khung. Dùng Production Layout và Full LiveOps Layout Preview để kiểm tra vị trí giỏ xa, quầy, số level, bóng tiếp xúc và glow ở 9:16, 19.5:9, 20:9 và Simulator.
