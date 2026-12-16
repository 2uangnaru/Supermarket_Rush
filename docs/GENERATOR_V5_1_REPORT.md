# Generator V5.1 — báo cáo (ĐỀ XUẤT 17/12/2026)

Nhánh `feature/generator-v5.1`, tách từ main a559ae7. V5.1 không xây lại hệ thống: giữ toàn bộ kiến trúc V5 và chỉ sửa những chỗ benchmark cho thấy V5 đo sai hoặc không đạt được. Run mặc định vẫn là **production Forgiving (V5.0)**. Catalog V5.1 chỉ là ứng viên, chờ human playtest. Mọi tỷ lệ thắng là proxy từ bot (Beginner/Casual/Skilled), không suy ra retention.

Cách đọc nhãn: ĐÃ KIỂM CHỨNG = đã chạy thật trong phiên này; ĐỀ XUẤT = chưa được chủ dự án duyệt.

## 1. Super Hard — vì sao V5 không tìm được (ĐÃ KIỂM CHỨNG)

Benchmark gồm 2.832 level giải được: pool cũ, production, draft B/C, board mới và draft của 9 loại slot. Trong đó 438 level vượt mọi gate công bằng của Super Hard (Casual ≥ 15%, Skilled ≥ 55%, trap ≤ 8%, mở đầu thắng ≥ 15%). Công cụ: `v5bench`, `v5calib`.

| Phát hiện | Số liệu |
|---|---|
| Điểm V5.0 cao nhất của một level công bằng | 74,1 (p99 = 73,0) |
| Trần lý thuyết khi cả 7 thành phần cùng đạt p99 của nhóm công bằng | 80,0 |
| Tương quan Practical ↔ Depth (đếm hai lần cùng tín hiệu "bot tham lam thua") | 0,82 |
| Gate làm rớt level có D ≥ 60 | skilled-win, casual-win, fairness |
| Band V5.0 so với anchor hành vi | khớp 46%, kappa 0,53; không có Super Hard |

Kết luận: ngưỡng 80 không đạt được nếu vẫn giữ công bằng. Lý do không nằm ở ngân sách tìm kiếm, kích thước board hay seed. Lý do là mỗi thành phần bị chặn trên bởi chính các gate công bằng: level càng khó với Casual thì càng dễ rớt gate fairness. Hạ gate thì vi phạm brief, nên V5.1 sửa thang đo.

### Classifier V5.1

| | V5.0 | V5.1 |
|---|---|---|
| Thành phần | Thô | Chia cho trần khả thi (p99 nhóm công bằng) |
| Depth | Proxy gần trùng Practical | ½ độ dài lời giải + ½ skill gap (Skilled − Greedy) |
| Band | 0/30/55/80 | Cấu trúc 0/48/62/76 (kappa tối đa) **và** hành vi theo Casual win ≥ 80/55/30%; lấy lớp **thấp hơn** |
| Super Hard | Chỉ cần điểm | Thêm gate chiều sâu: min ≥ 4 nước, Skilled − Casual ≥ 30 điểm, ≥ 2 cách thắng, critical ≥ 50% |
| Khớp anchor | 46% (kappa 0,53) | 62% (kappa 0,76) |

V5.1 không đổi nhãn Hard thành Super Hard. Lớp hành vi giới hạn trên lớp cấu trúc, nên level dễ thắng không thể được xếp khó. Ví dụ L507 (Casual thắng 93%) đổi từ Normal sang Easy.

Kết quả tìm Super Hard (slot `Climax multi,w2-3`, 900 lượt đánh giá): 3/3 ứng viên được chấp nhận sau 246 lượt (D 83–87, Casual 16–19%, Skilled 57–64%, min 4–5 nước, 8 cách thắng, trap 0%). Các Super Hard trong catalog:

| Level | D | Casual / Skilled | Cách thắng | Ghi chú |
|---|---:|---|---:|---|
| Balanced #20 (L620) | 85,7 | 23% / 80% | 13 | Climax, 2 chu kỳ rival, 2 wave; empty wave 7% exposure |
| Scale #39 (L739) | 87,5 | 27% / 60% | — | Achievement, multi-rival, 2 wave |
| Scale #50 (L750) | 82,6 | 22% / 68% | — | Achievement, multi-rival, 2 wave |

## 2. Cùng một catalog, đo bằng hai phương pháp (ĐÃ KIỂM CHỨNG)

| Catalog | V5.0 classifier | V5.1 classifier |
|---|---|---|
| Production Forgiving (run mặc định) | `EENEEENNENEENENEHENH`, 0 vi phạm cứng, score 0,814 | `EEEEEEEEENEEEEEEHEEN`, 8 vi phạm (6 Normal đo thành Easy, L520 Hard đo thành Normal, chuỗi Easy dài 7), score 0,714 |
| Balanced V5.1 | `EENEENEHENENNENHNNNH`, 3 vi phạm (lớp lệch plan vì plan dùng band V5.1), score 0,813 | `EEEEENEHENENNENHENNS`, **0 vi phạm**, score 0,747 |

Ý nghĩa: theo V5.1, Forgiving nhẹ hơn nhãn của nó. Nhiều level gắn "Normal" thực tế có Casual thắng ≥ 80%. Hai catalog chỉ được so trên cùng một classifier. Điểm mềm của hai classifier không so trực tiếp được với nhau.

## 3. Progression 20 — Balanced V5.1 so với Forgiving (classifier V5.1)

Thử ba vị trí cho Hard đầu tiên (8/9/10), cùng plan, cùng seed:

| Phương án | Lớp | Vi phạm cứng | Quality TB | Near-loss | Ghi chú |
|---|---|---:|---:|---:|---|
| Hard ở #8 | `EEEEENEHENENNENHENES` | 0 | 59,9 | 20% | Được chọn |
| Hard ở #9 | `EEEEENNEHEENNENHENES` | 1 | 61,0 | 35% | Chuỗi near-loss 4 (fatigue) |
| Hard ở #10 | `EEEEENENEHENNENENE` | 2 | 63,0 | 33% | Thiếu #16 và #20; spike +54 |

Bản cuối (`levels/production_v5_1_balanced.json`) lấy phương án Hard ở #8, và tìm lại #15 (Territory) và #19 (Tension) với gate mới:

| Chỉ số | Balanced V5.1 | Forgiving |
|---|---|---|
| Lớp | `EEEEENEHENENNENHENNS` (E10 N7 H2 S1) | `EEEEEEEEENEEEEEEHEEN` (E17 N2 H1) |
| Vi phạm cứng | 0 | 8 |
| Quality TB | 60,6 | 61,4 |
| Near-loss / comeback / rescue | 25% / 10% / 55% | 25% / 15% / 40% |
| SALE diversity (cửa sổ 5) | 100% | 80% |
| Chuỗi Easy dài nhất / near-loss dài nhất | 3 / 2 | 7 / 2 |
| Bước nhảy lớn nhất | +46 (4 cảnh báo) | +46 (4 cảnh báo) |
| Điểm mềm | 0,747 | 0,714 |

- **Nhịp.**
  - L1–3 giữ nguyên.
  - L4–6 dễ tiếp cận; #6 là Normal đầu tiên (GravityRescue).
  - Hard đầu tiên ở #8 (CriticalRescue: Casual 31%, Skilled 81%), sau đó #9 Easy để nghỉ.
  - #16 Hard, #17 Easy, #20 Super Hard.
  - Sau mỗi Hard có Release; không có hai level near-loss liền nhau quá 2.
- **Pin bị bỏ.** Pin L507 (#7) và L519 (#19) không qua V5.1: "mở đầu thắng" chỉ 43% và 36% (< 50%), tức lời giải nằm trong một cửa hẹp. Hai pin được thay bằng slot sinh mới cùng intent, và chất lượng near-loss/good-win của #7, #8, #19 được giữ:
  - #7 L607 (Rescue): stakes 100%, critical 100%.
  - #19 L619 (Normal Tension): T 58,9, Q 71,8.
- **Mechanic theo Design Intent, không theo quota.**

  | Level | Mechanic | Ghi chú |
  |---|---|---|
  | #9 | multi-wave | Trong level Relief |
  | #11 | timer Hybrid | Level Easy |
  | #13 | 2 chu kỳ AI | |
  | #15 | adaptive zone | Thật sự dời: relocation 50%, vùng mới có hàng cần 92% |
  | #18 | multi-rival + xen kẽ turn/timer | Competition: contested restock 96% |
  | #20 | 2 chu kỳ + 2 wave | |

  Learning load tối đa: 1 mechanic mới mỗi level.

## 4. Adaptive Zone — câu chuyện kế thừa L316

Câu chuyện: người chơi cứu hàng → ô SOLD OUT → AI chộp hụt → chu kỳ sau công bố vùng mới → AI lấy được hàng ở đó.

- Đo được:
  - Relocation = tỷ lệ chơi Casual gặp vùng adaptive khác vùng thiết kế.
  - Relocation threat = tỷ lệ vùng mới có hàng cần thiết.
  - Miss→relocate = tỷ lệ có cả chuỗi chộp hụt rồi dời vùng.
- Gate Territory:
  - Relocation ≥ 15% và threat ≥ 50%.
  - Thêm `adaptive-story-rare`: với chu kỳ adaptive nối sau, chuỗi miss→relocate phải ≥ 10%.
- Bản #15 đầu tiên chỉ có miss→relocate 3% nên bị loại. Bản mới đạt yêu cầu. Pack Scale #29 đạt relocation 91%.
- Production L515 có config adaptive nhưng relocation 0%. Đây là ví dụ "có config adaptive ≠ adaptive thật sự xảy ra". Finding này được ghi nhận, production không bị sửa.

## 5. FLASH SALE — empty wave trên đường thua (Casual)

Định dạng: exposure / tỷ lệ trong các lần thua / tỷ lệ bắn từ trạng thái còn thắng được.

| Vị trí | Production Forgiving | Balanced V5.1 |
|---|---|---|
| #5 | 0% / 3% / 100% | 1% / 17% / 18% |
| #6 | 0% / 10% / 100% | 0% / 0% / 0% |
| #7 | 0% / 6% / 31% | 0% / 0% / 0% |
| #11 | 0% / 0% / 0% | 0% / 0% / 0% |
| #12 | 3% / 58% / 100% | 0% / 0% / 0% |

Generator V5.1 phạt empty wave trong fitness (+100 × tỷ lệ thua, +200 × exposure). Đây không phải gate, vì mục tiêu không phải hiệu suất 100%. #5 của Balanced tăng tỷ lệ trong các lần thua (17%), nhưng exposure chỉ 1% và phần lớn xảy ra khi đã thua chắc. Trên mọi đường **thắng** vẫn không có empty wave (gate cứng giữ nguyên).

## 6. Metric — không còn gộp những thứ khác nhau

| Trước (V5.0) | V5.1 |
|---|---|
| AI chưa lấy = người chơi đã cứu | Rescue chỉ tính hàng cần thiết rời vùng bằng frame của người chơi (swap/match/gravity/cascade), trong countdown |
| Có config adaptive = adaptive | Relocation đo trong lúc chơi |
| Hàng nằm trong vùng = cạnh tranh | Contested restock: trên board đã settle sau wave và cascade, hàng vẫn cần thiết và nằm trong vùng còn hiệu lực |
| Có lời giải sau setback = comeback | Sale comeback: board không đủ goal nhưng còn wave, và thắng sau đó; độ dễ nhận biết đo bằng Beginner |
| Nhiều nước thắng = nhiều chiến lược | Strategy clusters: trạng thái thắng khác nhau về độ dài, hàng mất, lịch sử restock |
| Rescue critical theo tần suất | Stakes = winrate sau nước cứu tốt nhất − sau nước không cứu tốt nhất; critical = mọi nước không cứu đều thua |

Production dưới metric V5.1 (hard gate vẫn pass; finding intent được ghi nhận, production không bị sửa):

- L506 no-gravity-rescue: thực tế 0% hàng được gravity cứu.
- L515 adaptive-zone-static.
- L519 restock-not-contested (7%).

Giới hạn còn lại: Balanced #6 L606 (GravityRescue) qua gate nhưng rescue stakes −7%, critical 3%. Cứu hàng trong level này có xảy ra (100% bằng cascade) nhưng không đổi kết quả. Cần playtest; có thể cần gate stakes riêng cho GravityRescue.

## 7. Scale 21–50 (experimental, `levels/v5_1_scale_21_50_experimental.json`)

- **Slot thiếu.**
  - Trước: thiếu 26, 46, 49, 50.
  - Nguyên nhân chính là multi-wave: `sale-design-failed` 247/250 lần. Wave 2 phải ở `prev+2..prev+3` với reach ≥ 75%, nhưng board nhỏ hết nước trước đó. Wave cuối cũng không có vai trò.
  - Sửa:
    - wave sau có thể đến ngay sau nước kế tiếp, reach ≥ 60%;
    - goal cần ≥ 80% hàng các wave trước cộng một phần wave cuối;
    - board 6 hàng cho slot nhiều wave;
    - Preparation mở cửa sổ sớm hơn;
    - `LastFailure` báo lý do cụ thể.
  - Kết quả: Preparation w2 đạt 2/2.
- **Bản cuối:** 30/30 slot (E9 N14 H5 S2). Super Hard ở #39 và #50. Adaptive thật ở #29 (91%) và #42.
- **Spike.** Bản đầu có spike +54/+84/+59 do Easy đứng sát level khó. Đã đổi plan (#37 Easy, #38 Normal dẫn vào #39) và tìm lại 6 slot với 4 seed; chọn seed không còn spike.
- **Đánh giá liền mạch.** Đánh giá riêng thì pack Scale báo "learning overload #29", vì nó không biết 1–20 đã dạy multi-rival (#13) và adaptive (#15). Khi đánh giá 1–50 liền mạch: **0 vi phạm cứng**, learning load tối đa 1. Check tự động mới: `Generator V5.1 progression 1-50`.
- **Hạ tầng tìm kiếm.**
  - Cheap gate (tổng hàng, vùng rỗng) chạy trước khi dựng graph.
  - Cache theo fingerprint chuẩn hoá; ví dụ slot #26 có 115/433 lượt trúng cache.
  - Board mới có định hướng theo intent (`fresh=`).
  - Mọi thay đổi tìm kiếm chỉ bật với classifier V5.1, nên build V5.0 vẫn tái lập được.

## 8. Badge độ khó (tích hợp với Codex)

- Mirror `ProductionLevels.json` có thêm `difficultyClass` = `meta.measured` cho mỗi level (11 Easy, 7 Normal, 2 Hard; production V5.0). Test JS kiểm tra mirror khớp meta.
- Nhánh riêng `integration/v5.1-difficulty-badge`, tách từ HEAD mới nhất của `codex/gameplay-ui-redesign` (f03f147). Chỉ có 1 commit sửa `LevelDifficultyResolver`: parse `ProductionLevels` **sau cùng**, để lớp chính thức thắng mọi metadata cũ. Heuristic chỉ dùng cho level không có lớp chính thức.
- Không sửa art, animation, layout. Không push lên nhánh của Codex. Nhánh Codex chưa có V5 (thiếu `ProductionLevels.json`). Resolver bỏ qua resource không tồn tại, nên commit này an toàn cả trước khi Codex merge main.

## 9. Test đã chạy (17/12/2026, worktree feature/generator-v5.1)

| Check | Kết quả |
|---|---|
| Mono UnitChecks đầy đủ (prototype, timed, FLASH SALE, Generator V5, layout) | PASS 16.541 assertions |
| Generator V5 (sections 1–9 dưới v5.0 + section 10 V5.1) | PASS 477 |
| Fixture V5.1: balanced / scale / progression 1–50 | PASS 120 / 183 / hard rules |
| JS: core, bot-reference, expanded-reference, flash-sale, timed-rival, production-v5 | Đều thoát 0 (production-v5: 1.563 assertions, flash-sale 9.564, timed-rival 236) |
| Unity 6000.0.80f1 batchmode Expanded Checks (worktree riêng) | Exit 0, gồm cả V5.1 fixtures |
| Unity batchmode Play Mode smoke | PASS: catalog v5.0-forgiving, L504 thắng, 5 món restock, lưu tiến độ |
| .NET 8 CI | Chỉ GitHub CI chạy được (máy local không có dotnet) |

Check mới: bốn lớp có mặt; adaptive dời vùng thật; multi-rival; multi-wave; empty wave trên đường thắng và đường thua; refill thật; badge metadata; sinh L21–50; cả hai timing policy của timer.

## 10. Trạng thái và CHƯA CHỐT

- ĐỀ XUẤT: classifier V5.1, Balanced V5.1 (1–20) và Scale V5.1 (21–50) làm ứng viên. Production Forgiving **vẫn là run mặc định** cho đến khi human playtest xác nhận.
- CHƯA CHỐT:
  - trọng số và ngưỡng (mọi winrate là proxy từ bot);
  - mức độ Easy hợp lý cho L1–6;
  - gate stakes cho GravityRescue;
  - empty wave trên đường thua ở #5;
  - Super Hard có "đáng nhớ" hay chỉ khó (cần playtest).
- Tái lập:

  ```
  v5build tools/timed-rival/sources/v5/plan_v51_hard8.tsv 51 900 3 <out> <pool> v5.1-balanced 600 classifier=v5.1
  ```

  dùng `keep=`/`redo=15,19`. Pack Scale: plan `plan_v51_scale_21_50.tsv`, seed 81, `redo=21,22,37,38,40,41` trên bản seed 52/54/67.
