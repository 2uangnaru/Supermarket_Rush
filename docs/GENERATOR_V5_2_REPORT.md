# Generator V5.2 — báo cáo (ĐỀ XUẤT 17/12/2026)

> Cập nhật 20/12/2026 (INITIAL BOARD MUST BE FULL): board, lời giải và chỉ số của Balanced V5.2 #5, 6, 7, 8, 9, 12, 15, 16, 19, 20 và Scale V5.2 #21, 22, 28, 29, 30, 31, 33, 34, 36, 38, 40, 46, 47 đã thay đổi. Số liệu hiện hành của các level này nằm trong `docs/INITIAL_BOARD_FULL_REPORT.md`; bảng bên dưới là số liệu lúc phát hành V5.2. Phân bố lớp không đổi: Balanced E10 N7 H2 S1.

Nhánh `feature/generator-v5.2`, tách từ `origin/main` 42b564b (đã có Generator V5.1 và Checkout Conveyor năm giỏ). V5.2 không dựng lại generator. Nó thêm gate cho ý đồ Rescue/GravityRescue, test timer cho mọi tổ hợp hết giờ, chỉnh nhịp Balanced 1–20 và cho owner chơi thử catalog Balanced trong Unity.

**Run mặc định không đổi:** vẫn là production Forgiving V5.0 (`ProductionLevels.json`). Mọi winrate trong báo cáo là proxy từ state graph và bot (Beginner/Casual/Skilled), **không phải** tỷ lệ thắng hay retention của người thật.

## 1. Gravity Rescue và Rescue — gate theo ý đồ (ĐỀ XUẤT)

### 1.1 Vấn đề V5.1 (ĐÃ KIỂM CHỨNG bằng `v5rescue`)

Gate V5.1 chỉ đòi "có khoảnh khắc cứu hàng" và stakes trung bình. Nó **không** hỏi bốn câu mà brief yêu cầu:

1. Cứu có làm thay đổi cơ hội thắng không?
2. Người chơi có thấy lý do để cứu không?
3. Gravity có tạo ra quyết định thật không?
4. Người chơi có phải dựa vào may mắn không?

| Catalog | Level | Ý đồ | Vấn đề đo được |
|---|---|---|---|
| Production V5.0 | L506 | GravityRescue | Không có nước cứu nào dùng gravity |
| Production V5.0 | L508 | GravityRescue | Gravity stakes 10%, choice 3%: gần như nước nào cũng cứu được, cứu hay không cũng vậy |
| Production V5.0 | L517 | CriticalRescue | Critical 100% nhưng choice 0%: mọi nước đều cứu, nên chẳng có quyết định |
| Balanced V5.1 | #6 L606 | GravityRescue | Stakes −7%, choice 2%, chain-luck: cứu bằng gravity không tốt hơn không cứu |
| Balanced V5.1 | #7 L607 | Rescue | `rescue-automatic`: choice 2% |
| Scale V5.1 | #23 L723 | GravityRescue | Fail gate gravity |
| Scale V5.1 | #24 L724 | CriticalRescue | `rescue-automatic` |

Production chỉ được **ghi nhận**, không sửa: catalog đã duyệt giữ nguyên cho đến khi owner quyết định.

### 1.2 Metric mới (LevelEvaluator)

Metric tính trên các state có vùng đỏ, gồm các thước đo sau:

- **RescueChoice:** tỷ lệ khoảnh khắc mà nước cứu tốt nhất thắng hơn nước không cứu tốt nhất ít nhất 10 điểm (wC = Casual win từ state đó). Nếu mọi nước đều cứu thì choice = 0.
- **DecisiveCritical:** tỷ lệ khoảnh khắc mà mọi nước không cứu đều thua.
- **GravityMoments:** tỷ lệ state có vùng đỏ có ít nhất một nước thắng cứu hàng bằng gravity/cascade.
- **GravityStakes:** wC(gravity tốt nhất) − wC(không cứu tốt nhất).
- **GravityCritical:** tỷ lệ khoảnh khắc mà không dùng gravity thì thua.
- **GravityChoice:** tỷ lệ khoảnh khắc gravity tốt hơn ít nhất 10 điểm.
- **GravityReadability:** xác suất policy đơn giản (Casual) chọn nước gravity, tức "người chơi có nhìn ra không".
- **GravityPlanned:** tỷ lệ món cứu bằng gravity trực tiếp so với cascade. Thấp nghĩa là phụ thuộc may mắn của chuỗi rơi.

### 1.3 Gate theo ý đồ (không dùng một ngưỡng cho mọi intent)

| Ý đồ | Gate V5.2 |
|---|---|
| Rescue | Gồm ba gate:<br>• `rescue-automatic` khi choice < 15%<br>• `rescue-no-stakes` khi stakes < 10% **và** decisive < 15%<br>• `rescue-unreadable` khi readability < 50% |
| CriticalRescue | Gồm hai gate:<br>• `rescue-automatic` khi choice < 30%<br>• `rescue-not-decisive` khi stakes < 25% **và** decisive < 30% |
| GravityRescue | Gồm sáu gate:<br>• `gravity-rescue-rare` khi moments < 30%<br>• `gravity-no-stakes` khi stakes < 20% **và** critical < 30%<br>• `gravity-no-choice` khi choice < 30%<br>• `gravity-unreadable` khi readability < 40%<br>• `gravity-chain-luck` khi planned < 40% |

Gate Rescue chỉ bật khi tỷ lệ cơ hội cứu ≥ 30%. Level dạy (L3) không bị ép phải có lựa chọn khó: L3 qua gate với choice 17% và readable 79%. Classifier `v5.2` = classifier V5.1 + các gate trên. V5.0 và V5.1 vẫn chạy được (`classifier=v5.0` / `v5.1`).

## 2. Timer — mọi tổ hợp hết giờ (ĐÃ KIỂM CHỨNG)

`ExperienceGraph` có thêm `TimingPolicy.AnyTiming`. Tại mỗi nước, đồ thị phân nhánh 2^p tổ hợp: p là số timer đã đủ countdown, mỗi timer hết hoặc chưa hết độc lập. Nhờ đó các trường hợp sau đều được kiểm, không chỉ "tất cả hết" hoặc "không cái nào hết":

- timer hết xen kẽ;
- turn + time trong cùng level;
- multi-rival nối chuỗi.

Gate cứng cho level SALE có timer:

- `any-timing-incomplete`: đồ thị không đi hết trong ngân sách;
- `win-without-refill-some-timing`: tồn tại một timing mà người chơi thắng **không cần** SALE;
- `empty-wave-on-win-some-timing`: tồn tại một timing mà một wave nạp 0 món trên đường thắng. Lịch sử empty wave được mang theo trong state.

Test chính thức (không phải script ngoài):

- **C#**, `GeneratorV5Checks` section 11:
  - với 7 level có timer của time pack, tập state AnyTiming ⊇ Expired ∪ NeverExpired;
  - cả 7 level có state chỉ đạt được bằng timing xen kẽ;
  - gate any-timing chặt ít nhất bằng gate slow-timing.
- **JS**, `tests/production-v5.test.mjs`:
  - đi lại cùng đồ thị trên core JS độc lập;
  - mọi level SALE có timer của production và các catalog ứng viên đều không có đường thắng thiếu refill hay có empty wave (20 level);
  - kết quả: 7/7 level pack có mixed-only state.

## 3. Balanced V5.2 (1–20) — chọn nhịp theo retention (ĐỀ XUẤT)

### 3.1 Ba phương án, cùng phương pháp (classifier v5.2)

Cả ba phương án đều giữ L1–3 và các slot đang tốt của V5.1 (`keep=`). Chỉ tìm lại những slot có lý do thiết kế:

- #6 và #7 trượt gate V5.2;
- #8 là Hard đầu tiên với Casual 31%, rủi ro chặn người chơi sớm;
- #13 và #19 dùng để xen kẽ Turn/Time (#13 trộn turn + hybrid).

| Phương án | Thay đổi | Lớp 1–20 | Vi phạm cứng | Casual thấp nhất L1–10 | Spike lớn nhất | Điểm mềm |
|---|---|---|---:|---:|---:|---:|
| A | Giữ L608 Hard (Casual 31%) | `EEEEENEHENENNENHENNS` | 0 | 31% (#8) | +45 (#8) | 0,740 |
| **B (chọn)** | #8 Hard với `casual=0.45` | `EEEEENEHENENNENHENNS` | 0 | **47%** (#8) | +41 (#10) | 0,742 |
| C | #7 Easy Rescue, #8 Normal, Hard dời sang #10 | `EEEEENENEHENNENHENNS` | **1** (#10 spike +56) | 52% | +56 | 0,742 |
| V5.1 balanced | (đo lại bằng v5.2) | `EEEEENEHENENNENHENNS` | 0 progression, **2 level trượt gate V5.2** (#6, #7) | 31% (#8) | +45 | 0,747 |
| Forgiving (production) | — | `EEEEEEEEENEEEEEEHEEN` | 8 | — | — | 0,714 |

**Vì sao chọn B dù điểm mềm thấp hơn V5.1 0,005:**

1. **Retention đến L10.** Hard đầu tiên (#8) từ Casual 31% lên 47%, Skilled 75%. Đây là thử thách thật nhưng không phải bức tường ở level 8.
2. **Cứu hàng có ý nghĩa.** #6 GravityRescue có gravity stakes 98%, critical 98%, choice 98%, readable 49%: gần như mọi khoảnh khắc cứu bằng gravity đều quyết định thắng thua, và Casual chọn được khoảng một nửa. V5.1 #6 có stakes −7%.
3. **Không có level nào trượt gate V5.2.** V5.1 có 2.

C bị loại vì spike +56 ở #10 (vi phạm cứng). Điểm mềm là tổng hợp proxy, không đánh đổi được gate thiết kế.

### 3.2 Danh sách 20 level (Balanced V5.2, `levels/production_v5_2_balanced.json`)

Casual/Skilled = tỷ lệ thắng của bot, không phải người chơi.

| # | ID | Lớp (điểm) | Ý đồ | AI | SALE (wave) | Casual / Skilled | Near-loss | Rủi ro / ghi chú |
|---:|---:|---|---|---|---:|---|---:|---|
| 1 | 1 | Easy (4) | Teaching | — | 0 | 100 / 100 | 0% | Giữ nguyên (đã duyệt) |
| 2 | 2 | Easy (33) | Surprise | Turn | 0 | 89 / 100 | 0% | Giữ nguyên; rival xuất hiện |
| 3 | 3 | Easy (48) | Rescue | Turn | 0 | 95 / 100 | 21% | Giữ nguyên; dạy cứu hàng, classifier confidence Low |
| 4 | 604 | Easy (17) | IntroSale | — | 1 | 92 / 100 | 0% | Giữ từ V5.1; SALE đầu tiên |
| 5 | 605 | Easy (25) | Satisfaction | — | 1 | 96 / 100 | 5% | Giữ từ V5.1; wave graph-empty 18% trên đường thua |
| 6 | 606 | Normal (61) | GravityRescue | Turn | 1 | 59 / 90 | 100% | **Mới**: gravity quyết định; jump +36 (cảnh báo); confidence Low |
| 7 | 607 | Easy (37) | Tension | Turn | 1 | 95 / 100 | 100% | **Mới**: nghỉ sau #6 nhưng vẫn cảm giác sát nút |
| 8 | 608 | Hard (68) | Tension | Turn | 1 | 47 / 75 | 35% | **Mới**: Hard đầu tiên, đã nới để không chặn sớm |
| 9 | 609 | Easy (12) | Relief | — | 2 | 96 / 100 | 0% | Giữ; multi-wave đầu tiên |
| 10 | 610 | Normal (53) | Achievement | Turn | 1 | 78 / 92 | 1% | Giữ; jump +41 (cảnh báo) |
| 11 | 611 | Easy (17) | Novelty | Time (hybrid) | 1 | 97 / 100 | 0% | Giữ; dạy timer trên level dễ |
| 12 | 612 | Normal (52) | Preparation | Turn | 2 | 56 / 96 | 0% | Giữ; skill gap lớn |
| 13 | 613 | Normal (50) | Achievement | Turn + Time | 1 | 67 / 95 | 28% | **Mới**: multi-rival trộn turn và hybrid; confidence Low |
| 14 | 614 | Easy (18) | Relief | — | 1 | 98 / 100 | 0% | Giữ |
| 15 | 615 | Normal (54) | Territory | Turn ×2 (adaptive) | 1 | 78 / 96 | 100% | Giữ; adaptive zone; wave graph-empty 55% trên đường thua |
| 16 | 616 | Hard (70) | CriticalRescue | Turn | 2 | 53 / 88 | 65% | Giữ; qua gate V5.2 (decisive 39%) |
| 17 | 617 | Easy (33) | Release | — | 1 | 90 / 100 | 0% | Giữ |
| 18 | 618 | Normal (63) | Competition | Turn + Time | 1 | 60 / 100 | 0% | Giữ; confidence Low |
| 19 | 619 | Normal (64) | Tension | Time (hybrid) | 1 | 74 / 100 | 100% | **Mới**; confidence Low |
| 20 | 620 | SuperHard (86) | Climax | Turn ×2 | 2 | 23 / 80 | 26% | Giữ; wave 2 Casual-empty 7% trên đường thua |

Phân bố: 10 Easy, 7 Normal, 2 Hard, 1 Super Hard trên 20 level (Easy: 1–5, 7, 9, 11, 14, 17; Normal: 6, 10, 12, 13, 15, 18, 19; Hard: 8, 16; Super Hard: 20).

- **AI:** Turn từ L2; Time từ L11. Có hai level trộn turn + time (L13, L18) và một level hybrid đơn (L19). Timer luôn là Hybrid: có sàn số nước, chỉ lấy hàng sau nước kế tiếp. True timing không dùng.
- **FLASH SALE:** không có ở L1–3. Mọi level từ L4 đều có SALE; multi-wave ở L9, L12, L16, L20. Mọi đường thắng đều có refill thật và không có empty wave, kể cả dưới mọi timing (§2).

### 3.3 FLASH SALE — empty wave trên đường thua (V5.1 → V5.2, cùng phương pháp)

| | V5.1 balanced | V5.2 balanced |
|---|---:|---:|
| Số wave | 21 | 21 |
| Empty TB (Casual) | 1,0% | 1,0% |
| Empty TB (toàn graph) | 9,9% | **8,8%** |
| Wave có graph-empty ≥ 40% | 2 | **1** (#15) |
| Đường thắng thiếu refill hoặc có empty wave | 0 | 0 |

Ở #8, graph-empty giảm từ 50% xuống 0%, và Casual-empty từ 5% xuống 0%. #15 (giữ nguyên) vẫn còn 55% trên toàn graph nhưng chỉ 5% với Casual. Đây là level adaptive zone; vùng đỏ dời làm SALE rơi vào ô đã trống. Ghi nhận, cần playtest.

## 4. Scale 21–50 (experimental, `levels/v5_2_scale_21_50_experimental.json`)

Đo lại bằng gate V5.2: chỉ #23 và #24 trượt, nên chỉ tìm lại hai slot này. 28 slot giữ nguyên từ V5.1. Lệnh: plan `plan_v52_scale_21_50.tsv`, seed 91, `keep=levels/v5_1_scale_21_50_experimental.json redo=23,24`.

| # | V5.1 | V5.2 |
|---:|---|---|
| 23 GravityRescue | Trượt gravity gate | Normal (64): Casual 73%, gravity stakes/critical 95%/100%, choice 100%, readable 86%, planned 100% |
| 24 CriticalRescue | `rescue-automatic` | Hard (72): Casual 51%, decisive 100%, choice 100%, readable 76% |

Seed 93 cũng cho kết quả hợp lệ, nhưng #24 của seed đó có decisive 0% nên seed 91 được chọn. Liền mạch Balanced V5.2 + Scale V5.2 (1–50): 0 vi phạm cứng; bốn lớp đều có mặt.

## 5. Chơi thử catalog Balanced trong Unity (ĐỀ XUẤT)

- Menu **Supermarket Rush > Playtest Catalog** có ba mục:
  - `Production (default)`;
  - `Balanced candidate (V5.2)`;
  - `Use scene Inspector value`.

  Lựa chọn lưu trong EditorPrefs: không đổi scene, file level hay save của người chơi. Có dấu tick và bị khoá khi đang Play.
- `MobilePrototype` có thêm `playtestCatalog` (Inspector, mặc định Production). `Resources/CandidateBalancedLevels.json` là mirror của `levels/production_v5_2_balanced.json`, do `tools/sync-unity-fixtures.mjs` sinh ra. CI kiểm tra diff. `ProductionLevels.json` **không bao giờ** bị thay bởi catalog ứng viên.
- **Save slot theo catalog:**
  - production giữ `rush.progress.v1.production` (save cũ vẫn dùng được);
  - catalog ứng viên dùng `.candidate.<catalogVersion>` cho cả progress, streak và attempt.

  Catalog ứng viên không kế thừa tiến độ cũ, và một catalog sinh lại với version khác sẽ có slot mới. Thiếu resource thì quay về production, không trộn hai catalog.
- **Badge contract:** `Level.difficultyClass` (chỉ dùng cho presentation) = `meta.measured` của catalog đang chơi. Analytics vẫn ghi lớp **planned** như schema 3 trong ANALYTICS_TRACKING.md (không đổi nghĩa log tester); lớp đo được nằm trong `meta.measured` cùng catalog.
- Play Mode smoke mới (`Supermarket Rush > Run Play Mode Smoke (Balanced candidate)`, batchmode `PlayModeSmokeCandidate.Run`) chạy đường input thật. Các bước kiểm tra:
  1. New Game: slot mới, save cũ và production không bị đụng.
  2. Thắng L1 và lưu tiến độ.
  3. L2 đi một nước, rồi Continue từ attempt đã lưu và thắng.
  4. Thua L3 và tiến độ không đổi.
  5. Thắng level SALE đầu tiên với hàng restock rơi thật.

  Sau khi chạy, PlayerPrefs và EditorPrefs được khôi phục.

## 6. Tương thích với nhánh Codex / Antigravity

| Nhánh | Trạng thái so với `origin/main` | Ảnh hưởng tới V5.2 |
|---|---|---|
| `codex/main-screen-master`, `codex/board-visual-rework`, `codex/sold-out-batch-polish` | Đã ở trong main hoặc đứng sau main | Không có |
| `codex/gameplay-ui-redesign` (01927b3) | Đi trước 16, sau 9 | Có `LevelDifficultyResolver` (badge); không đụng file generator |
| `codex/typography-ui-polish` | Đi trước 3, sau 9 | Không đụng file V5.2 |
| `integration/v5.1-difficulty-badge` (03e206c) | Nhánh tích hợp của Generator, không phải nhánh Codex | Cần thêm bước ưu tiên `level.difficultyClass` |

**Contract độ khó (một nguồn duy nhất):** generator ghi `meta.measured`; mirror ghi `difficultyClass` lên từng level; UI đọc lớp đó trước. Heuristic của resolver chỉ dùng cho level không có lớp chính thức (pack thử nghiệm).

Khi merge main (17/12/2026) đã có commit `4b86303` của Codex (Checkout Difficulty Add-on V1, ĐÃ DUYỆT). Commit này thêm **cùng trường** `Level.difficultyClass` với `GetDifficulty()` (Normal/Hard/SuperHard; Easy hiển thị Normal). Level Tool cũng có thể ghi đè nhãn đó. Hai bên hội tụ về một contract. Conflict ở `RuleEngine.cs` được giải bằng cách giữ nguyên bản của Codex và bỏ khai báo trùng của V5.2. Sync script giữ quy tắc của Codex (`difficultyClass` do tác giả ghi, nếu không có thì lấy `meta.measured`). Catalog do generator sinh không có lớp tác giả, nên check V5.1/V5.2 khẳng định `difficultyClass` = lớp đo được. Giỏ Checkout của catalog Balanced vì vậy hiện đúng Hard ở #8 và #16, Super Hard ở #20.

Resolver hiện tra theo **id**. Với catalog ứng viên, L1–3 có cùng id với production, nên nếu tra theo id thì L3 có thể hiện lớp của production thay vì lớp của Balanced. Vì vậy resolver phải ưu tiên `level.difficultyClass` của chính level đang chơi.

Theo brief, nhánh Generator **không** merge nhánh UI. Bước ưu tiên `level.difficultyClass` được làm trên `integration/v5.1-difficulty-badge` sau khi V5.2 vào main. Không push lên nhánh của Codex.

## 7. Test đã chạy (17/12/2026, worktree feature/generator-v5.2; chạy lại toàn bộ sau khi merge main 4b86303)

| Check | Kết quả |
|---|---|
| Mono UnitChecks đầy đủ (prototype, timed, FLASH SALE, Generator V5 §1–11, layout) | PASS 16.014 assertions trước merge; **16.023 sau khi merge main** (thêm check Level Type của Codex). Timed 478, FLASH SALE 10.567, Generator V5 496 (gồm check save slot) |
| Fixture V5.1 (classifier v5.1): balanced / scale / progression 1–50 | PASS 140 / 213 / hard rules |
| Fixture V5.2 (classifier v5.2): balanced / scale / progression 1–50 | PASS 140 / 213 / hard rules |
| JS: production-v5, expanded-reference, bot-reference, mobile-layout, timed-rival, flash-sale | Đều thoát 0 (production-v5 2.434 assertions, timer regression 7/7 pack level có mixed-only state, 20 level SALE có timer; flash-sale 9.564; timed-rival 236; bot 75; layout 200) |
| Fixture sync (`node tools/sync-unity-fixtures.mjs`) | Không có diff ngoài file mới của V5.2 |
| Unity 6000.0.80f1 batchmode Expanded Checks (compile + checks, worktree riêng) | Exit 0, đủ các dòng PASS ở trên |
| Unity batchmode Play Mode smoke (production) | PASS: v5.0-forgiving, migration 3, L504 thắng, 5 món restock |
| Unity batchmode Play Mode smoke (Balanced candidate) | PASS: slot `.candidate.v5.2-balanced` mới, L1 thắng, L2 Continue rồi thắng, L3 thua (progress giữ 2), L604 thắng với 4 món restock; save cũ và production không đổi |
| .NET 8 CI | Chỉ GitHub CI chạy được (máy local không có dotnet); xem PR |

**Chưa có human playtest.** Các smoke là tự động. Cần người chơi thật cho L1–20 Balanced V5.2: cảm giác Hard đầu (#8), độ đọc được của GravityRescue #6 (Casual chỉ chọn đúng ~50%), timer đầu tiên (#11), và empty wave #15.
