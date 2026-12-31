# Visual slot map & animation review — stable ID contract

Đây là bản đồ vị trí dùng khi chủ dự án feedback asset/animation. Tên ID là khóa ổn định, KHÔNG phụ thuộc resolution hoặc level. Không đổi ID khi thay asset. Code logic, fixture, solver không được sửa chỉ vì đổi art.

## Screen slots
| ID | Location | Current binding / status |
|---|---|---|
| BG_01 | Full viewport supermarket background | Portrait sprite covers viewport; Safe Area still constrains UI |
| HUD_01 | Header panel | Sprite background |
| HUD_02 | Top-left title | Text placeholder for the logo; shows level in debug |
| HUD_03 | Top-center Shopping List | Container for goal counters and optional grocery sprites; flights use the existing GOAL_ITEM_ IDs |
| CHAR_01 | Left player avatar | Pink composite and P01–P07 expressions |
| CHAR_02 | Right rival avatar | Purple composite and R01–R07 expressions |
| HUD_04 | Rival Countdown | ĐÃ DUYỆT 29/12/2026 (Option 1): ẩn pill ngang dưới dải VS trong gameplay thường để gọn Header và phóng to board; người chơi theo dõi đếm ngược trực tiếp qua số `BOARD_03_COUNT` trên từng ô bị nhắm. Giữ nguyên ID `HUD_04` / `HUD_04_BG` (chỉ bật trong Debug mode). |
| HUD_05 | Tutorial hint | Text node |
| BOARD_01 | Lòng khay | Mesh bo góc và bóng trong theo BoardProjection |
| BOARD_02 | Mặt gỗ của mọi ô | Sprite tách từ một ô của board 6×6 đã duyệt, chỉnh sắc độ và chiếu theo từng hàng |
| BOARD_03 | Cảnh báo từng ô của Rival | Mỗi ô bị nhắm có một khung neon riêng theo kiểu Endless Rush: tím khi còn thời gian, đỏ kèm ba tia nhỏ ở góc khi HUD_04 vào trạng thái gấp. Nền ô mận khi tím, đỏ rượu khi đỏ. Ô đã SOLD OUT thì khung và số mờ đi. Mesh `BoardZoneGraphic`, không có PNG. Thay viền liền vùng H2-T4 (video B) từ 28/12/2026. `BoardWarningMotion` vẫn lo fade-in/out/chuyển vùng và nhịp thở chung với HUD_04. |
| BOARD_03_COUNT | Số nước trên từng ô bị nhắm | Vòng tròn viền trắng ở góc trên phải của ô (`BOARD_03_COUNT_01`, `_02`...). Số nước còn được bảo đảm, lấy từ `RivalCountdownDisplay.Cells`. Đợt có đồng hồ: giây chỉ hiện ở HUD_04, số đổi đỏ cùng lúc với HUD_04; `!` khi không còn nước bảo đảm (True timer). |
| BOARD_03_OUTGOING | Khung warning đang kết thúc/chuyển vùng | Layer runtime dùng đúng `BoardZoneGraphic`, chỉ fade-out ngắn cùng số của nó và bỏ qua raycast. Không có PNG hoặc màu/viền mới. |
| BOARD_04 | Khung ngoài | Mesh theo phối cảnh, bevel mỏng và cạnh trước có độ dày |
| BOARD_SOLD_OUT_01 | Mực in trên ô cạn hàng | PNG V2 với một vòng dày, hai sao và chữ SOLD OUT đậm, hẹp trên băng đỏ sẫm. Cùng mặt gỗ BOARD_02 |
| BOARD_SOLD_OUT_01_Imprint | Vết hằn dưới mực | Viền hằn khớp silhouette dấu V2, phối shadow trong và highlight nhẹ theo ánh sáng của gỗ |
| BOARD_SOLD_OUT_01_EmptyTile | Nền gỗ SOLD OUT V1 | ID giữ cho asset pack cũ. Renderer V2 dùng BOARD_02 |
| BOARD_SOLD_OUT_01_StampTool | Con dấu cao su | Giữ ID lớp con dấu; PNG gốc dùng dự phòng |
| BOARD_SOLD_OUT_FlightLayer | Lớp thân dấu bay | Một lớp runtime phía trên Red Zone. Thân hàng gần vẽ trên hàng xa khi các nhóm đi qua nhau. |
| BOARD_SOLD_OUT_01_StampPoses | Atlas tư thế con dấu V2 | 11 pose RGBA 512×512 từ cùng một mô hình, đặt tâm ở giữa đế (.50, .29). Approach 0–4, Press 5, Lift 6–10. Nạp một lần cho ANIM_13 |
| FX_SOLD_OUT_Impact / FX_SOLD_OUT_PressShadow / FX_SOLD_OUT_Dust | Tác động trong ô | Tia kem vàng và bóng tiếp xúc mềm dựng bằng mesh. ID bụi giữ cho asset pack cũ |
| CELL_R02_C03 | Example row 2 column 3 | Runtime hierarchy name, 1-based from top-left; actual position responsive |
| CHAR_03 | Left player pop-in | Optional sprite, only if safe reaction space exists |
| CHAR_04 | Right rival pop-in | Optional sprite, same constraint |
| REACT_01 | Reaction strip, between board and footer | Grouped caption / pop-in parent; may be inactive on compact screen |
| HUD_06 | Bottom control strip | Sprite background; booster placeholders in normal mode and authoring controls in debug |
| HUD_07 | Feedback/result text | Text node |
| HUD_08 | Top-left logo | Optional sprite above the title fallback |
| HUD_09 | Footer right gameplay Settings (ĐÃ DUYỆT 31/12/2026, Option 2) | Nút bánh răng xanh ngồi ngang hàng cụm 3 Booster trên kệ mini xanh–kem riêng (`SETTINGS_SHELF_BLUE`) bên phải quầy hồng (`BOOSTER_SHELF_WOOD`). |
| SETTINGS_SHELF_BLUE | Kệ mini xanh dương–kem bên phải quầy Booster (additive ID, 31/12/2026) | Sprite 260×400 đồng bộ ánh sáng và mặt bàn 2.5D với `BOOSTER_SHELF_WOOD` (1024×400), tự kéo bleed dưới Safe Area. |
| HUD_10 | Turn counter below Settings | Panel with label and total valid turns played |
| HUD_11 | VS strip above the board | Container for avatars, reaction labels, HUD_11_BADGE and two meters |
| HUD_12 | Player progress track | Collected goal items divided by total goal items |
| HUD_13 | Rival progress track | Món Rival đã lấy chia cho tổng số ô đỏ tối đa của các đợt. Thanh trống khi level không có Rival Event. |
| HUD_14–16 | Booster strip, left to right: Undo (Quay lại 1 nước), Shuffle (Đảo hàng), Hammer (Búa) | Working buttons since `feature/boosters` (ĐỀ XUẤT, [BOOSTERS.md](BOOSTERS.md)). Before its unlock level a slot shows `BOOSTER_LOCKED_01` and `LV n`; after it, `BOOSTER_COUNT_01` with the uses left; dimmed when it cannot be used now. The IDs name the slots (left, centre, right), not the booster; Undo replaced the Bomb and the order changed on 28/12/2026 |
| HUD_17 | Timed rival countdown bar | Thin strip at the bottom of the warning text, above the board. Visible only while a timed threat is active; fill = remaining active seconds, Danger colour in the last 3 s. Optional sprite HUD_17 (track); fill uses the HUD_17_FILL child |
| HUD_18 | FLASH SALE tracker pill (ĐỀ XUẤT 12/12/2026) | Small gold pill in the free strip under HUD_08, above CHAR_01. Text `SALE IN 3 \| 2 WAVES LEFT`, last wave `LAST SALE IN n`, item types when `saleVisibility=items`, suffix ` \| SOONER IF STUCK` when the level opts into `saleRescue`. Only on sale levels; hidden after the last wave. Never red (distinct from HUD_04/HUD_17), never over the board. Optional sprite HUD_18; placement is a placeholder for the art pipeline |
| HAND_01 | Player hand over match target (ID lưu cho asset cũ) | Đã ngừng hiển thị theo quyết định 18/12/2026. |
| HAND_02 | Rival hand over stolen target | Một tay cho mỗi món thực sự bị lấy. Sprite gốc được lật ngang cho tay đi từ trái. |

## Grocery IDs (all occurrences use same sprite)
ITEM_01 tomato; ITEM_02 milk; ITEM_03 cheese; ITEM_04 eggs; ITEM_05 lettuce; ITEM_06 steak. Current 15 levels use first four. Use sprite artwork with transparent background. ITEM_EMPTY is a debug node, not an asset request.
Fresh Market (ĐỀ XUẤT 22/12/2026, thêm ID mới, không đổi ID cũ): ITEM_07 grapes (G); ITEM_08 carrot (R); ITEM_09 fish (F); ITEM_10 chicken drumstick (D); ITEM_11 banana (B); ITEM_12 broccoli (O). Cùng importer với ITEM_01 (Sprite, 100 PPU, pivot giữa, 512, không mipmap). Level nào hiện món nào: docs/FRESH_MARKET_ITEM_SCHEDULE.md.

## Animation IDs
| ID | Trigger | Source / current state |
|---|---|---|
| ANIM_01 | Valid swap | 140 ms, two item visuals tween |
| ANIM_02 | Invalid swap | 200 ms, small nonblocking shake; rollback engine unchanged |
| ANIM_03 | Line match | 180 ms, shrink before removal |
| ANIM_04 | Square 2x2 | 220 ms, shrink + match FX và hàng bay vào Shopping List |
| ANIM_05 | Gravity | 200 ms, move actual item visuals down using column mapping |
| ANIM_06 | Cascade | Repeat match/gravity waves; no extra input lock; reserved ID for future dedicated VFX |
| ANIM_07 | Rival grab | Điểm nắm nằm đúng tâm sprite món theo phép chiếu. Nếu lấy nhiều món, tay đi vào từ hai phía. Tay mang món rời ô khi gravity bắt đầu. Các ô vừa cạn của lượt này vào chung đợt SOLD OUT khi board ổn định. |
| ANIM_08 | Rival miss | 300 ms, snapshot and feedback with the existing miss sound and avatar reaction. HAND_02 plays on successful pickup (ANIM_07). |
| ANIM_09 | Dual reaction | 650 ms, major 900 ms; grouped feedback, no extra input lock, pop-in only if space |
| ANIM_10 | Win | Terminal priority paired reaction; final celebration pending |
| ANIM_11 | Lose | Terminal priority paired reaction; final animation pending |
| ANIM_12 | Collect to list | 250 ms reserved tuning field; actual fly-to-goal tween pending |
| ANIM_13 | Ô mới SOLD OUT | Mặc định 0–160 ms lao xuống, 160–280 ms giữ tiếp xúc và nén gỗ 7%, 280–460 ms nhấc và lộ mực, 460–600 ms mực ổn định. Đợt nhiều hàng cùng hạ đến sát gỗ, chạm lần lượt từ trên xuống rồi cùng nhấc. Bỏ qua hàng trống. Nhịp mặc định khoảng 67 ms, tương đương hai khung ở 30 fps hoặc bốn khung ở 60 fps. Nhiều hàng rút nhịp theo nguyên khung trong giới hạn lệch 250 ms và tổng mặc định tối đa 850 ms |
| ANIM_14 | Timer expire pulse | 350 ms vertical pulse of HUD_17 when the active timer reaches zero; skipped with reduced motion. Placeholder tween, final FX pending. (Was ANIM_13 on the unmerged time-rival branch; renumbered at integration because main assigned ANIM_13 to SOLD OUT.) |
| ANIM_17 | FLASH SALE sweep banner (ĐỀ XUẤT) | 350 ms (`saleSweep`) gold strip with FLASH SALE text sweeping left to right along the top row; fades in and out, no fall, no stamp, no popup. Skipped with reduced motion. Optional sprite ANIM_17. Placeholder tween |
| ANIM_18 | FLASH SALE restock drop (ĐỀ XUẤT) | 300 ms (`saleDrop`) restocked items fall in from above the board with a small ease-out-back bounce, then the normal cascade. Driven by `FeelPlanner.SaleDrops` (frame kind Sale). Reduced motion: instant |
| ANIM_19 | Undo return (ĐỀ XUẤT) | 220 ms (`undo`) pop of the items that came back or changed. Input stays open. Reduced motion: instant |
| ANIM_20 | Shuffle (ĐỀ XUẤT) | 460 ms (`shuffle`) every moved item flies above the tiles, through the middle of the board, to its new cell. Driven by `FeelPlanner.ShuffleMotions`. Reduced motion: instant |
| ANIM_21 | Coin count | 550 ms (`coinCount`) số coin chạy lên và khung coin nảy nhẹ, ở màn thắng và sau quảng cáo x2. Reduced motion: hiện ngay số cuối |

FeelSettings on MobilePrototype inspector, durations in seconds, clamped 0–1.2. Reduced motion bypasses tweens. Combo counts player match waves per turn, not item count. Major nonterminal reaction cooldown 3 valid turns, terminal win/lose overrides. Resolve board first; reaction does not lock input. These are prototype timings, not final acceptance. Actual UI/animation clips, mobile frame pacing, touch QA need Unity.

## How to replace / review
- Sprite import: Assets/Resources/Visuals/<ID>.png, Texture Type Sprite (2D and UI), Single, apply. Only sprite-bound rows above automatically load. Text nodes, reserved animation IDs and future prefab clips require code/prefab work; no false claim of full drop-in animation replacement.
- Play mode hierarchy: MobilePrototype/PrototypeCanvas/SafeArea, named IDs on panel/sprite nodes. Each cell named CELL_Rxx_Cxx, GrocerySprite child named ITEM_xx at runtime. Inspector VisualSlot contains ID. Enable Show Visual Ids on MobilePrototype before Play to display item IDs/coordinates and current frame ID. For exact animation review, include level/turn and screenshot or clip.
- Example feedback: "ITEM_02 thay sữa", "CHAR_02 đổi expression", "ANIM_05 nhanh hơn 20%", "LV12 CELL_R02_C02 HAND_02 bị lệch". Asset substitutions should preserve original approved 3D casual style and aspect; don't modify board rules.
- See [art manifest](ART_ASSET_MANIFEST.md) for the installed sprites, expression variants, modal layers, event bindings and remaining gaps. The ID map is authoritative for future edits. Extend with new IDs and preserve existing names.

## Feedback V2 extension
See [FEEDBACK_V2.md](FEEDBACK_V2.md) for GOAL_ITEM_01–06, FX_01/02, HAND_03 and SFX_01–09. ANIM_12 flies credited items to the Shopping List. HAND_02 uses approach/hold/retreat during a successful Rival grab. HAND_01 and HAND_03 are retained as asset IDs and are no longer displayed.

## SOLD OUT

ĐÃ DUYỆT 20/12/2026: BOARD_SOLD_OUT_01 hiển thị trên mọi ô trống khi board ổn định, kể cả ô đang chờ FLASH SALE. ANIM_13 bắt đầu ngay sau từng gravity đã nén cột; các nhóm từ những wave cascade riêng có thể chạy đồng thời với timeline đầy đủ của mỗi nhóm và gộp tiếng dập trùng frame. Gravity không có món di chuyển không cần chờ tween. Các dấu tiếp tục chạy trong ANIM_17. Trong ANIM_18, mực trên ô đích giữ đến lần chạm đầu của món rơi rồi biến mất; hitbox nhận lại theo snapshot có hàng và input đợi board ổn định. Ô trống tạm trong animation không phát sinh dấu mới.

ANIM_13 gom các ô mới SOLD OUT từ player, Rival, gravity và cascade khi board đã ổn định. Một đồng hồ unscaled điều khiển cả đợt. SFX_10 phát một lần tại điểm chạm của từng hàng theo tùy chọn Sound. Một AudioSource dành riêng thay đuôi tiếng cũ khi hàng kế tiếp chạm, và các điểm chạm rơi trong cùng một frame chỉ phát một tiếng. Các ô nhận lại hàng hủy hiệu ứng ngay theo snapshot render. Reduced Motion hiện dấu tĩnh ngay và phát một tiếng cho lượt. Con dấu xoay từ tư thế lộ mặt dưới sang ép phẳng rồi nghiêng theo hướng ngược lại khi nhấc. Thân dấu bay phía trên lớp Red Zone, không bị viền cảnh báo cắt ngang, và dùng chung một atlas. Con dấu giữ opacity 100% từ lúc xuất hiện đến gần cuối pha nhấc, chỉ fade ở đoạn cuối khoảng 16 ms. Trong đợt nhiều hàng, tất cả con dấu hạ cùng nhau đến sát gỗ. Từng hàng đi nốt một đoạn ngắn để chạm theo nhịp. Sau cú chạm cuối, toàn đợt cùng nhấc và lộ mực. Đợt một hàng giữ chuyển động cũ. Khi bắt đầu một lượt hợp lệ mới hoặc Rival bắt đầu resolve, đợt cũ chốt thành mực tĩnh ngay để không chồng lên swap, match và gravity. Các lớp hiệu ứng được chuẩn bị trước khung đầu của đợt đóng dấu. Bóng, tia, mực và vết hằn được cắt trong ô. Các lớp hiệu ứng bỏ qua raycast.

Inspector `Board Look` điều khiển độ phối cảnh, tỷ lệ cạnh trên, rim/padding/gap, kích thước và bóng hàng, kích thước và độ hằn dấu, thời lượng, nén gỗ và impact. Nhịp theo hàng được cấu hình trong SoldOutStampWave. BOARD_01/03/04 và bóng đặt hàng được dựng bằng mesh uGUI.

`Board Look → Wood Palette` chọn Warm Caramel, Honey Wood hoặc Peach Caramel. Shader `BoardWood` dùng alpha và relief gốc của BOARD_02, làm dịu vân gỗ rồi ánh xạ ba dải sáng tối riêng. Cùng palette cấp màu cho viền, lòng khay và cạnh trước BOARD_01/04. Bóng hàng nâu ấm có strength 0,32. Dấu V2 vẫn dùng một lớp mực và một lớp vết hằn riêng.

## Mobile flow IDs
See [Mobile flow](MOBILE_FLOW.md) for Loading, Map, Settings, Win and Lose. `HOME_*` remain reserved for historical art review after Level Map replaces Home.

| ID | Runtime binding |
|---|---|
| `LOADING_BG_01` / `LOADING_LOGO` | Full-screen graded variant of BG_01 and the shared HUD_08 logo |
| `LOADING_CHAR_01` / `LOADING_TIP_ICON` | Transparent art cut from the approved Loading reference |
| `LOADING_BAR_TRACK` / `LOADING_BAR_FILL` / `LOADING_TEXT` | Reuses HUD_12 and HUD_12_FILL. The bar reports completed work at startup and when opening a level from the map. `LOADING_TEXT` only appears when loading fails (no percentage since 28/12/2026) |
| `MAP_BACKDROP` | Solid backdrop covers viewport outside the map Safe Area |
| `MAP_BG_01` / `MAP_PATH_01` | Legacy floor sprite and the fixed cream route sprite MAP_PATH_01 |
| `MAP_LEVEL_{NN}` | Live catalog position. Completed is green, Current is gold, and Locked is gray with a lock. The fixed window has up to three locked nodes above Current and one completed below |
| `MAP_HEADER` / `MAP_SETTINGS` | Fixed header and Settings access |
| `MAP_CONTINUE` / `MAP_DISCARD_01` | ID lịch sử của luồng saved attempt đã bỏ ngày 18/12/2026. |
| `ANIM_15` | Completion, movement along the fixed path, and reveal after the latest unlock. Settings can finish the transition immediately |
| `HUD_05_BG` | Cream panel behind tutorial copy, drawn using `HOME_STATUS_CARD` with 9-sliced edges |
| `WIN_STARS` | Reserved decorative stars sprite (hidden on Open-Stage Win popup per owner direction 22/12/2026) |
| `WIN_SUMMARY_CARD` / `LOSE_SUMMARY_CARD` | Slim S3 Open-Stage 3D sculpted checkout plaque (`RESULT_PLAQUE_WIN` / `RESULT_PLAQUE_LOSE`, 9-sliced `840×460`): left compartment shows icon-only Shopping List items + glossy `RESULT_BADGE_OK`/`RESULT_BADGE_MISS` (1–3 items 1 row, 4–6+ items centered 2-row grid with `RectMask2D`), right compartment holds `RESULT_SEAL_PAID` / `RESULT_STAMP_SOLD_OUT` / `RESULT_STAMP_NO_MOVES` |
| `RESULT_PLAQUE_WIN` / `RESULT_PLAQUE_LOSE` | 9-sliced 3D sculpted double-bevel checkout plaques (`840×460`, border 84px) |
| `RESULT_SEAL_PAID` / `RESULT_STAMP_SOLD_OUT` / `RESULT_STAMP_NO_MOVES` | Embossed 3D gold-emerald PAID seal & distressed crimson rubber stamps (`256×256`) |
| `RESULT_BADGE_OK` / `RESULT_BADGE_MISS` | Glossy 3D emerald checkmark & crimson X status circles (`128×128`) |
| `LOSE_PLAYER_STEAM` | Player angry steam puffs on Lose Popup | Left and mirrored right (`LOSE_PLAYER_STEAM_R`) sprites beside `LOSE_PLAYER_ANGRY` ears |
| `ANIM_16` | Gentle glow on Current. Static with Reduced Motion |
| `INTRO_VIDEO_01` / `INTRO_POSTER_01` / `INTRO_SKIP_01` | First-launch intro video and its first picture, which Loading dissolves into (`ANIM_INTRO_ARRIVE`), and its small pink Skip label (fades in halfway) (proposal 24/12/2026). See [Intro video](INTRO_VIDEO.md) |
| `INTRO_SIGN_01` / `ANIM_INTRO_SIGN` | SALE sign cut from the last video frame: fills the screen, then parts between A and L (SA / LE) to reveal Level 1. Replaced by a short fade with Reduced Motion |
| `HAND_04` / `ANIM_TUT_SWIPE` | Pointing hand of the first-time lessons and its 1.7 s swipe loop. Pivot on the finger tip, 1.12 cells wide (Microsoft Fluent Emoji 3D, MIT) (proposal 24/12/2026). See [Tutorial](TUTORIAL_SYSTEM.md) |
| `ANIM_TUT_TAP` | The same hand tapping a booster button or an item, 1.15 s loop (`TutorialPlan.TapAt`): lifts off and grows a little, then presses. Reduced Motion: still (proposal 28/12/2026) |
| `TUT_BUBBLE_01` / `TUT_RING_01` / `TUT_DIM_01` | Speech card over the avatar row with CHAR_01_P03 (Level 2: CHAR_02_R04, CHAR_01_P05, CHAR_01_P04), gold ring around a goal, the SALE tag, the Rival countdown or a booster button with its count badge, and the dim shader with rounded cut-outs |
| `UI_COIN_01` / `UI_COIN_PILL_01` | Đồng xu vàng có sao và khung kem chứa số coin (29/12/2026, [COIN_ECONOMY.md](COIN_ECONOMY.md)). Dùng chung cho mọi vị trí coin dưới đây |
| `MAP_COINS` | Số coin trên Map, bên trái `MAP_SETTINGS` |
| `COIN_BALANCE` | Số dư ở góc trên phải của màn thắng, popup Revive và hộp mua booster |
| `WIN_06` / `WIN_07` | Nút x2 bằng quảng cáo màu hổ phách (`UI_BUTTON_AMBER`, pill xanh dương `AD`, từ Level 5) và nhãn `+Coin` (`WIN_07`) đặt trực tiếp trong nút nhận coin chính (`WIN_03`/`WIN_05`) |
| `REVIVE_01` / `REVIVE_02` | Popup 1 khi thua (`Continue?`, dùng khung `SET_01_PANEL` + `UI_MODAL_INNER_CARD`) chứa icon món còn thiếu (không khung trắng, không badge `xN`), nút `LOSE_06` (`Play On` 150 coin) và nút đóng `X` (`REVIVE_02`) dẫn sang `LOSE_01` (29/12/2026) |
| `LOSE_06` | Nút Revive `Play On` kèm giá coin trong `REVIVE_01`. Mờ khi thiếu coin; khi không có board đáng bán thì mở thẳng `LOSE_01` (không còn nút `LOSE_05` Undo ở màn thua) |
| `SET_08` | Nút chính `Resume` (trong ván) / `Done` (trên Map) trong `SET_01`, đặt trên hàng 2 cột `SET_06` (`Restart`, màu hổ phách) và `SET_07` (`Home`, màu xanh dương) (29/12/2026) |
| `UI_MODAL_INNER_CARD` / `UI_BUTTON_AMBER` / `UI_BUTTON_BLUE` | Sprite 9-slice dựng sẵn theo phong cách glossy cho thẻ kem bên trong popup (`REVIVE_01`, `BUY_01`, `SET_01`) và nút màu hổ phách (`WIN_06`, `SET_06`) / xanh dương (`SET_07`) (29/12/2026) |
| `BUY_01` / `BUY_02` / `BUY_03` | Hộp mua một lượt booster (dùng khung `SET_01_PANEL` + `UI_MODAL_INNER_CARD`), icon + nhãn `x1`, mô tả `BUY_01_TEXT`, cảnh báo thiếu coin `BUY_01_SHORT`, nút xanh ghi giá coin (`BUY_02`), nút đóng (`BUY_03`) |
| `AD_TEST_01` | Quảng cáo giả để chơi thử, chỉ có trong Editor và development build |

## FLASH SALE (ĐỀ XUẤT 12/12/2026)
HUD_18, ANIM_17 và ANIM_18 là ID mới; không đổi hoặc tái dùng ID nào trước đó (ANIM_13 SOLD OUT, ANIM_14 timer, ANIM_15/16 map, HUD_17 timer, SFX_10 SOLD OUT). SFX_11 được giữ chỗ cho âm thanh FLASH SALE, chưa có file và chưa phát. Luật và smoke test: [FLASH_SALE.md](FLASH_SALE.md).

## Pot-Free Main Screen (lịch sử)

| ID | Thành phần |
|---|---|
| MAIN_BG_01 | Tấm nền phố chợ cố định, phủ ngoài Safe Area |
| MAIN_CHAR_IDLE / MAIN_CHAR_WIN / MAIN_CHAR_LOSE / MAIN_CHAR_WIN_STREAK | Bốn pose composite dùng chung pivot và xe hàng từ hàng đầu Character Expression Sheet |
| MAP_FIXED_CHARACTER | Image cố định đổi giữa bốn pose trong phiên |
| MAP_NODE_COMPLETED / MAP_NODE_CURRENT / MAP_NODE_LOCKED | Ba mặt node xanh lá / vàng / xám cùng tỷ lệ và bevel |
| MAIN_LOGO_01 / MAIN_SETTINGS_01 / MAIN_NAV_01 / MAIN_PLAY_01 | Art cố định tách từ Pot-Free |
| MAIN_LIVES_01 / MAIN_COIN_01 / MAIN_SHOP_01 / MAIN_CHALLENGE_01 | Slot preview, ẩn trong Production |
| MAIN_DAILY_REWARD / MAIN_EVENTS / MAIN_SPECIAL_OFFER / MAIN_SEASON_PASS / MAIN_STARTER_PACK / MAIN_DAILY_CHALLENGE | Slot LiveOps cố định trong preview |
| MAP_PLAY | Nút chính Play mở ván mới của Current, hoặc Replay màn cuối khi đã hoàn thành catalog. |
| ANIM_15 / ANIM_16 | Hoàn thành và chuyển node dọc đường cố định / pulse nhẹ của glow Current |
| MAP_PATH_01 | Sprite alpha đường cream từ Asset Pack Preview, căn theo phối cảnh Pot-Free và gắn ID runtime MAP_PATH_01. |
| MAP_FIXED_PATH_01 | Sprite render của vòng trước, giữ làm bản đối chiếu. |
| MAP_CURRENT_GLOW | Halo của Asset Guide ở node Current, xuất hiện khi bỏ khóa. |
| MAP_CURRENT_HIGHLIGHT | ID lịch sử của tia vàng trên node, đã dừng render. Tia trong sprite nhân vật Win vẫn giữ. |
| MAP_PATH_FIRST_01 | Sprite đường ngắn dành cho profile chưa có Completed Node. Dùng chung spline với MAP_PATH_01. |
| MAP_NODE_SHADOW | Contact shadow nâu hồng, bám đáy node và đổi tỷ lệ theo phối cảnh. |

## Checkout Conveyor Final V2

| ID | Runtime |
|---|---|
| MAIN_CHECKOUT_BG | Tranh nền tĩnh, gồm ray và mặt băng. Dùng chung khung 941×1672 với tọa độ giỏ |
| MAP_CHECKOUT_SLATS | Mesh UI lấy UV trên lòng băng của MAIN_CHECKOUT_BG và chỉ bật khi năm vị trí dịch chuyển sau thắng |
| MAP_BASKET_COMPLETED / MAP_BASKET_CURRENT / MAP_BASKET_LOCKED | Canvas 768×768, pivot runtime (.5, .0833). Xanh, vàng và xám tím |
| MAP_COMPLETED_ICON / MAP_LOCK_ICON / MAP_CURRENT_GLOW | Ảnh nguồn FinalPolish, giữ GUID hiện có |
| MAP_CURRENT_HALO | Lớp tán sáng nền lấy cùng silhouette MAP_CURRENT_GLOW. Viền sáng ôm giỏ dùng lớp MAP_CURRENT_GLOW |
| MAP_BASKET_SHADOW | Một bóng mềm bám điểm chạm dưới mỗi giỏ |
| FX_CHECKOUT_SCAN / FX_CHECKOUT_SPARK / FX_DISPATCH_TRAIL | Một lần quét và lóe khi thắng, trail theo giỏ rời bên phải, spark lúc mở khóa |
| MAP_LEVEL_{NN} | Level và điểm chạm của giỏ. FIVE VISIBLE LEVEL BASKETS gồm một Current và tối đa bốn Locked |
| MAP_LEVEL_NUMBER | Lilita One, fill kem, viền theo trạng thái và bóng scale theo khung giỏ |
| ANIM_15 / ANIM_16 | Scan, check pop, nhún rồi dispatch, tiến hàng cùng slat và mở khóa / viền sáng cùng halo pulse nhẹ |

Các ID đường kem và node tròn được giữ trong lịch sử asset.

## Checkout Conveyor Difficulty Add-on V1

| ID | Runtime |
|---|---|
| MAP_BASKET_CURRENT_NORMAL / MAP_BASKET_CURRENT_HARD / MAP_BASKET_CURRENT_SUPER_HARD | Ba sprite màu Current vàng, đỏ và tím, chung pivot |
| MAP_BASKET_LOCKED_NORMAL / MAP_BASKET_LOCKED_HARD / MAP_BASKET_LOCKED_SUPER_HARD | Ba sprite Locked đã lên màu, ghép với MAP_LOCK_ICON |
| MAP_BASKET_COMPLETED_SHARED | Sprite xanh chung trong pha hoàn thành và dispatch |
| MAP_DIFFICULTY_BADGE_NORMAL / MAP_DIFFICULTY_BADGE_HARD / MAP_DIFFICULTY_BADGE_SUPER_HARD | Nhãn theo Level Type từ lúc Locked đến hết dispatch |

## Hệ thống Typography (TMP SDF — `codex/typography-ui-polish`)

Giữ nguyên toàn bộ Visual ID hiện có (`HUD_*`, `MAP_*`, `WIN_*`, `LOSE_*`, `SET_*`, `LOADING_*`, `REACT_*`, `BOARD_SOLD_OUT_*`). Toàn bộ text runtime gắn vào các slot này đã chuyển sang `TMP_Text` (`TextMeshProUGUI`) qua `TypographySystem` và `TypographyConfig` (xem [TYPOGRAPHY_SYSTEM.md](TYPOGRAPHY_SYSTEM.md)).

| ID mới | Mục đích |
|---|---|
| `TYPOGRAPHY_SHOWCASE` | Màn QA runtime (`TypographyShowcase.cs`) hiển thị toàn bộ 16 mục showcase §23, node Level Map 1–4 chữ số và dòng kiểm thử dấu tiếng Việt trên đúng UI sprite thật của game. |

**Bảo vệ SOLD OUT:** Font, mực, vết hằn, Stamp Tool, atlas 11 frame và `ANIM_13` (`SoldOutStamp.cs`, `SoldOutWave.cs`, `BOARD_SOLD_OUT_*`) được giữ nguyên hoàn toàn, không chịu tác động của hệ thống typography UI.

## Final Gameplay UI Redesign (`codex/gameplay-ui-redesign`)

Giữ nguyên toàn bộ Visual ID cũ (`BG_01`, `HUD_01..18`, `BOARD_01..04`, `CHAR_01..04`, `ITEM_01..06`, `HAND_01..03`, `ANIM_01..18`, `BOARD_SOLD_OUT_*`). Bổ sung các slot ID mới:

| ID mới | Mục đích |
|---|---|
| `HUD_LEVEL_BADGE` / `LEVEL_BADGE_EASY` / `NORMAL` / `HARD` / `SUPER_HARD` | Capsule A2 nền kem (980×352) căn giữa trên cùng. Easy và Normal dùng cùng màu hồng dâu, Hard viền đỏ và icon lửa vàng, Super Hard viền tím toàn bộ và icon vương miện vàng. Chữ `LEVEL N` động căn giữa vùng kem còn lại, theo màu lớp. Đọc độ khó thực tế từ `LevelDifficultyResolver`, ưu tiên `level.difficultyClass` của level đang chơi (cùng trường với giỏ Checkout), giữ ID riêng của mỗi lớp. |
| `SHOPPING_LIST_PANEL` | Khung Shopping List căn giữa trục `x = 0.50` trong `HUD_03`, phân bố đều 1–4+ goal với icon trên / số dưới. |
| `FLASH_SALE_BODY_GRAY` / `FLASH_SALE_BODY_GOLD` / `FLASH_SALE_BODY_BROKEN` / `FLASH_SALE_MASK` / `FLASH_SALE_FILL_EDGE` | Tem FLASH SALE kiểu `T2` (đinh ghim tròn 3D ở đỉnh vòm) trong `HUD_18`: bản xám đơn sắc ở 0%, năng lượng vàng dâng từ đáy lên đỉnh bật màu đồng bộ trên nền + số (`2/1/0`) + vệt mặt mực sáng sống động (`FLASH_SALE_FILL_EDGE`) khi đang tích; riêng khi **đợt SALE cuối cùng nổ vỡ V1 (`1 → 0`)**, đổi sang sprite `FLASH_SALE_BODY_BROKEN` (Kiểu 2: mẻ góc đáy + vết nứt xám tối, giữ số `0` mờ) lắc lư tự nhiên trên đinh ghim; màn không có SALE vẫn giữ bản xám nguyên `0`. |
| `VFX_SALE_ACTIVATION_BURST` / `VFX_SALE_ENERGY_TRAIL` / `VFX_SALE_SWEEP_TEXT` / `VFX_SALE_REFILL_STREAK` / `VFX_SALE_SPARKLE` | Chuỗi FLASH SALE nâng cấp (`MobilePrototype.SaleVfx.cs` & `MobilePrototype.CollectVfx.cs`): Match bắn Comet vàng-trắng 8 chấm vào tem (kể cả lượt kích hoạt) → chạm tem bùng flash + 6 sparkle + dâng mực ngay → trạng thái đang tích thở glow ấm & gợn mặt mực → đạt 100%: còn lượt (`2→1`) phồng `1.34×` xả 2 vòng sóng + 12 sao (tem giữ nguyên, rút về `1`); đợt cuối (`1→0`) phồng `1.42×` nổ vỡ V1 (10 mảnh vàng + 2 vòng sóng + 14 sao → chuyển sang `FLASH_SALE_BODY_BROKEN`) → Comet cong xuống board + board flash → `FLASH SALE!` sweep (`ANIM_17`) → Refill drop + streaks (`ANIM_18`). |
| `RIVAL_COUNTDOWN_BG` / `RIVAL_COUNTDOWN_BG_URGENT` / `RIVAL_COUNTDOWN_ICON_WARN` / `RIVAL_COUNTDOWN_ICON_TIMER` / `HUD_11_CLASH_FX` | Pill S2 hồng pastel viền trắng ngọc rộng thoáng (`640×176`, đồng bộ 3 nút Booster; viền vàng ở trạng thái gấp `1 MOVE` / `≤ 3s`) căn đối xứng trục giữa `x = 0.50` dưới `VS`, dùng icon cảnh báo tam giác vàng (Turn-Based) / đồng hồ (Timed) và `HUD_17` ở đáy pill; `HUD_11_CLASH_FX` là lớp quầng xung đột cố định theo phe (**Hồng trái — Player ↔ Tím phải — Rival AI**, không xoay để giữ đúng màu nhân vật) kèm tia lửa nhịp thở/bùng phía sau `HUD_11_BADGE` (tĩnh khi bật Reduced Motion); viền ngoài `HUD_13` đồng bộ màu tím vòng Avatar AI `CHAR_02`. |
| `BOOSTER_SHELF_WOOD` / `BOOSTER_CONTACT_SHADOW` | Kệ gỗ siêu thị và bóng tiếp xúc oval dưới 3 booster `HUD_14/15/16` trong footer (bỏ nền hồng `HUD_06`). |
| `HUD_12_CART_0..3` / `HUD_13_CART_0..3` | Nút tròn tối giản `P2` viền trắng ngọc mang icon giỏ trắng (Player xanh hướng phải `→`, Rival AI tím hướng trái `←`, chuyển vàng rực khi `≥ 85%`), chỉ hiện khi tiến trình `> 0%`, chạy bám đầu thanh và dừng gọn tách hẳn khỏi `VS` ở `100%`. |

## Endless Rush (visual concept duyệt 28/12/2026; đã đạt Unity Play Mode, chờ máy thật)
Nhánh riêng `feature/endless-rush-visual`, không dùng lại ID cho gameplay campaign. ER_BG_01, ER_HUD_SCORE_01, ER_BOARD_FRAME_01 là ba sprite mới trong Resources/Visuals. ER_CELL_Rxx_Cxx là cell stable ID. ER_SCORE, ER_BEST, ER_RECORD_TRACK/FILL, ER_NEW_RECORD, ER_SALE_TAG/SEG_N/COUNT đọc snapshot. ER_CELL_EDGE/COUNT_BADGE: tím khi 2, đỏ khi 1, tọa độ từ engine. ER_RAID_HAND/CARGO chỉ có trong raid; ER_MATCH_SPARK, ER_GRAVITY_ITEM, ER_SALE_DROP/SWEEP đọc frame. Các hiệu ứng không nhận raycast, Reduced Motion có trạng thái tĩnh. ER_NAV_* và ER_LOBBY/TUT/RESULT_* là flow riêng. Danh sách và nghiệm thu: [ENDLESS_RUSH_VISUAL.md](ENDLESS_RUSH_VISUAL.md).


### Endless Rush — feel pass 2 (28/12/2026)
Slot mới: `ER_CHARGE_COMET`, `ER_SALE_SEG_FILL_N`, `ER_SALE_BURST`, `ER_SALE_REFILL_STREAK`, `ER_RAID_IMPACT`, `ER_RAID_SAVE_SPARK`, `ER_RECORD_SPARK`, `ER_CELL_THREAT`, `ER_CELL_SELECTION`, `ER_HAPTIC`. Giữ toàn bộ ID ER/campaign đã có. Sprite bind lại từ asset có sẵn VFX_SALE_ENERGY_TRAIL/ACTIVATION_BURST/REFILL_STREAK/SPARKLE, FX_COMBO; không thêm/mượn asset ngoài. `ER_POINTS` chuyển lên register, không chồng `ER_FEEDBACK`. Score count-up và badge progress là presentation snapshot. Pool image, tag charge/drop, raid một tay, warning và stamp được tune trong EndlessRushFeel. Reduced Motion không mất dữ liệu. Xem [Endless Rush visual handoff](ENDLESS_RUSH_VISUAL.md).

### Endless Rush — tích hợp (28/12/2026)
Slot mới: `ER_SWAP_ITEM` (hai món đang swap, lớp FX), `ER_NAV_BLEED` (nền thanh nav tràn xuống mép màn hình). `ER_NAV_PLAY_ICON` chuyển từ chữ sang sprite. Bỏ `ER_UNLOCK` vì lặp chữ trên `ER_LOBBY_PLAY`. Các ID khác giữ nguyên.

### Shared Bottom Navigation — Basic 1 • P5 Adaptive Theme (ĐÃ DUYỆT 29/12/2026)
Thống nhất một thanh footer 3 tab bằng nhau (`Shop` — `Home` — `Challenge`) dùng chung cho cả Home (`LevelMap`) và Challenge (`EndlessRush` Lobby) qua `MobilePrototype.BottomNav.cs` (`SharedNavHeightRatio = 0.182f`), tách nút `MAP_PLAY` lên trên thanh footer để không nhảy layout hay trùng chữ `PLAY`. Bảng màu thích ứng **P5**: Home tím mận hồng ấm (`#733282 → #411652`, viền đỉnh `#FFC8DE`), Challenge xanh teal đậm (`#0D8280 → #05474A`, viền đỉnh `#FFE28A`).
- Sprite icon mới (512×512 RGBA transparent, 3D Clay không viền 2D, không bake chữ — cập nhật bộ duyệt 29/12/2026): `NAV_ICON_SHOP_01` (hộp quà hồng dâu thắt nơ vàng + đồng xu ngôi sao vàng 3D), `NAV_ICON_HOME_01` (ngôi nhà 3D mái vàng mật ong, tường kem, cửa gỗ nâu), `NAV_ICON_CHALLENGE_01` (vương miện vàng 3D + đệm nhung đỏ + ngọc ruby/teal). Giữ nguyên GUID `.meta`.
- Slot runtime mới: `MAIN_NAV_BG`, `MAIN_NAV_HOME`, `NAV_TOP_RIM`, `NAV_DIVIDER_1`, `NAV_DIVIDER_2`. Toàn bộ ID cũ (`MAIN_NAV_01`, `MAIN_NAV_BLEED`, `ER_NAV`, `ER_NAV_BASE`, `ER_NAV_BLEED`, `ER_NAV_MAP_SHOP`, `ER_NAV_MAP_CHALLENGE`, `ER_NAV_SHOP`, `ER_NAV_PLAY`, `ER_NAV_CHALLENGE`, `MAIN_SHOP_01`, `MAIN_CHALLENGE_01`, `ER_NAV_*_ICON_01`, `ER_NAV_TAB_*`) được giữ nguyên để tương thích ngược và smoke test.

### Endless Rush — visual parity pass (29/12/2026, nhánh `fix/endless-rush-visual-parity`)
Bổ sung 15 sprite 3D riêng cho Challenge/Endless Rush trong `Assets/Resources/Visuals` (không sửa bất kỳ sprite, TMP preset dùng chung hay layout nào của Campaign):
- `ER_LOBBY_TITLE_PLAQUE_01` (plaque teal 3D bo mây + 4 tia vàng, nền trống cho TMP `ENDLESS\nRUSH`), `ER_LOBBY_BEST_CARD_01` (card 3D viền kem/vàng có vòm đỉnh riêng cho `BEST SCORE` + lòng nâu cho crown & điểm động).
- `ER_MODAL_CARD_01` (card modal 3D 9-slice viền vàng bo lớn), `ER_MODAL_RIBBON_01` (ribbon cong đỏ-cam 3D kèm 6 tia vàng cho tiêu đề mọi modal ER), `ER_NEW_RECORD_BADGE_01` (ribbon kem-vàng 3D kèm vương miện + nguyệt quế cho `NEW RECORD!` trên nóc register).
- `ER_BTN_CREAM_01` (nút/pill kem bóng 3D 9-slice cho `HOME`, `LEAVE`, `Beat your best!`, hàng Settings), `ER_BTN_ICON_SQ_01` (nút vuông bo kem bóng 3D cho Back/Settings gameplay), `ER_SCORE_WELL_01` (lòng nâu 3D 9-slice cho score & track thanh tiến độ), `ER_BAR_FILL_GOLD_01` (fill vàng bóng 3D 9-slice đầu tròn).
- `ER_CROWN_01`, `ER_ARROW_RIGHT_01`, `ER_NAV_TAB_PURPLE_01`, `ER_NAV_TAB_GOLD_01`, `ER_NAV_SHOP_ICON_01`, `ER_NAV_CHALLENGE_ICON_01`.
- Slot runtime bổ sung: `ER_ITEM_SHADOW` (bóng tiếp xúc mềm dưới từng món trong ô), `ER_RAID_TRAIL` (vệt sáng tím theo tay `HAND_02`), `ER_BANNER_GLOW` & `ER_SALE_BANNER_ART` (dùng `VFX_SALE_SWEEP_TEXT` cho banner 3D `FLASH SALE!`), `ER_RESULT_CROWN`, `ER_RESULT_STEAM_L/R` (dùng `LOSE_PLAYER_ANGRY`/`LOSE_PLAYER_STEAM` và `WIN_PLAYER_CHEER` cho Result). Lớp làm tối modal `erOverlay` gắn thẳng vào root Canvas để phủ toàn màn hình (kể cả notch/home bar), còn card nằm trong `*_SAFE` bám `SafeArea`.



### Endless Rush — Lobby hero Option A (29/12/2026)
- ĐÃ DUYỆT phương án A từ demo: nữ chính phiên bản thể thao (băng đô teal–vàng, tạp dề cam, tay giơ cổ vũ), không có xe đẩy. Sprite transparent mới `ER_LOBBY_HERO_SPORT_01` chỉ dùng ở slot `ER_LOBBY_HERO` của Challenge Lobby; giữ nguyên `MAIN_CHAR_IDLE` và các pose Campaign/Home.
- `ER_LOBBY_HERO_SHADOW` là contact shadow cache hiện có, phục vụ riêng lobby. Giữ tỉ lệ sprite, chân neo đáy, silhouette giới hạn ở phần trái quầy, không đè Best Score. Không đổi các ID hoặc asset khác.
