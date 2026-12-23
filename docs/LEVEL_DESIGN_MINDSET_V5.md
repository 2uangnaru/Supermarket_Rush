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

## 10. Generator V5.1 (ĐỀ XUẤT 16/12/2026)

V5.1 kế thừa toàn bộ kiến trúc V5 (Predictive Refill, Actual Refill, SALE bắt buộc từ Level 4, Quality, Near-Loss, Progression Director, catalog production). Chỉ hiệu chỉnh ở những chỗ benchmark chứng minh V5 đo sai hoặc không đạt được. Số liệu nằm trong [GENERATOR_V5_1_REPORT.md](GENERATOR_V5_1_REPORT.md).

### 10.1 Classifier V5.1

Benchmark gồm 2.832 level giải được: pool cũ, production, draft B/C, board mới, và draft của 9 loại slot. Trong đó 438 level vượt mọi gate công bằng của Super Hard.

- Với công thức V5.0, điểm cao nhất mà một level công bằng đạt được là 74,1. Ngay cả khi cả 7 thành phần cùng đạt p99 thì trần cũng chỉ là 80,0. Ngưỡng Super Hard ≥ 80 vì vậy gần như không thể đạt nếu vẫn giữ công bằng.
- Practical và Depth tương quan 0,82, vì cả hai đều đo "bot tham lam/Casual thua". Như vậy cùng một tín hiệu bị đếm hai lần.
- Band 0/30/55/80 chỉ khớp 46% với anchor hành vi (kappa 0,53). Ví dụ L7 có Casual thắng 93% nhưng bị gắn nhãn Normal.

V5.1 thay đổi:

- **Chuẩn hoá theo trần khả thi.** Mỗi thành phần được chia cho p99 của nhóm công bằng: practical 0,76; forgiveness 0,74; criticality 1; depth 0,80; rival 0,57; stock 1; mechanic 0,90. Trọng số giữ nguyên.
- **Depth mới** = 0,5 × độ dài lời giải ((min − 2)/6) + 0,5 × skill gap ((Skilled − Greedy)/0,8). Tức là đo việc lập kế hoạch có giúp thắng hay không. Tương quan với practical giảm từ 0,82 xuống 0,75.
- **Hai bằng chứng.**
  - Band cấu trúc 0/48/62/76, chọn theo kappa tối đa với anchor.
  - Band hành vi theo tỷ lệ thắng Casual: ≥ 80% Easy, ≥ 55% Normal, ≥ 30% Hard, còn lại Super Hard. Các mốc này chính là sàn công bằng của từng lớp.
  - Lớp đo được là lớp **thấp hơn** của hai band. Vì vậy một level chỉ "khó" khi vừa khó thắng vừa có chiều sâu cấu trúc. Đây không phải đổi nhãn: level Hard cũ có Casual thắng 60% vẫn là Normal.
- **Gate chiều sâu cho Super Hard.** Lời giải tối thiểu ≥ 4 nước; Skilled thắng hơn Casual ≥ 30 điểm; có ≥ 2 cách thắng (cụm trạng thái thắng khác nhau về độ dài, hàng mất và lịch sử restock); critical decision ≥ 50%. Các sàn công bằng giữ nguyên: Casual ≥ 15%, Skilled ≥ 55%, trap ≤ 8%, mở đầu thắng ≥ 15%.
- V5.0 vẫn chạy được (`classifier=v5.0`) để đo lại catalog V5.0 bằng chính phương pháp của nó. Catalog production giữ nhãn V5.0.

### 10.2 Metric trải nghiệm đã kiểm chứng

- **Rescue.** Chỉ tính khi hàng cần thiết rời vùng đỏ nhờ chính frame của người chơi (swap, match, gravity, cascade), ở bất kỳ nước nào trong countdown. AI chưa lấy hàng, hoặc goal hoàn thành ở chỗ khác, không được tính là cứu.
  - Gravity/Cascade rescue lấy từ frame thật, không đoán.
  - Rescue stakes = tỷ lệ thắng Casual sau nước cứu tốt nhất trừ đi sau nước không cứu tốt nhất. Critical share = tỷ lệ tình huống mà mọi nước không cứu đều dẫn tới thua.
- **Adaptive Zone.** Relocation = vùng của event adaptive được công bố khác vùng đã thiết kế. Miss = AI chộp hụt. Chuỗi "chộp hụt → vùng mới" được đo riêng. Intent Territory phải có relocation ≥ 15% (Casual), và ≥ 50% số vùng mới phải có hàng cần thiết.
- **Competitive SALE.** Hàng mới được tính là bị đe dọa chỉ khi, trên board đã ổn định sau wave và cascade, nó vẫn là hàng cần thiết, nằm trong vùng đỏ còn hiệu lực.
- **Comeback qua SALE.** Hàng cần thiết bị lấy, board không còn đủ goal, nhưng vẫn còn wave sắp tới. Đo tỷ lệ thắng sau đó; độ dễ nhận biết đo bằng tỷ lệ phục hồi của Beginner.
- **Strategy clusters.** Số cách thắng khác nhau, không phải số chuỗi nước đi.
- **Empty wave ngoài đường thắng.** Gồm ba số: tỷ lệ Casual gặp wave rỗng; tỷ lệ trong các lần thua có wave rỗng; tỷ lệ wave rỗng bắn ra từ trạng thái vẫn còn thắng được. Không phải gate. Generator phạt nó trong hàm fitness, và evaluator ghi chú khi vượt 5% hoặc 25%.

### 10.3 Mechanic và generation

- Slot flag mới:
  - `cycles=N`: các chu kỳ AI nối tiếp bằng `after`/`rest = 0` trên cùng kệ, cùng countdown và capacity.
  - `multi`: chu kỳ xen kẽ đặt ở kệ đối xứng, và nhắm mặt hàng còn lại nếu level có hai goal.
  - `mixtimed`: event đầu chạy theo lượt, các event nối sau dùng timer Hybrid.
  - `adaptive`: đặt chế độ Replenish cho chu kỳ nối sau (câu chuyện của L316). Với một event duy nhất, từ 20/12/2026 (§12, board đầy từ đầu) vùng đỏ chỉ dời khi event công bố sau khi người chơi đã làm trống một phần vùng đỏ (trigger ≥ 1); gate `adaptive-zone-static` loại mọi bản mà vùng đỏ không dời.
  - `fresh=x`: tỷ lệ khởi đầu bằng board mới có định hướng.
- **Guided generation.** Motif chọn theo intent (Gravity, Critical, Swap, Sacrifice, Cascade). Board 6 hàng cho Hard/Super Hard và slot nhiều wave.
- **Cheap gate trước khi dựng graph.** Loại khi tổng hàng (board + mọi wave) không đủ goal, hoặc khi vùng cố định không có hàng.
- **Cache đánh giá.** Dùng fingerprint chuẩn hoá, bất biến khi đổi màu hoặc soi gương.
- **Multi-wave.**
  - Wave sau có thể đến ngay sau nước kế tiếp, vì board nhỏ thường hết nước trước `prev + 2`.
  - Ngưỡng reach của wave sau là 60%.
  - Goal cần phần lớn hàng của các wave trước cộng một phần của wave cuối, để wave nào cũng có vai trò trên đường thắng.
  - Trước khi sửa, slot Preparation hai wave thất bại ở thiết kế SALE trong 247/250 lần; sau khi sửa đạt 2/2 candidate.
- Mọi thay đổi tìm kiếm chỉ bật với classifier V5.1. Build V5.0 vẫn tái lập được.

## 11. Generator V5.2 (ĐỀ XUẤT 17/12/2026)

Chi tiết và số đo: [GENERATOR_V5_2_REPORT.md](GENERATOR_V5_2_REPORT.md).

### 11.1 Cứu hàng phải là một quyết định

- Một level Rescue chỉ hay khi cứu **làm đổi cơ hội thắng** và người chơi **nhìn ra** nước cứu. Nếu nước nào cũng cứu được (choice ≈ 0) thì chỉ là hoạt cảnh; nếu cứu hay không cũng thắng (stakes ≈ 0) thì không có lý do để cứu.
- GravityRescue còn phải trả lời thêm hai câu:
  - gravity có tốt hơn cách cứu khác không;
  - món được cứu do người chơi tính trước (gravity trực tiếp) hay do may mắn của cascade.
- Ngưỡng **khác nhau theo ý đồ**:
  - level dạy (L3) chỉ cần đọc được và có cơ hội cứu;
  - CriticalRescue cần khoảnh khắc quyết định;
  - GravityRescue cần cả stakes, choice, readability và planned.

  Không áp một threshold cho mọi intent.

### 11.2 Timer: kiểm mọi thứ tự hết giờ

Với nhiều timer, người chơi thật có thể để một timer hết rồi mới chạm timer kia. Hai cực "tất cả hết" và "không cái nào hết" không đủ. Generator V5.2 đi mọi tổ hợp; đường thắng không được bỏ qua SALE hay có empty wave **dưới bất kỳ timing nào**.

### 11.3 Nhịp 1–10 cho retention

- Hard đầu tiên là thử thách, không phải bức tường. Balanced V5.2 giữ Hard ở #8 nhưng nới Casual từ 31% lên ≥ 45% bằng flag slot `casual=`/`casualmax=`. Không dời Hard ra sau vì điều đó tạo spike +56 ở #10.
- Sau mỗi level căng (Normal/Hard có near-loss) là một level nghỉ. Timer chỉ xuất hiện từ #11, trên level dễ trước, rồi mới trộn turn + time (#13, #18).
- Bot thắng ≠ người thắng ≠ retention. Mọi con số là proxy; quyết định cuối cùng sau human playtest.

## 12. INITIAL BOARD MUST BE FULL (ĐÃ DUYỆT 20/12/2026)

Quy tắc bắt buộc cho mọi level, mọi catalog đang dùng và mọi bản generate mới:

1. Khi level bắt đầu, 100% ô trên board có item. Không có ô trống, không có ô SOLD OUT.
2. SOLD OUT chỉ xuất hiện trong lúc chơi: người chơi match hoặc Rival lấy hàng, và ô đó không còn được SALE nạp lại.
3. Board đầu không có match sẵn và có ít nhất một nước hợp lệ; lời giải mẫu thắng được từ chính board đó.
4. Không còn headroom. Generator không khoét ô trống để chừa chỗ cho wave đầu: mutation chỉ được lấp lỗ, không mở lỗ; board mới (fresh) không bị khoét; seed cũ có lỗ được lấp ngay khi lấy ra (`InitialBoard.Fill`, không tạo match). `ZoneDesigner.IntroCandidates` bỏ biến thể "kệ trống từ đầu"; kệ trong vùng đỏ phải trống ra trong lúc chơi rồi mới công bố.
5. Wave đầu nhận hàng vào chỗ trống do người chơi match ra. Mọi gate FLASH SALE giữ nguyên: từ Level 4, mọi trạng thái thắng phải đi qua ít nhất một wave thực nhập ≥ 1 món, không trạng thái thắng nào đi qua wave nhập 0 món, kể cả mọi thứ tự hết giờ của timer.

Hard gate (không có ngoại lệ cho catalog đang dùng):

| Gate | Nơi kiểm |
|---|---|
| `initialEmptyCells == 0`, `initialSoldOutCells == 0`, `initialMatchCount == 0`, có valid move, lời giải mẫu thắng | `InitialBoardChecks` (CI .NET và Unity Expanded Checks), `tests/initial-board.test.mjs` (JS, CI) |
| Bản generate không có lỗ | `GeneratorV5.Valid` (mọi draft trước khi đánh giá), check determinism của generator, check mutation 400 bước |
| Catalog V5.2 (Balanced, Scale) | `RunV51Catalog` với classifier v5.2 |

`LevelEvaluator` vẫn đo được board có lỗ, vì các rule test (FLASH SALE, SOLD OUT) cố ý dùng board tay có ô trống. Gate nằm ở generator và ở catalog, không nằm trong evaluator.

Catalog lưu trữ V5.1 (`production_v5_1_balanced.json`, `v5_1_scale_21_50_experimental.json`) và `v5_scale_21_50_experimental.json` không còn được dùng, giữ nguyên board đã ghi làm lịch sử và không qua gate này. Không dùng lại chúng làm catalog chơi nếu chưa lấp lại bằng `v5fill`.

Sửa catalog cũ: `tools/timed-rival` lệnh `v5fill` (xem README) thử mọi cách lấp lỗ, giải lại và đánh giá lại với đúng intent/target/display đã ghi. Một phương án chỉ được giữ khi qua mọi gate V5, giữ lớp đo được, Casual/Skilled không giảm quá 5 điểm, số đường thắng không giảm quá một nửa, Tension lệch ≤ 15 và Quality không giảm quá 10. Không có phương án lấp trực tiếp thì retune nhỏ nhất trước (một bước trigger/countdown, một mục tiêu ±1, một lần đổi chỗ hoặc đổi màu, rồi hai lần đổi chỗ); vẫn không được thì regenerate riêng level đó. Kết quả từng level: `docs/INITIAL_BOARD_FULL_REPORT.md`.

## 13. Năng lượng FLASH SALE theo Shopping List: đo và cân bằng (ĐỀ XUẤT 22/12/2026)

Luật runtime (ĐÃ DUYỆT 22/12/2026, `RuleEngine.Resolve`, xem [FLASH_SALE.md](FLASH_SALE.md)): một nước của người chơi tích tối đa một điểm, khi một bước match có hàng ngoài danh sách hoặc loại đã đủ. Phần dư của chính lần ghép hoàn thành một loại không tích (owner chọn theo runtime ngày 22/12/2026). Simulator, solver, generator và bot đều gọi `RuleEngine.Play`, nên không có bản sao luật nào khác cần đồng bộ.

`ChargeAnalysis` (`Core/Generation`) đo trên đúng đồ thị trạng thái của evaluator. Một cạnh là "nước tích năng lượng" khi frame của runtime có `SaleChargeCells`. `ChargeChecks` đối chiếu dấu này với bộ đếm `SaleCharge` của state trên mọi nước của mọi level.

Chỉ số chính (Casual trừ khi ghi khác):

- **Tỷ lệ thắng theo chiến lược:**
  - bot thuần Random, ưu tiên Shopping List (Objective), **ưu tiên SALE** (luôn chọn nước tích năng lượng khi còn đợt), ưu tiên cứu hàng, nhìn trước 2 nước;
  - ba mô hình Beginner, Casual, Skilled.
- **Nhịp:** số nước trung bình, thời lượng ước tính. Mỗi nước tính 3,5 giây suy nghĩ, cộng 0,45 giây mỗi bước match, 2,0 giây mỗi đợt SALE, 1,2 giây mỗi lần Rival lấy. Đây là proxy để so sánh giữa các level, không phải thời gian người chơi thật.
- **SALE:**
  - tỷ lệ kích hoạt đợt đầu và đợt cuối, số nước tới đợt đầu;
  - thắng có SALE và không có SALE (phải bằng 0 từ Level 4).
- **Lựa chọn List–SALE:** tỷ lệ trạng thái còn thắng, còn đợt chờ, trong đó cả nước thu hàng danh sách và nước tích năng lượng đều giữ được thắng. **Có hệ quả** khi hai loại tốt nhất lệch ≥ 10 điểm Casual win.
- **Thiếu năng lượng khi cần:** xác suất tới trạng thái mà board không đủ hàng, còn đợt chờ, và không còn đường nào kích hoạt được đợt đó.
- **Nước chỉ để tích:** nước tích năng lượng mà không thu món cần, không cứu hàng. Gồm tỷ lệ trong lối chơi, và số tối thiểu trên mọi đường thắng (cày bắt buộc).
- **Kẹt board:** xác suất thua vì không còn nước, trước hoặc sau SALE.
- **Near-loss, comeback, khoảng cách kỹ năng:** lấy từ V5. RNG = 0, vì nạp hàng theo kịch bản và Rival deterministic.

Gate năng lượng (`V5Config.ChargeGates`, từ Level 4 trên level có SALE; không áp cho fixture lưu trữ chạy luật cũ):

| Gate | Ngưỡng |
|---|---|
| `charge-starved` | thiếu năng lượng khi cần ≤ 3% |
| `forced-charge-moves` | mọi đường thắng cần tối đa 1 nước chỉ để tích |
| `charge-grind` | nước chỉ để tích ≤ 40% số nước Casual |
| `no-list-sale-choice` | từ Level 5, lựa chọn List–SALE ≥ 10% |

**Experience** (0–100) là mục tiêu cân bằng, đặt cạnh Quality. Trọng số các phần:

| Phần | Trọng số | Ý nghĩa |
|---|---:|---|
| choice | 0,20 | có lựa chọn List–SALE thật |
| stakes | 0,10 | lựa chọn đó có hệ quả |
| agency | 0,15 | thua vì Rival, thiếu hàng hoặc kế hoạch, không vì kẹt board |
| drama | 0,15 | near-loss lật lại, comeback sau khi mất hàng (Easy luôn được 1) |
| flow | 0,15 | ít nước chỉ để tích, ít nước vô ích |
| depth | 0,10 | Easy: cả hai kế hoạch đơn giản đều thắng; từ Normal: ít nhất một kế hoạch đơn giản thua |
| pace | 0,15 | số nước Casual nằm trong dải của lớp: Easy 2–4, Normal 2,5–5, Hard 3–6, Super Hard 3,5–7 |

Dài hơn không được cộng điểm.

Cân bằng catalog: lệnh `v5tune` (README công cụ) tìm từ phiên bản hiện tại của từng level. Nó đột biến mọi tham số: board, mục tiêu, lịch và vùng Rival, ngưỡng, số đợt, cột và thành phần SALE, với 3–4 seed mỗi level. Level chỉ được thay khi đang trượt gate hoặc fitness tăng ≥ 3. Bản thay thế không được xấu đi: kẹt board tăng tối đa 5 điểm, Casual win giảm tối đa 10 điểm; Level 1–10 bị phạt cho mọi mức giảm Casual win. Kết quả, bảng trước/sau và nghiên cứu tương quan biến: `docs/FLASH_SALE_CHARGE_BALANCE_REPORT.md`.

## 14. Hành trình: thiết kế cả dải level (ĐỀ XUẤT 23/12/2026)

Từ đây một level không được chọn riêng lẻ. `JourneyPlanner` lập kế hoạch cho cả dải trước, rồi mới tìm level cho từng chỗ.

- **Nhịp:** thư giãn → khám phá → cạnh tranh → suýt thua → lật kèo → thỏa mãn. Cảm xúc quyết định lớp độ khó, kiểu Rival và số đợt SALE. Khi ghép chuỗi, level phải thể hiện cảm xúc đó trong mô phỏng, không chỉ mang nhãn.
- **Đỉnh:** không có hai level Hard trở lên liền nhau. Super Hard có ít nhất hai đợt tranh hàng. Không dạy cơ chế mới trên Hard.
- **Chiều sâu:** mỗi chương đặt khoảng số nước, số nước cần quyết định, số nước sau SALE và trần tỷ lệ kẹt board. Giới hạn này chỉ siết thêm trên gate V5.2. Từ chương 3 trở đi giới hạn không tăng nữa: level sau đa dạng hơn chứ không phình to.
- **Không lặp:** trừ điểm khi giống ba level liền trước. Hai level lớn lên từ cùng một bản nháp không được cùng có mặt trong dải.
- **Sản phẩm:** `JourneyItems` chia món cho cả dải, mỗi level 4–6 loại, mỗi lần tối đa một món mới, không trùng ngày với cơ chế mới.
- **Thêm level 31+:** chạy `v5journey plan|pool|assemble 31 60 ...`, không cần sửa mã.
- **Sản phẩm từ Level 31:** `ItemDirector` tự chọn theo lịch sử, độ khó và cơ chế, dùng `after=<catalog đã duyệt>`. Xem [ITEM_DIRECTOR.md](ITEM_DIRECTOR.md).

Kết quả, số liệu và giới hạn: [FIRST_30_LEVELS_REPORT.md](FIRST_30_LEVELS_REPORT.md).
