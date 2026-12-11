# Manifest art tích hợp

Sprite trong `unity/Assets/Resources/Visuals` dùng pivot (.5, .5) và import Sprite (Single). Trạng thái “Đã bind” ghi nhận binding trong source. Vòng Art QA đã chạy và chụp ảnh trong Unity 6000.0.80f1. Kết quả kiểm thử nằm trong [Decision Log](MASTER_CONTEXT.md#decision-log--tích-hợp-art-theo-demo).

- **Master Assets** là `Supermarket_Rush_Master_Assets.zip`.
- **Stage6 UI Assets** là `Supermarket_Rush_Stage6_UI_Assets.zip`.
- **SR UI VFX (2)** là `SR_UI_VFX_Assets (2).zip`.
- **Avatar sheet** là `Supermarket Rush Avatar Asset Sheet.png`. Tách nền nối tiếp quanh silhouette và dùng một composite cho mỗi biểu cảm. Gói `Supermarket_Rush_Avatar_Assets_V3.zip` có portrait/frame mẫu ở trạng thái mặc định, độ phân giải gốc thấp. Bộ biểu cảm ưu tiên sheet để giữ nhất quán cả 14 trạng thái.
- Các gói đầu vào và asset SOLD OUT đã duyệt được giữ nguyên. `22.zip` đóng góp background dọc. `Unconfirmed 206658.crdownload` chưa mở được dưới dạng ZIP.

| ID | Filename | Nguồn | Binding | Màn hình | Lớp | Pivot | Event | Trạng thái |
|---|---|---|---|---|---|---|---|---|
| `BG_01` | `BG_01.png` | 22.zip · `BG_01_9x16_v002.png` | Sprite Resources | Gameplay / Home | Cảnh nền phủ viewport | Giữa | Mở màn | Đã bind |
| `BOARD_04` | `BOARD_04.png` | Master Assets · `BOARD_01.png`, bỏ lề trong suốt | Sprite Resources | Gameplay | Khung ngoài sau BOARD_01 | Giữa | Load board / đổi viewport | Đã bind |
| `BOARD_02` | `BOARD_02.png` | Stage6 UI Assets · `BOARD_02.png`, cắt phần nền thừa | Sprite Resources | Gameplay | Nền ô thường | Giữa | Render ô | Đã bind |
| `BOARD_03` | `BOARD_03.png` | Stage6 UI Assets · `BOARD_03.png`, cắt phần nền thừa | Sprite Resources | Gameplay | Nền ô cảnh báo | Giữa | Zone đang active | Đã bind |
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
| `HUD_14` | `HUD_14.png` | Stage6 UI Assets · `BOOSTER_HAMMER.png` | Sprite Resources | Gameplay | Booster Hammer inactive | Giữa | Mở màn | Inactive |
| `HUD_15` | `HUD_15.png` | Stage6 UI Assets · `BOOSTER_SHUFFLE.png` | Sprite Resources | Gameplay | Booster Shuffle inactive | Giữa | Mở màn | Inactive |
| `HUD_16` | `HUD_16.png` | Stage6 UI Assets · `BOOSTER_BOMB.png` | Sprite Resources | Gameplay | Booster Bomb inactive | Giữa | Mở màn | Inactive |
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
| `HAND_01` | `HAND_01.png` | Master Assets · `HAND_01.png` | Sprite Resources | Gameplay | Overlay không nhận input | Giữa | ANIM_04 | Đã bind |
| `HAND_02` | `HAND_02.png` | Master Assets · `HAND_02.png` | Sprite Resources | Gameplay | Overlay không nhận input | Giữa | ANIM_07 / ANIM_08 | Đã bind |
| `HAND_03` | `HAND_03.png` | Master Assets · `HAND_03.png` | Sprite Resources | Gameplay | Overlay không nhận input | Giữa | ANIM_04, tay thứ hai | Đã bind |
| `HOME_PLAYER_CART` | `HOME_PLAYER_CART.png` | SR UI VFX (2) · `HOME_PLAYER_CART.png` | Sprite Resources | Home | Minh họa tách nền phía sau nút | Giữa | Mở Home | Bản draft |
| `SET_01_PANEL` | `SET_01_PANEL.png` | SR UI VFX (2) · `SET_01_PANEL.png` | Sprite Resources | Settings | Panel dưới các hàng chức năng | Giữa | Mở Settings | Đã bind |
| `SET_SOUND_ICON` | `SET_SOUND_ICON.png` | SR UI VFX (2) · `UI_SOUND_ICON.png` | Sprite Resources | Settings | Hình cạnh nhãn Sound | Giữa | Mở Settings | Đã bind |
| `SET_VIBRATION_ICON` | `SET_VIBRATION_ICON.png` | SR UI VFX (2) · `UI_VIBRATION_ICON.png` | Sprite Resources | Settings | Hình cạnh nhãn Vibration | Giữa | Mở Settings | Đã bind |
| `SET_TOGGLE_ON` | `SET_TOGGLE_ON.png` | SR UI VFX (2) · `UI_TOGGLE_ON.png` | Sprite Resources | Settings | Hình switch trên hàng đang bật | Giữa | Toggle hoặc đọc setting | Đã bind |
| `SET_TOGGLE_OFF` | `SET_TOGGLE_OFF.png` | SR UI VFX (2) · `UI_TOGGLE_OFF.png` | Sprite Resources | Settings | Hình switch trên hàng đang tắt | Giữa | Toggle hoặc đọc setting | Đã bind |
| `UI_BUTTON_PRIMARY` | `UI_BUTTON_PRIMARY.png` | SR UI VFX (2) · `UI_BTN_PRIMARY_GREEN.png` | Sprite Resources | Home / Settings / Result | Nền nút, chữ và action của từng ID | Giữa | Play / Continue / Restart / Next / Retry | Đã bind |
| `UI_BUTTON_HOME` | `UI_BUTTON_HOME.png` | SR UI VFX (2) · `UI_HOME.png` | Sprite Resources | Settings / Result | Icon nút trong SET_07, WIN_05, LOSE_04 | Giữa | Home | Đã bind |
| `UI_BUTTON_CLOSE` | `UI_BUTTON_CLOSE.png` | SR UI VFX (2) · `UI_CLOSE.png` | Sprite Resources | Settings | Icon đóng trong SET_05 | Giữa | Back | Đã bind |
| `WIN_PLAYER_CHEER` | `WIN_PLAYER_CHEER.png` | SR UI VFX (2) · `WIN_PLAYER_CHEER.png` | Sprite Resources | Win | Player trước nền, sau ribbon | Giữa | Terminal Win | Đã bind |
| `WIN_01_PANEL` | `WIN_01_PANEL.png` | SR UI VFX (2) · `WIN_BG_RAYS.png` | Sprite Resources | Win | Nền tia vàng | Giữa | Terminal Win | Đã bind |
| `WIN_RIBBON` | `WIN_RIBBON.png` | SR UI VFX (2) · `WIN_RIBBON.png` | Sprite Resources | Win | Trang trí sau chữ You Win! | Giữa | Terminal Win | Đã bind |
| `LOSE_PLAYER_ANGRY` | `LOSE_PLAYER_ANGRY.png` | SR UI VFX (2) · `LOSE_PLAYER_ANGRY.png` | Sprite Resources | Lose | Player tức giận ở giữa | Giữa | Terminal Lose | Đã bind |
| `LOSE_RIVAL_CART_AWAY` | `LOSE_RIVAL_CART_AWAY.png` | SR UI VFX (2) · `LOSE_RIVAL_CART_AWAY.png` | Sprite Resources | Lose | Rival quay lưng ở góc trên phải | Giữa | Terminal Lose | Đã bind |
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
| `SFX_10` | `SFX_10.wav` | Bản SOLD OUT hiện có | Audio Resources | Gameplay | SFX | Impact / Reduced Motion với ô SOLD OUT mới | Giữ nguyên |

## Slot và asset còn thiếu

- Các file mẫu không có đủ layer nền, viền trước/sau, portrait và tay cho từng biểu cảm. Composite giữ đúng viền hồng/tím và silhouette gốc. `CHAR_03/04` vẫn là slot tùy chọn, chưa có bộ full-body pop-in tách sạch cho cả hai phía.
- `HOME_PLAYER_CART` lấy từ thư mục Drafts, kích thước nguồn 299 × 208. Minh họa này đứng riêng sau UI live.
- HUD_04 và HUD_17 giữ warning/timer dạng runtime. HUD_17_FILL hiện dùng màu và tỷ lệ do code điều khiển. BOARD_04 cấp nền gỗ và viền khi có sprite, BOARD_01 giữ màu gỗ dự phòng khi thiếu khung. Hai thanh VS dùng track/fill tách từ mẫu, icon xe còn nằm trên ảnh nguồn.
- Bộ sprite FX tích hợp là frame tĩnh trên tween và sự kiện sẵn có. Sprite SOLD OUT generic trong sheet, màn hình phẳng, nút bị dính chữ, badge số booster và icon tiền thưởng minh họa không được import.
