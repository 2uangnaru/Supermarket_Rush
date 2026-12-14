# Supermarket Rush — Global Typography System & Style Catalog

> Trạng thái: **ĐÃ TRIỂN KHAI** trên nhánh `codex/typography-ui-polish` (15/12/2026). **CHƯA KIỂM CHỨNG** trực quan trong Unity Play Mode / thiết bị thật — chờ Owner chạy Unity Play Mode & duyệt visual trước khi merge `main`.

## 1. Kiến trúc hệ thống (Centralized TMP SDF)

- **Engine:** TextMeshPro (`com.unity.ugui@2.0.0`, `TMP_Text` / `TextMeshProUGUI`) với `TMP Essential Resources` chính thức tại `unity/Assets/TextMesh Pro/`.
- **Cấu hình tập trung:** `TypographyConfig` (`ScriptableObject`, `unity/Assets/Scripts/UI/TypographyConfig.cs`) lưu toàn bộ 20 preset, font asset, kích thước min/max, bảng màu, outline SDF, underlay shadow, gradient và optical offset để Owner tinh chỉnh một chỗ không cần sửa code từng màn hình.
- **Runtime Manager:** `TypographySystem` (`unity/Assets/Scripts/UI/TypographySystem.cs`) nạp `Resources/Typography/TypographyConfig` (nếu đã bake qua Editor menu) hoặc dựng động `TMP_FontAsset` chuẩn **90pt / padding 9px / `GlyphRenderMode.SDFAA` / atlas 1024×1024** từ `Resources/Fonts/*.ttf`, nối sẵn chuỗi fallback tiếng Việt, đăng ký vào `MaterialReferenceManager`, và dùng **shared SDF `Material` cache** (`fontSharedMaterial`) — không clone material theo từng label, không phát sinh GC bất thường khi timer/counter cập nhật.
- **Editor Tools:** `unity/Assets/Editor/TypographyTools.cs`
  - `Supermarket Rush → Typography → Build SDF Font Assets & Config`: bake toàn bộ 5 `TMP_FontAsset` + `TypographyConfig.asset` vào `Assets/Resources/Typography/`.
  - `Supermarket Rush → Typography → Open Typography Showcase (Play Mode)`: tạo màn `TypographyShowcase` trên sprite UI thật của game.
- **Bảo toàn phạm vi:** Không thay đổi gameplay, `RuleEngine`, `RivalClock`, `Solver`, level JSON, progression, save key, artwork đã duyệt hay bất kỳ asset/animation **SOLD OUT** nào (`SoldOutStamp`, `SoldOutWave`, `BOARD_SOLD_OUT_*`).

## 2. Font Families & SIL Open Font License

Chỉ dùng **2 font family chính** (+ **Baloo 2 ExtraBold** làm fallback tiếng Việt cho display text):

| Vai trò | File TTF (`unity/Assets/Resources/Fonts/`) | Glyphs | Thiếu dấu tiếng Việt | Giấy phép (`Licenses/`) | Mục đích |
|---|---|---:|---:|---|---|
| Primary Display | `LilitaOne-Regular.ttf` | 229 | 55 (dùng fallback) | `LilitaOne-OFL.txt` (SIL OFL 1.1) | Screen/Level titles, Primary CTA (`PLAY`, `NEXT`, `RETRY`), `YOU WIN!`, `YOU LOSE!`, `FLASH SALE!`, Combo feedback, Moves/Countdown, Reward, Map level number |
| Display Vietnamese Fallback | `Baloo2-ExtraBold.ttf` | 394 | **0** | `Baloo2-OFL.txt` (SIL OFL 1.1) | Fallback đầu tiên của `LilitaOne` và bộ `Nunito` khi hiển thị dấu tiếng Việt đầy đủ, giữ phom tròn đậm đồng nhất |
| Secondary Bold 700 | `Nunito-Bold.ttf` | 416 | **0** | `Nunito-OFL.txt` (SIL OFL 1.1) | Tutorial, Settings labels, Body text, Loading tips, Descriptions |
| Secondary ExtraBold 800 | `Nunito-ExtraBold.ttf` | 416 | **0** | `Nunito-OFL.txt` (SIL OFL 1.1) | Shopping List title, Rival Warning, Secondary buttons, Gameplay/Small labels, Loading label |
| Secondary Black 900 | `Nunito-Black.ttf` | 416 | **0** | `Nunito-OFL.txt` (SIL OFL 1.1) | Item quantities (`1/3`, `0/6`, …) trên Shopping List |

Không dùng font Light/Thin, không dùng Regular cho thông tin gameplay, không dùng fake bold (`FontStyles.Bold`) khi đã có static weight thật.

## 3. Global Text Color Palette

### Main Text Colors

| Token | HEX | Ứng dụng |
|---|---|---|
| `Text_Cream` | `#FFF5DC` | CTA, title, nhãn trên panel màu |
| `Text_White` | `#FFFFFF` | High-contrast feedback, node Current |
| `Text_DarkBrown` | `#4B2B20` | Text trên panel kem/sáng (Shopping List, Settings, Tutorial, Summary card) |
| `Text_SoftBrown` | `#79503D` | Supporting text, footer status |
| `Text_Gold` | `#FFE16B` | Victory, Flash Sale, Combo, Reward |
| `Text_WarmGold` | `#FFC14D` | Bottom gradient, highlight |
| `Text_Positive` | `#378A32` | Goal hoàn thành trên Shopping List |
| `Text_Warning` | `#E34A45` | Warning / countdown highlight |
| `Text_Disabled` | `#9B929D` | Trạng thái vô hiệu |

### Outline Colors (tông nền đậm hơn, không dùng viền đen thuần)

| Token | HEX | Ứng dụng |
|---|---|---|
| `Outline_Brown` | `#693919` | Gold / Victory / Flash Sale / Combo / Reward |
| `Outline_Purple` | `#632566` | Lose ribbon, Purple panels, Loading text/tip |
| `Outline_Red` | `#9D252C` | Pink/Red tabs (`Goals`, `Turns`, `Settings`, `Saved`, confirm action) |
| `Outline_Green` | `#28632F` | Green primary CTA (`PLAY`, `NEXT LEVEL`, `RETRY`, `RESTART`) |
| `Outline_Blue` | `#245889` | Blue buttons/panels |
| `Outline_Neutral` | `#513B45` | Display trung tính |
| `Outline_MapCurrent` / `Completed` / `Locked` | `#A43F09` / `#225230` / `#3F374D` | Độ tương phản từng trạng thái node Level Map |

## 4. Typography Style Catalog (20 Presets)

Reference canvas: `1080×1920` (`CanvasScaler.ScaleWithScreenSize`, `matchWidthOrHeight = 0.5`). SDF `outlineWidth` và `shadowOffset` được tinh chỉnh theo tỷ lệ padding `9px / 90pt` (SDFAA):

| Preset | Font | Size (Min–Max) | Color / Gradient | SDF Outline | SDF Underlay Shadow | Case / Notes |
|---|---|---:|---|---|---|---|
| `DisplayTitle` | Lilita One | 72 (36–86) | `#FFF5DC` | `#632566` (0.20) | `(0.35, -0.50)` | Title |
| `ScreenTitle` | Lilita One | 64 (30–76) | `#FFF5DC` | `#632566` (0.17) | `(0.26, -0.38)` | Modal/Settings headers |
| `PrimaryButton` | Lilita One | 56 (26–64) | `#FFF5DC` | `#28632F` (0.17)* | `(0.22, -0.34)` | UPPERCASE, optical center |
| `SecondaryButton` | Nunito ExtraBold | 42 (22–48) | `#FFF5DC` | `#245889` (0.12)* | `(0.18, -0.26)` | Secondary actions |
| `LevelTitle` | Lilita One | 50 (24–58) | `#FFF5DC` | `#632566` (0.16) | `(0.22, -0.32)` | Gameplay header title |
| `GameplayCounter` | Lilita One | 60 (28–72) | `#FFF5DC` | `#9D252C` (0.17) | `(0.22, -0.34)` | Turns / moves number |
| `GameplayLabel` | Nunito ExtraBold | 30 (16–36) | `#FFF5DC` | `#9D252C` (0.11) | `(0.14, -0.22)` | Turns heading, Loading status |
| `ShoppingListTitle` | Nunito ExtraBold | 36 (18–42) | `#4B2B20` (cream) / `#FFF5DC` (pink tab) | Off trên nền kem / `#9D252C` trên tab hồng | Off / nhẹ trên tab | Shopping List header |
| `ItemQuantity` | Nunito Black | 42 (20–48) | `#4B2B20` → `#378A32` khi xong | Off | Off | Sạch, không outline thừa |
| `Timer` | Lilita One | 58 (26–72) | `#FFF5DC` | `#9D252C` (0.17) | `(0.24, -0.36)` | Timed countdown |
| `Warning` | Nunito ExtraBold | 36 (18–42) | `#9E1F28` (+ Lilita One token `#C8232C`) | Off | Off | Rival warning bar |
| `Tutorial` | Nunito Bold | 34 (18–40) | `#4B2B20` | Off | Off | Sentence case, sạch |
| `BodyText` | Nunito Bold | 34 (18–42) | `#4B2B20` | Off | Off | Settings labels, summaries |
| `SmallLabel` | Nunito ExtraBold | 26 (14–30) | `#79503D` / `#4B2B20` | Off | Off | Footer status, SALE pill, faces |
| `ComboFeedback` | Lilita One | 86 (36–100) | Gradient `#FFF3B0 → #FFC14D` | `#693919` (0.24) | `(0.42, -0.62)` | UPPERCASE, 2.5D pop |
| `FlashSale` | Lilita One | 92 (38–104) | Gradient `#FFF6B8 → #FFAE34` | `#693919` (0.25) | `(0.44, -0.64)` | UPPERCASE, `ANIM_17` sweep |
| `VictoryText` | Lilita One | 112 (44–126) | Gradient `#FFF7B8 → #FFC14D` | `#693919` (0.26) | `(0.46, -0.68)` | `YOU WIN!` trên `WIN_RIBBON` |
| `DefeatText` | Lilita One | 108 (44–122) | `#FFF5DC` | `#632566` (0.23) | `(0.40, -0.60)` | `YOU LOSE!` trên `LOSE_RIBBON` |
| `RewardNumber` | Lilita One | 54 (26–64) | Gradient `#FFF5BA → #FFC14D` | `#693919` (0.20) | `(0.30, -0.44)` | Showcase / future rewards |
| `MapLevelNumber` | Lilita One | 48 (22–64) | Theo trạng thái node | `#A43F09` / `#225230` / `#3F374D` (0.18) | `(0.26, -0.38)` | Hỗ trợ 1–4 chữ số không chạm viền |

\* `ModalButton` tự động chọn outline hài hòa với sprite skin (`Outline_Green` cho nút xanh, `Outline_Red` cho `HUD_10`/Close, `Outline_Blue` cho nút xanh dương, `Outline_Purple` cho fallback tím).
