# Level Design Mindset V5 — Intelligent Refill, Quality, Difficulty & Progression

Trạng thái: **ĐỀ XUẤT** (16/12/2026, nhánh `feature/generator-v5`). Code, catalog và check đã có. Mọi trọng số, ngưỡng và mô hình người chơi là **giả thuyết**, chưa hiệu chỉnh bằng người thật. Kết quả bot không phải tỷ lệ thắng của người chơi.

Mục tiêu: **game hay hơn, không phải nhiều mechanic hơn**. V5 không thêm luật chơi. Rule engine, Turn-Based mặc định, luật Rival lấy hết hàng trong vùng đỏ, thứ tự Rival trước SALE, Art Direction và UI giữ nguyên.

## 1. Ba trục độc lập

| Trục | Câu hỏi | Dùng để |
|---|---|---|
| **Difficulty** (0–100, 4 lớp) | Người chơi thường thắng khó đến đâu? | Đặt level vào đúng chỗ trong progression. |
| **Quality** (0–100) | Level có đáng chơi không: lựa chọn, cảm giác đã, rival có nghĩa, SALE có vai trò? | Loại level nhạt và chọn bản tốt nhất. |
| **Tension** (0–100) | Người chơi có cảm thấy nguy hiểm hay không? | Nhịp căng/nghỉ của chuỗi level. |

Một level có thể dễ mà vẫn hay (Satisfaction), hoặc khó mà ít căng (Preparation). Ba trục không được gộp thành một số. **Fairness** và **clarity** là gate cứng, điểm Quality cao không bù được.

## 2. Difficulty Classifier

`D = 100 × Σ wᵢ·partᵢ`. Trọng số là giả thuyết, đặt trong `V5Config.DifficultyWeights`:

| Thành phần | w | Định nghĩa (đo trên state graph chính xác) |
|---|---:|---|
| Practical | .25 | `1 − (.3·Beginner + .5·Casual + .2·Skilled)` tỷ lệ thắng |
| Forgiveness | .20 | `1 − forgiveness`; forgiveness = tỷ lệ nước giữ được thắng, trung bình theo occupancy Casual trên các trạng thái còn thắng |
| Criticality | .15 | Tỷ lệ (Casual) trạng thái còn thắng, có ≥ 2 nước, mà ít nhất một nước dẫn tới thua |
| Depth | .15 | `.4·(min moves − 2)/8 + .6·(1 − Greedy win)` |
| Rival | .10 | `.5·(2·món cần bị lấy / tổng goal) + .5·threat exposure` |
| Stock | .10 | `1 − stock margin / .6` (kho hữu hạn, có cả hàng SALE tương lai) |
| Mechanic | .05 | Độ phức tạp cơ chế (SaleAnalysis.Complexity / 5) |

Ngưỡng lớp: **Easy 0–29, Normal 30–54, Hard 55–79, Super Hard 80–100**.

**Target, Measured và Confidence** tách riêng:
- Target là lớp designer muốn.
- Measured là lớp đo được.
- Confidence là High, Medium hoặc Low: High khi điểm cách ngưỡng lớp gần nhất ít nhất 6 điểm, Medium khi cách ít nhất 3 điểm, còn lại là Low.

Measured khác Target thì level **trượt**. Không đổi nhãn cho khớp, không hạ gate.

Mô hình người chơi là các hỗn hợp bot chính xác trên từng nước, lấy từ BotSimulation:

| Mô hình | Random | Greedy | Objective | Rescue | Lookahead |
|---|---:|---:|---:|---:|---:|
| Beginner | .3 | .5 | .2 | – | – |
| Casual | .1 | .3 | .35 | .25 | – |
| Skilled | – | – | .2 | .4 | .4 |

Sàn thắng cho từng lớp (Easy, Normal, Hard, Super Hard):

| | Easy | Normal | Hard | Super Hard |
|---|---:|---:|---:|---:|
| Casual | 80% | 55% | 30% | 15% |
| Skilled | 95% | 85% | 70% | 55% |
| Trần hidden trap | 1% | 3% | 5% | 8% |

Super Hard vẫn phải thắng được bằng kỹ năng. Level không qua sàn Skilled là level bất công, không phải level khó.

## 3. Experience analysis

`ExperienceGraph` dựng toàn bộ state graph (turn nằm trong key nên graph là DAG). Mỗi cạnh mang dữ kiện lấy từ frame của rule engine: món thu được, món bị lấy, rescue, cascade, wave SALE đã nhập bao nhiêu món. Các chỉ số dưới đây là xác suất chính xác dưới mô hình Casual:

| Chỉ số | Định nghĩa |
|---|---|
| **Near-Loss** | Trạng thái còn thắng được nhưng ít nhất một nửa nước dẫn tới thua, và kho đang thiếu hoặc biên kho ≤ 0. Recoverability là tỷ lệ near-loss vẫn kết thúc bằng thắng. |
| **Rescue** | Có vùng đỏ chứa món cần, và tồn tại nước kéo món đó ra trước khi Rival lấy. Tách thành direct, gravity và cascade. Readability = xác suất người chơi "nhìn bề mặt" (Greedy/Objective 50:50) chọn được nước cứu. |
| **Comeback** | Bị Rival lấy món cần mà vẫn thắng. Exposure và tỷ lệ thắng sau đó. |
| **Clutch** | Trạng thái còn thắng có ≥ 4 nước nhưng chỉ ≤ 2 nước giữ thắng, ngay trước lượt Rival lấy món cần hoặc khi còn đúng wave cuối mà biên kho ≤ 0; tính phần Casual gặp và vẫn thắng. |
| **Hidden Trap** | Nước làm mất thắng mà người chơi không thấy nguy hiểm: không có món cần trong vùng đỏ, và thua chỉ lộ ra sau ít nhất 3 nước. |

## 4. FLASH SALE thông minh (predictive refill)

### Vấn đề cũ

Baseline audit trên main 0d4b208 cho thấy catalog cũ ghi số món theo cấu hình wave (NextSaleWave). Số món thực sự rơi xuống board thì thấp hơn:

- Pack FLASH SALE: thực nhập **47 trên 57 món cấu hình (82%)** trên expected solution.
- L307 wave 1 nhập 0 món nhưng đường giải vẫn thắng.
- 13 trong 17 level hiển thị 4–20 không có SALE.

### Luật V5 (ĐỀ XUẤT)

1. Level 1–3 giữ nguyên, không có SALE. Từ Level 4, mọi level có FLASH SALE.
2. **Mọi trạng thái thắng**, không chỉ expected solution, phải đi qua ít nhất một wave thực nhập ít nhất 1 món.
3. **Không trạng thái thắng nào** đi qua một wave đã kích hoạt mà nhập 0 món.
4. Hai luật trên được kiểm exhaustive bằng cờ lịch sử trên DAG: bit "đã nhập" và bit "wave rỗng" lan theo mọi đường. Số món nhập lấy từ `Frame.Cells` của frame Sale, không lấy từ cấu hình. Level có timer kiểm thêm graph timer không bao giờ hết giờ (người chơi chậm).
5. Kho vẫn hữu hạn và deterministic. Không khóa thắng giả tạo: goal = hàng trên kệ + max(1, round(lượng nhập dự kiến × tỷ lệ)), nên thắng cần restock thật chứ không cần chặn đường.

### Thiết kế ngược (RefillDesigner)

1. **Dự báo**: dựng level song sinh. Các wave chưa thiết kế được dời thành một wave giả ở turn 64, để không đường nào kết thúc sớm vì thiếu hàng. Graph được dựng tới turn T, và phân phối board tại T được lấy theo trọng số occupancy Casual. Từ đó suy ra số ô trống từng cột (phân phối, trung bình, sàn).
2. **Số lượng**: chọn q lớn nhất sao cho kỳ vọng `Σ P(space=s)·min(s,q) / q` ≥ efficiency target. Target của Easy, Normal, Hard, Super Hard lần lượt là 95%, 88%, 80%, 75%. Preparation dùng 65%.
3. **Món hàng**: mô phỏng việc món rơi trên các board dự báo. Chấm theo cascade ngay (mục tiêu theo intent) và món liên quan goal (Easy 50%, Normal 65%, Hard 80%, Super Hard 90%).
4. **Nhiều wave**: wave sau chỉ thiết kế sau khi wave trước đã nằm trong level. Wave 1 cần reach ≥ 85%, wave sau cần ≥ 75%.
5. **Gate từng wave**:
   - Wave Casual thường tới phải nhập ít nhất 2 món và có vai trò: goal ≥ 1 hoặc cascade ≥ 30%.
   - Wave không ai tới là `unused-wave`.
   - Wave không có vai trò là `wave-without-purpose`.
   - Pre-sale deadlock tối đa 2%. SALE reach ít nhất 90%.
   - `refill-waste` (gate cứng): wave Casual tới ≥ 50% phải có efficiency ≥ 60% (Preparation ≥ 50%), để HUD không báo số món mà phần lớn bị bỏ phí.
   - Gate được thêm sau khi báo cáo đầu tiên lộ một wave efficiency 43% (6 món cấu hình, thực nhập 2,6). Slot đó được tìm lại bằng `keep=`/`redo=`.

## 5. Quality

Mười thành phần, mỗi thành phần 0–1: choice, satisfaction, rival, tension, fairness, sale, pacing, clarity, comeback, novelty.

- Trọng số gốc lần lượt là .15, .15, .10, .15, .15, .10, .05, .05, .05, .05.
- Mỗi intent nhân trọng số gốc với một profile rồi chuẩn hóa lại (`V5Config.QualityProfile`). Ví dụ: Satisfaction ưu tiên satisfaction và sale, Tension ưu tiên tension và rival, Relief giảm trọng số tension.
- Pacing đo vị trí wave 1 trên tổng số nước kỳ vọng, đỉnh ở 40%.
- Novelty do Progression gán, vì cần biết level đứng cạnh.

## 6. Design Intent

Có 19 intent. Mỗi intent có một gate riêng và một cung cảm xúc tiếng Việt, ghi trong `v5.arc` của catalog.

| Intent | Gate riêng |
|---|---|
| Teaching | — |
| Surprise | Phải có Rival |
| Rescue, CriticalRescue | Rescue ≥ 30% |
| IntroSale | Đúng 1 wave, efficiency ≥ 80% |
| Satisfaction, Relief, Release, Reward | Có cascade, refill ≥ 75% |
| GravityRescue | Rescue bằng gravity hoặc cascade ≥ 20% |
| Tension | Near-loss ≥ 10%, recoverability ≥ 50% |
| Clutch | Clutch ≥ 5% |
| Comeback | Behind ≥ 10%, thắng sau đó ≥ 30% |
| Preparation | Post-sale stakes 3–70% |
| Competition | Restock rơi vào vùng đỏ ≥ 30% |
| Territory | Adaptive hoặc shrink zone |
| Achievement, Climax | Quyết định then chốt ≥ 20% |
| Novelty | — |

## 7. Progression Director V5

Gate cứng:
- Measured khác planned.
- SALE trước Level 4, hoặc Level 4+ thiếu restock.
- Learning load lớn hơn 1, tức nhiều hơn một mechanic mới mỗi level.
- Dạy mechanic mới ở level Hard trở lên.
- Có Super Hard trong 10 level đầu.
- Hard ngay sau Hard trong 10 level đầu.
- Super Hard liền nhau.
- Bước nhảy độ khó lớn hơn 50.
- Easy liên tiếp quá 3 level.
- Near-loss cao liên tiếp quá 2 level.

Điểm mềm gồm:
- Quality trung bình.
- Tension & Release: sau level căng có level nghỉ.
- SALE diversity trong cửa sổ 5 level.
- Similarity giữa các level kề nhau.
- Spikes trên 35.
- Tỷ lệ near-loss và satisfaction.

Có ba phương án được dựng và so sánh: **A Forgiving**, **B Balanced** và **C Challenge**. Kết quả nằm trong [GENERATOR_V5_REPORT.md](GENERATOR_V5_REPORT.md).

## 8. Quy trình generate (tái lập)

```
mono tools/timed-rival/bin/timed-rival.exe v5build tools/timed-rival/sources/v5/plan_<p>.tsv 7 1500 2 <out.json> levels/prototype_levels.json+levels/time_rival_levels.json+levels/flash_sale_levels.json v5.0-<p> 500
mono tools/timed-rival/bin/timed-rival.exe v5report docs/GENERATOR_V5_REPORT.md forgiving=<a.json> balanced=<b.json> challenge=<c.json>
```

- Plan TSV có các cột: display, class, intent (có fallback, ngăn bằng `|`), flags (norival, timed, adaptive, multi, wN-M, q=, moves=, rows=, cols=) và `pin=<id>` cho Level 1–3.
- Mỗi seed level chỉ dùng một lần. Board và bản gương của board không trùng nhau.
- `exclude=<catalog>` loại seed và board của catalog khác (pack Scale tránh trùng production).
- `keep=<catalog> redo=<d,...>` giữ nguyên các level khác và chỉ tìm lại slot được chỉ định.
- Seed file có thể có `gen:<RescueIntent>:<n>`: board sinh mới từ Level Generator V2, theo lượt, đã verify, id 800+. Pack Scale dùng:
  `...flash_sale_levels.json+gen:Direct:8+gen:Gravity:8+gen:Cascade:8+gen:Critical:8+gen:Relax:8+gen:Swap:6+gen:Sacrifice:4 v5.0-scale-experimental 500 exclude=levels/production_v5_levels.json`
- Level phải được solver verify lại (500.000 trạng thái) rồi đánh giá lại trước khi ghi.
- Hết ngân sách tìm kiếm thì slot báo `NO CANDIDATE`. Không hạ gate.

## 9. Giới hạn đã biết

- Mọi tỷ lệ thắng là proxy từ bot. Cần human playtest để hiệu chỉnh trọng số, ngưỡng và hỗn hợp người chơi. Analytics schema 3 ghi Display Level, Internal ID, Catalog Version, Difficulty Class, Design Intent, cấu hình Rival và SALE cho mục đích này.
- Timer chỉ được kiểm exhaustive ở hai cực: luôn hết giờ (worst case) và không bao giờ hết giờ. Các thời điểm hết giờ ở giữa chưa được kiểm.
- Generator mutate từ seed level có sẵn, nên độ đa dạng phụ thuộc pool seed (prototype, time pack, sale pack).
- Super Hard rất khó tìm trong ngân sách hiện tại. Mỗi lớp còn trống được báo rõ, không lấp bằng level không đạt.
