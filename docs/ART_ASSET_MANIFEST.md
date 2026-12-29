# Manifest art tích hợp

Sprite trong `unity/Assets/Resources/Visuals` dùng pivot (.5, .5) và import Sprite (Single). Trạng thái “Đã bind” ghi nhận binding trong source. Vòng Art QA đã chạy và chụp ảnh trong Unity 6000.0.80f1. Kết quả kiểm thử nằm trong [Decision Log](MASTER_CONTEXT.md#decision-log--tích-hợp-art-theo-demo).

- **Master Assets** là `Supermarket_Rush_Master_Assets.zip`.
- **Stage6 UI Assets** là `Supermarket_Rush_Stage6_UI_Assets.zip`.
- **SR UI VFX (2)** là `SR_UI_VFX_Assets (2).zip`.
- **Avatar sheet** là `Supermarket Rush Avatar Asset Sheet.png`. Tách nền nối tiếp quanh silhouette và dùng một composite cho mỗi biểu cảm. Gói `Supermarket_Rush_Avatar_Assets_V3.zip` có portrait/frame mẫu ở trạng thái mặc định, độ phân giải gốc thấp. Bộ biểu cảm ưu tiên sheet để giữ nhất quán cả 14 trạng thái.
- Các gói đầu vào được giữ làm nguồn. `22.zip` đóng góp background dọc. `Unconfirmed 206658.crdownload` chưa mở được dưới dạng ZIP.

| ID | Filename | Nguồn | Binding | Màn hình | Lớp | Pivot | Event | Trạng thái |
|---|---|---|---|---|---|---|---|---|
| `BG_01` | `BG_01.png` | 22.zip · `BG_01_9x16_v002.png` | Sprite Resources | Gameplay / Home | Cảnh nền phủ viewport | Giữa | Mở màn | Đã bind |
| `BOARD_04` | — | Khung bo gỗ theo ảnh board 6×6 duyệt | Mesh uGUI | Gameplay | Khung ngoài phía trước và sau lòng khay | Giữa | Load board / đổi viewport | Đã bind |
| `BOARD_01` | — | Lòng khay tối với bóng tiếp xúc theo ảnh board 6×6 duyệt | Mesh uGUI | Gameplay | Lòng khay dưới ô | Giữa | Load board / đổi viewport | Đã bind |
| `BOARD_02` | `BOARD_02.png` | Một mặt ô từ Warm Wooden 6×6 Puzzle Board, chỉnh sắc độ | Sprite Resources | Gameplay | Mặt gỗ dùng cả khi cạn hàng | Giữa | Render ô | Đã thay sprite |
| `BOARD_03` | — | Gameplay Showcase · đỏ trong, dashed perimeter | Mesh uGUI | Gameplay | Vùng nguy hiểm chiếu cùng board | Giữa | Zone đang active | Đã bind |
| `BOARD_SOLD_OUT_01` | `BOARD_SOLD_OUT_01.png` | Vòng tròn, hai sao và băng chữ V2, pigment đỏ sẫm và chữ kem | Sprite Resources | Gameplay | Mực trên BOARD_02 | Giữa | ANIM_13, restore | Đã thay sprite |
| `BOARD_SOLD_OUT_01_Imprint` | `BOARD_SOLD_OUT_01_Imprint.png` | Vết hằn sát silhouette V2, dùng bóng trong và highlight viền mềm | Sprite Resources | Gameplay | Vết hằn dưới mực | Giữa | ANIM_13, restore | Mới |
| `BOARD_SOLD_OUT_01_StampTool` | `BOARD_SOLD_OUT_01_StampTool.png` | Thân 3D V1 | Sprite Resources | Gameplay | Đóng dấu trong ô | Giữa | ANIM_13 | Dự phòng khi thiếu atlas |
| `BOARD_SOLD_OUT_01_StampPoses` | `BOARD_SOLD_OUT_01_StampPoses.png` | Một mô hình đỏ/vàng dựng theo GIF duyệt, nguồn tại `tools/sold-out-stamp/render-pose-atlas.mjs` | Texture Resources RGBA, 11 frame 512×512 | Gameplay | Con dấu nằm ngoài mask của ô | Tâm đế (.50, .29) | ANIM_13 Approach, Press, Lift | Chờ Owner duyệt |
| `FX_SOLD_OUT_Impact` | `FX_SOLD_OUT_Impact.png` | Tia kem alpha, dựng riêng | Sprite Resources | Gameplay | Va chạm trong ô | Giữa | ANIM_13 | Đã thay sprite |
| `HUD_03` | `HUD_03.png` | Stage6 UI Assets · `HUD_03.png` | Sprite Resources | Gameplay | Nền mục tiêu, dưới icon và số | Giữa | Render goals | Đã bind |
| `HUD_04_BG` | `HUD_04_BG.png` | Stage6 UI Assets · `HUD_04.png` | Sprite Resources | Gameplay | Nền cảnh báo dưới HUD_04 và HUD_17 | Giữa | Có warning | Đã bind |
| `HUD_06` | `HUD_06.png` | Stage6 UI Assets · `HUD_06.png` | Sprite Resources | Gameplay | Nền footer | Giữa | Mở màn | Đã bind |
| `HUD_08` | `HUD_08.png` | Stage6 UI Assets · `UI_LOGO.png` | Sprite Resources | Gameplay / Home | Logo độc lập, HOME_LOGO dùng lại sprite | Giữa | Mở màn | Đã bind |
| `HUD_09` | `HUD_09.png` | Stage6 UI Assets · `UI_SETTINGS_ICON.png` | Sprite Resources | Gameplay / Home | Nút Settings, HOME_05 dùng lại sprite | Giữa | Mở Settings | Đã bind |
| `HUD_10` | `HUD_10.png` | Stage6 UI Assets · `HUD_MOVES_PANEL.png` | Sprite Resources | Gameplay | Nền bộ đếm lượt | Giữa | Valid turn | Đã bind |
| `HUD_11_BADGE` | `HUD_11_BADGE.png` | Stage6 UI Assets · `HUD_VS_BADGE.png` | Sprite Resources | Gameplay | Hình VS độc lập trong HUD_11 | Giữa | Mở màn | Đã bind |
| `HUD_12` | `HUD_12.png` | Stage6 UI Assets · `HUD_VS_PLAYER.png` (tách) | Sprite Resources | Gameplay | Track rỗng phía Player | Giữa | Mở màn | Đã bind |
| `HUD_12_FILL` | `HUD_12_FILL.png` | Stage6 UI Assets · `HUD_VS_PLAYER.png` (tách) | Sprite Resources | Gameplay | Fill trong HUD_12 | Giữa | Goals / total, trái sang phải | Đã bind |
| `HUD_13` | `HUD_13.png` | Stage6 UI Assets · `HUD_VS_RIVAL.png` (tách) | Sprite Resources | Gameplay | Track rỗng phía Rival | Giữa | Mở màn | Đã bind |
| `HUD_13_FILL` | `HUD_13_FILL.png` | Stage6 UI Assets · `HUD_VS_RIVAL.png` (tách) | Sprite Resources | Gameplay | Fill trong HUD_13 | Giữa | Stolen / capacity, phải sang trái | Đã bind |
| `HUD_14` | `HUD_14.png` | Mũi tên quay đầu vàng 3D dựng riêng (phương án A, 28/12/2026), trên nền nút hồng của `HUD_15` | Sprite Resources | Gameplay | Booster Quay lại 1 nước (Undo), ô trái, mở ở Level 6 | Giữa | Từ level mở | Đã bind |
| `HUD_15` | `HUD_15.png` | Stage6 UI Assets · `BOOSTER_SHUFFLE.png` (recolored soft pastel-pink pad, clean pearl rim) | Sprite Resources | Gameplay | Booster Đảo hàng (Shuffle), ô giữa, mở ở Level 12 | Giữa | Từ level mở | Đã bind |
| `HUD_16` | `HUD_16.png` | Stage6 UI Assets · `BOOSTER_HAMMER.png` (recolored soft pastel-pink pad, clean pearl rim), chuyển nguyên file từ `HUD_14` ngày 28/12/2026; thay `BOOSTER_BOMB.png` | Sprite Resources | Gameplay | Booster Búa (Hammer), ô phải, mở ở Level 21 | Giữa | Từ level mở | Đã bind |
| `CHAR_01` | `CHAR_01.png` | Avatar sheet · ô P01 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_01 | Giữa | Happy / mặc định và match | Đã bind |
| `CHAR_02` | `CHAR_02.png` | Avatar sheet · ô R01 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_02 | Giữa | Default / mặc định và match | Đã bind |
| `CHAR_01_P02` | `CHAR_01_P02.png` | Avatar sheet · ô P02 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_01 | Giữa | Cheer / combo và rival miss | Đã bind |
| `CHAR_02_R02` | `CHAR_02_R02.png` | Avatar sheet · ô R02 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_02 | Giữa | Smug / rival grab | Đã bind |
| `CHAR_01_P03` | `CHAR_01_P03.png` | Avatar sheet · ô P03 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_01 | Giữa | Excited / Fever và Win | Đã bind |
| `CHAR_02_R03` | `CHAR_02_R03.png` | Avatar sheet · ô R03 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_02 | Giữa | Laugh / Lose phía Player | Đã bind |
| `CHAR_01_P04` | `CHAR_01_P04.png` | Avatar sheet · ô P04 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_01 | Giữa | Focus / warning | Đã bind |
| `CHAR_02_R04` | `CHAR_02_R04.png` | Avatar sheet · ô R04 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_02 | Giữa | Confident / warning | Đã bind |
| `CHAR_01_P05` | `CHAR_01_P05.png` | Avatar sheet · ô P05 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_01 | Giữa | Worried / warning có floor ≤ 1 | Đã bind |
| `CHAR_02_R05` | `CHAR_02_R05.png` | Avatar sheet · ô R05 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_02 | Giữa | Surprised / combo và rival miss | Đã bind |
| `CHAR_01_P06` | `CHAR_01_P06.png` | Avatar sheet · ô P06 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_01 | Giữa | Surprised / rival grab | Đã bind |
| `CHAR_02_R06` | `CHAR_02_R06.png` | Avatar sheet · ô R06 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_02 | Giữa | Worried / Fever | Đã bind |
| `CHAR_01_P07` | `CHAR_01_P07.png` | Avatar sheet · ô P07 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_01 | Giữa | Angry / Lose | Đã bind |
| `CHAR_02_R07` | `CHAR_02_R07.png` | Avatar sheet · ô R07 | Sprite Resources | Gameplay | Composite 2.5D trong CHAR_02 | Giữa | Angry / Win phía Player | Đã bind |
| `ITEM_01` | `ITEM_01.png` | Master Assets · `ITEM_01.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly | Giữa | Cà chua | Đã bind |
| `ITEM_02` | `ITEM_02.png` | Master Assets · `ITEM_02.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly | Giữa | Sữa | Đã bind |
| `ITEM_03` | `ITEM_03.png` | Master Assets · `ITEM_03.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly | Giữa | Phô mai | Đã bind |
| `ITEM_04` | `ITEM_04.png` | Master Assets · `ITEM_04.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly | Giữa | Trứng | Đã bind |
| `ITEM_05` | `ITEM_05.png` | Master Assets · `ITEM_05.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly | Giữa | Xà lách | Đã bind |
| `ITEM_06` | `ITEM_06.png` | Master Assets · `ITEM_06.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly | Giữa | Thịt | Đã bind |
| `ITEM_07` | `ITEM_07.png` | SR_Fresh_Market_Expansion · `ITEM_07.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly (Fresh Market 22/12/2026, importer như ITEM_01, GUID mới) | Giữa | Nho | Đã bind |
| `ITEM_08` | `ITEM_08.png` | SR_Fresh_Market_Expansion · `ITEM_08.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly (Fresh Market 22/12/2026, importer như ITEM_01, GUID mới) | Giữa | Cà rốt | Đã bind |
| `ITEM_09` | `ITEM_09.png` | SR_Fresh_Market_Expansion · `ITEM_09.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly (Fresh Market 22/12/2026, importer như ITEM_01, GUID mới) | Giữa | Cá | Đã bind |
| `ITEM_10` | `ITEM_10.png` | SR_Fresh_Market_Expansion · `ITEM_10.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly (Fresh Market 22/12/2026, importer như ITEM_01, GUID mới) | Giữa | Đùi gà sống | Đã bind |
| `ITEM_11` | `ITEM_11.png` | SR_Fresh_Market_Expansion · `ITEM_11.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly (Fresh Market 22/12/2026, importer như ITEM_01, GUID mới) | Giữa | Chuối | Đã bind |
| `ITEM_12` | `ITEM_12.png` | SR_Fresh_Market_Expansion · `ITEM_12.png` | Sprite Resources | Gameplay | Sprite dùng chung cho ô, mục tiêu và item fly (Fresh Market 22/12/2026, importer như ITEM_01, GUID mới) | Giữa | Súp lơ xanh | Đã bind |
| `HAND_01` | `HAND_01.png` | Master Assets · `HAND_01.png` | Sprite Resources | Gameplay | Overlay không nhận input | Giữa | ANIM_04 | Đã bind |
| `HAND_02` | `HAND_02.png` | Master Assets · `HAND_02.png` | Sprite Resources | Gameplay | Overlay không nhận input | Giữa | ANIM_07 / ANIM_08 | Đã bind |
| `HAND_03` | `HAND_03.png` | Master Assets · `HAND_03.png` | Sprite Resources | Gameplay | Overlay không nhận input | Giữa | ANIM_04, tay thứ hai | Đã bind |
| `HOME_PLAYER_CART` | `HOME_PLAYER_CART.png` | SR UI VFX (2) · `HOME_PLAYER_CART.png` | Sprite Resources | Home | Minh họa tách nền phía sau nút | Giữa | Mở Home | Bản draft |
| `SET_01_PANEL` | `SET_01_PANEL.png` | Tái tạo từ panel SR UI VFX (2), 768 px, alpha sạch | Sprite Resources | Settings / Xác nhận | Panel hồng kem dưới các hàng chức năng | Giữa | Mở Settings và xác nhận | Đã bind |
| `SET_SOUND_ICON` | `SET_SOUND_ICON.png` | SR UI VFX (2) · `UI_SOUND_ICON.png` | Sprite Resources | Settings | Hình cạnh nhãn Sound | Giữa | Mở Settings | Đã bind |
| `SET_VIBRATION_ICON` | `SET_VIBRATION_ICON.png` | SR UI VFX (2) · `UI_VIBRATION_ICON.png` | Sprite Resources | Settings | Hình cạnh nhãn Vibration | Giữa | Mở Settings | Đã bind |
| `SET_TOGGLE_ON` | `SET_TOGGLE_ON.png` | SR UI VFX (2) · `UI_TOGGLE_ON.png` | Sprite Resources | Settings | Hình switch trên hàng đang bật | Giữa | Toggle hoặc đọc setting | Đã bind |
| `SET_TOGGLE_OFF` | `SET_TOGGLE_OFF.png` | SR UI VFX (2) · `UI_TOGGLE_OFF.png` | Sprite Resources | Settings | Hình switch trên hàng đang tắt | Giữa | Toggle hoặc đọc setting | Đã bind |
| `UI_BUTTON_PRIMARY` | `UI_BUTTON_PRIMARY.png` | SR UI VFX (2) · `UI_BTN_PRIMARY_GREEN.png` | Sprite Resources | Home / Settings / Result | Nền nút, chữ và action của từng ID | Giữa | Play / Continue / Restart / Next / Retry | Đã bind |
| `UI_BUTTON_HOME` | `UI_BUTTON_HOME.png` | SR UI VFX (2) · `UI_HOME.png` | Sprite Resources | Settings / Result | Icon nút trong SET_07, WIN_05, LOSE_04 | Giữa | Home | Đã bind |
| `UI_BUTTON_CLOSE` | `UI_BUTTON_CLOSE.png` | SR UI VFX (2) · `UI_CLOSE.png` | Sprite Resources | Settings | Icon đóng trong SET_05 | Giữa | Back | Đã bind |
| `WIN_PLAYER_CHEER` | `WIN_PLAYER_CHEER.png` | Tái tạo từ sprite SR UI VFX (2), 1024 px, alpha sạch | Sprite Resources | Win | Player trước nền, sau ribbon | Giữa | Terminal Win | Đã bind |
| `WIN_STARS` | `WIN_STARS.png` | Art tạo mới theo ba sao vàng trong reference Win, 768 px | Sprite Resources | Win | Trang trí cố định ở mép trên | Giữa | Terminal Win | Đã bind |
| `WIN_01_PANEL` | `WIN_01_PANEL.png` | SR UI VFX (2) · `WIN_BG_RAYS.png` | Sprite Resources | Win | Nền tia vàng | Giữa | Terminal Win | Đã bind |
| `WIN_RIBBON` | `WIN_RIBBON.png` | SR UI VFX (2) · `WIN_RIBBON.png` | Sprite Resources | Win | Trang trí sau chữ You Win! | Giữa | Terminal Win | Đã bind |
| `LOSE_PLAYER_ANGRY` | `LOSE_PLAYER_ANGRY.png` | Tái tạo từ sprite SR UI VFX (2), 1024 px, alpha sạch | Sprite Resources | Lose | Player tức giận ở giữa | Giữa | Terminal Lose | Đã bind |
| `LOSE_RIVAL_CART_AWAY` | `LOSE_RIVAL_CART_AWAY.png` | Tái tạo từ sprite SR UI VFX (2), 512 px, góc nhìn từ sau | Sprite Resources | Lose | Rival quay lưng ở góc trên phải | Giữa | Terminal Lose | Đã bind |
| `WIN_SUMMARY_CARD` / `LOSE_SUMMARY_CARD` | `HOME_STATUS_CARD.png` | Master Assets · nền kem tái sử dụng | Sprite Resources | Win / Lose | Tấm nền cho kết quả động | Giữa | Terminal Win/Lose | Đã bind |
| `LOSE_01_PANEL` | `LOSE_01_PANEL.png` | SR UI VFX (2) · `LOSE_BG_RAYS.png` | Sprite Resources | Lose | Nền tia tím | Giữa | Terminal Lose | Đã bind |
| `LOSE_RIBBON` | `LOSE_RIBBON.png` | SR UI VFX (2) · `LOSE_RIBBON.png` | Sprite Resources | Lose | Trang trí sau chữ You Lose! | Giữa | Terminal Lose | Đã bind |
| `FX_02` | `FX_02.png` | SR UI VFX (2) · `FX_02.png` | Sprite Resources | Gameplay | Overlay một nhịp trên match | Giữa | ANIM_03 | Đã bind |
| `FX_SQUARE` | `FX_SQUARE.png` | SR UI VFX (2) · `FX_SQUARE.png` | Sprite Resources | Gameplay | Overlay trên tâm 2×2 | Giữa | ANIM_04 | Đã bind |
| `FX_COMBO` | `FX_COMBO.png` | SR UI VFX (2) · `FX_COMBO.png` | Sprite Resources | Gameplay | Overlay cạnh avatar | Giữa | Combo / Fever qua ANIM_09 | Đã bind |
| `FX_WIN` | `FX_WIN.png` | SR UI VFX (2) · `FX_WIN.png` | Sprite Resources | Gameplay | Overlay cạnh avatar | Giữa | ANIM_10 | Đã bind |
| `FX_LOSE` | `FX_LOSE.png` | SR UI VFX (2) · `FX_LOSE.png` | Sprite Resources | Gameplay | Overlay cạnh avatar | Giữa | ANIM_11 | Đã bind |
| `FX_REACT_ATTENTION` | `FX_REACT_ATTENTION.png` | SR UI VFX (2) · `FX_REACT_ATTENTION.png` | Sprite Resources | Gameplay | Overlay cạnh avatar | Giữa | Rival grab, gồm grab khi đứng yên | Đã bind |
| `FX_REACT_SPARKLE` | `FX_REACT_SPARKLE.png` | SR UI VFX (2) · `FX_REACT_SPARKLE.png` | Sprite Resources | Gameplay | Overlay cạnh avatar | Giữa | Rival miss / cứu hàng | Đã bind |
| `HOME_STATUS_CARD` | `HOME_STATUS_CARD.png` | Master Assets · `SET_02.png` | Sprite Resources | Home | Nền trạng thái và progression | Giữa | Mở Home / đọc attempt | Đã bind |
| `LOSE_PLAYER_STEAM` | `LOSE_PLAYER_STEAM.png` | SR UI VFX (2) · `VFX/LOSE_PLAYER_STEAM.png` | Sprite Resources | Lose | Hai luồng khói tức giận bên tai Player (trái / phải lật X) | Giữa | Terminal Lose | Đã bind |

## Âm thanh

Các ZIP không có audio. Bộ WAV mono ngắn dưới đây là âm thanh tổng hợp tạm, đi qua `FeedbackPlanner` và cài đặt Sound hiện có. Import bằng AudioClip, Load Type Decompress On Load, trong `unity/Assets/Resources/Audio`. Pivot không áp dụng.

| ID | Filename | Nguồn | Binding | Màn hình | Lớp | Event | Trạng thái |
|---|---|---|---|---|---|---|---|
| `SFX_01` | `SFX_01.wav` | Tổng hợp | Audio Resources | Gameplay | SFX | Swap hợp lệ | Bản tạm |
| `SFX_02` | `SFX_02.wav` | Tổng hợp | Audio Resources | Gameplay | SFX | Swap không hợp lệ | Bản tạm |
| `SFX_03` | `SFX_03.wav` | Tổng hợp | Audio Resources | Gameplay | SFX | Match hàng / cột | Bản tạm |
| `SFX_04` | `SFX_04.wav` | Tổng hợp | Audio Resources | Gameplay | SFX | Match 2×2 | Bản tạm |
| `SFX_05` | `SFX_05.wav` | Tổng hợp | Audio Resources | Gameplay | SFX | Rival grab | Bản tạm |
| `SFX_06` | `SFX_06.wav` | Tổng hợp | Audio Resources | Gameplay | SFX | Rival miss | Bản tạm |
| `SFX_07` | `SFX_07.wav` | Tổng hợp | Audio Resources | Gameplay | SFX | Combo / Fever | Bản tạm |
| `SFX_08` | `SFX_08.wav` | Tổng hợp | Audio Resources | Gameplay | SFX | Win | Bản tạm |
| `SFX_09` | `SFX_09.wav` | Tổng hợp | Audio Resources | Gameplay | SFX | Lose | Bản tạm |
| `SFX_10` | `SFX_10.wav` | Bản SOLD OUT hiện có | Audio Resources | Gameplay | SFX | Một lần mỗi hàng tại impact / một lần mỗi lượt ở Reduced Motion | Giữ nguyên |
| `SFX_INTRO_SIGN` | `SFX_INTRO_SIGN.wav` | Tổng hợp | Audio Resources | Intro | SFX | Biển SALE phủ kín rồi tách đôi mở ra Level 1 | Đề xuất 24/12/2026 |

## Slot và asset còn thiếu

- Các file mẫu không có đủ layer nền, viền trước/sau, portrait và tay cho từng biểu cảm. Composite giữ đúng viền hồng/tím và silhouette gốc. `CHAR_03/04` vẫn là slot tùy chọn, chưa có bộ full-body pop-in tách sạch cho cả hai phía.
- `HOME_PLAYER_CART` lấy từ thư mục Drafts, kích thước nguồn 299 × 208. Minh họa này đứng riêng sau UI live.
- HUD_04 và HUD_17 giữ warning/timer dạng runtime. HUD_17_FILL hiện dùng màu và tỷ lệ do code điều khiển. BOARD_04 cấp nền gỗ và viền khi có sprite, BOARD_01 giữ màu gỗ dự phòng khi thiếu khung. Hai thanh VS dùng track/fill tách từ mẫu, icon xe còn nằm trên ảnh nguồn.
- Bộ sprite FX tích hợp là frame tĩnh trên tween và sự kiện sẵn có. Sprite SOLD OUT generic trong sheet, màn hình phẳng, nút bị dính chữ, badge số booster và icon tiền thưởng minh họa không được import.

## Loading và Level Map

Loading reference và Map reference là hai ảnh được duyệt ngày 11/12/2026. Các sprite sở hữu trong repo nằm tại `unity/Assets/Resources/Visuals`, pivot giữa (.5, .5). `MAP_PATH_01` là mesh sinh trong UI nên không có PNG hoặc pivot sprite.

| Asset ID | File | Source | Unity Path | Screen | Component / Layer | Pivot | Animation | Status |
|---|---|---|---|---|---|---|---|---|
| `LOADING_BG_01` | LOADING_BG_01.png | Art Integration · BG_01, chuyển sắc tím theo Loading reference | Resources/Visuals | Loading | Cover / nền | Giữa | — | Biến thể |
| `LOADING_LOGO` | HUD_08.png | Art Integration · logo | Resources/Visuals | Loading | Image / logo | Giữa | — | Tái sử dụng |
| `LOADING_CHAR_01` | LOADING_CHAR_01.png | Tái tạo từ Loading reference, 1024 px, alpha sạch quanh tóc, tay, gầm và bánh xe | Resources/Visuals | Loading | Image / nhân vật | Giữa | — | Đã bind |
| `LOADING_CART_SHADOW` | LOADING_CART_SHADOW.png | Loading reference · bóng dưới xe | Resources/Visuals | Loading | Image / sau nhân vật | Giữa | — | Mới |
| `LOADING_BAR_TRACK` | HUD_12.png | Art Integration · track cream | Resources/Visuals | Loading | Image / nền thanh | Giữa | — | Tái sử dụng |
| `LOADING_BAR_FILL` | HUD_12_FILL.png | Art Integration · fill xanh có highlight | Resources/Visuals | Loading | Image Filled / tiến trình | Giữa | Theo bước khởi tạo | Tái sử dụng |
| `LOADING_TIP_PANEL` | LOADING_TIP_PANEL.png | Loading reference · màu và hình panel | Resources/Visuals | Loading | Image / nền tip | Giữa | — | Mới |
| `LOADING_TIP_ICON` | LOADING_TIP_ICON.png | Bản loa 3D làm sạch alpha, 256×231 px | Resources/Visuals | Loading | Image / mép tip | Giữa | — | Đã bind |
| `MAP_BACKDROP` | — | Màu tím viền từ Map reference | Scripts/UI/MobilePrototype.LevelMap.cs | Level Map | Nền phủ màn hình ngoài Safe Area | — | Cố định | Runtime |
| `MAP_BG_01` | MAP_BG_01.png | Map reference · lát gạch vùng trống, mirror hai chiều | Resources/Visuals | Level Map | ScrollRect + Image Tiled / nền | Giữa | Cuộn cùng content | Mới |
| `MAP_PATH_01` | — | Map reference · màu và hướng zigzag | Scripts/UI/LevelMapPath.cs | Level Map | LevelMapPath mesh / sau node | — | Cuộn cùng content | Runtime |
| `MAP_HEADER` | MAP_HEADER.png | Map reference · hình và màu pill | Resources/Visuals | Level Map | Image / header, tiêu đề là Text | Giữa | Cố định | Mới |
| `MAP_FRAME` | MAP_FRAME.png | Map reference · viền hồng bo góc | Resources/Visuals | Level Map | Image 9-slice / viền và stencil clip viewport | Giữa | Cố định | Mới |
| `MAP_NODE_COMPLETED` | MAP_NODE_COMPLETED.png | Map reference · token vàng, dựng vòng rỗng | Resources/Visuals | Level Map | Image / node đã thắng | Giữa | ANIM_15 | Mới |
| `MAP_NODE_CURRENT` | MAP_NODE_CURRENT.png | Token từ map reference, chuyển sang xám sáng | Resources/Visuals | Level Map | Image / node hiện tại | Giữa | ANIM_15 | Đã chỉnh màu |
| `MAP_NODE_LOCKED` | MAP_NODE_LOCKED.png | Map reference · token xám tím, dựng vòng rỗng | Resources/Visuals | Level Map | Image / node khóa | Giữa | — | Mới |
| `MAP_LOCK_ICON` | MAP_LOCK_ICON.png | Map reference · crop ổ khóa | Resources/Visuals | Level Map | Image / badge khóa | Giữa | — | Mới |
| `MAP_COMPLETED_ICON` | MAP_COMPLETED_ICON.png | Badge dấu tích cho trạng thái Completion | Resources/Visuals | Level Map | Image / badge đã thắng | Giữa | ANIM_15 | Mới |
| `MAP_CURRENT_GLOW` | MAP_CURRENT_GLOW.png | Ánh viền xám trắng theo token Current | Resources/Visuals | Level Map | Image / sau node | Giữa | ANIM_15/16 | Đã chỉnh màu |
| `MAP_DECOR_CART_01` | MAP_DECOR_CART_01.png | Map reference · tách props | Resources/Visuals | Level Map | Image / dưới path và node | Giữa | Cuộn cùng content | Mới |
| `MAP_DECOR_CART_02` | MAP_DECOR_CART_02.png | Map reference · tách props | Resources/Visuals | Level Map | Image / dưới path và node | Giữa | Cuộn cùng content | Mới |
| `MAP_DECOR_TREE` | MAP_DECOR_TREE.png | Map reference · tách props | Resources/Visuals | Level Map | Image / dưới path và node | Giữa | Cuộn cùng content | Mới |
| `MAP_DECOR_SHOP` | MAP_DECOR_SHOP_FULL.png | ImageGen từ sprite gốc và phong cách Map reference | Resources/Visuals | Level Map | Mặt tiền nguyên vẹn ở đầu đường, giữ tỷ lệ | Giữa | Cuộn cùng content | Đang dùng. Giữ `MAP_DECOR_SHOP.png` làm bản nguồn cũ |
| `MAP_DECOR_GIFT` | MAP_DECOR_GIFT.png | Map reference · tách props | Resources/Visuals | Level Map | Image / dưới path và node | Giữa | Cuộn cùng content | Mới |
| `MAP_SETTINGS` | HUD_09.png | Art Integration · gear | Resources/Visuals | Level Map | Button / header | Giữa | Cố định | Tái sử dụng |
| `MAP_CONTINUE` | UI_BUTTON_PRIMARY.png | Art Integration · nền nút xanh | Resources/Visuals | Level Map | Button / CTA của saved attempt | Giữa | Cố định | Tái sử dụng |

Chưa có file phân lớp sạch của toàn bộ cảnh phố và từng token. Nền map lấy vùng gạch trống, còn token, đường nối và số được dựng độc lập để hỗ trợ bất kỳ số lượng level nào trong catalog. Cây và cửa hàng dùng crop từ các mép reference. Nhân vật Loading và xe là một sprite. Highlight sọc dùng chung với thanh fill HUD, và dấu tích thay badge sao.

## Main Screen Pot-Free (14/12/2026)

Các dòng của Level Map ngày 11–12/12 ghi lại art cũ. Bảng dưới áp dụng cho Main Screen hiện tại. Đường dẫn PNG là unity/Assets/Resources/Visuals/ theo tên file. Các sprite UI mới giữ tâm (.5, .5); ảnh nhân vật đặt qua RectTransform trên một canvas chuẩn hóa 360×425.

| Asset ID | File | Nguồn | Unity Path | Component | Layer | Pivot | State | Status |
|---|---|---|---|---|---|---|---|---|
| MAIN_BG_01 | MAIN_BG_01.png | Pot-Free Playfield, built-in ImageGen phục hồi vùng bị UI/nhân vật che | Resources/Visuals | Image | Nền tĩnh | Giữa | Tất cả | Giữ nguyên tấm nền. Căn theo khung tham chiếu để nhìn trọn hai mép |
| MAIN_CHAR_IDLE / MAIN_CHAR_WIN / MAIN_CHAR_LOSE / MAIN_CHAR_WIN_STREAK | MAIN_CHAR_*.png | Character Expression Sheet hàng 1, mask alpha, giữ pixel nhân vật | Resources/Visuals | Image | Nhân vật cố định | Giữa | Idle / Win / Lose / Win Streak | Đã tách, có xe và shadow |
| MAP_FIXED_PATH_01 / MAP_PATH_01 | MAP_FIXED_PATH_01.png | Đo spline từ Pot-Free rồi render thành sprite alpha 941×1672, có bevel, độ dày và bóng tiếp xúc | Resources/Visuals | Image | Nền đường cố định | Giữa | Tất cả | Sprite tách riêng. Node dùng cùng tim đường từ LevelMapLayout |
| MAP_NODE_COMPLETED / MAP_NODE_CURRENT / MAP_NODE_LOCKED / MAP_CURRENT_GLOW | MAP_NODE_*.png / MAP_CURRENT_GLOW.png | Render mặt oval nổi khối và glow theo Pot-Free, giữ palette trạng thái | Resources/Visuals | Image | Viewport | Giữa | Xanh / vàng / xám / glow vàng | GUID giữ nguyên |
| MAP_LOCK_ICON / MAP_COMPLETED_ICON | MAP_LOCK_ICON.png / MAP_COMPLETED_ICON.png | Asset đang có | Resources/Visuals | Image | Viewport | Giữa | Locked / Completed | Tái sử dụng |
| MAIN_LOGO_01 / MAIN_SETTINGS_01 | MAIN_LOGO_01.png / MAIN_SETTINGS_01.png | Pot-Free UI | Resources/Visuals | Image / Button | Header | Giữa | Tất cả | Đã tách |
| MAIN_NAV_01 / MAIN_PLAY_01 | MAIN_NAV_01.png / MAIN_PLAY_01.png | Pot-Free UI | Resources/Visuals | Image / Button | Nav | Giữa | Tất cả | Play tách alpha và nền nav lấy dải màu/bevel từ ảnh |
| MAIN_SHOP_01 / MAIN_CHALLENGE_01 | MAIN_SHOP_01.png / MAIN_CHALLENGE_01.png | Pot-Free UI | Resources/Visuals | Image | Nav | Giữa | Preview | Đã tách |
| MAIN_LIVES_01 / MAIN_COIN_01 | MAIN_LIVES_01.png / MAIN_COIN_01.png | Pot-Free UI | Resources/Visuals | Image | Header | Giữa | Preview | Ảnh minh họa cố định |
| MAIN_DAILY_REWARD / MAIN_EVENTS / MAIN_SPECIAL_OFFER / MAIN_SEASON_PASS / MAIN_STARTER_PACK / MAIN_DAILY_CHALLENGE | MAIN_*.png theo ID | Pot-Free UI | Resources/Visuals | Image | LiveOps | Giữa | Preview | Đã tách icon và label |
| MAIN_NOTIFICATION_BADGE / MAIN_COUNTDOWN_PANEL | — | Góc badge chồng nhau trong Pot-Free | Resources/Visuals | Tương lai | LiveOps | Giữa | Tương lai | Cần file PNG alpha từ Artist: badge đỏ ~52×52 và dải countdown vàng ~140×45 ở tỷ lệ ảnh master. Chữ và giá trị để runtime |

## Asset sheet Level Path và Level Nodes

| Asset ID | File | Nguồn | Unity Path | Component | Layer | Pivot | State | Status |
|---|---|---|---|---|---|---|---|---|
| MAP_PATH_01 | MAP_PATH_01.png | Asset Pack Preview, city-street cream surface lấy từ panel A và căn lại theo tim đường đã đo | Resources/Visuals | Image | Đường tĩnh | Giữa | Tất cả | 941×1672 alpha, không gộp node |
| MAP_NODE_COMPLETED / MAP_NODE_CURRENT / MAP_NODE_LOCKED | MAP_NODE_*.png | Hai sheet hình khối, ImageGen khôi phục màu và bề mặt che bởi số, icon | Resources/Visuals | Image | Node | Giữa | Xanh / vàng / xám | 448×324 alpha, số và huy hiệu nằm ở các lớp runtime |
| MAP_COMPLETED_ICON / MAP_LOCK_ICON | MAP_COMPLETED_ICON.png / MAP_LOCK_ICON.png | Asset Guide, hai icon rời | Resources/Visuals | Image | Huy hiệu trên node | Giữa | Completed / Locked | Đã tách alpha |
| MAP_CURRENT_GLOW / MAP_CURRENT_HIGHLIGHT | MAP_CURRENT_GLOW.png / MAP_CURRENT_HIGHLIGHT.png | Asset Guide, halo và tia sáng rời | Resources/Visuals | Image | FX node | Giữa | Current | Đã tách alpha, reveal theo node Current |
| MAP_NODE_SHADOW | MAP_NODE_SHADOW.png | Asset Pack Preview, bóng riêng trong panel D | Resources/Visuals | Image | Dưới node | Giữa | Tất cả | Đã tách alpha, scale theo node |

Bộ nhân vật trong hai sheet là hình tham khảo. Các sprite MAIN_CHAR vẫn dùng bốn pose đã duyệt. Bậc năm giữ trống ở Level 1 và đường cream đi dưới nút Play. MAP_FIXED_PATH_01 là sprite lịch sử của vòng trước.

## Global Typography & TMP SDF Assets (15/12/2026)

Nhánh `codex/typography-ui-polish` import `TMP Essential Resources` (`unity/Assets/TextMesh Pro/`) và 5 file TTF thương mại kèm SIL OFL 1.1 tại `unity/Assets/Resources/Fonts/`. `TypographySystem` dựng động SDF 90pt/9px-padding/1024×1024 (`SDFAA`) hoặc nạp bản bake từ `Assets/Resources/Typography/` (tạo qua menu `Supermarket Rush → Typography → Build SDF Font Assets & Config`).

| Asset / Script | File | Nguồn / Giấy phép | Unity Path | Mục đích | Trạng thái |
|---|---|---|---|---|---|
| `FONT_LILITA_ONE` | `LilitaOne-Regular.ttf` | Google Fonts · SIL OFL 1.1 (`Licenses/LilitaOne-OFL.txt`) | `Resources/Fonts` | Primary Display (`YOU WIN!`, `YOU LOSE!`, CTA, Moves, Map Number, Feedback) | Đã import, chờ Unity Play Mode QA |
| `FONT_BALOO2_EXTRABOLD` | `Baloo2-ExtraBold.ttf` | Google Fonts · SIL OFL 1.1 (`Licenses/Baloo2-OFL.txt`) | `Resources/Fonts` | Vietnamese Display Fallback (0 missing VN glyphs) | Đã import, chờ Unity Play Mode QA |
| `FONT_NUNITO_BOLD` | `Nunito-Bold.ttf` | Google Fonts · SIL OFL 1.1 (`Licenses/Nunito-OFL.txt`) | `Resources/Fonts` | Secondary 700 (Tutorial, Settings labels, Body, Tips) | Đã import, chờ Unity Play Mode QA |
| `FONT_NUNITO_EXTRABOLD` | `Nunito-ExtraBold.ttf` | Google Fonts · SIL OFL 1.1 (`Licenses/Nunito-OFL.txt`) | `Resources/Fonts` | Secondary 800 (Shopping List heading, Warning, Secondary CTA, Small labels) | Đã import, chờ Unity Play Mode QA |
| `FONT_NUNITO_BLACK` | `Nunito-Black.ttf` | Google Fonts · SIL OFL 1.1 (`Licenses/Nunito-OFL.txt`) | `Resources/Fonts` | Secondary 900 (Item Quantities `1/3`, `0/6`) | Đã import, chờ Unity Play Mode QA |
| `TMP Essential Resources` | `TMP Settings.asset`, `TMP_SDF.shader`, … | `com.unity.ugui@2.0.0` chính thức | `Assets/TextMesh Pro` | Shader SDF & cấu hình TextMeshPro | Đã import |
| `TypographyConfig` / `TypographySystem` | `TypographyConfig.cs`, `TypographySystem.cs` | Nội bộ | `Scripts/UI` | 20 preset, palette, shared SDF material cache, VN fallback | Đã compile-check (0 errors) |
| `TypographyShowcase` / `TypographyTools` | `TypographyShowcase.cs`, `TypographyTools.cs` | Nội bộ | `Scripts/UI`, `Editor` | QA Showcase trên sprite thật + menu bake SDF | Đã compile-check (0 errors) |

## Final Gameplay UI Redesign Assets (16/12/2026)

Nhánh `codex/gameplay-ui-redesign` (xây trên `codex/typography-ui-polish`) import 15 PNG RGBA native từ `Supermarket_Rush_Antigravity_Art_V2/Assets/` cùng 2 sprite cắt sạch alpha từ `Glossy Wooden Booster Shelf.webp` và `Three Soft Oval Contact Shadows.webp` vào `unity/Assets/Resources/Visuals/` (Sprite Single, FullRect, Uncompressed, `alphaIsTransparency: 1`, `enableMipMap: 0`, `maxTextureSize: 1024`, pivot `.5, .5`).

| Asset ID | File | Kích thước | Nguồn | Lớp / Mục đích | Trạng thái |
|---|---|---:|---|---|---|
| `LEVEL_BADGE_EASY` | `LEVEL_BADGE_EASY.png` | 980×352 | A2 (18/12/2026) | Capsule nền kem, viền hồng dâu, chung hình với Normal | Đã bind |
| `LEVEL_BADGE_NORMAL` | `LEVEL_BADGE_NORMAL.png` | 980×352 | A2 (18/12/2026) | Capsule nền kem, viền hồng dâu, chữ tím dâu động | Đã bind |
| `LEVEL_BADGE_HARD` | `LEVEL_BADGE_HARD.png` | 980×352 | A2 (18/12/2026) | Capsule nền kem, viền đỏ, icon lửa vàng ở trái, chữ đỏ động | Đã bind |
| `LEVEL_BADGE_SUPER_HARD` | `LEVEL_BADGE_SUPER_HARD.png` | 980×352 | A2 (18/12/2026) | Capsule nền kem, viền tím toàn bộ, icon vương miện vàng ở trái, chữ tím động | Đã bind |
| `SHOPPING_LIST_PANEL` | `SHOPPING_LIST_PANEL.png` | 840×315 | Art V2 (widened 2.67:1 demo ratio + luminous pastel strawberry-pink border/tab matching `PastelPinkTray` board) | Khung Shopping List kéo dài chuẩn demo (căn trái-sát-SALE ở L4+, căn giữa ở L1–3), viền hồng pastel sáng đồng bộ Board & Bàn | Đã bind |
| `FLASH_SALE_BODY_GRAY` | `FLASH_SALE_BODY_GRAY.png` | 316×447 | T2 (20/12/2026) | Nền tem FLASH SALE đơn sắc xám bạc/chì toàn bộ (bỏ dây treo lơ lửng, thay bằng đinh ghim tròn 3D bạc ở đỉnh; chữ `FLASH SALE` dập nổi xám không chói màu khi 0% / hết SALE `0`) | Đã bind |
| `FLASH_SALE_BODY_GOLD` | `FLASH_SALE_BODY_GOLD.png` | 316×447 | T2 (20/12/2026) | Lớp năng lượng vàng + chữ đỏ/vàng + đinh ghim vàng 3D `Filled Vertical Bottom` khớp 1:1 bản xám | Đã bind |
| `FLASH_SALE_MASK` | `FLASH_SALE_MASK.png` | 316×447 | T2 (20/12/2026) | Silhouette mask trọn thân tem & đỉnh vòm đinh ghim (`Y=90..423`, `V=0.0537..0.7987`) cho vệt highlight ranh giới fill & mask cắt màu số đếm | Đã bind |
| `FLASH_SALE_FILL_EDGE` | `FLASH_SALE_FILL_EDGE.png` | 512×48 | Art V2 | Highlight mỏng tại ranh giới vàng đang dâng lên | Đã bind |
| `RIVAL_COUNTDOWN_BG` | `RIVAL_COUNTDOWN_BG.png` | 560×195 | Art V2 (widened single-line pill) | Badge đỏ đếm ngược Rival dưới khu vực Rival Avatar (1 dòng gọn `2 MOVES` / `8s`) | Đã bind |
| `VFX_SALE_ACTIVATION_BURST` | `VFX_SALE_ACTIVATION_BURST.png` | 768×768 | Art V2 | Hào quang vàng quanh tem FLASH SALE khi đầy 100% | Đã bind |
| `VFX_SALE_ENERGY_TRAIL` | `VFX_SALE_ENERGY_TRAIL.png` | 1024×256 | Art V2 | Vệt năng lượng bay cong từ tem FLASH SALE xuống board | Đã bind |
| `VFX_SALE_REFILL_STREAK` | `VFX_SALE_REFILL_STREAK.png` | 192×768 | Art V2 | Vệt sáng dọc cột khi hàng FLASH SALE rơi xuống | Đã bind |
| `VFX_SALE_SPARKLE` | `VFX_SALE_SPARKLE.png` | 256×256 | Art V2 | Hạt lấp lánh đi theo quỹ đạo kích hoạt FLASH SALE | Đã bind |
| `VFX_SALE_SWEEP_TEXT` | `VFX_SALE_SWEEP_TEXT.png` | 499×229 | Art V2 | Chữ nghệ thuật `FLASH SALE!` vụt ngang board (`ANIM_17`) | Đã bind |
| `BOOSTER_SHELF_WOOD` | `BOOSTER_SHELF_WOOD.png` | 1024×400 | Option 1 elevated 2.5D trapezoid blush-cream & glossy pastel strawberry-pink supermarket counter (sculpted rounded 3D ends + tall banner-safe lower cabinet) | Bàn quầy thu ngân đặc cao 2.5D có 2 đầu bo tròn 3D khớp phối cảnh Board `PastelPinkTray`, đẩy 3 booster lùi sâu vào giữa mặt kem và chừa khoảng mặt trước cao (~54–60dp) an toàn cho Ad Banner tương lai | Đã bind |
| `BOOSTER_CONTACT_SHADOW` | `BOOSTER_CONTACT_SHADOW.png` | 287×103 | `Three Soft Oval Contact Shadows.webp` (tách 1 oval giữa) | Bóng tiếp xúc tái sử dụng dưới cả 3 booster `HUD_14/15/16` | Đã bind |
| `BOOSTER_LOCKED_01` | `BOOSTER_LOCKED_01.png` | 282×266 | Nền nút booster đổi sang tím nhạt + ổ khóa `MAP_LOCK_ICON` (28/12/2026) | Ô booster chưa mở; số level là text TMP | Đã bind |
| `BOOSTER_COUNT_01` | `BOOSTER_COUNT_01.png` | 96×96 | Dựng riêng (28/12/2026) | Huy hiệu tròn tím ghi số lượt còn lại, ở góc ô booster và nút Undo màn thua (`LOSE_05`) | Đã bind |
| `UI_COIN_01` | `UI_COIN_01.png` | 192×192 | Dựng riêng (29/12/2026) | Đồng xu vàng có sao, dùng ở Map, màn thắng, màn thua và hộp mua booster | Đã bind |
| `UI_COIN_PILL_01` | `UI_COIN_PILL_01.png` | 192×96, 9-slice | Dựng riêng (29/12/2026) | Khung kem chứa số coin | Đã bind |
| `HUD_12_CART_0..3` | `HUD_12_CART_0..3.png` | 256×256 | P2 Minimalist Round Cart Badge (21/12/2026) | Nút huy hiệu tròn bóng viền trắng ngọc mang 1 icon giỏ trắng tối giản chạy đầu thanh Player `HUD_12` (xanh dương cho `< 85%`, chuyển vàng rực ở `HUD_12_CART_3` khi `≥ 85%`; dừng gọn tách khỏi `VS` ở `100%`) | Đã bind |
| `HUD_13_CART_0..3` | `HUD_13_CART_0..3.png` | 256×256 | P2 Minimalist Round Cart Badge (21/12/2026) | Nút huy hiệu tròn bóng viền trắng ngọc của Rival AI chạy đầu thanh `HUD_13` (tím orchid hướng trái cho `< 85%`, chuyển vàng rực ở `HUD_13_CART_3` khi `≥ 85%`; dừng gọn tách khỏi `VS` ở `100%`) | Đã bind |

### Bóng, đường và hiệu ứng bản polish

- MAP_PATH_01 kết thúc phía sau Completed. MAP_PATH_FIRST_01 kết thúc gần Current ở Level 1. Cả hai là sprite alpha 941×1672 dựng lại theo spline mới từ chất liệu đường đã duyệt.
- MAP_NODE_SHADOW là sprite contact shadow mềm màu nâu hồng 256×48. Matte bán trong của ba mặt node được làm sạch để giảm bóng chồng.
- MAP_CURRENT_HIGHLIGHT là ID lịch sử và không còn file runtime. MAP_CURRENT_GLOW tiếp tục dùng ở node vàng. Nhân vật Win giữ nguyên tia trong sprite.

## Main Screen Checkout Conveyor Final V2

Art runtime lấy nguyên tệp từ SR_Checkout_Conveyor_V2_FinalPolish_Assets.zip. Cả 11 file PNG giữ đúng bytes của ZIP. Unity import dạng Sprite (Single), mipmaps tắt, giữ độ phân giải nguồn và alpha của layer trong suốt.

| PNG | Kích thước nguồn | Vai trò |
|---|---|---|
| MAIN_CHECKOUT_BG | 941×1672 | Nền sạch và băng chuyền tĩnh |
| MAP_BASKET_COMPLETED / CURRENT / LOCKED | 768×768 | Ba trạng thái trên cùng silhouette, không bake số |
| MAP_CURRENT_GLOW | 768×768 | Viền ánh vàng theo silhouette |
| MAP_BASKET_SHADOW | 512×256 | Bóng tiếp xúc |
| MAP_COMPLETED_ICON / MAP_LOCK_ICON | 512×512 | Huy hiệu ghép một lần ở góc trước bên phải |
| FX_CHECKOUT_SCAN / FX_CHECKOUT_SPARK / FX_DISPATCH_TRAIL | 1024×1024 | VFX dùng straight alpha |

Master, GIF, hình QA và bản thử mask chỉ dùng để đối chiếu. Sai khác art nguồn được ghi trong [Main Screen](MAIN_SCREEN.md).

## Checkout Difficulty Add-on V1

Mười PNG trong `SR_Checkout_Difficulty_Addon_V1.zip` được đưa nguyên bản vào `Resources/Visuals`. Các sprite giỏ 768×768 có chung canvas và điểm tiếp xúc. Unity import Sprite Single, Full Rect, bilinear, alpha transparency, tắt mipmap và giữ màu ở độ phân giải gốc.

| Nhóm | Asset |
|---|---|
| Giỏ Current | MAP_BASKET_CURRENT_NORMAL, MAP_BASKET_CURRENT_HARD, MAP_BASKET_CURRENT_SUPER_HARD |
| Giỏ Locked | MAP_BASKET_LOCKED_NORMAL, MAP_BASKET_LOCKED_HARD, MAP_BASKET_LOCKED_SUPER_HARD |
| Giỏ sắp rời băng | MAP_BASKET_COMPLETED_SHARED |
| Nhãn 512×192 | MAP_DIFFICULTY_BADGE_NORMAL, MAP_DIFFICULTY_BADGE_HARD, MAP_DIFFICULTY_BADGE_SUPER_HARD |

Demo và ảnh ghép QA trong ZIP dùng để đối chiếu. Runtime ghép nhãn, số, khóa và dấu tích từ các lớp độc lập.
