# Generator benchmark — Level Generator V2 (10/12/2026)

Lệnh: `mono tools/timed-rival/bin/timed-rival.exe bench 1-6 300 <config> <out.md>` (Mono của Unity 6000.0.80f1, nhánh `feature/time-based-rival`). 17 cấu hình × seed 1–6, 300 lần thử mỗi lệnh, want 1. Các cấu hình theo lượt lấy từ đợt 1; các cấu hình timed lấy từ đợt 3, sau khi đã thêm gate Hybrid PTR và gate trap. Mọi chỉ số là cấu trúc puzzle hoặc bot, **không phải dữ liệu người chơi**. Thời gian đo khi chạy song song 7 tiến trình trên 8 nhân, nên cao hơn khi chạy một lệnh riêng lẻ.

## Kết quả

Cột: Necessity = tỉ lệ đường thắng cần đúng cơ chế của intent (Direct: shareD, Swap: shareS, Cascade: shareC, Gravity/Critical: shareGC, Sacrifice: có hi sinh hàng, FlashSale: 1 − tỉ lệ nước đầu kích hoạt sale, Relax: mở màn có cascade). Trap, Traps on sol., Recovery, Forgiveness, Greedy win: `PlaythroughAnalysis` ở chế độ slow (TIME_BASED_RIVAL.md §6.2). Beg/Avg win, PTR Cas: báo cáo timer của Designer. Repro: chạy lại seed đầu, so fingerprint và JSON.

| Config | Success | Median ms | Max ms | Solvable | Unique (colour/mirror) | Strategies | Necessity | Trap | Traps on sol. | Recovery | Forgiveness | Greedy win | Beg win | Avg win | PTR Cas | Repro |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Direct/turn/Tension | 6/6 | 81 | 400 | 6/6 | 6/6 | 6 | 86% | 34% | 0.8 | 34% | 57% | 40% | - | - | - | yes |
| Gravity/turn/Tension | 6/6 | 495 | 612 | 6/6 | 6/6 | 6 | 100% | 20% | 0.3 | 34% | 69% | 20% | - | - | - | yes |
| Swap/turn/Tension | 6/6 | 151 | 720 | 6/6 | 6/6 | 6 | 46% | 26% | 0.7 | 19% | 47% | 21% | - | - | - | yes |
| Cascade/turn/Tension | 6/6 | 116 | 250 | 6/6 | 6/6 | 4 | 44% | 20% | 0.3 | 30% | 57% | 35% | - | - | - | yes |
| Critical/turn/Tension | 6/6 | 13923 | 25346 | 6/6 | 6/6 | 4 | 100% | 24% | 0.8 | 32% | 61% | 8% | - | - | - | yes |
| Sacrifice/turn/Tension | 6/6 | 522 | 573 | 6/6 | 6/6 | 6 | 24% | 28% | 0.8 | 50% | 73% | 38% | - | - | - | yes |
| Relax/turn/Tension | 6/6 | 209 | 344 | 6/6 | 6/6 | 5 | 100% | 30% | 1.0 | 49% | 77% | 62% | - | - | - | yes |
| Direct/hybrid/Intro | 1/6 | 16266 | 25345 | 1/1 | 1/1 | 1 | 55% | 8% | 0.0 | 55% | 75% | 100% | 93% | 98% | 79% | yes |
| Direct/hybrid/Tension | 5/6 | 15800 | 32459 | 5/5 | 5/5 | 4 | 57% | 32% | 0.6 | 36% | 66% | 22% | 55% | 96% | 46% | yes |
| Swap/hybrid/Tension | 2/6 | 21690 | 29110 | 2/2 | 2/2 | 2 | 48% | 22% | 0.5 | 55% | 78% | 30% | 50% | 98% | 0% | yes |
| Cascade/hybrid/Tension | 4/6 | 7399 | 12725 | 4/4 | 4/4 | 2 | 35% | 37% | 0.8 | 33% | 59% | 40% | 53% | 97% | 59% | yes |
| Gravity/hybrid/Climax | 1/6 | 6946 | 13599 | 1/1 | 1/1 | 1 | 100% | 20% | 1.0 | 33% | 66% | 30% | 26% | 95% | 83% | yes |
| Sacrifice/hybrid/Climax | 6/6 | 22659 | 37953 | 6/6 | 6/6 | 4 | 33% | 24% | 0.5 | 61% | 78% | 56% | 74% | 98% | 55% | yes |
| Direct/true/Tension | 5/6 | 172987 | 244637 | 5/5 | 5/5 | 5 | 56% | 28% | 0.4 | 57% | 78% | 61% | 56% | 98% | 75% | yes |
| Sacrifice/true/Climax | 5/6 | 126011 | 216908 | 5/5 | 5/5 | 4 | 29% | 32% | 0.6 | 47% | 70% | 23% | 43% | 97% | 78% | yes |
| FlashSale/hybrid/Tension | 3/6 | 159880 | 358914 | 3/3 | 3/3 | 2 | 90% | 25% | 0.3 | 56% | 80% | 67% | 48% | 93% | 50% | yes |
| FlashSale/true/Tension | 2/6 | 184764 | 278563 | 2/2 | 2/2 | 1 | 88% | 41% | 0.5 | 48% | 71% | 8% | 33% | 86% | 55% | yes |

## Phân bố độ khó (Greedy win; thấp = cần nhìn ra lời giải)

- Direct/turn/Tension: <25% 3, 25–75% 1, 75–99% 0, ≈100% 2; min moves 1,2,2,3,3,3
- Gravity/turn/Tension: <25% 3, 25–75% 3, 75–99% 0, ≈100% 0; min moves 3,3,4,4,5,5
- Swap/turn/Tension: <25% 5, 25–75% 0, 75–99% 0, ≈100% 1; min moves 2,2,3,3,3,4
- Cascade/turn/Tension: <25% 1, 25–75% 4, 75–99% 1, ≈100% 0; min moves 2,2,2,2,3,3
- Critical/turn/Tension: <25% 5, 25–75% 1, 75–99% 0, ≈100% 0; min moves 4,4,4,5,5,5
- Sacrifice/turn/Tension: <25% 3, 25–75% 2, 75–99% 0, ≈100% 1; min moves 2,2,2,2,3,4
- Relax/turn/Tension: <25% 1, 25–75% 2, 75–99% 2, ≈100% 1; min moves 2,2,2,3,3,4
- Direct/hybrid/Intro: <25% 0, 25–75% 0, 75–99% 0, ≈100% 1; min moves 2
- Direct/hybrid/Tension: <25% 4, 25–75% 0, 75–99% 1, ≈100% 0; min moves 2,2,2,2,3
- Swap/hybrid/Tension: <25% 1, 25–75% 1, 75–99% 0, ≈100% 0; min moves 2,2
- Cascade/hybrid/Tension: <25% 1, 25–75% 2, 75–99% 1, ≈100% 0; min moves 2,2,2,2
- Gravity/hybrid/Climax: <25% 0, 25–75% 1, 75–99% 0, ≈100% 0; min moves 3
- Sacrifice/hybrid/Climax: <25% 2, 25–75% 1, 75–99% 2, ≈100% 1; min moves 2,2,2,2,2,2
- Direct/true/Tension: <25% 1, 25–75% 2, 75–99% 1, ≈100% 1; min moves 2,2,2,2,3
- Sacrifice/true/Climax: <25% 4, 25–75% 0, 75–99% 0, ≈100% 1; min moves 2,2,2,2,2
- FlashSale/hybrid/Tension: <25% 1, 25–75% 0, 75–99% 1, ≈100% 1; min moves 3,3,4
- FlashSale/true/Tension: <25% 2, 25–75% 0, 75–99% 0, ≈100% 0; min moves 3,3

## Tỉ lệ và nguyên nhân bị loại
Gate đầu tiên trượt của mỗi ứng viên ở vòng tìm board theo lượt; phần sau mũi tên là các vòng sau (timer, trap, dedup).

- Direct/turn/Tension: 171 evaluations, rejected 96%; opening<0.5 49%, direct-share<0.5 22%, unsolvable 21%, silent-fatal>0.6 5%
- Gravity/turn/Tension: 738 evaluations, rejected 99%; opening<0.4 33%, first-move-collects-target 32%, unsolvable 26%, silent-fatal>0.6 4%
- Swap/turn/Tension: 369 evaluations, rejected 98%; opening<0.4 28%, swap-share<0.3 28%, unsolvable 19%, no-threat 17%
- Cascade/turn/Tension: 177 evaluations, rejected 97%; cascade-share<0.3 37%, unsolvable 33%, opening<0.4 25%, no-threat 5%
- Critical/turn/Tension: 894 evaluations, rejected 99%; opening<0.5 48%, silent-fatal>0.6 17%, unsolvable 11%, one-move-rescue-exists 10%
- Sacrifice/turn/Tension: 370 evaluations, rejected 98%; no-real-tradeoff 32%, opening<0.6 30%, silent-fatal>0.6 26%, exposure<1 5%
- Relax/turn/Tension: 236 evaluations, rejected 97%; opening<0.8 47%, unsolvable 26%, minMoves>4 22%, silent-fatal>0.6 5%
- Direct/hybrid/Intro: 866 evaluations, rejected 96%; opening<0.7 45%, silent-fatal>0.6 24%, direct-share<0.5 15%, minMoves>3 11% → timer: Beginner thắng < sàn intro ×30, timer: hết giờ gần như thua chắc ×26, timer: ít pha cứu giây cuối ×15, timer: làm mất pha cứu lượt cuối của bản theo lượt ×8, timer: Average chỉ thắng < sàn ×7, timer: hết giờ là thua chắc ×6, timer: Beginner bị lấy hàng ×5, timer: Beginner thua điểm so với theo lượt ×2, timer: đồng hồ gần như luôn hết ×1, timer: đồng hồ hầu như không hết ×1
- Direct/hybrid/Tension: 1053 evaluations, rejected 97%; direct-share<0.5 34%, silent-fatal>0.6 32%, opening<0.5 26%, unsolvable 5% → timer: ít pha cứu giây cuối ×19, timer: Average chỉ thắng < sàn ×16, timer: hết giờ là thua chắc ×12, timer: làm mất pha cứu lượt cuối của bản theo lượt ×5, timer: đồng hồ gần như luôn hết ×3, timer: đồng hồ hầu như không hết ×2
- Swap/hybrid/Tension: 1583 evaluations, rejected 98%; swap-share<0.3 50%, silent-fatal>0.6 18%, opening<0.4 18%, unsolvable 8% → timer: hết giờ là thua chắc ×15, timer: ít pha cứu giây cuối ×15, timer: Average chỉ thắng < sàn ×11, timer: làm mất pha cứu lượt cuối của bản theo lượt ×5, timer: đồng hồ hầu như không hết ×1, timer: đồng hồ gần như luôn hết ×1
- Cascade/hybrid/Tension: 1759 evaluations, rejected 99%; cascade-share<0.3 54%, opening<0.4 18%, silent-fatal>0.6 13%, unsolvable 9% → timer: ít pha cứu giây cuối ×11, timer: hết giờ là thua chắc ×4, hidden traps on the solution when slow (2) ×2
- Gravity/hybrid/Climax: 1800 evaluations, rejected 99%; first-move-collects-target 36%, minMoves<3 17%, opening<0.4 17%, unsolvable 12% → timer: hết giờ là thua chắc ×12, timer: ít pha cứu giây cuối ×10, timer: làm mất pha cứu lượt cuối của bản theo lượt ×8, timer: Average chỉ thắng < sàn ×8, timer: đồng hồ gần như luôn hết ×3, timer: đồng hồ hầu như không hết ×3
- Sacrifice/hybrid/Climax: 995 evaluations, rejected 96%; no-real-tradeoff 36%, opening<0.6 34%, silent-fatal>0.6 16%, unsolvable 9% → timer: ít pha cứu giây cuối ×10, timer: làm mất pha cứu lượt cuối của bản theo lượt ×8, timer: hết giờ là thua chắc ×7, timer: Average chỉ thắng < sàn ×5, timer: đồng hồ gần như luôn hết ×3, hidden traps on the solution when slow (2) ×1
- Direct/true/Tension: 1351 evaluations, rejected 94%; direct-share<0.5 57%, silent-fatal>0.6 31%, opening<0.5 7%, exposure<1 4% → timer: cuộc đua với đồng hồ không thật ×45, timer: hết giờ gần như thua chắc ×19, timer: Average chỉ thắng < sàn ×17, timer: hết giờ gần như không mất gì ×17, timer: Average thua điểm so với theo lượt ×6, timer: Beginner thua điểm so với theo lượt ×5, timer: Casual thua điểm so với theo lượt ×5, timer: không thắng được với mọi thời điểm hết giờ ×4, timer: Experienced thua điểm so với theo lượt ×4, timer: đồng hồ hầu như không hết ×3, timer: timer nới khoảng cách tốc độ điểm ×2, timer: đồng hồ gần như luôn hết ×2
- Sacrifice/true/Climax: 1392 evaluations, rejected 94%; no-real-tradeoff 40%, silent-fatal>0.6 24%, minMoves<2 20%, opening<0.6 12% → timer: hết giờ gần như không mất gì ×40, timer: cuộc đua với đồng hồ không thật ×22, timer: hết giờ gần như thua chắc ×9, timer: Average chỉ thắng < sàn ×8, timer: Beginner thua điểm so với theo lượt ×5, timer: Casual thua điểm so với theo lượt ×4, timer: Average thua điểm so với theo lượt ×4, timer: timer nới khoảng cách tốc độ điểm ×3, hidden traps on the solution when slow (2) ×2, timer: Experienced thua điểm so với theo lượt ×1, timer: đồng hồ gần như luôn hết ×1, timer: không thắng được với mọi thời điểm hết giờ ×1
- FlashSale/hybrid/Tension: 1757 evaluations, rejected 98%; sale-starts-on-move-1 56%, silent-fatal>0.6 23%, opening<0.4 12%, unsolvable 4% → timer: Average chỉ thắng < sàn ×15, timer: hết giờ là thua chắc ×13, timer: ít pha cứu giây cuối ×11, timer: đồng hồ hầu như không hết ×8, timer: làm mất pha cứu lượt cuối của bản theo lượt ×4, timer: đồng hồ gần như luôn hết ×1, timer: Flash Sale ít khi xuất hiện ×1, timer: Experienced thua điểm so với theo lượt ×1
- FlashSale/true/Tension: 1793 evaluations, rejected 97%; sale-starts-on-move-1 56%, minMoves<3 20%, silent-fatal>0.6 13%, opening<0.4 6% → timer: Average chỉ thắng < sàn ×29, timer: hết giờ gần như không mất gì ×26, timer: hết giờ gần như thua chắc ×12, timer: đồng hồ hầu như không hết ×12, timer: Average thua điểm so với theo lượt ×10, timer: Casual thua điểm so với theo lượt ×10, timer: Experienced thua điểm so với theo lượt ×9, timer: cuộc đua với đồng hồ không thật ×8, timer: Beginner thua điểm so với theo lượt ×5, hidden traps on the solution when slow (2) ×2, timer: timer nới khoảng cách tốc độ điểm ×1, timer: không thắng được với mọi thời điểm hết giờ ×1

## Đọc kết quả
- **Theo lượt (công cụ chính của GD):**
  - Thành công 42/42, solver verify 42/42.
  - Không có bản trùng sau khi chuẩn hóa màu và gương. Mỗi intent có 4–6 chữ ký chiến lược khác nhau trên 6 seed.
  - Median dưới 1 s; riêng Critical khoảng 14 s, vì board 6×6 có đồ thị lớn.
  - Mechanic Necessity: Gravity và Critical 100%, Direct 86%. Swap/Cascade 44–46% và Sacrifice 24% là gate mềm theo thiết kế (≥ 30% hoặc 15–85%).
  - Độ khó trải rộng: đa số draft có Greedy < 25% (cần nhìn ra lời giải). Relax có Greedy cao, đúng intent.
- **Timed:**
  - Thành công 34/60, solver verify 34/34.
  - Phần lớn thất bại là Designer **từ chối thêm timer** ("ít pha cứu giây cuối", "hết giờ là thua chắc", "sàn Average"). Đây là kết quả đúng của nguyên tắc "timer chỉ dùng khi làm game hay hơn", không phải lỗi tool.
  - Gravity/hybrid 1/6 và Swap/hybrid 2/6 khớp kết luận phase 1: board cứu sát nút bằng gravity/swap nên để Turn-Based.
- **Chậm nhất:**
  - True và FlashSale mất 2–6 phút mỗi lệnh khi chạy song song. Phân tích thời gian chính xác cho từng ứng viên là phần tốn nhất.
  - FlashSale bị loại nhiều nhất vì sale kích hoạt ngay nước đầu (56%).
- **Intro 1/6 với 300 lần thử:** gate Intro rất chặt (opening ≥ 0,7, Beginner ≥ 70%, PTR Beginner ≥ 30%). Level 105 được sinh với 900 lần thử. Khuyến nghị: Intro dùng ≥ 900 lần thử.
- **Tái lập:**
  - 17/17 cấu hình cho cùng kết quả khi chạy lại.
  - Lệnh `generate` của các file nguồn 105, 106, 107 cho file giống từng byte.
  - File 108 đổi ở draft #2. Draft cũ có 2 Hidden Trap trên đường giải và bị gate mới loại. Level 900 dùng trong pack không đổi, pack dựng lại giống từng byte.

## Lỗi phát hiện và đã sửa trong lúc benchmark
| Vấn đề | Bằng chứng (trước → sau) | Sửa |
|---|---|---|
| Hybrid Tension sinh ra level mà hết giờ là thua chắc (lý do đã rút 103) | PTR Casual: Direct/hybrid 0% → 46%, Cascade/hybrid 0% → 59% | Gate Designer `HybridRecoverMin` = 25% (ĐỀ XUẤT); generator đặt hàng dư cho Hybrid Tension/Climax (trừ Critical, FlashSale). Swap/hybrid còn hiển thị 0% ở draft mà Casual hầu như không hết giờ (gate chỉ áp dụng khi Casual hết giờ > 1%) |
| Draft timed có Hidden Trap ngay trên đường giải khi người chơi chậm (kiểu 109) | FlashSale/true: trap trên đường giải trung bình 1,0 → 0,5; draft #2 của 108 (2 trap) bị loại | Gate generator: timed draft có ≥ 2 trap trên đường giải (chế độ slow) bị loại (`MaxTimedTrapsOnSolution`, ĐỀ XUẤT). Theo lượt không áp dụng, vì ở đó trap là "Aha" |
| Trùng lặp chỉ khác màu hoặc đối xứng | Fingerprint cũ so khớp chính xác | `CanonicalFingerprint`: gán nhãn lại item theo thứ tự xuất hiện, lấy min của bản gốc và bản gương ngang (gravity không cho lật dọc). Dùng trong tìm kiếm và shortlist; có unit check mục 22 |
| Không biết vì sao không ra level | Trước chỉ có stderr | Hook `Audit` + `bench`: thống kê gate trượt theo từng vòng |

## Khuyến nghị dùng tool (ít công GD nhất)
1. Level theo lượt: `generate <Intent> turn Tension <seed> 300 3`, xong trong vài giây. Đổi seed để có biến thể (đã dedup).
2. Level timed: `generate <Intent> hybrid|true <TimedIntent> <seed> 600 3`, tính 1–5 phút. Intro dùng 900. Nếu Designer nói "giữ Turn-Based" thì nên tin: level đó không hay hơn khi thêm timer.
3. Trước khi đưa vào progression: chạy `quality` (trap trên đường giải, recovery cuối màn) và `judge`, rồi `pack` (verify lại, mirror Unity).

## Giới hạn
- 6 seed mỗi cấu hình là mẫu nhỏ; tỉ lệ thành công là ước lượng thô.
- Kiểm tra trùng lặp chéo giữa các cấu hình chưa tính (mỗi cấu hình chạy trong một tiến trình riêng). Board khác intent hầu như khác kích thước, mục tiêu hoặc vùng.
- Ngưỡng gate và tham số bot là giả thuyết, cần playtest.

## Multi-Rival Event (11/12/2026, nhánh `feature/multi-rival-events`)

Lệnh: `bench 1-4 400 <config>` cho 5 cấu hình đầu, `bench 1-4 1000 <config>` cho 2 cấu hình của level mẫu 111/112. Chạy song song 5–7 tiến trình trên 8 nhân. Tên cấu hình: `/xN(timing event phụ)`, `xauto` = generator tự quyết số event theo intent. Necessity và các cột Designer (Beg/Avg win, PTR) để trống vì chúng đo cho một event; chất lượng từng event nằm ở gate chuỗi và CLI `sequence`.

| Config | Success | Median ms | Max ms | Solvable | Unique (colour/mirror) | Strategies | Necessity | Trap | Traps on sol. | Recovery | Forgiveness | Greedy win | Beg win | Avg win | PTR Cas | Repro |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Direct/turn/Tension/x2(turn) | 3/4 | 33056 | 37533 | 3/3 | 3/3 | 3 | - | 34% | 1.0 | 27% | 61% | 26% | - | - | - | yes |
| Cascade/turn/Tension/x2(hybrid) | 0/4 | 29356 | 41532 | 0/0 | 0/0 | 0 | - | - | - | - | - | - | - | - | - | yes |
| Direct/turn/Tension/x2(triggered) | 2/4 | 239985 | 328196 | 2/2 | 2/2 | 2 | - | 42% | 1.0 | 31% | 59% | 32% | - | - | - | yes |
| Gravity/turn/Climax/xauto | 2/4 | 18858 | 23087 | 2/2 | 2/2 | 2 | - | 21% | 1.0 | 23% | 69% | 9% | - | - | - | yes |
| Swap/turn/Climax/x3(true,turn) | 0/4 | 27426 | 41463 | 0/0 | 0/0 | 0 | - | - | - | - | - | - | - | - | - | yes |
| Gravity/turn/Tension/x2(hybrid) | 2/4 | 48121 | 52688 | 2/2 | 2/2 | 2 | - | 20% | 0.5 | 37% | 80% | 13% | - | - | - | yes |
| Direct/turn/Tension/x2(true) | 2/4 | 79243 | 110143 | 2/2 | 2/2 | 2 | - | 34% | 1.0 | 26% | 58% | 17% | - | - | - | yes |

Phân bố độ khó (Greedy thắng dưới worst case):

- Direct/turn/Tension/x2(turn): <25% 1 · 25–75% 2 · 75–99% 0 · ≈100% 0; min moves 4,4,5
- Direct/turn/Tension/x2(triggered): <25% 0 · 25–75% 2 · 75–99% 0 · ≈100% 0; min moves 4,4
- Gravity/turn/Climax/xauto: <25% 2 · 25–75% 0 · 75–99% 0 · ≈100% 0; min moves 5,6
- Gravity/turn/Tension/x2(hybrid): <25% 1 · 25–75% 1 · 75–99% 0 · ≈100% 0; min moves 4,6
- Direct/turn/Tension/x2(true): <25% 1 · 25–75% 1 · 75–99% 0 · ≈100% 0; min moves 4,4

Lý do loại (gate đầu tiên trượt ở bước board; sau mũi tên là bước chuỗi):

- Direct/turn/Tension/x2(turn): 1530 evaluations, rejected 98%; opening<0.5 32%, silent-fatal>0.6 28%, direct-share<0.5 27%, unsolvable 8% → follow-up: too hard for bots ×300, follow-up: every event has the same countdown ×50, follow-up: grab never costs anything ×47, follow-up: zone empty when it appears ×37, chain: no follow-up passed ×28, follow-up: no real threat ×28, follow-up: cannot be rescued ×27, chain: hidden traps on the solution ×8, follow-up: repeats an earlier situation ×1
- Cascade/turn/Tension/x2(hybrid): 1600 evaluations, rejected 99%; cascade-share<0.3 46%, opening<0.4 25%, silent-fatal>0.6 15%, unsolvable 9% → follow-up: too hard for bots ×175, follow-up: every event has the same countdown ×26, follow-up: grab never costs anything ×23, chain: no follow-up passed ×20, follow-up: zone empty when it appears ×16, follow-up: cannot be rescued ×14, follow-up: no real threat ×14, timer: other ×5, chain: hidden traps on the solution ×2
- Direct/turn/Tension/x2(triggered): 1530 evaluations, rejected 98%; opening<0.5 32%, silent-fatal>0.6 28%, direct-share<0.5 27%, unsolvable 8% → follow-up: too hard for bots ×300, follow-up: every event has the same countdown ×50, follow-up: grab never costs anything ×47, follow-up: zone empty when it appears ×37, chain: no follow-up passed ×28, follow-up: no real threat ×28, follow-up: cannot be rescued ×27, timer: other ×10, chain: hidden traps on the solution ×6, follow-up: repeats an earlier situation ×1
- Gravity/turn/Climax/xauto: 1600 evaluations, rejected 99%; first-move-collects-target 33%, opening<0.4 27%, silent-fatal>0.6 16%, unsolvable 15% → follow-up: too hard for bots ×290, follow-up: grab never costs anything ×81, follow-up: no real threat ×56, follow-up: every event has the same countdown ×49, follow-up: cannot be rescued ×47, follow-up: zone empty when it appears ×44, chain: no follow-up passed ×17, chain: hidden traps on the solution ×9, follow-up: repeats an earlier situation ×8
- Swap/turn/Climax/x3(true,turn): 1600 evaluations, rejected 99%; swap-share<0.3 35%, silent-fatal>0.6 26%, opening<0.4 23%, unsolvable 10% → follow-up: too hard for bots ×148, follow-up: cannot be rescued ×36, follow-up: zone empty when it appears ×32, chain: no follow-up passed ×15, follow-up: every event has the same countdown ×15, follow-up: grab never costs anything ×13, follow-up: no real threat ×11, follow-up: repeats an earlier situation ×3, timer: other ×1
- Gravity/turn/Tension/x2(hybrid): 3398 evaluations, rejected 99%; opening<0.4 29%, first-move-collects-target 27%, silent-fatal>0.6 19%, unsolvable 15% → follow-up: too hard for bots ×603, follow-up: every event has the same countdown ×123, follow-up: grab never costs anything ×120, follow-up: cannot be rescued ×84, follow-up: no real threat ×78, follow-up: zone empty when it appears ×63, chain: no follow-up passed ×32, timer: other ×17, follow-up: repeats an earlier situation ×15
- Direct/turn/Tension/x2(true): 2131 evaluations, rejected 98%; opening<0.5 35%, silent-fatal>0.6 27%, direct-share<0.5 24%, unsolvable 10% → follow-up: too hard for bots ×405, follow-up: grab never costs anything ×68, follow-up: every event has the same countdown ×65, follow-up: zone empty when it appears ×46, follow-up: no real threat ×38, chain: no follow-up passed ×37, follow-up: cannot be rescued ×33, timer: other ×13, chain: hidden traps on the solution ×6, follow-up: repeats an earlier situation ×1

Nhận xét:
- Tỉ lệ thành công 0–3/4 seed, thời gian trung vị 19–240 s mỗi level. Thấp hơn bản một event vì mỗi event phụ phải qua gate chuỗi và sàn bot.
- Lý do loại nhiều nhất là **too hard for bots**: event phụ đẩy Average/Casual xuống dưới sàn của intent. Đây là gate chủ đích ("game hay hơn, không phải mechanic nhiều hơn"), không nới.
- Cascade + Hybrid và Swap + 3 event (True, Turn) chưa ra level ở 4 seed. Cần nhiều attempt hoặc seed hơn. Đây là giới hạn đã biết, không phải lỗi.
- Tái lập: chạy lại seed đầu của mỗi cấu hình cho fingerprint và JSON giống hệt (cột Repro).

## Generator V5 (16/12/2026, nhánh `feature/generator-v5`)
Benchmark trước/sau, A/B/C, FLASH SALE từng wave, pack Scale 21–50 và thời gian chạy: [GENERATOR_V5_REPORT.md](GENERATOR_V5_REPORT.md). Không dùng lại các chỉ số Greedy win ở trên làm thước đo độ khó V5, vì V5 dùng classifier 7 thành phần (LEVEL_DESIGN_MINDSET_V5.md).
