# Supermarket Rush — Global Typography System & Style Catalog

> Trạng thái: **ĐÃ TRIỂN KHAI & SỬA LỖI P0** trên nhánh `codex/typography-ui-polish` (16/12/2026).
> - **ĐÃ KIỂM CHỨNG:** Biên dịch C# Unity `6000.0.80f1` (`Assembly-CSharp` & `Assembly-CSharp-Editor` — 0 errors, 0 warnings); phủ 100% glyph tiếng Việt trên 4 font body/fallback; toàn bộ bảng dưới đồng bộ 1:1 với `TypographyConfig.cs`.
> - **CHƯA KIỂM CHỨNG:** Bake `Assets/Resources/Typography/*.asset` từ Unity Editor, Play Mode visual QA, chụp Before/After trực tiếp trên các tỷ lệ màn hình `320×568` → `768×1024`, và chạy regression suite trong Unity Editor (Unity Editor đang mở ở phiên người dùng, CLI batchmode trả license exit `198`). Chờ Owner kiểm tra trực quan trong Unity trước khi merge `main`.

---

## 1. Kiến trúc hệ thống (Centralized TMP SDF)

- **Engine:** TextMeshPro (`com.unity.ugui@2.0.0`, `TMP_Text` / `TextMeshProUGUI`) với `TMP Essential Resources` chính thức tại `unity/Assets/TextMesh Pro/`.
- **Cấu hình tập trung:** `TypographyConfig` (`ScriptableObject`, `unity/Assets/Scripts/UI/TypographyConfig.cs`) quản lý toàn bộ **22 presets** (20 preset gốc + `LoadingTip` + `BadgeLabel`). Hỗ trợ `EnsureAllPresetsPresent()` để tương thích ngược nếu `TypographyConfig.asset` đã lưu từ trước.
- **Runtime Manager & TMP Lifecycle (`TypographySystem.cs`):**
  - Ưu tiên nạp bản bake `Resources/Typography/TypographyConfig` và 5 `TMP_FontAsset` đã bake; nếu chưa bake thì dùng **static `RuntimeFontPool`** (`HideFlags.DontSave`, 90pt / padding 9px / `SDFAA` / atlas 1024×1024) dùng chung giữa mọi instance (`MobilePrototype` + `TypographyShowcase`) và an toàn qua nhiều lần Enter/Exit Play Mode kể cả khi **Domain Reload OFF** (không để `MaterialReferenceManager` giữ tham chiếu đã hủy).
  - Tự động gán `hashCode` & `materialHashCode` duy nhất và đổi hậu tố generation nếu slot trong `MaterialReferenceManager` bị chiếm bởi object cũ/đã hủy.
  - Shared SDF `Material` cache theo tham số (`fontSharedMaterial`): không clone material từng label, không phát sinh GC bất thường khi counter/timer đổi.
  - **Defensive Override Guard:** Khi caller truyền `outlineOverride` / `useOutlineOverride = true` hoặc `shadowOverride`, hệ thống tự đảm bảo `outlineWidth > 0` (`0.13f`, `faceDilate >= 0.025f`) và `shadowOffset != (0,0)` — không còn lỗi override "có trên code nhưng không render".
- **Localization Tiếng Việt (Uniform Display Font):**
  - Khi một tiêu đề display dùng `LilitaOne` chứa ký tự tiếng Việt ngoài glyph gốc của `LilitaOne` (`CHIẾN THẮNG!`, `THẤT BẠI!`, `CHƠI NGAY`, `TIẾP TỤC`, `CÀI ĐẶT`), `TypographySystem.ResolveFontForContent()` tự động chuyển **toàn bộ nhãn** sang `Baloo 2 ExtraBold` và giữ nguyên đúng outline, shadow, gradient của preset — **không bao giờ trộn 2 font trong cùng một từ**.
  - Các font body (`Nunito Bold / ExtraBold / Black`) đã đủ 100% dấu tiếng Việt và có `Baloo 2 ExtraBold` làm fallback.
- **Editor Tools (`unity/Assets/Editor/TypographyTools.cs`):**
  - `Supermarket Rush → Typography → Build SDF Font Assets & Config`: bake & pre-populate sẵn ASCII + ký hiệu gameplay + toàn bộ 134 ký tự tiếng Việt (giữ `Dynamic` fallback và giữ nguyên GUID khi chạy lại).
  - `Supermarket Rush → Typography → Open Typography Showcase (Play Mode)`: mở `TypographyShowcase` trên sprite UI thật của game (kèm Safe Area, CTA consistency, 1–4 chữ số Map Node, Loading Tip, Saved Badge và dải kiểm thử tiếng Việt).
  - `Supermarket Rush → Typography → Validate Typography System (Edit Mode)`: kiểm tra tự động 22 presets, invariant stroke, chuyển font tiếng Việt và vòng đời khởi tạo/hủy nhiều lần.
- **Bảo toàn phạm vi:** Không thay đổi gameplay, `RuleEngine`, `RivalClock`, `Solver`, level JSON, progression, save key, artwork đã duyệt hay bất kỳ asset/animation **SOLD OUT** nào (`SoldOutStamp`, `SoldOutWave`, `BOARD_SOLD_OUT_*`).

---

## 2. Font Families & SIL Open Font License

| Vai trò | File TTF (`unity/Assets/Resources/Fonts/`) | Weight thật | Glyphs | Thiếu dấu VN | Giấy phép (`Licenses/`) |
|---|---|---|---:|---:|---|
| Primary Display | `LilitaOne-Regular.ttf` | Regular (display bold) | 229 | 55 (chuyển trọn nhãn sang Baloo 2) | `LilitaOne-OFL.txt` (SIL OFL 1.1) |
| Vietnamese Display & Fallback | `Baloo2-ExtraBold.ttf` | ExtraBold 800 | 394 | **0** | `Baloo2-OFL.txt` (SIL OFL 1.1) |
| Secondary Bold | `Nunito-Bold.ttf` | Bold 700 | 416 | **0** | `Nunito-OFL.txt` (SIL OFL 1.1) |
| Secondary ExtraBold | `Nunito-ExtraBold.ttf` | ExtraBold 800 | 416 | **0** | `Nunito-OFL.txt` (SIL OFL 1.1) |
| Secondary Black | `Nunito-Black.ttf` | Black 900 | 416 | **0** | `Nunito-OFL.txt` (SIL OFL 1.1) |

---

## 3. Global Text Color Palette (`TypographyPalette`)

| Token | HEX / RGBA | Ứng dụng |
|---|---|---|
| `TextCream` | `#FFF5DC` | CTA, title, nhãn trên panel màu |
| `TextWhite` | `#FFFFFF` | High-contrast feedback, node Current |
| `TextDarkBrown` | `#4B2B20` | Text trên panel kem/sáng (Shopping List fallback, Item Quantity, Tutorial, Settings, Summary) |
| `TextSoftBrown` | `#79503D` | Supporting text, footer status |
| `TextGold` / `TextWarmGold` | `#FFE16B` → `#FFC14D` | Gradient Victory, Flash Sale, Combo, Reward |
| `TextPositive` | `#378A32` | Goal hoàn thành trên Shopping List |
| `TextWarning` | `#E34A45` | Warning highlight |
| `TextDisabled` | `#9B929D` | Disabled state |
| `OutlineBrown` / `OutlinePurple` / `OutlineRed` | `#693919` / `#632566` / `#9D252C` | Gold/Victory/Combo · Purple panels/Lose/Loading · Pink/Red tabs & badges |
| `OutlineGreen` / `OutlineBlue` / `OutlineNeutral` | `#28632F` / `#245889` / `#513B45` | Green CTA · Blue buttons · Neutral display |
| `OutlineMapCurrent` / `Completed` / `Locked` | `#A43F09` / `#225230` / `#3F374D` | Tương phản từng trạng thái node Level Map |
| `ShadowWarm` / `Purple` / `Green` / `Red` / `Blue` / `Neutral` | Alpha `155–168` cùng tông nền | Underlay 2.5D mềm, không dùng đen thuần |

---

## 4. Chính sách Font Scaling (Font Size Consistency Policy)

1. **Consistent / Narrow-Capped (`maxSize == fontSize`):** Áp dụng cho `PrimaryButton`, `SecondaryButton`, `GameplayCounter`, `GameplayLabel`, `ItemQuantity`, `Timer`, `ShoppingListTitle`, `LevelTitle`, `ScreenTitle`, `DisplayTitle`, `RewardNumber`, `SmallLabel`, `BadgeLabel`. Chuỗi ngắn (`PLAY`, `9`, `1/3`) **không bao giờ phóng to hơn** chuỗi dài hơn (`RETRY`, `10`, `10/12`); sàn `minSize` chỉ kích hoạt bảo vệ chống tràn trên màn nhỏ `320×568` hoặc tablet.
2. **Deterministic Perspective Fixed Size (`autoSize = false`):** Áp dụng cho `MapLevelNumber` qua `TypographySystem.ApplyMapNodeSize(label, levelNum, nodeDiameter)` — level `1..99` dùng chung tỷ lệ `0.42 × diameter` (100% đồng nhất kích thước giữa `1`, `8`, `10`, `99`), 3 chữ số (`100..999`) dùng `0.34 × diameter`, 4+ chữ số (`1000+`) dùng `0.28 × diameter`.
3. **Adaptive Auto Size:** Chỉ dùng cho text dài / động / localized (`Tutorial`, `BodyText`, `Warning`, `LoadingTip`, `ComboFeedback`, `FlashSale`, `VictoryText`, `DefeatText`).

---

## 5. Typography Style Catalog (Đồng bộ 1:1 với `TypographyConfig.cs` — Baseline chờ Unity Visual QA)

Reference canvas: `1080×1920` (`ScaleWithScreenSize`, `matchWidthOrHeight = 0.5`). SDF atlas: `90pt`, padding `9px`, `outlineSoftness = 0.035`.

| # | Preset | Font (Weight) | Size (Min–Max) | AutoSize Policy | Text Color / Gradient | Outline (Color · Width · Dilate) | Shadow (Color · Offset · Dilate · Soft) | Char / Line Space | Optical Y | Screens / Usage |
|---:|---|---|---:|---|---|---|---|---:|---:|---|
| 1 | `DisplayTitle` | Lilita One (Regular) | 66 (34–66) | Narrow-cap | `#FFF5DC` | `#632566` · `0.17` · `0.05` | ShadowPurple · `(0,-0.40)` · `0.18` · `0.20` | `1.4` / `-6` | `0` | Loading fallback title, Showcase header |
| 2 | `ScreenTitle` | Lilita One (Regular) | 52 (28–52) | Narrow-cap | `#FFF5DC`* | `#632566`* · `0.15` · `0.04` | ShadowPurple* · `(0,-0.32)` · `0.14` · `0.18` | `1.0` / `0` | `0.02` | Settings (`OutlineRed` trên tab hồng, DarkBrown nếu fallback kem), Confirm Discard |
| 3 | `PrimaryButton` | Lilita One (Regular) | 48 (32–48) | Narrow-cap (UPPER) | `#FFF5DC` | `#28632F`* · `0.16` · `0.045` | ShadowGreen* · `(0,-0.34)` · `0.15` · `0.16` | `1.6` / `0` | `0.03` | `PLAY`, `NEXT LEVEL`, `RETRY`, `RESTART`, `CONTINUE`, `REPLAY` |
| 4 | `SecondaryButton` | Nunito ExtraBold (800) | 32 (22–34) | Narrow-cap | `#FFF5DC` | `#245889`* · `0.12` · `0.03` | ShadowBlue* · `(0,-0.24)` · `0.11` · `0.16` | `0.5` / `0` | `0.02` | `Keep Save`, `Continue Level X`, `Start Level X`, Debug bar |
| 5 | `LevelTitle` | Lilita One (Regular) | 44 (26–46) | Narrow-cap | `#FFF5DC` | `#632566` · `0.15` · `0.04` | ShadowPurple · `(0,-0.28)` · `0.14` · `0.16` | `0.9` / `0` | `0` | Gameplay `HUD_02` fallback / debug level banner, Avatar initial |
| 6 | `GameplayCounter` | Lilita One (Regular) | 42 (28–42) | Narrow-cap | `#FFF5DC` | `#9D252C` · `0.16` · `0.045` | ShadowRed · `(0,-0.30)` · `0.14` · `0.16` | `0.8` / `0` | `0.02` | Gameplay `TurnCount` (`1..99` không nhảy size) |
| 7 | `GameplayLabel` | Nunito ExtraBold (800) | 24 (16–26) | Narrow-cap | `#FFF5DC` | `#9D252C`* · `0.12` · `0.025` | ShadowRed* · `(0,-0.22)` · `0.09` · `0.15` | `0.4` / `0` | `0` | Gameplay `Turns` heading; Loading status (`OutlinePurple`, `0.14`) |
| 8 | `ShoppingListTitle` | Nunito ExtraBold (800) | 30 (20–32) | Narrow-cap | `#4B2B20`* | Off* (`#9D252C` · `0.13` trên `HUD_03` hồng) | Off* (ShadowRed trên `HUD_03` hồng) | `0.4` / `0` | `0` | Gameplay `Goals` / `Shopping List` (an toàn cả nền kem lẫn tab hồng) |
| 9 | `ItemQuantity` | Nunito Black (900) | 34 (24–34) | Narrow-cap | `#4B2B20` → `#378A32` | Off (`0`) | Off | `0.4` / `0` | `0` | Gameplay Shopping List counts (`0/6`, `1/3`, `10/12`) |
| 10 | `Timer` | Lilita One (Regular) | 44 (28–44) | Narrow-cap | `#FFF5DC` | `#9D252C` · `0.16` · `0.045` | ShadowRed · `(0,-0.32)` · `0.14` · `0.18` | `0.8` / `0` | `0` | Timed rival countdown number |
| 11 | `Warning` | Nunito ExtraBold (800) | 30 (15–34) | Adaptive | `#9D252C` (+ Lilita `#C8232C`) | Off (`0`) | Off | `0.2` / `0` | `0` | Gameplay `HUD_04` Rival warning trên nền kem |
| 12 | `Tutorial` | Nunito Bold (700) | 30 (16–34) | Adaptive | `#4B2B20` | Off (`0`) | Off | `0.1` / `-2` | `0` | Gameplay `HUD_05` Tutorial trên thẻ kem |
| 13 | `BodyText` | Nunito Bold (700) | 34 (18–38) | Adaptive | `#4B2B20` | Off (`0`) | Off | `0.1` / `-2` | `0` | Settings rows, Confirm body, Win/Lose summary card |
| 14 | `SmallLabel` | Nunito ExtraBold (800) | 24 (15–26) | Narrow-cap | `#4B2B20` / `#79503D` | Off (`0`) | Off | `0.25` / `0` | `0` | Footer result, Flash Sale pill, Avatar status, fallback labels |
| 15 | `ComboFeedback` | Lilita One (Regular) | 84 (34–96) | Adaptive (UPPER) | Gradient `#FFE16B → #FFC14D` | `#693919` · `0.23` · `0.075` | ShadowWarm · `(0,-0.50)` · `0.24` · `0.22` | `1.8` / `0` | `0` | `NICE!`, `GREAT!`, `AMAZING!`, `COMBO!`, `NICE SAVE!`, `VS` fallback |
| 16 | `FlashSale` | Lilita One (Regular) | 88 (36–100) | Adaptive (UPPER) | Gradient `#FFE16B → #FFC14D` | `#693919` · `0.24` · `0.08` | ShadowWarm · `(0,-0.52)` · `0.26` · `0.22` | `2.0` / `0` | `0` | `FLASH SALE!` sweep (`ANIM_17`) |
| 17 | `VictoryText` | Lilita One (Regular) | 108 (42–120) | Adaptive | Gradient `#FFE16B → #FFC14D` | `#693919` · `0.25` · `0.08` | ShadowWarm · `(0,-0.56)` · `0.28` · `0.24` | `1.8` / `0` | `0.02` | `YOU WIN!` trên `WIN_RIBBON` |
| 18 | `DefeatText` | Lilita One (Regular) | 104 (42–116) | Adaptive | Gradient `#FFFFFF → #FFF5DC` | `#632566` · `0.22` · `0.07` | ShadowPurple · `(0,-0.50)` · `0.24` · `0.22` | `1.6` / `0` | `0.02` | `YOU LOSE!` trên `LOSE_RIBBON` |
| 19 | `RewardNumber` | Lilita One (Regular) | 52 (32–52) | Narrow-cap | Gradient `#FFE16B → #FFC14D` | `#693919` · `0.20` · `0.06` | ShadowWarm · `(0,-0.42)` · `0.20` · `0.20` | `1.0` / `0` | `0` | Showcase `+100` / future reward numbers |
| 20 | `MapLevelNumber` | Lilita One (Regular) | 46 (`autoSize=false`) | Deterministic per diameter | Theo trạng thái node | `#A43F09` / `#225230` / `#3F374D` · `0.16` · `0.05` | ShadowWarm / Green / Neutral · `(0,-0.34)` · `0.16` · `0.18` | `0.5` / `0` | `0.02` | Level Map nodes (`1..1024`) |
| 21 | `LoadingTip` | Nunito Bold (700) | 30 (17–34) | Adaptive | `#FFF5DC` | `#632566` · `0.13` · `0.025` | ShadowPurple · `(0,-0.22)` · `0.10` · `0.16` | `0.2` / `0` | `0` | Loading tip bar trên `LOADING_TIP_PANEL` hồng/tím |
| 22 | `BadgeLabel` | Nunito ExtraBold (800) | 24 (14–26) | Narrow-cap | `#FFF5DC` | `#9D252C` · `0.13` · `0.025` | ShadowRed · `(0,-0.20)` · `0.10` · `0.15` | `0.3` / `0` | `0` | Level Map `Saved` badge trên nền hồng/đỏ |

\* Tự động khớp theo sprite nền thực tế (`ModalButton` khớp outline + shadow theo skin xanh lá/đỏ/xanh dương/tím; `ShoppingListTitle` và `ScreenTitle` kiểm tra sprite tab hồng vs nền kem fallback).
