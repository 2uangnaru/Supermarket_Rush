# Endless Rush — Visual & integration handoff (28/12/2026)

Trạng thái: **visual concept đã được chủ dự án duyệt**, mã Unity UI/VFX là bản triển khai chờ Unity review; **engine chưa có trong nhánh visual**. Không merge riêng nhánh này vào main. Base main `013414ffdf3442e7aeb4bbfec89d2409219ca0e5`, contract chung `f88194bb6cc1e52379be4934b88baad505a5fe03`.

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
