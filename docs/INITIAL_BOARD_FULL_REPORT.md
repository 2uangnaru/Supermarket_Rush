# INITIAL BOARD MUST BE FULL — báo cáo sửa catalog (20/12/2026)

Trạng thái: quy tắc **ĐÃ DUYỆT** (owner, 20/12/2026). Các board mới **ĐÃ KIỂM CHỨNG** bằng solver, evaluator V5, test JS, Expanded Checks Unity và hai Play Mode smoke. **CHƯA KIỂM CHỨNG** bằng human playtest. Quy tắc và gate: `docs/LEVEL_DESIGN_MINDSET_V5.md` §12.

## 1. Phạm vi

Audit mọi level trong các catalog đang dùng: ô trống, ô SOLD OUT, match sẵn và nước hợp lệ ở board đầu.

| Catalog | Level có ô trống trước khi sửa | Sau khi sửa |
|---|---|---|
| Prototype (1–15) | 0 | 0 |
| Time Rival pack | 0 | 0 |
| FLASH SALE pack (301–317) | 1 (L311) | 0 |
| Production V5.0 | 6 (#5, 7, 15, 17, 18, 19) | 0 |
| Balanced V5.2 | 10 (#5, 6, 7, 8, 9, 12, 15, 16, 19, 20) | 0 |
| Scale V5.2 | 13 (#21, 22, 28, 29, 30, 31, 33, 34, 36, 38, 40, 46, 47) | 0 |

Danh sách khớp đúng với danh sách owner gửi. Không level nào có match sẵn hoặc thiếu nước hợp lệ.

Catalog lưu trữ V5.1 (Balanced, Scale) và `v5_scale_21_50_experimental.json` cũng có ô trống, nhưng không còn được dùng. Chúng được giữ nguyên làm lịch sử, như §12 đã ghi.

## 2. Cách sửa

- **Lấp trực tiếp** (`v5fill`): thử mọi cách lấp ô trống không tạo match, giải lại, đánh giá lại với intent/target/display đã ghi.
- Một phương án chỉ được giữ khi:
  - qua mọi gate V5 (fairness, FLASH SALE, mọi thứ tự hết giờ);
  - giữ lớp đo được;
  - Casual/Skilled không giảm quá 5 điểm, số đường thắng không giảm quá một nửa;
  - Tension lệch ≤ 15, Quality giảm ≤ 10;
  - board (và bản gương) không trùng level khác trong catalog.
- **Retune nhỏ nhất** khi không có phương án lấp trực tiếp: một bước trigger/countdown, một mục tiêu ±1, một lần đổi chỗ hoặc đổi màu, rồi hai lần đổi chỗ. Mỗi ô bị đổi thêm đều bị phạt điểm.
- **Regenerate riêng slot** (`v5build keep=… redo=<slot>`) khi retune vẫn không đạt, với đúng plan và classifier của catalog đó.
- **L505**: dùng đúng board owner chỉ định, `ETEEMC` (R1C1 = Egg, R1C2 = Tomato).

## 3. Kết quả từng level (lấp hoặc retune)

Cột "Lời giải" cho biết lời giải mẫu cũ còn thắng với cùng số nước (giữ) hay phải dùng lời giải solver mới.

| # | Level | Lớp, intent | Thay đổi | Lời giải | Difficulty | Quality | Tension | Casual | Skilled | Min | Đường thắng (log10) | Wave nhập |
|---:|---|---|---|---|---|---|---|---|---|---|---|---|
| #5 | L505 | Easy Satisfaction | R1C1 E, R1C2 T | giữ | 3.0 → 2.9 | 67.2 → 67.2 | 0.0 → 0.0 | 99% → 99% | 100% → 100% | 2 → 2 | 3.81 → 4.17 | 6.0 of 6 |
| #7 | L507 | Normal Tension | R1C4 C, R1C5 M | giữ | 39.0 → 32.4 | 74.8 → 78.1 | 63.2 → 63.4 | 93% → 93% | 100% → 100% | 2 → 2 | 0.48 → 0.70 | 5.9 of 6 |
| #17 | L517 | Hard CriticalRescue | R1C4 T, goal E 8->9 (retune: 1 change(s) besides the holes) | giữ | 58.0 → 65.5 | 64.5 → 63.3 | 62.6 → 62.6 | 47% → 44% | 100% → 100% | 5 → 5 | 0.70 → 1.04 | 3.9 of 4 |
| #18 | L518 | Easy Relief | R1C1 C | giữ | 13.0 → 13.0 | 66.6 → 66.6 | 8.2 → 8.2 | 83% → 83% | 100% → 100% | 2 → 2 | 2.20 → 2.20 | 4.3 of 5 |
| #19 | L519 | Normal Competition | R1C5 E, R4C1 E->M, R4C3 E->T, R4C5 T->E, R5C3 M->E (retune: 2 change(s) besides the holes) | mới | 43.6 → 45.1 | 74.5 → 70.0 | 62.6 → 62.6 | 86% → 88% | 100% → 100% | 3 → 2 | 1.04 → 1.20 | 2.9 of 3 |
| #5 | L605 | Easy Satisfaction | R1C3 M | giữ | 25.4 → 32.8 | 74.5 → 70.2 | 3.9 → 3.9 | 96% → 96% | 100% → 100% | 2 → 2 | 1.40 → 1.28 | 2.9 of 3 |
| #6 | L606 | Normal GravityRescue | R1C1 T, R1C4 M | giữ | 61.3 → 62.5 | 68.3 → 67.3 | 77.5 → 77.5 | 59% → 58% | 90% → 90% | 3 → 3 | 0.95 → 1.00 | 2.6 of 3 |
| #7 | L607 | Easy Tension | R1C1 M | giữ | 36.5 → 36.5 | 79.8 → 79.8 | 63.6 → 63.6 | 95% → 95% | 100% → 100% | 2 → 2 | 1.32 → 1.32 | 4.9 of 5 |
| #8 | L608 | Hard Tension | R1C1 C, goal C 10->11 (retune: 1 change(s) besides the holes) | giữ | 67.8 → 67.7 | 52.2 → 51.0 | 28.8 → 28.1 | 47% → 51% | 75% → 70% | 2 → 2 | 1.32 → 1.28 | 5.0 of 6 |
| #9 | L609 | Easy Relief | R1C4 T, R5C1 C->E, R6C1 E->C (retune: 1 change(s) besides the holes) | giữ | 12.1 → 12.8 | 72.1 → 71.0 | 0.0 → 0.0 | 96% → 97% | 100% → 100% | 3 → 3 | 3.08 → 3.04 | 4.8 of 5/10.7 of 11 |
| #12 | L612 | Normal Preparation | R1C3 T, R4C1 M->T, R6C2 T->M (retune: 1 change(s) besides the holes) | mới | 51.7 → 50.7 | 54.5 → 52.0 | 0.2 → 0.1 | 56% → 61% | 96% → 100% | 4 → 4 | 2.53 → 2.71 | 3.2 of 6/5.6 of 6 |
| #15 | L615 | Normal Territory | R1C5 M, R4C1 E->T, R5C1 T->E, R5C3 M->C (retune: 2 change(s) besides the holes) | mới | 53.6 → 51.0 | 74.1 → 75.4 | 62.6 → 50.9 | 78% → 76% | 96% → 98% | 3 → 3 | 1.64 → 1.91 | 2.9 of 3 |
| #16 | L616 | Hard CriticalRescue | R1C5 M, R3C5 E->M, R5C1 M->E (retune: 1 change(s) besides the holes) | mới | 70.1 → 77.5 | 72.7 → 66.9 | 77.2 → 64.0 | 53% → 48% | 88% → 100% | 2 → 3 | 1.11 → 1.81 | 3.1 of 4/2.2 of 2 |
| #19 | L619 | Normal Tension | R1C1 T, R1C4 M, R4C3 M->C, R5C1 C->M (retune: 1 change(s) besides the holes) | mới | 63.7 → 64.4 | 69.8 → 68.2 | 78.0 → 92.6 | 74% → 76% | 100% → 100% | 3 → 2 | 0.60 → 0.85 | 3.7 of 4 |
| #20 | L620 | SuperHard Climax | R1C1 E | giữ | 85.7 → 85.0 | 55.7 → 55.7 | 55.0 → 54.9 | 23% → 23% | 80% → 80% | 4 → 4 | 2.10 → 2.10 | 7.9 of 9/7.9 of 11 |
| #21 | L721 | Easy Reward | R1C1 T, R1C4 E, R1C5 T, R2C4 T | giữ | 16.1 → 15.9 | 70.7 → 69.2 | 0.0 → 0.0 | 97% → 97% | 100% → 100% | 2 → 2 | 2.13 → 3.27 | 4.9 of 5 |
| #22 | L722 | Normal Competition | R1C5 M | giữ | 63.7 → 63.7 | 52.0 → 52.1 | 13.9 → 13.9 | 59% → 59% | 100% → 100% | 2 → 2 | 0.60 → 0.78 | 2.9 of 3 |
| #28 | L728 | Easy Satisfaction | R1C2 C, R1C5 T | giữ | 34.6 → 34.7 | 62.9 → 62.8 | 0.2 → 0.2 | 86% → 86% | 100% → 100% | 2 → 2 | 1.20 → 1.20 | 4.9 of 5 |
| #29 | L729 | Normal Territory | R1C4 M, R2C4 T->E, R5C4 E->T (retune: 1 change(s) besides the holes) | giữ | 60.8 → 60.4 | 72.1 → 72.0 | 62.8 → 62.6 | 78% → 79% | 100% → 100% | 4 → 4 | 1.30 → 1.49 | 3.9 of 4 |
| #31 | L731 | Easy Release | R1C1 C, R1C2 C, R2C1 E | giữ | 27.1 → 23.7 | 65.1 → 63.6 | 0.0 → 0.0 | 95% → 97% | 100% → 100% | 3 → 3 | 1.75 → 2.06 | 6.9 of 7 |
| #34 | L734 | Hard CriticalRescue | R1C3 T, R1C5 E->T, R2C3 T->E (retune: 1 change(s) besides the holes) | mới | 63.8 → 70.9 | 67.4 → 67.8 | 62.6 → 62.7 | 52% → 47% | 80% → 90% | 3 → 4 | 3.00 → 3.19 | 4.1 of 5/7.4 of 7 |
| #36 | L736 | Normal Competition | R1C2 T | giữ | 51.7 → 49.5 | 54.8 → 52.2 | 6.6 → 1.1 | 71% → 70% | 100% → 100% | 3 → 3 | 3.05 → 3.06 | 4.7 of 5 |
| #38 | L738 | Normal Preparation | R1C1 C, R1C4 M | giữ | 48.5 → 48.1 | 54.4 → 50.4 | 15.7 → 2.0 | 60% → 61% | 100% → 100% | 3 → 3 | 1.93 → 2.42 | 4.9 of 9 |
| #40 | L740 | Easy Relief | R1C4 E | giữ | 18.0 → 18.3 | 70.4 → 70.0 | 0.0 → 0.0 | 84% → 84% | 100% → 100% | 2 → 2 | 2.74 → 2.82 | 3.9 of 4 |
| #46 | L746 | Normal Preparation | R1C4 C, R4C6 M->C (retune: 1 change(s) besides the holes) | giữ | 50.1 → 49.2 | 48.4 → 45.4 | 0.9 → 0.9 | 57% → 57% | 100% → 100% | 3 → 3 | 2.97 → 3.35 | 4.4 of 6/8.9 of 12 |
| #47 | L747 | Easy Satisfaction | R1C3 C | giữ | 19.5 → 16.3 | 70.6 → 72.4 | 15.0 → 15.2 | 96% → 97% | 100% → 100% | 2 → 2 | 1.65 → 1.46 | 5.9 of 6 |

## 4. Level regenerate

| # | Level | Lớp, intent | Trước (D / Q / T) | Sau (D / Q / T) | Ghi chú |
|---:|---|---|---|---|---|
| #15 | L515 Production | Normal Territory | 35.1 / 47.3 / 0.1 | 34.5 / 45.1 / 0.6 | Vùng đỏ replenish của bản cũ chỉ dời được nhờ ô trống có sẵn. Hơn 10.000 biến thể board đầy đều cho vùng đỏ đứng yên, nên phải regenerate (plan Forgiving, seed 7, classifier v5.0, seed level L315). Vẫn replenish, trigger 1, 1 wave. Board mới không còn phát hiện `adaptive-zone-static` dưới gate V5.1. |
| #30 | L730 Scale | Hard CriticalRescue | 69.2 / 59.5 / 40.1 | 72.4 / 59.2 / 38.6 | Retune không đạt. Seed 91 của build Scale không cho ứng viên; chọn seed 94 (các seed 92, 93, 95 cũng đạt nhưng lệch xa bản cũ hơn). Min 3, 2 wave, mục tiêu M×12 → M×11. |
| #33 | L733 Scale | Normal Rescue | 51.6 / 69.7 / 53.5 | 60.8 / 67.8 / 66.3 | Retune không đạt (wave đầu thiếu chỗ hoặc không có mục đích). Regenerate với plan Scale V5.2, seed 91; vẫn Rival turn + time, 1 wave. |

## 5. FLASH SALE pack — L311 "Next Shelf"

Design intent cũ dạy Adaptive Zone bằng một kệ (1,4) **trống từ đầu**, nên chỉ lấp ô là mất bài học: không có ô SOLD OUT, vùng đỏ không dời. Retune giữ bài học nhưng để kệ trống ra **trong lúc chơi**:

- R1C4 = M (không tạo match). Vùng đỏ công bố sau nước 1 (trigger 0 → 1), countdown 2 như cũ, Replenish như cũ.
- Cả 6 nước đầu hợp lệ đều làm ô (1,4) thành SOLD OUT. Vùng đỏ công bố luôn dời sang ô còn hàng gần nhất.
- Engine JS, liệt kê mọi lối chơi:

  | | Bản cũ | Bản mới |
  |---|---|---|
  | Vùng đỏ dời | 100% | 100% |
  | AI lấy hàng | 23% | 82% |
  | Đường thắng | 14 | 27 |
  | Tối thiểu | 3 nước | 3 nước |

- Lời giải mẫu giữ nguyên. AI lấy hàng sau nước 3 thay vì nước 2. Phương án giữ đúng "lấy sau nước 2" (countdown 1) làm tối thiểu thành 4 nước và chỉ còn 8 đường thắng, nên không chọn.

## 6. Generator

- `GeneratorV5`:
  - bỏ mutation "headroom" (chỉ còn lấp lỗ);
  - bỏ khoét ô trống trên board mới;
  - lấp lỗ cho seed cũ bằng `InitialBoard.Fill`;
  - `Valid` từ chối mọi draft không qua `InitialBoard.Audit`.
- `ZoneDesigner.IntroCandidates`:
  - bỏ biến thể "kệ trống từ đầu";
  - thêm countdown 1 vào lưới tìm.
- Check determinism của generator vẫn tìm được đúng 1 level trong 40 lượt đánh giá. Mọi draft được chấp nhận đều có board đầy.

## 7. Kiểm chứng đã chạy (nhánh `feature/full-initial-board`)

- **JS** (Node 12 đi kèm Unity, bản hạ cấp cú pháp):
  - core, expanded-reference, bot-reference (75 policy), mobile-layout (200);
  - timed-rival (236 assertions), flash-sale (9.616 assertions);
  - production-v5 (2.435 assertions);
  - **initial-board** (858 assertions, 108 level).
- **C# trên Mono**, cùng mã với CI .NET: UnitChecks (27.355 assertions), FlashSale, Timed Rival, Generator V5, fixture V5.1/V5.2, progression 1–50 (V5.1 và V5.2), **InitialBoardChecks** (1.279 assertions).
- **Unity 6000.0.80f1 batchmode**:
  - compile 0 lỗi;
  - Expanded Checks: mọi check trên, cùng Difficulty badge (124) và LevelDifficultyResolver (40 level);
  - Play Mode smoke production và Balanced V5.2: PASS.
- **Chưa kiểm chứng:**
  - Hai smoke chỉ chơi L504 và L604, đều không đổi. Các level đã sửa mới được kiểm bằng replay C#/JS và solver, chưa chơi trong Play Mode.
  - Human playtest.

## 8. Rủi ro cần owner xem

- **L519** (Normal Competition): retune hai lần đổi chỗ (4 ô ngoài lỗ); tối thiểu 3 → 2 nước, Quality 74.5 → 70.0.
- **L517, L608**: mục tiêu tăng 1 (E 8 → 9, C 10 → 11).
- **L605**: Difficulty 25.4 → 32.8, vẫn Easy. Không lấp bằng Egg được vì board trùng L607.
- **L311**: AI lấy sau nước 3 thay vì nước 2.
- Board đầy làm wave đầu chỉ nhận hàng vào chỗ do match mở ra. Mọi level đã sửa vẫn qua gate "mọi trạng thái thắng đi qua wave thực nhập ≥ 1 món".
