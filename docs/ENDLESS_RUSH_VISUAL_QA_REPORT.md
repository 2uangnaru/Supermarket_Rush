# Endless Rush — Visual Parity QA Report (29/12/2026)

- **Repo / base HEAD:** `2uangnaru/Supermarket_Rush` — `main` @ `851ea98` (`Merge feature/boosters into main`)
- **Fix branch:** `fix/endless-rush-visual-parity`
- **Unity version & simulator:** Unity `6000.0.80f1`, Punch Hole Left `1080×2340` (`safeTop=132`, `safeBot=0`) + 6 secondary responsive profiles (`1080×1920`, `320×568`, `390×844`, `412×915`, `768×1024`, `834×1194`)
- **Canvas / Safe Area:** `ScaleWithScreenSize (1080×1920, match=0.5, scaleFactor=1.104)`, `SafeRect = (0, 0, 1080, 2208)`
- **Verdict:** **PASS (Unity Editor Play Mode + real-engine smoke + Expanded Checks + full Before/After visual parity)** — pending GitHub Actions CI (`endless-rush-visual` Node/dotnet) on PR and physical Android/iOS playtest.

## 1. Audit & Root-Cause Log

| Issue | Demo frame | Before evidence | Root cause đã xác minh | File/asset sửa | After verdict |
|---|---|---|---|---|---|
| Header–HUD spacing, title & buttons | 01 normal | `Gap Title→HUD = 72.9px`, muddy 128px procedural buttons | `HudTop = .897 - .48*extra` dropped HUD away from header; 8.2% / 6.3% transparent padding on `ER_HUD_SCORE_01` & `FLASH_SALE_BODY_GOLD` created 84px inner gap and 20.8px baseline mismatch | `EndlessRushFeel.cs`, `MobilePrototype.EndlessRushSkin.cs`, `ER_BTN_ICON_SQ_01.png` | **PASS** (`Gap Title→HUD = 12.7px`, symmetric outer margins, aligned baseline) |
| Register face + BEST/progress | 01 normal | Stretched oval progress bar, left-shoved `BEST 0` | Non-sliced 128px `ERSkin.BrownWell`/`GoldFill` stretched 7:1; fixed `ER_BEST` anchor | `MobilePrototype.EndlessRush.cs`, `MobilePrototype.EndlessRushFeel.cs`, `ER_SCORE_WELL_01.png`, `ER_BAR_FILL_GOLD_01.png`, `ER_CROWN_01.png` | **PASS** (9-slice semicircular ends, optically centered crown+BEST, bold 3D score) |
| Flash Sale 4 segments | 01 normal | Flat thin brown slots, floating bottom lip | Narrow track & flat procedural squares | `MobilePrototype.EndlessRush.cs`, `MobilePrototype.EndlessRushFeel.cs`, `MobilePrototype.EndlessRushSkin.cs`, `ER_BTN_CREAM_01.png` | **PASS** (plump distinct 3D segments + 9-slice cream count pill) |
| Tray lip/well corners, tile/item | 01 normal | Dark teal corners poking outside top-left/top-right gold lip | `ER_BOARD_OPAQUE_WELL` at `0.047..0.953`/`0.07..0.955` with small corner radius extended past `ER_BOARD_FRAME_01` diagonal (`d=0.067..0.100`) | `MobilePrototype.EndlessRush.cs`, `MobilePrototype.EndlessRushSkin.cs` (`ERSkin.BoardWell` at `0.076..0.924`, 256px `Tile`, `ItemShadow`) | **PASS** (zero corner bleed, full gold rim, recessed teal tiles + item contact shadows) |
| Lobby composition | 02 left | Flat blob plaque, dull tan tagline box | 128px procedural stretched `TealBadge` / `CreamPlaque` | `MobilePrototype.EndlessRushSkin.cs`, `MobilePrototype.EndlessRush.cs`, `ER_LOBBY_TITLE_PLAQUE_01.png`, `ER_BTN_CREAM_01.png` | **PASS** (3D sculpted teal cloud plaque + rays, bright cream pill `Beat your best!`) |
| BEST SCORE badge + nav | 02 left | `BEST SCORE` straddling border; `PLAY` forced uppercase; purple smudge behind `Challenge` | `ER_LOBBY_BEST_LABEL` too high; `PrimaryButton` forced uppercase; `MAIN_CHALLENGE_01` baked purple fringe | `MobilePrototype.EndlessRush.cs`, `ER_LOBBY_BEST_CARD_01.png`, `ER_CROWN_01.png`, `ER_NAV_TAB_PURPLE_01.png`, `ER_NAV_TAB_GOLD_01.png`, `ER_NAV_SHOP_ICON_01.png`, `ER_NAV_CHALLENGE_ICON_01.png` | **PASS** (`BEST SCORE` inside dark-brown arch; 0 / 5,000 / 123,456 centered; clean `Shop`/`Play`/`Challenge`) |
| Leave Run hollow TMP / modal styling | 02 style | Hollow white-outlined `LEAVE RUN?`/`SETTINGS`, flat rectangular card, flat tan buttons | `ScreenTitle` default cream face vanished on cream card leaving purple outline; `ERModal` used flat `ERRound` rects | `MobilePrototype.EndlessRush.cs`, `ER_MODAL_CARD_01.png`, `ER_MODAL_RIBBON_01.png`, `ER_BTN_CREAM_01.png`, `ER_ARROW_RIGHT_01.png` | **PASS** (9-slice 3D gold/cream card + curved red 3D ribbon + `LOSE_PLAYER_ANGRY`/`WIN_PLAYER_CHEER` on Result) |
| Full-bleed modal dim + input | 02 style | Un-dimmed 132px strip at top punch-hole notch | `erOverlay` parented to `erRoot` (inside `safe`) instead of root `canvas` | `MobilePrototype.EndlessRush.cs`, `MobilePrototype.EndlessRushFeel.cs` | **PASS** (full-screen dim over notch & home bar, raycast blocked) |
| Warning 2/1, Raid, Flash Sale, Combo, Record | 01 & 03 | Flat TMP `FLASH SALE!` & `COMBO`, plain yellow `NEW RECORD!` box off to top-left | `VFX_SALE_SWEEP_TEXT` unused; `erRecord` was flat `ERRound`; `erFeedback` un-arched without glow | `MobilePrototype.EndlessRush.cs`, `MobilePrototype.EndlessRushFeel.cs`, `MobilePrototype.EndlessRushSkin.cs`, `ER_NEW_RECORD_BADGE_01.png` | **PASS** (neon 2/1 + corner rays, purple Raid trail, 3D `VFX_SALE_SWEEP_TEXT` clear of `4/4`, arched glowing `COMBO x4!`, aspect-locked crown+laurel `NEW RECORD!` ribbon) |
| Pass 3 text containment & modal polish | All 3 demo sheets | Pillarboxed `ERArt(..., preserve=true)` let child TMP drift onto/past borders (`ENDLESS RUSH`, `BEST SCORE`, `NEW RECORD!`, modal ribbons, `100%`, Watch Out neon glow); thick modal rim; peeking nav strip | `ERArt` kept full container rect while sprite rendered pillarboxed inside; `ERArchTitle` arch (`9°`) was too steep for curved ribbons; `ER_MODAL_CARD_01` rim was `26px`; `ER_NAV` drew `MAIN_NAV_01` behind rounded tabs | `MobilePrototype.EndlessRush.cs` (`ERFittedArt`, modal/result/lobby/nav layout), `MobilePrototype.EndlessRushSkin.cs` (`ERArchRibbon`), `ER_MODAL_CARD_01.png/.meta` (`17px` rim) | **PASS** (100% zero text spill-out & zero border touch across all 7 resolutions & 39 Play Mode screenshots) |

## 2. Optical Measurements (1080×2340 Punch Hole Left)

- `SafeRect`: `1080.0 × 2208.0` (`safeTop=132, safeBot=0`)
- `Board`: `1123.2 px` (`104.0% W` nominal, `~98.4% W` opaque gold rim); `Grid`: `932.3 × 932.3 px` (`133.2 × 133.2 px` square cells, `grid/tray = 0.830`)
- `Gap Title → HUD`: `72.9 px (0.068 W)` → **`12.7 px (0.012 W)`**
- `Gap HUD → Board`: `118.0 px (0.109 W)` → **`136.2 px (0.126 W)`**
- `Register`: `w = 693.4 px (64.2% W nominal, ~53.5% W opaque)`
- `SaleTag`: `w = 338.8 px (31.4% W nominal, ~27.2% W opaque)`, aligned bottom baseline
- `Bottom Nav (Lobby)`: `h = 199.8 px (8.5% H)`

## 3. Regression & Smoke Verification

- **Unity `6000.0.80f1` compile & console:** PASS (0 errors, 0 missing references/glyphs)
- **`SupermarketRush.EditorTools.EndlessRushPlaySmoke.Run`:** PASS (Exit 0 — 241 real moves, 2 sessions, restart persistence, 7-wave cascade, Raid+Sale same move, board revival, all-saved Raid, Reduced Motion, pause/resume, resize mid-move, 8 sizes & 392 cell hitboxes, Campaign Level 13 unchanged, `EndlessRushVisualSmoke` PASS)
- **`SupermarketRush.EditorTools.ExpandedChecks.Run`:** PASS (Exit 0 — 90 difficulty levels, 1,725 initial-board assertions, 1,605 charge assertions / 74,880 graph moves, 175,023 rival countdown assertions, 776 Fresh Market checks, 12 item sprites)
- **Campaign visuals:** Verified unchanged via `10_campaign_map_1080x2340.png` and `11_campaign_level4_1080x2340.png` (zero shared Campaign scripts/assets/typography presets modified)
- **Pending:** GitHub Actions CI (`node tests/endless-rush-visual.test.mjs`, `tests/endless-feel` dotnet checks) on PR push, and physical Android/iOS device playtest.
