# Generator V5 — Báo cáo kết quả (16/12/2026, nhánh `feature/generator-v5`)

Trạng thái: **ĐỀ XUẤT**, chờ chủ dự án duyệt. Có ba lớp kiểm tra khác nhau:

- **Số liệu kiểm chứng chính xác** (exhaustive, state graph đầy đủ): solver, restock trên mọi trạng thái thắng, parity C#/JS.
- **Số liệu proxy bot**: Beginner/Casual/Skilled là hỗn hợp bot, **không phải người chơi thật**. Trọng số và ngưỡng là giả thuyết, cần human playtest để hiệu chỉnh.
- **Unity**: compile, Expanded Checks và Play Mode smoke chạy tự động (mục 4). Chưa có QA bằng mắt hoặc thiết bị thật.

Định nghĩa và công thức: [LEVEL_DESIGN_MINDSET_V5.md](LEVEL_DESIGN_MINDSET_V5.md).

## 1. Quyết định đề xuất

Catalog production chọn **A — Forgiving** (`levels/production_v5_levels.json`, mirror `unity/Assets/Resources/ProductionLevels.json`, `catalogVersion` = `v5.0-forgiving`):

- Đây là phương án **duy nhất đủ 20 slot** và qua mọi gate cứng của cả level lẫn progression.
- B — Balanced và C — Challenge đều thiếu slot 20 (Super Hard Climax/Achievement). Không có ứng viên nào qua mọi gate trong 1.500 lần đánh giá cho mỗi intent.
- Hai bản 19 level được giữ trong `tools/timed-rival/sources/v5/draft_*_19.json` làm đối chứng, không ship.

Game mặc định chơi catalog này mà **không cần bật** `includeFlashSalePack` hay `includeTimeRivalPack`. Hai cờ cũ vẫn hoạt động như trước.

## 2. Benchmark trước / sau

"Trước" là progression đang chạy khi bật `includeFlashSalePack` (main 0d4b208), được chấm bằng V5 theo target của plan Balanced. "Sau" là catalog production V5.

| Chỉ số | Trước (sale pack, main 0d4b208) | Sau (V5 production) |
|---|---|---|
| Level qua mọi gate V5 | 4/20 (L1, L2, L3, L302) | **20/20** |
| Level 4–20 có FLASH SALE | 4/17 (13 level `no-flash-sale`) | **17/17** |
| Mọi trạng thái thắng đã được restock thật (exhaustive) | không xét; L307 thắng sau wave nhập 0 món | **17/17**; 0 trạng thái thắng sau wave rỗng (C# + JS độc lập) |
| Món thực nhập / cấu hình | 47/57 (82%) trên expected solution của pack | 96.9/106 (**91%**) kỳ vọng Casual trên 19 wave; mọi wave thường tới ≥ 60% (gate `refill-waste`) |
| Lớp đo được khớp target | 9/20 | **20/20** (Measured = Target là gate cứng) |
| Quality trung bình | 44.7 | **61.2** |
| Tension trung bình | 30.1 | 22.6 (A ưu tiên nhịp nghỉ, xem mục 3) |
| Vi phạm cứng progression | (không đánh giá) | **0** |

## 3. Những điểm chủ dự án cần quyết định (CHƯA CHỐT)

1. **Super Hard chưa tìm được.** Với trọng số hiện tại, D ≥ 80 đòi gần như mọi thành phần chạm trần. Cùng lúc level vẫn phải giữ Casual ≥ 15%, Skilled ≥ 55%, fairness ≥ 0.3 và trap ≤ 8%. Bản gần nhất chỉ đạt D 40–46.
   - Đây là phát hiện hiệu chỉnh, không phải lý do để hạ gate.
   - Hai hướng: hiệu chỉnh band hoặc trọng số Super Hard sau playtest, hoặc mở rộng pool seed bằng level lớn hơn và nhiều Rival Event hơn.
2. **A — Forgiving dễ hơn hai phương án kia**: 11 Easy, 7 Normal, 2 Hard; không có Hard nào trong 10 level đầu; Tension trung bình 22.6. Cần human playtest để biết A có quá nhẹ không, hoặc B (19/20) có hay hơn nếu bổ sung được slot 20.
3. **Migrate save**: người chơi cũ giữ nguyên **số level đã qua**, nên L1–3 giống hệt bản cũ. Từ Level 4 họ vào progression mới. Key cũ không bị sửa, và attempt dở của catalog cũ không bị phát lại trên level khác.
4. Tên level V5 (`#n Intent — Shelf`) chỉ dùng trong tool vì UI không hiển thị tên. Có thể đặt tên hiển thị sau.
5. **Tích hợp với nhánh Codex `codex/gameplay-ui-redesign`** (chưa merge main):
   - Phần code merge tự động được. Chỉ `docs/MASTER_CONTEXT.md` xung đột do cả hai cùng thêm mục cuối file; khi merge phải giữ cả hai mục.
   - `LevelDifficultyResolver` của nhánh đó đọc `difficulty`/`difficultyClass` từ ba catalog cũ, không đọc `ProductionLevels.json`. Trên run mặc định, badge sẽ rơi về heuristic từ `verification`; mirror production vẫn giữ `verification` để fallback này có dữ liệu.
   - Nên cho resolver đọc `meta[].measured` (lớp V5 đã đo). Việc này thuộc nhánh Codex nên tôi chưa làm.

## 4. Gate đã chạy (local, Windows, 16/12/2026)

| Gate | Kết quả |
|---|---|
| Core regression (Mono, UnitChecks đầy đủ, có production) | PASS 16.302 assertion, 7.074 BFS state, 200 layout case |
| Generator V5 checks (C#) | PASS 238 assertion: graph = BotSimulation (5 profile × 9 level), graph = solver, gate restock, L307 wave rỗng, forecast, lớp, luật progression, determinism, migration save, catalog production |
| JS reference, 7 bộ (Node 12 bundled Unity, bản down-level tạm) | core, expanded, bot, layout 200, timed 236, flash sale 9.564, **production-v5 746** (20 production + 26 scale) — PASS |
| Parity C#/JS catalog production | states, winning terminals, min moves, openings, steal counts khớp cho 17 level SALE |
| Fixture sync | `node tools/sync-unity-fixtures.mjs` không gây diff |
| Unity 6000.0.80f1 compile + Expanded Unit Checks (batchmode) | PASS 16.302 assertion (có Generator V5 238) |
| Unity Play Mode smoke (batchmode, scene thật) | PASS: boot đúng catalog production, migrate 3 → 3, chơi Level 4 qua `TryMove`, thắng, 5 món restock rơi xuống, lưu progress 4, key cũ giữ nguyên, PlayerPrefs của editor được khôi phục |
| .NET 8 CI (`dotnet run`) | Máy này không có dotnet. Cùng mã đã chạy trên Mono và Unity; CI GitHub sẽ chạy sau khi push |

**Chưa kiểm chứng**: QA hình ảnh, cảm giác và touch trên Game View hoặc thiết bị thật; tỷ lệ thắng của người thật; các thời điểm hết giờ ở giữa của timer (chỉ kiểm hai cực).

## 5. Pack Scale 21–50 (thử nghiệm, không ship)

File: `levels/v5_scale_21_50_experimental.json` (id 521–550; slot không có ứng viên thì bỏ trống). Không nằm trong run mặc định và không có mirror Unity. Test JS kiểm cùng các gate như production: parity C#/JS, restock exhaustive, board không trùng production.

| Lần dựng | Pool seed | Kết quả | Ghi chú |
|---|---|---|---|
| 1 | 3 file catalog (~40 level), không loại trừ | 25/30 | Có board trùng production, nên bị loại. |
| 2 | 3 file catalog, loại seed và board của production (`exclude=`) | **12/30** | Pool cạn: hầu hết slot hỏng với `sale-design-failed` ×1000. |
| 3 | 3 file catalog + 50 board sinh mới từ Level Generator V2 (`gen:<RescueIntent>:<n>`) | **26/30** | Thiếu #26, #46 (Normal Preparation/Achievement), #49 (Hard Clutch/CriticalRescue), #50 (Super Hard). |

Kết luận về khả năng mở rộng:
- V5 là bộ mutate và thiết kế SALE trên seed. Số level đạt chuẩn tỷ lệ với độ đa dạng của pool seed, không tỷ lệ với ngân sách tìm kiếm.
- Thêm seed sinh mới giúp từ 12 lên 26 level.
- Super Hard và Preparation ở cuối pack vẫn thiếu. Gate không bị hạ.
- Lớp đo được: `ENNHENENHENNHENNEHNENNHEEN` (9 E, 12 N, 5 H). Quality trung bình 66.2, min 52.5. Không vi phạm cứng; hai cảnh báo nhảy độ khó (+43, +42).

## 6. Thời gian chạy (Windows, 8 nhân, Mono của Unity 6000.0.80f1)

- Đánh giá V5 một level (graph chính xác, 3 mô hình, timeline): 1–100 ms.
- `v5report` cho 20 level: khoảng 1,3 s.
- Tìm một slot: 0,1 s (IntroSale) đến khoảng 8 phút (Hard hoặc Super Hard, 1.500 đánh giá × intent fallback).
- Dựng cả catalog, 4 tiến trình song song:

| Catalog | Thời gian | Kết quả |
|---|---:|---|
| Forgiving | 633 s | 20/20 |
| Balanced | 1.471 s | 19/20 |
| Challenge | 1.348 s | 19/20 |

- Dựng lại slot 19 bằng `keep=`/`redo=`: 8 s. Bản Scale với seed sinh mới, chạy riêng: 1.136 s.
- Check trong CI: GeneratorV5Checks khoảng 1,3 s; `production-v5.test.mjs` khoảng 5 s trên Node 12.

## 7. Chi tiết (sinh bằng `v5report`)

Mọi con số là proxy từ state graph chính xác và mô hình bot (Beginner/Casual/Skilled), **không phải** tỷ lệ thắng của người chơi thật. Cần human playtest để hiệu chỉnh.

### Level Quality Report

| # | ID | Target | Measured (score, conf.) | Quality | Tension | Intent | Board | Goals | Waves | Rival | Casual/Skilled win | Near-loss | Rescue | Comeback | Clutch | Forgiveness | Trap | Gate |
|---:|---:|---|---|---:|---:|---|---|---|---:|---|---|---:|---:|---:|---:|---:|---:|---|
| 1 | 1 | Easy | Easy (4.4, High) | 43.2 | 0.0 | Teaching | 4x4 | T×3 | 0 | — | 100% / 100% | 0% | 0% | 0%→0% | 0% | 100% | 0% | PASS |
| 2 | 2 | Easy | Easy (27.7, Low) | 34.9 | 17.0 | Surprise | 5x5 | T×3,M×4 | 0 | turn/fixed T1+1 | 89% / 100% | 0% | 0% | 93%→93% | 56% | 68% | 0% | PASS |
| 3 | 3 | Normal | Normal (40.4, High) | 51.3 | 50.5 | Rescue | 5x5 | M×4 | 0 | turn/fixed T0+2 | 95% / 100% | 21% | 100% | 4%→0% | 19% | 63% | 0% | PASS |
| 4 | 504 | Easy | Easy (2.7, High) | 61.6 | 0.0 | IntroSale | 5x5 | M×9,C×2,T×2 | 1 | — | 99% / 100% | 0% | 0% | 0%→0% | 0% | 99% | 0% | PASS |
| 5 | 505 | Easy | Easy (3.0, High) | 67.2 | 0.0 | Satisfaction | 6x6 | M×9,C×4 | 1 | — | 99% / 100% | 0% | 0% | 0%→0% | 0% | 98% | 1% | PASS |
| 6 | 506 | Easy | Easy (15.4, High) | 52.3 | 0.7 | GravityRescue | 6x5 | C×9,M×4 | 1 | turn/fixed T1+2 | 96% / 100% | 0% | 100% | 7%→65% | 0% | 91% | 0% | PASS |
| 7 | 507 | Normal | Normal (39.0, High) | 74.8 | 63.2 | Tension | 6x5 | T×10 | 1 | turn/fixed T0+2 | 93% / 100% | 100% | 100% | 4%→0% | 1% | 69% | 0% | PASS |
| 8 | 508 | Normal | Normal (30.1, Low) | 81.4 | 63.6 | GravityRescue | 5x5 | C×7,T×11 | 1 | turn/fixed T0+2 | 95% / 100% | 100% | 100% | 2%→0% | 2% | 74% | 0% | PASS |
| 9 | 509 | Easy | Easy (13.7, High) | 62.2 | 0.0 | Relief | 5x5 | M×6,C×3 | 1 | — | 88% / 100% | 0% | 0% | 0%→0% | 0% | 91% | 0% | PASS |
| 10 | 510 | Normal | Normal (41.5, High) | 45.6 | 33.2 | Achievement | 6x5 | E×6,T×13 | 1 | turn/fixed T0+2 | 59% / 94% | 1% | 100% | 2%→4% | 0% | 79% | 0% | PASS |
| 11 | 511 | Easy | Easy (9.7, High) | 63.4 | 15.7 | Novelty | 5x5 | E×6,M×8 | 1 | hybrid/fixed T0+2 | 98% / 100% | 0% | 0% | 2%→50% | 1% | 99% | 0% | PASS |
| 12 | 512 | Easy | Easy (26.3, Medium) | 68.5 | 0.7 | Satisfaction | 5x5 | M×7 | 1 | turn/fixed T0+2 | 94% / 100% | 0% | 0% | 1%→22% | 0% | 77% | 0% | PASS |
| 13 | 513 | Normal | Normal (31.6, Low) | 53.7 | 0.5 | Preparation | 6x6 | M×14,C×3 | 2 | turn/fixed T0+3 | 69% / 100% | 0% | 0% | 26%→11% | 0% | 91% | 1% | PASS |
| 14 | 514 | Easy | Easy (3.6, High) | 66.4 | 0.0 | Release | 5x5 | C×9,E×3 | 1 | — | 99% / 100% | 0% | 0% | 0%→0% | 0% | 98% | 0% | PASS |
| 15 | 515 | Normal | Normal (35.1, Medium) | 47.3 | 0.1 | Territory | 6x5 | T×10,C×3 | 1 | turn/replenish T0+1 | 77% / 100% | 0% | 0% | 6%→20% | 0% | 75% | 1% | PASS |
| 16 | 516 | Easy | Easy (24.4, Medium) | 75.3 | 3.2 | Satisfaction | 6x5 | E×6,T×12 | 1 | turn/fixed T0+2 | 88% / 100% | 0% | 0% | 25%→91% | 7% | 86% | 0% | PASS |
| 17 | 517 | Hard | Hard (58.0, Medium) | 63.1 | 62.6 | CriticalRescue | 5x5 | C×8,E×8 | 1 | turn/fixed T0+2 | 47% / 100% | 100% | 100% | 4%→0% | 0% | 58% | 0% | PASS |
| 18 | 518 | Easy | Easy (13.0, High) | 66.6 | 8.2 | Relief | 5x5 | T×4,M×9 | 1 | — | 83% / 100% | 18% | 0% | 0%→0% | 0% | 91% | 0% | PASS |
| 19 | 519 | Normal | Normal (43.6, High) | 72.9 | 62.6 | Competition | 5x5 | T×10 | 1 | turn/fixed T0+2 | 86% / 100% | 100% | 100% | 3%→0% | 0% | 60% | 0% | PASS |
| 20 | 520 | Hard | Hard (57.8, Low) | 73.1 | 70.2 | CriticalRescue | 5x5 | C×13 | 2 | turn/fixed T0+1 | 68% / 100% | 100% | 100% | 38%→42% | 16% | 57% | 0% | PASS |

#### Lý do, vị trí, khác biệt, rủi ro

- **#1 L1 First Shopping** — Hiểu luật -> thử -> thành công. casual 100% / skilled 100% win (bot proxy).
  - Vị trí: Easy ở #1.
  - Rủi ro cần human playtest: tỷ lệ thắng thật so với proxy.
- **#2 L2 Shopping Rival** — Bình thường -> Nguy cơ -> Cứu hàng -> Giải tỏa. casual 89% / skilled 100% win (bot proxy); comeback 93% -> win 93%.
  - Vị trí: Easy ở #2, sau Easy Teaching (D 4.4 → 27.7); similarity với level trước 0.10.
  - Rủi ro cần human playtest: độ khó gần ngưỡng lớp (Low).
- **#3 L3 Grab It First** — Bình thường -> Nguy cơ -> Cứu hàng -> Giải tỏa. casual 95% / skilled 100% win (bot proxy); threat 100%, rescue 100% (0% gravity); near-loss 21% recoverable 91%; comeback 4% -> win 0%.
  - Vị trí: Normal ở #3, sau Easy Surprise (D 27.7 → 40.4); similarity với level trước 0.25.
  - Rủi ro cần human playtest: tỷ lệ thắng thật so với proxy.
- **L504 #4 IntroSale — Deli Counter** — Hiểu luật -> thử -> thành công. casual 99% / skilled 100% win (bot proxy); near-loss 0% recoverable 93%; SALE 1 wave(s), landed 4.9 of 5, every win restocked.
  - Vị trí: Easy ở #4, sau Normal Rescue (D 40.4 → 2.7); similarity với level trước 0.11.
  - Rủi ro cần human playtest: trap proxy 0%.
- **L505 #5 Satisfaction — Deli Counter** — Hiểu board -> Match -> SALE -> Cascade -> Thỏa mãn. casual 99% / skilled 100% win (bot proxy); near-loss 0% recoverable 31%; SALE 1 wave(s), landed 6.0 of 6, every win restocked.
  - Vị trí: Easy ở #5, sau Easy IntroSale (D 2.7 → 3.0); similarity với level trước 0.35.
  - Rủi ro cần human playtest: trap proxy 1%.
- **L506 #6 GravityRescue — Market Morning** — Bình thường -> Nguy cơ -> Cứu hàng -> Giải tỏa. casual 96% / skilled 100% win (bot proxy); threat 2%, rescue 100% (100% gravity); near-loss 0% recoverable 3%; comeback 7% -> win 65%; SALE 1 wave(s), landed 3.9 of 4, every win restocked.
  - Vị trí: Easy ở #6, sau Easy Satisfaction (D 3.0 → 15.4); similarity với level trước 0.30.
  - Rủi ro cần human playtest: trap proxy 0%.
- **L507 #7 Tension — Fruit Stand** — Áp lực tăng -> Suýt thua -> Quyết định quan trọng -> Chiến thắng. casual 93% / skilled 100% win (bot proxy); threat 100%, rescue 100% (0% gravity); near-loss 100% recoverable 93%; comeback 4% -> win 0%; SALE 1 wave(s), landed 5.9 of 6, every win restocked.
  - Vị trí: Normal ở #7, sau Easy GravityRescue (D 15.4 → 39.0); similarity với level trước 0.48.
  - Rủi ro cần human playtest: near-loss cao, cần xem người chơi có mệt không.
- **L508 #8 GravityRescue — Deli Counter** — Bình thường -> Nguy cơ -> Cứu hàng -> Giải tỏa. casual 95% / skilled 100% win (bot proxy); threat 100%, rescue 100% (0% gravity); near-loss 100% recoverable 95%; comeback 2% -> win 0%; SALE 1 wave(s), landed 4.9 of 5, every win restocked.
  - Vị trí: Normal ở #8, sau Normal Tension (D 39.0 → 30.1); similarity với level trước 0.50.
  - Rủi ro cần human playtest: độ khó gần ngưỡng lớp (Low); near-loss cao, cần xem người chơi có mệt không.
- **L509 #9 Relief — Deli Counter** — Hiểu board -> Match -> SALE -> Cascade -> Thỏa mãn. casual 88% / skilled 100% win (bot proxy); SALE 1 wave(s), landed 2.8 of 3, every win restocked.
  - Vị trí: Easy ở #9, sau Normal GravityRescue (D 30.1 → 13.7); similarity với level trước 0.29.
  - Rủi ro cần human playtest: tỷ lệ thắng thật so với proxy.
- **L510 #10 Achievement — Quick Restock** — Cạnh tranh -> Bất lợi -> Cứu ván -> Cao trào -> Chiến thắng. casual 59% / skilled 94% win (bot proxy); threat 100%, rescue 100% (34% gravity); near-loss 1% recoverable 2%; comeback 2% -> win 4%; SALE 1 wave(s), landed 8.6 of 11, every win restocked.
  - Vị trí: Normal ở #10, sau Easy Relief (D 13.7 → 41.5); similarity với level trước 0.16.
  - Rủi ro cần human playtest: trap proxy 0%; có wave nhập dưới 80% lượng dự kiến (carry/discard).
- **L511 #11 Novelty — Dairy Dash** — Hiểu luật -> thử -> thành công. casual 98% / skilled 100% win (bot proxy); comeback 2% -> win 50%; SALE 1 wave(s), landed 4.9 of 5, every win restocked.
  - Vị trí: Easy ở #11, sau Normal Achievement (D 41.5 → 9.7); similarity với level trước 0.15.
  - Rủi ro cần human playtest: timer: chỉ worst-case expiry được kiểm chứng exhaustive.
- **L512 #12 Satisfaction — Dairy Dash** — Hiểu board -> Match -> SALE -> Cascade -> Thỏa mãn. casual 94% / skilled 100% win (bot proxy); threat 2%, rescue 0% (0% gravity); comeback 1% -> win 22%; SALE 1 wave(s), landed 2.9 of 3, every win restocked.
  - Vị trí: Easy ở #12, sau Easy Novelty (D 9.7 → 26.3); similarity với level trước 0.42.
  - Rủi ro cần human playtest: độ khó gần ngưỡng lớp (Medium).
- **L513 #13 Preparation — Snack Shelf** — Chuẩn bị -> SALE -> Tận dụng -> Chuẩn bị -> SALE. casual 69% / skilled 100% win (bot proxy); near-loss 0% recoverable 33%; comeback 26% -> win 11%; SALE 2 wave(s), landed 4.7 of 6/9.6 of 12, every win restocked.
  - Vị trí: Normal ở #13, sau Easy Satisfaction (D 26.3 → 31.6); similarity với level trước 0.12.
  - Rủi ro cần human playtest: độ khó gần ngưỡng lớp (Low); trap proxy 1%; có wave nhập dưới 80% lượng dự kiến (carry/discard).
- **L514 #14 Release — Fruit Stand** — Hiểu board -> Match -> SALE -> Cascade -> Thỏa mãn. casual 99% / skilled 100% win (bot proxy); SALE 1 wave(s), landed 5.0 of 5, every win restocked.
  - Vị trí: Easy ở #14, sau Normal Preparation (D 31.6 → 3.6); similarity với level trước 0.12.
  - Rủi ro cần human playtest: tỷ lệ thắng thật so với proxy.
- **L515 #15 Territory — Dairy Dash** — Cảnh báo -> Hàng mới -> Tranh giành -> Thành tựu. casual 77% / skilled 100% win (bot proxy); comeback 6% -> win 20%; SALE 1 wave(s), landed 4.4 of 5, every win restocked.
  - Vị trí: Normal ở #15, sau Easy Release (D 3.6 → 35.1); similarity với level trước 0.23.
  - Rủi ro cần human playtest: độ khó gần ngưỡng lớp (Medium); trap proxy 1%.
- **L516 #16 Satisfaction — Bakery Run** — Hiểu board -> Match -> SALE -> Cascade -> Thỏa mãn. casual 88% / skilled 100% win (bot proxy); comeback 25% -> win 91%; SALE 1 wave(s), landed 7.9 of 8, every win restocked.
  - Vị trí: Easy ở #16, sau Normal Territory (D 35.1 → 24.4); similarity với level trước 0.33.
  - Rủi ro cần human playtest: độ khó gần ngưỡng lớp (Medium); trap proxy 0%.
- **L517 #17 CriticalRescue — Fruit Stand** — Áp lực tăng -> Suýt thua -> Quyết định quan trọng -> Chiến thắng. casual 47% / skilled 100% win (bot proxy); threat 100%, rescue 100% (100% gravity); near-loss 100% recoverable 47%; comeback 4% -> win 0%; SALE 1 wave(s), landed 3.9 of 4, every win restocked.
  - Vị trí: Hard ở #17, sau Easy Satisfaction (D 24.4 → 58.0); similarity với level trước 0.11.
  - Rủi ro cần human playtest: độ khó gần ngưỡng lớp (Medium); near-loss cao, cần xem người chơi có mệt không; trap proxy 0%.
- **L518 #18 Relief — Fresh Aisle** — Hiểu board -> Match -> SALE -> Cascade -> Thỏa mãn. casual 83% / skilled 100% win (bot proxy); near-loss 18% recoverable 26%; SALE 1 wave(s), landed 4.3 of 5, every win restocked.
  - Vị trí: Easy ở #18, sau Hard CriticalRescue (D 58.0 → 13.0); similarity với level trước 0.20.
  - Rủi ro cần human playtest: trap proxy 0%.
- **L519 #19 Competition — Corner Shop** — Cảnh báo -> Hàng mới -> Tranh giành -> Thành tựu. casual 86% / skilled 100% win (bot proxy); threat 100%, rescue 100% (66% gravity); near-loss 100% recoverable 86%; comeback 3% -> win 0%; SALE 1 wave(s), landed 2.9 of 3, every win restocked.
  - Vị trí: Normal ở #19, sau Easy Relief (D 13.0 → 43.6); similarity với level trước 0.23.
  - Rủi ro cần human playtest: near-loss cao, cần xem người chơi có mệt không; trap proxy 0%.
- **L520 #20 CriticalRescue — Fruit Stand** — Áp lực tăng -> Suýt thua -> Quyết định quan trọng -> Chiến thắng. casual 68% / skilled 100% win (bot proxy); threat 100%, rescue 100% (65% gravity); near-loss 100% recoverable 68%; comeback 38% -> win 42%; SALE 2 wave(s), landed 2.3 of 3/7.2 of 7, every win restocked.
  - Vị trí: Hard ở #20, sau Normal Competition (D 43.6 → 57.8); similarity với level trước 0.29.
  - Rủi ro cần human playtest: độ khó gần ngưỡng lớp (Low); near-loss cao, cần xem người chơi có mệt không; trap proxy 0%; có wave nhập dưới 80% lượng dự kiến (carry/discard).

### FLASH SALE Report

| # | ID | Wave | Turn | Drops | Planned | Reach | Landed mean [min..max] | Space | Carry | Discard | Empty (Casual / graph) | Efficiency | Goal items | Cascade | Into zone | Post-sale win | All wins restocked | Gate |
|---:|---:|---:|---:|---|---:|---:|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---|---|
| 4 | 504 | 1 | 2 | c4:MMMMT | 5 | 100% | 4.89 [1..5] | 4.9 | 0.00 | 0.11 | 0% / 0% | 98% | 4.85 | 99% | 0% | 99% | yes | PASS |
| 5 | 505 | 1 | 2 | c4:MMM,c5:MMM | 6 | 100% | 5.96 [0..6] | 8.8 | 0.00 | 0.04 | 0% / 4% | 99% | 5.96 | 100% | 0% | 99% | yes | PASS |
| 6 | 506 | 1 | 2 | c4:CCCC | 4 | 100% | 3.88 [0..4] | 4.7 | 0.00 | 0.12 | 0% / 37% | 97% | 3.86 | 97% | 0% | 96% | yes | PASS |
| 7 | 507 | 1 | 2 | c3:TTTTTT | 6 | 100% | 5.90 [0..6] | 5.9 | 0.00 | 0.10 | 0% / 37% | 98% | 5.90 | 99% | 0% | 94% | yes | PASS |
| 8 | 508 | 1 | 2 | c2:TTTTT | 5 | 100% | 4.86 [2..5] | 4.9 | 0.00 | 0.14 | 0% / 0% | 97% | 4.85 | 96% | 0% | 95% | yes | PASS |
| 9 | 509 | 1 | 2 | c2:M,c3:TM | 3 | 100% | 2.85 [1..3] | 5.7 | 0.00 | 0.15 | 0% / 0% | 95% | 1.10 | 56% | 0% | 98% | yes | PASS |
| 10 | 510 | 1 | 3 | c1:TTTTM,c2:TTTTTT | 11 | 98% | 8.61 [2..11] | 8.6 | 0.00 | 2.39 | 0% / 0% | 78% | 6.81 | 100% | 0% | 60% | yes | PASS |
| 11 | 511 | 1 | 2 | c2:MMMMM | 5 | 100% | 4.93 [2..5] | 4.9 | 0.00 | 0.07 | 0% / 0% | 99% | 4.93 | 100% | 0% | 98% | yes | PASS |
| 12 | 512 | 1 | 1 | c3:MMM | 3 | 100% | 2.87 [0..3] | 4.7 | 0.00 | 0.13 | 3% / 33% | 96% | 2.87 | 94% | 0% | 96% | yes | PASS |
| 13 | 513 | 1 | 3 | c2:MEMMMC | 6 | 100% | 4.67 [2..6] | 4.7 | 1.33 | 0.00 | 0% / 0% | 78% | 3.66 | 80% | 0% | 74% | yes | PASS |
| 13 | 513 | 2 | 5 | c2:MEMMMM,c3:MMMMMM | 12 | 98% | 9.58 [2..12] | 9.6 | 0.00 | 3.72 | 0% / 0% | 80% | 5.75 | 100% | 0% | 74% | yes | PASS |
| 14 | 514 | 1 | 2 | c2:CC,c3:CCC | 5 | 100% | 4.96 [2..5] | 5.7 | 0.00 | 0.04 | 0% / 0% | 99% | 4.52 | 99% | 0% | 100% | yes | PASS |
| 15 | 515 | 1 | 2 | c4:CTTTT | 5 | 100% | 4.37 [2..5] | 4.4 | 0.00 | 0.63 | 0% / 0% | 87% | 4.37 | 80% | 0% | 77% | yes | PASS |
| 16 | 516 | 1 | 2 | c3:MM,c4:TTTTTT | 8 | 100% | 7.92 [1..8] | 8.1 | 0.00 | 0.08 | 0% / 0% | 99% | 5.93 | 100% | 0% | 89% | yes | PASS |
| 17 | 517 | 1 | 3 | c3:CCEC | 4 | 97% | 3.91 [1..4] | 4.1 | 0.00 | 0.09 | 0% / 0% | 98% | 3.20 | 0% | 0% | 76% | yes | PASS |
| 18 | 518 | 1 | 2 | c2:MM,c4:MMM | 5 | 100% | 4.34 [2..5] | 6.4 | 0.00 | 0.66 | 0% / 0% | 87% | 4.34 | 80% | 0% | 98% | yes | PASS |
| 19 | 519 | 1 | 1 | c4:T,c5:TT | 3 | 100% | 2.87 [1..3] | 2.9 | 0.00 | 0.13 | 0% / 0% | 96% | 2.87 | 92% | 98% | 94% | yes | PASS |
| 20 | 520 | 1 | 1 | c4:ECE | 3 | 100% | 2.31 [2..3] | 2.6 | 0.69 | 0.00 | 0% / 0% | 77% | 1.00 | 1% | 0% | 94% | yes | PASS |
| 20 | 520 | 2 | 3 | c1:CCCC,c3:CCM | 7 | 96% | 7.24 [1..8] | 6.6 | 0.00 | 0.44 | 0% / 0% | 100% | 5.64 | 92% | 0% | 94% | yes | PASS |

Định nghĩa: *Planned* = số món cấu hình; *Landed* = số ô thực nhận hàng trong frame Sale (không dùng NextSaleWave); *Space* = ô trống ở cột nhận ngay trước wave; *Empty (graph)* = tỷ lệ mọi lần wave kích hoạt trong toàn state graph mà nhập 0 món (gồm cả đường thua); *All wins restocked* = kiểm chứng exhaustive bằng cờ lịch sử refill trên từng trạng thái thắng.

### Progression Report

#### production (A-Forgiving)

- Lớp đo được theo thứ tự: `EENEEENNENEENENEHENH` (E/N/H/S); mix Easy 11, Normal 7, Hard 2, SuperHard 0.
- Đường độ khó: 4 → 28 → 40 → 3 → 3 → 15 → 39 → 30 → 14 → 42 → 10 → 26 → 32 → 4 → 35 → 24 → 58 → 13 → 44 → 58.
- Giới thiệu mechanic: #2 rival, #4 sale, #11 timer, #13 multi-wave, #15 adaptive-zone; learning load tối đa 1.
- Tension & Release 100%; chuỗi Easy dài nhất 3; chuỗi near-loss dài nhất 2; bước nhảy độ khó lớn nhất +34 (0 cảnh báo).
- Near-loss 25% số level; comeback 15%; rescue 40%; satisfaction TB 0.85; SALE diversity (cửa sổ 5) 80%; similarity kề nhau TB 0.25 / max 0.50.
- Quality TB 61.2 (min 34.9); điểm progression (mềm) 0.813.
- Vi phạm cứng: không có.
- Cảnh báo: không có.

#### B-Balanced (19/20)

- Lớp đo được theo thứ tự: `EENEENNHENENHENNHEN` (E/N/H/S); mix Easy 8, Normal 8, Hard 3, SuperHard 0.
- Đường độ khó: 4 → 28 → 40 → 3 → 3 → 30 → 36 → 69 → 12 → 50 → 10 → 34 → 58 → 24 → 43 → 39 → 62 → 4 → 33.
- Giới thiệu mechanic: #2 rival, #4 sale, #11 timer, #12 multi-wave, #15 adaptive-zone; learning load tối đa 1.
- Tension & Release 100%; chuỗi Easy dài nhất 2; chuỗi near-loss dài nhất 3; bước nhảy độ khó lớn nhất +38 (1 cảnh báo).
- Near-loss 21% số level; comeback 11%; rescue 32%; satisfaction TB 0.86; SALE diversity (cửa sổ 5) 100%; similarity kề nhau TB 0.25 / max 0.50.
- Quality TB 59.0 (min 34.9); điểm progression (mềm) 0.800.
- Vi phạm cứng: near-loss run of 3 (fatigue)
- Cảnh báo: #10: difficulty jump +38

#### C-Challenge (19/20)

- Lớp đo được theo thứ tự: `EENENNHNEHNNHENHNEH` (E/N/H/S); mix Easy 6, Normal 8, Hard 5, SuperHard 0.
- Đường độ khó: 4 → 28 → 40 → 3 → 46 → 30 → 61 → 32 → 11 → 58 → 33 → 30 → 62 → 22 → 35 → 57 → 41 → 15 → 62.
- Giới thiệu mechanic: #2 rival, #4 sale, #11 timer, #12 multi-wave, #15 adaptive-zone; learning load tối đa 1.
- Tension & Release 100%; chuỗi Easy dài nhất 1; chuỗi near-loss dài nhất 2; bước nhảy độ khó lớn nhất +47 (3 cảnh báo).
- Near-loss 37% số level; comeback 11%; rescue 42%; satisfaction TB 0.84; SALE diversity (cửa sổ 5) 100%; similarity kề nhau TB 0.23 / max 0.38.
- Quality TB 61.5 (min 34.9); điểm progression (mềm) 0.743.
- Vi phạm cứng: không có.
- Cảnh báo: #5: difficulty jump +43; #10: difficulty jump +47; #19: difficulty jump +47

#### So sánh

| Phương án | Số level | Lớp | Vi phạm cứng | Quality TB | Tension&Release | SALE diversity | Similarity TB | Near-loss | Comeback | Spikes | Điểm |
|---|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| production (A-Forgiving) | 20 | `EENEEENNENEENENEHENH` | 0 | 61.2 | 100% | 80% | 0.25 | 25% | 15% | 0 | 0.813 |
| B-Balanced (19/20) | 19 | `EENEENNHENENHENNHEN` | 1 | 59.0 | 100% | 100% | 0.25 | 21% | 11% | 1 | 0.800 |
| C-Challenge (19/20) | 19 | `EENENNHNEHNNHENHNEH` | 0 | 61.5 | 100% | 100% | 0.23 | 37% | 11% | 3 | 0.743 |
- B-Balanced (19/20): thiếu 1 slot (không tìm được ứng viên qua mọi gate trong ngân sách), không đủ điều kiện làm catalog production.
- C-Challenge (19/20): thiếu 1 slot (không tìm được ứng viên qua mọi gate trong ngân sách), không đủ điều kiện làm catalog production.

Đề xuất theo dữ liệu hiện có: **production (A-Forgiving)** (đủ slot, qua mọi gate cứng, điểm mềm cao nhất). Các phương án còn lại giữ làm đối chứng cho human playtest; không suy ra retention từ bot.
