# Báo cáo cân bằng FLASH SALE theo Shopping List (22/12/2026)

Trạng thái: **ĐỀ XUẤT**, chờ owner duyệt và playtest người thật. Dữ liệu đo, solver và test là **ĐÃ KIỂM CHỨNG** bằng máy (xem §6). Không có số liệu người chơi thật.

Nguồn: nhánh `feature/flash-sale-charge-balance`, tách từ `main` `1eb1651`, có luật năng lượng FLASH SALE mới của Codex (`RuleEngine.Resolve`). Không sửa runtime, UI, animation, VFX hay asset.

## 1. Luật được mô phỏng

Simulator, solver, generator và mọi bot đều gọi `RuleEngine.Play`, nên chỉ có một bản luật. Theo quyết định của owner ngày 22/12/2026 ("Theo runtime main"):

- món còn thiếu trong Shopping List chỉ tính vào danh sách;
- món ngoài danh sách, hoặc thuộc loại đã đủ, tích năng lượng SALE;
- phần dư của chính bước match hoàn thành một loại **không** tích; chỉ các cascade sau đó mới tích;
- mỗi nước tích tối đa 1 điểm; không tính hai lần;
- đợt nạp nổ khi điểm tích đạt ngưỡng; sau mỗi đợt, bộ đếm về 0.

`ChargeChecks` đối chiếu dấu "nước có tích" của bộ đo với bộ đếm `SaleCharge` của state trên **mọi cạnh** của đồ thị trạng thái, cho mọi level trong 3 catalog.

## 2. Thay đổi Generator và Simulator

| Thành phần | Thay đổi |
|---|---|
| `ExperienceGraph` | Mỗi cạnh ghi `Charged` (frame của runtime có `SaleChargeCells`). |
| `ChargeAnalysis` (mới) | Đo trên đúng đồ thị trạng thái của evaluator. Gồm tỷ lệ thắng theo 5 chiến lược và 3 mô hình người chơi, số nước, thời lượng ước tính, tỷ lệ và thời điểm kích hoạt SALE, thắng có hoặc không có SALE, lựa chọn List–SALE và hệ quả của nó, thiếu năng lượng khi cần, nước chỉ để tích (tỷ lệ và tối thiểu trên mọi đường thắng), nước vô ích, kẹt board. Tính thêm điểm **Experience** 0–100. |
| `LevelEvaluator` | Báo cáo V5 có thêm `Charge`. Có 4 hard gate mới (`V5Config.ChargeGates`), áp từ Level 4 trên level có SALE: `charge-starved` ≤ 3%, `forced-charge-moves` ≤ 1, `charge-grind` ≤ 40%, `no-list-sale-choice` ≥ 10% từ Level 5. Fixture lưu trữ chạy luật cũ thì không áp. |
| `v5charge` (CLI) | Audit từng level, xuất JSONL toàn bộ chỉ số. |
| `v5tune` (CLI) | Tìm kiếm cục bộ từ phiên bản hiện tại của level. Đột biến board, mục tiêu, lịch và vùng Rival, ngưỡng, số đợt, cột và thành phần SALE. Giữ nhãn lớp đo được (Measured), Tension lệch ≤ 15, board không trùng. Không cho xấu đi: kẹt board tăng tối đa 5 điểm, Casual win giảm tối đa 10 điểm. Từ Level 1 đến 10, mọi mức giảm Casual win đều bị phạt. Sàng lọc hai tầng: bỏ đồ thị timing khi lọc, rồi đánh giá đủ trước khi nhận. |
| Test | `ChargeChecks` chạy trên .NET CI (`tests/dotnet`) và Unity Expanded Checks. Nó kiểm tra 4 gate thực sự bật khi đưa level ra ngoài ngưỡng, và tắt khi `ChargeGates=false`. |

Mô hình thời lượng: mỗi nước tính 3,5 giây suy nghĩ, mỗi bước match 0,45 giây, mỗi đợt SALE 2,0 giây, mỗi lần Rival lấy 1,2 giây. Đây là proxy để so sánh giữa các level, không phải thời gian người chơi thật.

Chiến lược bot:

| Bot | Cách chơi |
|---|---|
| Random | chọn ngẫu nhiên |
| Ưu tiên Shopping List | luôn chọn nước thu nhiều món cần nhất |
| Ưu tiên SALE | luôn chọn nước tích năng lượng khi còn đợt chờ |
| Ưu tiên cứu hàng | cứu hàng khỏi vùng đỏ trước |
| Nhìn trước 2 nước | tính trước hai nước |

Các mô hình Beginner, Casual và Skilled là hỗn hợp có trọng số của các bot trên.

RNG = 0: mọi đợt nạp là kịch bản cố định, Rival deterministic. Các tỷ lệ là xác suất trên đồ thị trạng thái đầy đủ, không phải lấy mẫu.

## 3. Cách cân bằng

1. **Audit trước:** 108 level trên 6 catalog.
   - 17 level có SALE trượt gate mới, chủ yếu `no-list-sale-choice`.
   - Ví dụ L507 có mục tiêu chỉ một loại T. Mọi nước tích năng lượng cũng là nước thu T, nên người chơi không có lựa chọn.
2. **`v5tune`:** 3–4 seed cho mỗi level có SALE từ Level 4, 2 500 lượt đánh giá, tối đa 5 phút mỗi lượt. Bốn level khó (L517, L608, L744, L749) chạy thêm 3–4 seed, 8 000 lượt đánh giá, tối đa 15 phút.
3. **Chọn bản thay thế:** fitness = 0,4·Quality + 0,6·Experience − 0,3·|ΔDifficulty| − 0,5·số chỉnh sửa. Chỉ thay level khi nó đang trượt gate, hoặc khi fitness tăng ≥ 3 mà không vi phạm ràng buộc "không xấu đi".
4. **Giữ nguyên có chủ đích:**
   - Level 1–3: level đã duyệt.
   - L505 và L513: test và tài liệu luật năng lượng dùng làm ví dụ.
   - L511: level Production duy nhất có Rival theo thời gian; `RivalCountdownChecks` khóa định dạng đồng hồ hybrid gốc ("10s · 2M"). Bản tinh chỉnh (Experience 84 → 97) đổi lịch Rival nên không dùng.
   - Pack FLASH SALE 301–317: pack kiểm thử, có các ca kẹt cố ý.
   - Prototype và Time Rival: không có SALE.
5. **Không đổi:** nhãn lớp Measured, chế độ Rival theo lượt hoặc thời gian, xen kẽ lớp độ khó. Mọi level mới đều thỏa INITIAL BOARD MUST BE FULL, có lời giải mẫu thắng và được solver kiểm exhaustive.

Kết quả: **64 level có SALE, trước có 17 level trượt gate, sau còn 0.**
- 47 level được chỉnh: Production 10, Balanced 12, Scale 25 trên 30 level đo.
- Các level còn lại giữ nguyên vì không có phương án tốt hơn rõ rệt.

## 4. Bảng trước/sau theo level

Định nghĩa các cột:
- **Lựa chọn List–SALE:** tỷ lệ trạng thái còn thắng, còn đợt chờ, mà cả nước thu hàng danh sách và nước tích năng lượng đều giữ được thắng.
- **Kẹt board:** xác suất Casual thua vì không còn nước.
- **Nước TB:** số nước Casual trung bình, kèm giây ước tính.
- **Đến SALE:** số nước tới đợt đầu, Skilled.

### Production V5.0 (run mặc định)

| # | ID | Lớp | Intent | Thay đổi | Experience | Quality | D / T | Casual / Skilled | Lựa chọn List–SALE | Kẹt board | Nước TB (giây) | Ngưỡng SALE | Đến SALE (nước) | Near-loss / Comeback |
|---:|---:|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 1 | Easy | Teaching | — | 85 | 43 | 4 / 0 | 100% / 100% | — | 0% | 1.2 (5) | — | — | 0% / 0% |
| 2 | 2 | Easy | Surprise | — | 83 | 35 | 28 / 17 | 89% / 100% | — | 11% | 3.2 (14) | — | — | 0% / 93% |
| 3 | 3 | Normal | Rescue | — | 58 | 51 | 40 / 50 | 95% / 100% | — | 1% | 1.3 (5) | — | — | 21% / 4% |
| 4 | 504 | Easy | IntroSale | đã chỉnh | 63 → 95 | 60 → 71 | 18 → 15 / 0 | 97% → 96% / 100% | 2% → 98% | 3% → 1% | 3.0 → 2.3 (15 → 12) | 2 → 1 | 3.0 → 1.1 | 0% / 0% |
| 5 | 505 | Easy | Satisfaction | — | 85 | 67 | 3 / 0 | 99% / 100% | 52% | 1% | 2.1 (12) | 2 | 2.0 | 0% / 0% |
| 6 | 506 | Easy | GravityRescue | — | 87 | 60 | 26 / 6 | 80% / 100% | 99% | 1% | 2.5 (13) | 1 | 1.1 | 0% / 20% |
| 7 | 507 | Normal | Tension | đã chỉnh | 38 → 79 | 70 → 79 | 40 → 30 / 63 | 73% → 92% / 92% → 100% | 0% → 97% | 16% → 2% | 2.3 → 2.9 (13 → 16) | 2 | 2.0 → 2.1 | 100% / 5% → 7% |
| 8 | 508 | Normal | GravityRescue | — | 81 | 62 | 36 / 35 | 80% / 100% | 42% | 2% | 2.7 (14) | 1 | 1.9 | 4% / 2% |
| 9 | 509 | Easy | Relief | đã chỉnh | 78 → 97 | 48 → 68 | 23 → 26 / 0 | 92% → 98% / 100% | 99% → 53% | 5% → 1% | 2.9 → 3.0 (14 → 15) | 1 → 2 | 1.0 → 2.0 | 0% / 0% |
| 10 | 510 | Normal | Achievement | đã chỉnh | 66 → 72 | 49 → 65 | 39 → 33 / 34 → 38 | 69% → 83% / 99% → 100% | 49% → 51% | 30% → 16% | 4.0 → 4.3 (20 → 21) | 3 → 2 | 3.1 → 2.0 | 1% → 47% / 14% → 24% |
| 11 | 511 | Easy | Novelty | — | 84 | 67 | 19 / 15 | 95% / 100% | 98% | 2% | 3.0 (16) | 1 | 1.1 | 0% / 2% |
| 12 | 512 | Easy | Satisfaction | đã chỉnh | 78 → 95 | 70 → 81 | 23 → 20 / 0 → 3 | 96% → 93% / 100% | 100% | 4% → 0% | 2.1 → 2.4 (12 → 13) | 1 | 1.0 | 0% → 3% / 1% → 31% |
| 13 | 513 | Normal | Preparation | — | 54 | 51 | 39 / 1 | 87% / 100% | 51% | 4% | 3.0 (17) | 1,2 | 1.0 | 1% / 1% |
| 14 | 514 | Easy | Release | — | 87 | 65 | 3 / 0 | 99% / 100% | 95% | 1% | 2.3 (12) | 1 | 1.9 | 0% / 0% |
| 15 | 515 | Normal | Territory | — | 64 | 55 | 36 / 0 | 85% / 100% | 97% | 10% | 3.0 (15) | 1 | 1.1 | 0% / 2% |
| 16 | 516 | Easy | Satisfaction | đã chỉnh | 85 → 98 | 68 → 71 | 11 → 8 / 1 → 0 | 97% → 99% / 100% | 91% → 54% | 2% → 0% | 3.0 → 2.0 (15 → 11) | 2 | 2.2 → 2.0 | 0% / 3% → 1% |
| 17 | 517 | Hard | CriticalRescue | đã chỉnh | 41 → 83 | 68 → 66 | 57 → 56 / 69 → 79 | 45% → 42% / 82% → 92% | 0% → 28% | 49% → 18% | 3.2 → 3.1 (16) | 1 → 2 | 1.0 → 2.0 | 100% / 37% → 100% |
| 18 | 518 | Easy | Relief | đã chỉnh | 56 → 95 | 68 → 70 | 15 → 17 / 0 | 94% → 96% / 100% | 2% → 50% | 6% → 2% | 2.1 (11) | 1 → 2 | 2.0 → 2.1 | 0% / 0% |
| 19 | 519 | Normal | Competition | đã chỉnh | 35 → 76 | 70 → 73 | 45 → 43 / 63 | 88% → 79% / 100% → 86% | 0% → 99% | 7% → 9% | 2.0 → 3.2 (11 → 16) | 1 | 1.0 | 100% / 1% → 14% |
| 20 | 520 | Hard | CriticalRescue | đã chỉnh | 82 → 93 | 71 → 73 | 58 → 56 / 67 → 64 | 65% → 64% / 96% → 100% | 31% → 37% | 7% → 1% | 4.1 → 3.4 (22 → 19) | 1,2 | 1.6 → 1.0 | 100% / 39% → 99% |

### Balanced V5.2 (candidate)

| # | ID | Lớp | Intent | Thay đổi | Experience | Quality | D / T | Casual / Skilled | Lựa chọn List–SALE | Kẹt board | Nước TB (giây) | Ngưỡng SALE | Đến SALE (nước) | Near-loss / Comeback |
|---:|---:|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 1 | Easy | Teaching | — | 85 | 43 | 4 / 0 | 100% / 100% | — | 0% | 1.2 (5) | — | — | 0% / 0% |
| 2 | 2 | Easy | Surprise | — | 83 | 35 | 33 / 17 | 89% / 100% | — | 11% | 3.2 (14) | — | — | 0% / 93% |
| 3 | 3 | Easy | Rescue | — | 82 | 48 | 48 / 50 | 95% / 100% | — | 1% | 1.3 (5) | — | — | 21% / 4% |
| 4 | 604 | Easy | IntroSale | — | 84 | 67 | 15 / 0 | 93% / 100% | 51% | 7% | 2.3 (13) | 2 | 2.0 | 0% / 0% |
| 5 | 605 | Easy | Satisfaction | — | 89 | 68 | 33 / 0 | 95% / 100% | 100% | 0% | 2.0 (11) | 1 | 1.0 | 0% / 0% |
| 6 | 606 | Normal | GravityRescue | đã chỉnh | 23 → 66 | 46 → 47 | 60 → 49 / 1 → 0 | 61% → 60% / 100% → 94% | 0% → 41% | 39% → 40% | 2.1 → 2.7 (11 → 14) | 2 | 2.0 → 2.6 | 0% / 0% |
| 7 | 607 | Easy | Tension | — | 83 | 80 | 37 / 63 | 94% / 100% | 45% | 2% | 2.2 (12) | 1 | 2.1 | 100% / 2% |
| 8 | 608 | Hard | Tension | đã chỉnh | 42 → 67 | 67 → 69 | 63 / 65 → 63 | 50% → 53% / 83% → 100% | 0% → 99% | 42% → 12% | 3.4 → 2.3 (17 → 13) | 1 | 1.0 | 100% / 27% → 12% |
| 9 | 609 | Easy | Relief | đã chỉnh | 78 → 95 | 65 → 67 | 6 → 8 / 0 | 99% / 100% | 41% → 95% | 1% | 3.8 → 2.7 (20 → 14) | 2,3 → 2 | 2.7 → 2.1 | 0% / 0% |
| 10 | 610 | Normal | Achievement | — | 55 | 45 | 53 / 34 | 79% / 100% | 36% | 19% | 3.9 (20) | 3 | 3.1 | 1% / 3% |
| 11 | 611 | Easy | Novelty | đã chỉnh | 86 → 98 | 55 → 62 | 42 → 43 / 16 → 17 | 89% / 100% | 51% | 10% → 1% | 2.1 → 3.0 (13 → 16) | 2 | 2.1 | 0% → 1% / 94% |
| 12 | 612 | Normal | Preparation | đã chỉnh | 57 → 79 | 45 → 50 | 57 → 52 / 1 → 13 | 58% / 100% | 61% | 5% | 2.9 → 3.3 (17 → 20) | 1,2 | 1.0 | 2% → 0% / 0% → 52% |
| 13 | 613 | Normal | Achievement | đã chỉnh | 75 → 90 | 46 → 57 | 51 → 52 / 19 → 33 | 66% → 65% / 99% | 78% → 99% | 14% | 3.6 → 3.9 (18 → 19) | 1 | 1.3 → 1.6 | 0% → 22% / 11% → 76% |
| 14 | 614 | Easy | Relief | đã chỉnh | 82 → 90 | 70 → 74 | 19 → 17 / 0 | 97% / 100% | 95% → 96% | 3% → 0% | 2.1 (12 → 11) | 1 | 1.1 | 0% / 0% |
| 15 | 615 | Normal | Territory | đã chỉnh | 66 → 83 | 70 → 77 | 52 / 49 → 47 | 76% → 69% / 87% → 96% | 99% | 15% → 20% | 3.5 → 3.6 (17 → 18) | 1 | 1.0 | 33% → 31% / 6% → 46% |
| 16 | 616 | Hard | CriticalRescue | đã chỉnh | 80 → 90 | 67 → 68 | 72 → 73 / 63 | 42% → 38% / 96% → 92% | 69% | 32% → 37% | 3.3 → 3.7 (19 → 20) | 1,2 | 1.6 | 100% / 6% → 70% |
| 17 | 617 | Easy | Release | đã chỉnh | 73 → 99 | 68 → 72 | 32 → 26 / 0 | 90% → 92% / 100% → 96% | 50% → 97% | 8% → 0% | 3.8 → 3.0 (18 → 15) | 2 → 1 | 2.0 → 1.1 | 1% → 0% / 0% |
| 18 | 618 | Normal | Competition | đã chỉnh | 59 → 80 | 60 → 71 | 56 → 53 / 40 → 47 | 62% → 58% / 100% | 97% | 36% → 11% | 2.5 → 4.0 (13 → 21) | 1 | 1.0 | 32% → 37% / 10% → 87% |
| 19 | 619 | Normal | Tension | — | 62 | 53 | 53 / 51 | 69% / 100% | 62% | 20% | 2.8 (14) | 1 | 1.6 | 20% / 14% |
| 20 | 620 | SuperHard | Climax | đã chỉnh | 77 → 92 | 53 → 56 | 83 → 80 / 72 → 64 | 21% → 24% / 78% | 44% → 77% | 20% → 11% | 3.6 → 3.5 (19) | 2,3 | 2.0 → 2.2 | 100% / 7% → 85% |

### Scale V5.2 21–50 (experimental)

| # | ID | Lớp | Intent | Thay đổi | Experience | Quality | D / T | Casual / Skilled | Lựa chọn List–SALE | Kẹt board | Nước TB (giây) | Ngưỡng SALE | Đến SALE (nước) | Near-loss / Comeback |
|---:|---:|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 21 | 721 | Easy | Reward | đã chỉnh | 84 → 97 | 68 → 73 | 15 → 13 / 0 | 97% → 98% / 100% | 53% | 2% → 0% | 2.2 → 3.2 (12 → 16) | 2 | 2.0 | 0% / 0% |
| 22 | 722 | Normal | Competition | đã chỉnh | 22 → 72 | 43 → 59 | 51 → 54 / 2 → 13 | 61% → 60% / 100% | 0% → 97% | 39% → 7% | 2.3 → 2.2 (13 → 12) | 1 | 1.0 | 0% → 2% / 39% → 49% |
| 23 | 723 | Normal | GravityRescue | đã chỉnh | 47 → 84 | 74 → 73 | 64 / 63 | 73% → 70% / 100% | 0% → 44% | 5% → 9% | 2.7 → 3.5 (13 → 17) | 1 | 1.0 → 1.8 | 100% / 2% |
| 24 | 724 | Hard | CriticalRescue | đã chỉnh | 23 → 79 | 68 → 65 | 72 → 67 / 66 → 63 | 51% → 49% / 100% → 90% | 0% → 99% | 44% → 45% | 2.1 → 3.4 (12 → 17) | 1 | 1.0 | 100% / 2% → 1% |
| 25 | 725 | Easy | Relief | đã chỉnh | 74 → 94 | 67 → 70 | 29 → 28 / 0 | 89% → 87% / 100% | 70% → 84% | 11% → 5% | 2.3 → 3.0 (12 → 16) | 2 | 2.2 → 2.4 | 0% / 1% |
| 26 | 726 | Normal | Preparation | đã chỉnh | 67 → 80 | 48 → 57 | 50 / 1 → 2 | 72% → 63% / 100% | 71% → 97% | 13% → 1% | 2.8 → 2.4 (17 → 16) | 1,2 | 1.0 | 2% / 4% → 67% |
| 27 | 727 | Normal | Tension | đã chỉnh | 69 → 86 | 72 | 60 → 58 / 78 | 60% → 59% / 90% → 94% | 99% → 98% | 38% | 2.3 → 2.8 (13 → 15) | 1 | 1.0 | 100% / 5% → 26% |
| 28 | 728 | Easy | Satisfaction | đã chỉnh | 57 → 98 | 69 → 70 | 30 → 26 / 1 → 0 | 83% → 95% / 100% | 16% → 51% | 17% → 0% | 2.5 → 2.0 (13 → 15) | 2 → 1,2 | 2.0 → 1.0 | 0% / 23% → 7% |
| 29 | 729 | Normal | Territory | — | 69 | 76 | 52 / 64 | 74% / 85% | 99% | 16% | 3.5 (17) | 1 | 1.0 | 100% / 5% |
| 30 | 730 | Hard | CriticalRescue | đã chỉnh | 68 → 79 | 44 → 49 | 62 → 63 / 4 → 12 | 43% → 39% / 83% → 80% | 51% → 64% | 36% → 15% | 3.0 → 3.2 (17) | 1,2 | 1.0 | 1% → 8% / 30% → 6% |
| 31 | 731 | Easy | Release | — | 87 | 70 | 24 / 0 | 98% / 100% | 100% | 1% | 2.0 (11) | 1 | 1.0 | 0% / 0% |
| 32 | 732 | Normal | Achievement | đã chỉnh | 49 → 72 | 42 → 37 | 50 → 49 / 1 → 0 | 77% → 73% / 100% → 96% | 51% | 22% → 2% | 3.0 → 2.8 (15) | 2 | 2.0 | 0% / 0% → 2% |
| 33 | 733 | Normal | Rescue | — | 71 | 71 | 62 / 60 | 64% / 100% | 94% | 36% | 3.8 (19) | 1 | 1.1 | 25% / 42% |
| 34 | 734 | Hard | CriticalRescue | — | 68 | 42 | 64 / 2 | 55% / 100% | 43% | 10% | 2.8 (16) | 1,2 | 1.6 | 2% / 11% |
| 35 | 735 | Easy | Relief | đã chỉnh | 76 → 96 | 73 | 14 → 13 / 0 → 1 | 96% → 98% / 100% | 98% → 87% | 4% → 1% | 3.3 → 4.0 (16 → 22) | 1 → 2,3 | 1.0 → 2.2 | 0% / 7% → 98% |
| 36 | 736 | Normal | Competition | đã chỉnh | 47 → 78 | 50 → 54 | 62 → 59 / 12 → 16 | 61% → 58% / 100% | 51% → 83% | 37% → 23% | 2.5 → 3.8 (13 → 19) | 2 | 2.0 → 2.4 | 0% → 5% / 2% → 62% |
| 37 | 737 | Easy | Satisfaction | đã chỉnh | 77 → 95 | 69 → 75 | 21 → 22 / 1 | 95% → 97% / 100% | 49% → 52% | 5% → 2% | 2.1 → 3.0 (11 → 15) | 2 | 2.0 | 2% → 0% / 0% → 1% |
| 38 | 738 | Normal | Preparation | đã chỉnh | 55 → 77 | 42 → 56 | 54 → 51 / 1 → 14 | 57% → 58% / 100% → 86% | 1% → 40% | 5% → 6% | 3.2 → 3.6 (15 → 18) | 2 | 2.6 | 1% → 2% / 2% → 38% |
| 39 | 739 | SuperHard | Climax | đã chỉnh | 53 → 92 | 53 → 58 | 84 → 83 / 75 | 28% → 24% / 80% → 84% | 0% → 65% | 61% → 25% | 4.5 → 3.5 (24 → 21) | 1,2 | 1.0 | 100% / 15% → 100% |
| 40 | 740 | Easy | Relief | đã chỉnh | 83 → 99 | 66 → 71 | 25 → 20 / 0 | 92% → 98% / 100% | 97% → 95% | 3% → 0% | 2.1 (12 → 11) | 2 | 2.1 → 2.0 | 0% / 0% |
| 41 | 741 | Normal | Tension | đã chỉnh | 39 → 71 | 70 → 75 | 62 → 57 / 78 | 72% → 78% / 100% | 0% → 51% | 21% → 19% | 2.6 (14) | 2 | 2.0 | 100% / 5% → 31% |
| 42 | 742 | Normal | Competition | — | 71 | 57 | 50 / 4 | 58% / 91% | 38% | 40% | 4.8 (27) | 1,2 | 1.8 | 3% / 61% |
| 43 | 743 | Normal | GravityRescue | đã chỉnh | 40 → 82 | 81 → 79 | 57 → 53 / 60 → 65 | 68% → 60% / 100% | 0% → 98% | 26% → 3% | 3.7 → 3.1 (19 → 16) | 1 | 1.0 → 1.1 | 53% → 100% / 95% → 82% |
| 44 | 744 | Hard | CriticalRescue | đã chỉnh | 45 → 68 | 57 → 61 | 66 → 67 / 29 → 44 | 47% / 84% → 98% | 0% → 37% | 44% → 35% | 3.7 → 4.9 (19 → 23) | 1 → 2 | 1.0 → 2.5 | 37% → 40% / 43% → 39% |
| 45 | 745 | Easy | Relief | đã chỉnh | 78 → 93 | 73 → 76 | 44 → 45 / 34 | 83% → 90% / 100% | 52% | 17% → 4% | 3.1 → 3.0 (15 → 14) | 2 | 2.0 | 2% → 4% / 7% → 3% |
| 46 | 746 | Normal | Preparation | đã chỉnh | 45 → 72 | 47 → 54 | 52 → 49 / 0 | 61% / 100% | 61% → 97% | 39% → 3% | 2.9 → 2.8 (18 → 17) | 1,2 | 1.0 | 0% / 0% → 1% |
| 47 | 747 | Easy | Satisfaction | đã chỉnh | 88 → 94 | 71 → 74 | 16 / 16 | 98% → 96% / 100% | 95% | 1% → 0% | 2.1 (12) | 1 | 2.1 → 2.0 | 0% → 2% / 0% → 2% |
| 48 | 748 | Normal | Competition | đã chỉnh | 23 → 80 | 61 → 65 | 56 → 50 / 30 → 44 | 62% → 69% / 100% | 0% → 99% | 34% → 11% | 2.3 → 3.1 (12 → 16) | 1 | 1.0 | 3% → 36% / 23% → 39% |
| 49 | 749 | Hard | CriticalRescue | đã chỉnh | 41 → 88 | 68 → 66 | 71 → 69 / 63 → 60 | 41% → 37% / 100% → 80% | 1% → 48% | 32% → 16% | 3.1 → 3.3 (17 → 19) | 1,2 | 1.0 | 100% → 92% / 32% → 56% |
| 50 | 750 | SuperHard | Achievement | đã chỉnh | 70 → 90 | 55 → 54 | 86 / 59 → 72 | 21% → 25% / 63% → 80% | 50% → 51% | 75% → 2% | 3.5 → 3.3 (20 → 19) | 1,2 | 1.0 | 43% → 91% / 34% → 83% |

### Tổng hợp mọi level có FLASH SALE (Level 4 trở đi, 3 catalog)

| Chỉ số | Trước | Sau | Easy trước → sau | Normal trước → sau | Hard trước → sau | SuperHard trước → sau |
|---|---|---|---|---|---|---|
| Experience (0–100) | 64.4 | 83.0 | 79.3 → 92.6 | 53.6 → 74.3 | 54.3 → 79.5 | 66.4 → 91.2 |
| Quality | 61.6 | 65.0 | 67.0 → 70.6 | 57.7 → 61.9 | 61.1 → 61.9 | 53.6 → 55.9 |
| Casual win | 74% | 74% | 93% → 95% | 69% → 69% | 49% → 47% | 23% → 24% |
| Skilled win | 97% | 97% | 100% → 100% | 98% → 97% | 91% → 92% | 74% → 81% |
| Random | 26% | 21% | 46% → 38% | 14% → 12% | 13% → 6% | 5% → 2% |
| Ưu tiên Shopping List | 90% | 87% | 100% → 100% | 95% → 94% | 68% → 57% | 15% → 17% |
| Ưu tiên SALE | 81% | 74% | 100% → 96% | 85% → 75% | 41% → 32% | 15% → 8% |
| Ưu tiên cứu hàng | 96% | 98% | 100% → 100% | 98% → 97% | 86% → 97% | 80% → 92% |
| Nhìn trước 2 nước | 100% | 100% | 100% → 100% | 100% → 100% | 100% → 100% | 100% → 100% |
| Số nước trung bình (Casual) | 2.87 | 3.00 | 2.52 → 2.53 | 2.99 → 3.27 | 3.18 → 3.33 | 3.86 → 3.42 |
| Thời lượng ước tính (giây) | 15.2 | 16.0 | 13.3 → 13.6 | 15.7 → 17.1 | 17.3 → 17.9 | 21.2 → 19.7 |
| Tỷ lệ kích hoạt SALE | 100% | 100% | 100% → 100% | 100% → 100% | 100% → 99% | 100% → 100% |
| Số nước tới đợt SALE đầu | 1.57 | 1.59 | 1.79 → 1.70 | 1.51 → 1.56 | 1.21 → 1.43 | 1.35 → 1.39 |
| Thắng khi đã kích hoạt SALE | 74% | 74% | 94% → 95% | 70% → 69% | 49% → 48% | 23% → 24% |
| Thắng không qua SALE | 0% | 0% | 0% → 0% | 0% → 0% | 0% → 0% | 0% → 0% |
| Lựa chọn List–SALE thật | 50% | 72% | 68% → 76% | 46% → 75% | 22% → 58% | 31% → 64% |
| Lựa chọn có hệ quả | 24% | 59% | 9% → 39% | 37% → 73% | 23% → 69% | 43% → 65% |
| Số nước hợp lệ / trạng thái | 5.7 | 5.7 | 6.0 → 5.9 | 5.4 → 5.5 | 5.9 → 5.6 | 4.7 → 5.3 |
| Số nước còn thắng / trạng thái | 3.6 | 3.7 | 4.9 → 4.8 | 3.1 → 3.2 | 2.5 → 2.5 | 1.7 → 2.0 |
| Kẹt board (deadlock) | 18% | 10% | 5% → 1% | 22% → 14% | 33% → 21% | 52% → 13% |
| Không thể tích SALE khi cần | 0% | 0% | 0% → 0% | 0% → 0% | 0% → 0% | 0% → 0% |
| Nước chỉ để tích SALE | 9% | 6% | 6% → 2% | 10% → 6% | 13% → 16% | 19% → 15% |
| Nước vô ích | 9% | 5% | 4% → 3% | 10% → 7% | 22% → 7% | 14% → 3% |
| Nước tích bắt buộc tối thiểu | 0.08 | 0.09 | 0.04 → 0.00 | 0.07 → 0.04 | 0.11 → 0.33 | 0.33 → 0.67 |
| Near-loss | 28% | 31% | 4% → 4% | 29% → 35% | 71% → 71% | 81% → 97% |
| Near-loss lật lại | 34% | 38% | 16% → 19% | 49% → 53% | 44% → 51% | 31% → 24% |
| Bị Rival lấy hàng cần | 12% | 28% | 6% → 11% | 13% → 31% | 25% → 44% | 19% → 89% |
| Comeback sau khi mất hàng | 14% | 26% | 13% → 19% | 16% → 31% | 10% → 30% | 3% → 22% |
| Khoảng cách kỹ năng (Skilled − Random) | 71% | 76% | 54% → 62% | 84% → 85% | 79% → 87% | 68% → 78% |

Số level: 64 (Easy 25, Normal 27, Hard 9, SuperHard 3). Gate trượt trước: 17, sau: 0.

### Production Level 1–10 (onboarding, retention)

| # | Lớp | Casual win | Nước TB | Thời lượng (giây) | Kẹt board | Lựa chọn List–SALE | Experience |
|---:|---|---|---|---|---|---|---|
| 1 | Easy | 100% → 100% | 1.2 → 1.2 | 5 → 5 | 0% → 0% | — | 85 → 85 |
| 2 | Easy | 89% → 89% | 3.2 → 3.2 | 14 → 14 | 11% → 11% | — | 83 → 83 |
| 3 | Normal | 95% → 95% | 1.3 → 1.3 | 5 → 5 | 1% → 1% | — | 58 → 58 |
| 4 | Easy | 97% → 96% | 3.0 → 2.3 | 15 → 12 | 3% → 1% | 2% → 98% | 63 → 95 |
| 5 | Easy | 99% → 99% | 2.1 → 2.1 | 12 → 12 | 1% → 1% | 52% → 52% | 85 → 85 |
| 6 | Easy | 80% → 80% | 2.5 → 2.5 | 13 → 13 | 1% → 1% | 99% → 99% | 87 → 87 |
| 7 | Normal | 73% → 92% | 2.3 → 2.9 | 13 → 16 | 16% → 2% | 0% → 97% | 38 → 79 |
| 8 | Normal | 80% → 80% | 2.7 → 2.7 | 14 → 14 | 2% → 2% | 42% → 42% | 81 → 81 |
| 9 | Easy | 92% → 98% | 2.9 → 3.0 | 14 → 15 | 5% → 1% | 99% → 53% | 78 → 97 |
| 10 | Normal | 69% → 83% | 4.0 → 4.3 | 20 → 21 | 30% → 16% | 49% → 51% | 66 → 72 |

### Tương quan biến thiết kế ↔ trải nghiệm (Pearson, 64 level có SALE sau cân bằng)

| Biến | Lựa chọn List–SALE | Kẹt board | Số nước TB | Casual win | Nước tới SALE | Near-loss | Experience |
|---|---:|---:|---:|---:|---:|---:|---:|
| Kích thước board | -0.12 | 0.06 | 0.11 | -0.05 | 0.21 | 0.12 | -0.20 |
| Số loại sản phẩm | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 |
| Số món trong Shopping List | -0.04 | 0.10 | 0.25 | -0.01 | 0.05 | 0.08 | -0.03 |
| Tỷ lệ hàng mục tiêu trên board | 0.40 | 0.20 | 0.07 | 0.01 | -0.13 | 0.07 | -0.04 |
| Ngưỡng năng lượng đợt đầu | -0.44 | -0.04 | 0.12 | 0.23 | 0.85 | -0.19 | 0.05 |
| Số đợt SALE | -0.23 | 0.06 | 0.22 | -0.49 | -0.28 | 0.12 | -0.01 |
| Số món được nạp | -0.29 | -0.13 | 0.14 | -0.16 | 0.00 | -0.10 | 0.04 |
| Số Rival event | -0.01 | 0.43 | 0.58 | -0.61 | -0.12 | 0.34 | -0.33 |
| Số nước tối thiểu | -0.19 | 0.45 | 0.73 | -0.74 | 0.03 | 0.52 | -0.18 |

## 5. Design intent và giải thích độ khó

### Production Level 1–10 (onboarding, retention)

Thứ tự lớp: Easy, Easy, Normal, Easy, Easy, Easy, Normal, Normal, Easy, Normal.
- Không có Hard trong 10 level đầu.
- Không có hai level khó liên tiếp.
- Mechanic mới luôn xuất hiện ở level Easy: FLASH SALE ở #4, Gravity Rescue ở #6.

| # | Level | Intent | Thay đổi | Giải thích |
|---:|---|---|---|---|
| 1 | L1 First Shopping | Teaching | giữ | Level đã duyệt. Board 4×4, một loại hàng; dạy swap và match. |
| 2 | L2 Shopping Rival | Surprise | giữ | Level đã duyệt. Rival theo lượt xuất hiện lần đầu. Comeback 93%: mất hàng vẫn thắng lại được. |
| 3 | L3 Grab It First | Rescue | giữ | Level đã duyệt. Vùng đỏ đếm ngược 2 nước; dạy cứu hàng bằng gravity. |
| 4 | L504 IntroSale | IntroSale | chỉnh | **Trước:** ngưỡng 2 điểm, mục tiêu M9+C2+T2; lựa chọn List–SALE 2%, gần như chỉ có một hướng đi. **Sau:** ngưỡng 1 điểm, mục tiêu M9+C1+T1, một đợt 4 M vào cột 4. Nước đầu đã có thể tích SALE, nên luật "ghép món ngoài danh sách hoặc món đã đủ thì nạp SALE" được dạy ngay. SALE đến sau trung bình 1,1 nước, lựa chọn 98%, Casual 96%, kẹt 1%. |
| 5 | L505 Satisfaction | Satisfaction | giữ | Ví dụ luật trong test và tài liệu: lần ghép hoàn thành C không tích; hai nước chỉ được một điểm. Casual 99%. |
| 6 | L506 GravityRescue | GravityRescue | giữ | Rival theo lượt và cứu hàng. Lựa chọn 99%, Casual 80%. Không có bản thay thế tốt hơn rõ rệt. |
| 7 | L507 Tension | Tension | chỉnh | **Trước:** mục tiêu chỉ có T10, nên mọi nước tích cũng là nước thu T; lựa chọn 0%, Casual 73%, kẹt 16%. **Sau:** mục tiêu T10+E7, vùng đỏ dời xuống một hàng, đợt nạp có thêm một M. Người chơi phải chọn giữa thu T trong vùng đỏ và tích SALE. Lựa chọn 97%, Casual 92%, kẹt 2%; near-loss vẫn 100%, giữ cảm giác căng. |
| 8 | L508 GravityRescue | GravityRescue | giữ | Level đầu tiên mà bot "ưu tiên SALE" thua: phải cân nhắc khi nào tích. Casual 80%. |
| 9 | L509 Relief | Relief | chỉnh | Nghỉ sau hai level Normal. **Trước:** M6+C3, một đợt. **Sau:** M9, hai đợt ngưỡng 2 (c2 MMM, c4 MCM). Experience 78 → 97, Casual 92 → 98%, kẹt 5 → 1%. Lựa chọn 99 → 53%, vẫn rõ. |
| 10 | L510 Achievement | Achievement | chỉnh | Kết chặng đầu. **Trước:** ngưỡng 3 làm SALE đến muộn (3,1 nước), kẹt 30%, Casual 69%. **Sau:** Rival công bố ở lượt 1 và đếm 1 nước; ngưỡng 2 với hai cột T lớn; mục tiêu E7+T13. Casual 83%, kẹt 16%, near-loss 1 → 47%, comeback 14 → 24%: thắng sát nút có chủ đích. |

Level 1–3 vẫn ngắn (1–3 nước). Đó là level đã duyệt; không kéo dài để tăng số liệu.

### Level 11 trở đi

Mỗi dòng gồm: vai trò trong nhịp, mục tiêu và SALE sau cân bằng, rồi lý do độ khó, rút từ số đo. SALE ghi theo dạng `ngưỡng:cột+hàng`.

**Production**

- #11 L511 Easy · Novelty: nghỉ, củng cố kỹ năng. Mục tiêu E6+M8, SALE 1:c2MMMMM. Độ khó: Rival theo thời gian, ít nhất 3 nước; Casual 95%, Skilled 100%.
- #12 L512 Easy · Satisfaction: nghỉ, củng cố kỹ năng. Mục tiêu M9, SALE 1:c3MMMM,c5EM. Độ khó: Rival theo lượt, ít nhất 2 nước; Casual 93%, Skilled 100%.
- #13 L513 Normal · Preparation: áp lực vừa, một lựa chọn chính. Mục tiêu M11, SALE 1:c2TT,c3MMM;2:c2MCMM. Độ khó: Rival theo lượt, ít nhất 3 nước; Casual 87%, Skilled 100%.
- #14 L514 Easy · Release: nghỉ, củng cố kỹ năng. Mục tiêu C9+E3, SALE 1:c2CC,c3CCC. Độ khó: không Rival, ít nhất 2 nước; Casual 99%, Skilled 100%.
- #15 L515 Normal · Territory: áp lực vừa, một lựa chọn chính. Mục tiêu C12+M6, SALE 1:c1CCCC,c3MCEC. Độ khó: Rival theo lượt, ít nhất 3 nước; Casual 85%, Skilled 100%.
- #16 L516 Easy · Satisfaction: nghỉ, củng cố kỹ năng. Mục tiêu T12, SALE 2:c4TTTT,c5TTTC. Độ khó: Rival theo lượt, ít nhất 2 nước; Casual 99%, Skilled 100%.
- #17 L517 Hard · CriticalRescue: đỉnh căng thẳng, phải tính trước. Mục tiêu C11+T5, SALE 2:c3CCCCC,c4CCC. Độ khó: Rival theo lượt, ít nhất 4 nước, ưu tiên SALE mù quáng thua, chỉ gom danh sách thì thua, dễ kẹt board nếu đi ẩu (18%); Casual 42%, Skilled 92%.
- #18 L518 Easy · Relief: nghỉ, củng cố kỹ năng. Mục tiêu T13, SALE 2:c2TTTTT,c3TTTT. Độ khó: không Rival, ít nhất 2 nước; Casual 96%, Skilled 100%.
- #19 L519 Normal · Competition: áp lực vừa, một lựa chọn chính. Mục tiêu T10+M3, SALE 1:c4T,c5TT. Độ khó: Rival theo lượt, ít nhất 3 nước; Casual 79%, Skilled 86%.
- #20 L520 Hard · CriticalRescue: đỉnh căng thẳng, phải tính trước. Mục tiêu C13, SALE 1:c4MC;2:c1CCCC,c5CCM. Độ khó: Rival theo lượt, ít nhất 4 nước, ưu tiên SALE mù quáng thua; Casual 64%, Skilled 100%.

**Balanced**

- #11 L611 Easy · Novelty: nghỉ, củng cố kỹ năng. Mục tiêu E14, SALE 2:c2EEEEE,c5EETE. Độ khó: Rival theo thời gian, ít nhất 3 nước; Casual 89%, Skilled 100%.
- #12 L612 Normal · Preparation: áp lực vừa, một lựa chọn chính. Mục tiêu C12+M5, SALE 1:c3CCCCME;2:c3CCMCCM. Độ khó: Rival theo lượt, ít nhất 3 nước; Casual 58%, Skilled 100%.
- #13 L613 Normal · Achievement: áp lực vừa, một lựa chọn chính. Mục tiêu C7+T5+M4, SALE 1:c5CCM. Độ khó: 2 Rival event theo thời gian, ít nhất 4 nước; Casual 65%, Skilled 99%.
- #14 L614 Easy · Relief: nghỉ, củng cố kỹ năng. Mục tiêu M10+T7, SALE 1:c3MTM,c5MMMM. Độ khó: không Rival, ít nhất 2 nước; Casual 97%, Skilled 100%.
- #15 L615 Normal · Territory: áp lực vừa, một lựa chọn chính. Mục tiêu T9+E7, SALE 1:c3ETE. Độ khó: 2 Rival event theo lượt, ít nhất 3 nước, dễ kẹt board nếu đi ẩu (20%); Casual 69%, Skilled 96%.
- #16 L616 Hard · CriticalRescue: đỉnh căng thẳng, phải tính trước. Mục tiêu C11+E4, SALE 1:c4CMET,c5CC;2:c5CC. Độ khó: Rival theo lượt, ít nhất 4 nước, ưu tiên SALE mù quáng thua, dễ kẹt board nếu đi ẩu (37%); Casual 38%, Skilled 92%.
- #17 L617 Easy · Release: nghỉ, củng cố kỹ năng. Mục tiêu M9+C3, SALE 1:c4EMMM. Độ khó: không Rival, ít nhất 3 nước; Casual 92%, Skilled 96%.
- #18 L618 Normal · Competition: áp lực vừa, một lựa chọn chính. Mục tiêu M9+E3, SALE 1:c3CMMM,c5MM. Độ khó: 2 Rival event theo thời gian, ít nhất 4 nước; Casual 58%, Skilled 100%.
- #19 L619 Normal · Tension: áp lực vừa, một lựa chọn chính. Mục tiêu C7, SALE 1:c4CCCC. Độ khó: Rival theo thời gian, ít nhất 2 nước, dễ kẹt board nếu đi ẩu (20%); Casual 69%, Skilled 100%.
- #20 L620 SuperHard · Climax: cao trào của chặng. Mục tiêu M11+C1, SALE 2:c2TT,c3MMM;3:c2TCMM. Độ khó: 2 Rival event theo lượt, ít nhất 5 nước, ưu tiên SALE mù quáng thua; Casual 24%, Skilled 78%.

**Scale**

- #21 L721 Easy · Reward: nghỉ, củng cố kỹ năng. Mục tiêu C6+E6, SALE 2:c3ECCC. Độ khó: không Rival, ít nhất 2 nước; Casual 98%, Skilled 100%.
- #22 L722 Normal · Competition: áp lực vừa, một lựa chọn chính. Mục tiêu C6+M1+T2, SALE 1:c2MCCM. Độ khó: Rival theo lượt, ít nhất 2 nước; Casual 60%, Skilled 100%.
- #23 L723 Normal · GravityRescue: áp lực vừa, một lựa chọn chính. Mục tiêu E9+T4, SALE 1:c2M,c4EEME. Độ khó: Rival theo lượt, ít nhất 4 nước, ưu tiên SALE mù quáng thua; Casual 70%, Skilled 100%.
- #24 L724 Hard · CriticalRescue: đỉnh căng thẳng, phải tính trước. Mục tiêu C6+M6+T4, SALE 1:c3CMC,c4CCT. Độ khó: Rival theo lượt, ít nhất 4 nước, ưu tiên SALE mù quáng thua, chỉ gom danh sách thì thua, dễ kẹt board nếu đi ẩu (45%); Casual 49%, Skilled 90%.
- #25 L725 Easy · Relief: nghỉ, củng cố kỹ năng. Mục tiêu E11+T3, SALE 2:c1EEEE,c5T. Độ khó: Rival theo lượt, ít nhất 3 nước; Casual 87%, Skilled 100%.
- #26 L726 Normal · Preparation: áp lực vừa, một lựa chọn chính. Mục tiêu C14, SALE 1:c1CCCCE;2:c1CCCCME,c3TTEETC. Độ khó: Rival theo lượt, ít nhất 2 nước; Casual 63%, Skilled 100%.
- #27 L727 Normal · Tension: áp lực vừa, một lựa chọn chính. Mục tiêu C6+E3+T6, SALE 1:c5CC. Độ khó: Rival theo thời gian, ít nhất 3 nước, dễ kẹt board nếu đi ẩu (38%); Casual 59%, Skilled 94%.
- #28 L728 Easy · Satisfaction: nghỉ, củng cố kỹ năng. Mục tiêu M15, SALE 1:c3MM,c4TMMMM;2:c3MME,c4MMMM. Độ khó: Rival theo lượt, ít nhất 2 nước; Casual 95%, Skilled 100%.
- #29 L729 Normal · Territory: áp lực vừa, một lựa chọn chính. Mục tiêu T9, SALE 1:c3ETC. Độ khó: 2 Rival event theo lượt, ít nhất 3 nước, dễ kẹt board nếu đi ẩu (16%); Casual 74%, Skilled 85%.
- #30 L730 Hard · CriticalRescue: đỉnh căng thẳng, phải tính trước. Mục tiêu M11+C2, SALE 1:c2TT,c3MMM;2:c2MCCMM. Độ khó: Rival theo lượt, ít nhất 3 nước, chỉ gom danh sách thì thua, dễ kẹt board nếu đi ẩu (15%); Casual 39%, Skilled 80%.
- #31 L731 Easy · Release: nghỉ, củng cố kỹ năng. Mục tiêu M3+E12, SALE 1:c4EEEE,c5EEE. Độ khó: không Rival, ít nhất 2 nước; Casual 98%, Skilled 100%.
- #32 L732 Normal · Achievement: áp lực vừa, một lựa chọn chính. Mục tiêu E9, SALE 2:c1EEEEEE,c5EECE. Độ khó: 2 Rival event theo lượt, ít nhất 3 nước; Casual 73%, Skilled 96%.
- #33 L733 Normal · Rescue: áp lực vừa, một lựa chọn chính. Mục tiêu C9+T5, SALE 1:c2TMCC. Độ khó: 2 Rival event theo thời gian, ít nhất 3 nước, dễ kẹt board nếu đi ẩu (36%); Casual 64%, Skilled 100%.
- #34 L734 Hard · CriticalRescue: đỉnh căng thẳng, phải tính trước. Mục tiêu C11, SALE 1:c3CE,c5CC;2:c5CC. Độ khó: Rival theo lượt, ít nhất 3 nước, ưu tiên SALE mù quáng thua; Casual 55%, Skilled 100%.
- #35 L735 Easy · Relief: nghỉ, củng cố kỹ năng. Mục tiêu C17+M3, SALE 2:c2MMC,c3CCC;3:c1CCCC,c2CCCC. Độ khó: Rival theo lượt, ít nhất 3 nước; Casual 98%, Skilled 100%.
- #36 L736 Normal · Competition: áp lực vừa, một lựa chọn chính. Mục tiêu E7+M3, SALE 2:c3ECTE. Độ khó: 2 Rival event theo lượt, ít nhất 4 nước, ưu tiên SALE mù quáng thua, dễ kẹt board nếu đi ẩu (23%); Casual 58%, Skilled 100%.
- #37 L737 Easy · Satisfaction: nghỉ, củng cố kỹ năng. Mục tiêu M10, SALE 2:c2MMM,c4M. Độ khó: Rival theo lượt, ít nhất 3 nước; Casual 97%, Skilled 100%.
- #38 L738 Normal · Preparation: áp lực vừa, một lựa chọn chính. Mục tiêu T9+M3, SALE 2:c1TTTT,c3ETC. Độ khó: Rival theo lượt, ít nhất 4 nước, ưu tiên SALE mù quáng thua; Casual 58%, Skilled 86%.
- #39 L739 SuperHard · Climax: cao trào của chặng. Mục tiêu M10+C5, SALE 1:c2M,c3MTM;2:c1MM,c3MMM. Độ khó: 2 Rival event theo lượt, ít nhất 4 nước, ưu tiên SALE mù quáng thua, chỉ gom danh sách thì thua, dễ kẹt board nếu đi ẩu (25%); Casual 24%, Skilled 84%.
- #40 L740 Easy · Relief: nghỉ, củng cố kỹ năng. Mục tiêu M13, SALE 2:c2MMMMMC. Độ khó: không Rival, ít nhất 2 nước; Casual 98%, Skilled 100%.
- #41 L741 Normal · Tension: áp lực vừa, một lựa chọn chính. Mục tiêu T10+C1, SALE 2:c1CT,c3TTTTT. Độ khó: Rival theo thời gian, ít nhất 2 nước, dễ kẹt board nếu đi ẩu (19%); Casual 78%, Skilled 100%.
- #42 L742 Normal · Competition: áp lực vừa, một lựa chọn chính. Mục tiêu E4+T13+M4, SALE 1:c2TT;2:c1TETTT,c2TTCT. Độ khó: 2 Rival event theo lượt, ít nhất 3 nước, ưu tiên SALE mù quáng thua, dễ kẹt board nếu đi ẩu (40%); Casual 58%, Skilled 91%.
- #43 L743 Normal · GravityRescue: áp lực vừa, một lựa chọn chính. Mục tiêu T8+E2, SALE 1:c4TTT,c5TM. Độ khó: Rival theo lượt, ít nhất 3 nước; Casual 60%, Skilled 100%.
- #44 L744 Hard · CriticalRescue: đỉnh căng thẳng, phải tính trước. Mục tiêu E9, SALE 2:c3MCEEE,c4MCEE. Độ khó: Rival theo lượt, ít nhất 4 nước, chỉ gom danh sách thì thua, dễ kẹt board nếu đi ẩu (35%); Casual 47%, Skilled 98%.
- #45 L745 Easy · Relief: nghỉ, củng cố kỹ năng. Mục tiêu T10, SALE 2:c2TETT,c3TT. Độ khó: Rival theo lượt, ít nhất 2 nước; Casual 90%, Skilled 100%.
- #46 L746 Normal · Preparation: áp lực vừa, một lựa chọn chính. Mục tiêu C12+M6, SALE 1:c3CCCCM;2:c3CCECCE. Độ khó: Rival theo lượt, ít nhất 3 nước; Casual 61%, Skilled 100%.
- #47 L747 Easy · Satisfaction: nghỉ, củng cố kỹ năng. Mục tiêu T12+C2, SALE 1:c1TTTTT,c4TT. Độ khó: Rival theo thời gian, ít nhất 2 nước, ưu tiên SALE mù quáng thua; Casual 96%, Skilled 100%.
- #48 L748 Normal · Competition: áp lực vừa, một lựa chọn chính. Mục tiêu C6+M2, SALE 1:c1C,c2CT. Độ khó: 2 Rival event theo thời gian, ít nhất 3 nước; Casual 69%, Skilled 100%.
- #49 L749 Hard · CriticalRescue: đỉnh căng thẳng, phải tính trước. Mục tiêu M11+E2, SALE 1:c2M,c3MTM;2:c1MM,c3MM. Độ khó: Rival theo lượt, ít nhất 4 nước, ưu tiên SALE mù quáng thua, chỉ gom danh sách thì thua, dễ kẹt board nếu đi ẩu (16%); Casual 37%, Skilled 80%.
- #50 L750 SuperHard · Achievement: cao trào của chặng. Mục tiêu E14, SALE 1:c2EE,c5EET;2:c4EECEE. Độ khó: 2 Rival event theo lượt, ít nhất 4 nước, ưu tiên SALE mù quáng thua, chỉ gom danh sách thì thua; Casual 25%, Skilled 80%.

## 6. Kết quả mô phỏng và kiểm thử

Chạy trên nhánh này, với dữ liệu cuối cùng, ngày 22/12/2026.

| Bộ kiểm thử | Kết quả |
|---|---|
| JS (Node 24): core, expanded-reference, bot-reference, mobile-layout-reference | PASS (458 assertion expanded, 200 ca layout) |
| JS: timed-rival | PASS, 239 assertion |
| JS: flash-sale | PASS, 11 305 assertion, 168 lượt chơi |
| JS: production-v5 | PASS, 2 446 assertion |
| JS: initial-board | PASS, 873 assertion, 108 level đầy hàng khi mở |
| JS: rival-retarget | PASS |
| `sync-unity-fixtures --check` | PASS, mirror Unity và fixture khớp nguồn |
| Unity 6000.0.80f1 batchmode, Expanded Unit Checks | PASS (exit 0) |
| — core | 28 303 assertion |
| — Generator V5 | 503 assertion |
| — V5.1 và V5.2 | Balanced, Scale, progression 1–50 |
| — Difficulty badge | 124 assertion |
| — Initial board | 1 294 assertion |
| — **Charge analysis (mới)** | 1 605 assertion, 64 level, 74 880 nước đối chiếu với runtime |
| — Rival countdown | 88 503 assertion |
| Mono (bộ C# giống CI .NET) | PASS, cùng các check trên |
| CI .NET 8 trên GitHub | xem kết quả trên commit merge |
| Play Mode smoke (Production và Candidate) | **Chưa qua, lỗi có sẵn trên main** (xem dưới) |

**Play Mode smoke:**
- Cả hai smoke trượt trên main `1eb1651` nguyên bản, chưa có thay đổi nào của nhánh này, ở bước thoát về Map: "exit did not return to level 4 Play" và "Back did not return to level 2 Play". Đây là luồng điều hướng UI, không phụ thuộc level data.
- Chạy thử một bản vá cục bộ, không commit, bỏ qua hai assert này: ứng dụng vẫn không quay lại màn chơi (timeout). Nhánh này không sửa UI. Lỗi cần được xử lý ở phía luồng Loading/Home.
- Các bước smoke phụ thuộc dữ liệu được `GeneratorV5Checks` kiểm tra lại trên cùng catalog, đều PASS:
  - đường Level 5 không tích khi hoàn thành món, hai nước một điểm, nạp bốn món;
  - Level 13 có hai đợt sau nước chỉ thu danh sách;
  - mọi đường thắng từ Level 4 có hàng nạp thực.

Mô phỏng: chỉ số của 108 level được tính bằng `v5charge` trên đồ thị trạng thái đầy đủ, trước và sau cân bằng (§4). Kẹt board, near-loss, comeback và RNG được định nghĩa ở §2.

## 7. Nghiên cứu biến thiết kế

Bảng tương quan Pearson trên 64 level có SALE sau cân bằng (cuối §4) cho thấy:

- **Số nước tối thiểu** là đòn bẩy độ khó mạnh nhất: Casual win −0,74, số nước +0,73, near-loss +0,52, kẹt board +0,45.
- **Số Rival event:** Casual win −0,61, số nước +0,58, kẹt board +0,43. Thêm Rival tăng áp lực, đổi lại tăng rủi ro kẹt; event thứ hai cần đi kèm đường phục hồi (comeback) đo được.
- **Ngưỡng năng lượng đợt đầu** quyết định thời điểm SALE (+0,85) và làm giảm lựa chọn (−0,44). Ngưỡng 1–2 điểm giữ được cả lựa chọn lẫn nhịp. Ngưỡng 3 làm SALE đến muộn và tăng kẹt, như L510 trước khi chỉnh.
- **Tỷ lệ hàng mục tiêu trên board** tăng lựa chọn List–SALE (+0,41), vì có nhiều món "đã đủ" để tích mà vẫn còn món cần thu.
  - Level chỉ có một loại mục tiêu thường không có lựa chọn: mọi nước tích cũng là nước thu.
  - Cách sửa hiệu quả nhất là thêm loại thứ hai, cỡ nhỏ, vào Shopping List (L507, L519, L608, L722, L724, L739...).
- **Số đợt SALE:** Casual win −0,49. Thêm đợt không làm level hay hơn; dùng nhiều đợt cho Preparation và Achievement.
- **Kích thước board** và **số món trong danh sách** tương quan yếu với trải nghiệm (|r| ≤ 0,25).
- **Số loại sản phẩm** bằng 4 ở mọi level, nên không đo được ảnh hưởng.

Không có công thức đơn biến. Cùng một vấn đề (thiếu lựa chọn), mỗi level được sửa bằng tổ hợp khác nhau:
- thêm một loại mục tiêu nhỏ;
- dời vùng đỏ;
- đổi thành phần đợt nạp;
- hạ ngưỡng.

Không level nào được sửa chỉ bằng cách hạ ngưỡng gate.

## 8. Vấn đề còn lại

1. **Level ngắn.**
   - Casual trung bình khoảng 3 nước (14–20 giây ước tính) cho level có SALE.
   - Mô hình "suy nghĩ 3,5 giây mỗi nước" chưa có dữ liệu người thật. Cần playtest để biết thời lượng thật và cảm nhận "quá ngắn" hay không.
   - Cố ý không kéo dài, theo yêu cầu "không độn thời lượng".
2. **Kẹt board** vẫn ≥ 30% ở một số level Normal và Hard, dù trung bình đã giảm (Hard 33 → 21%, Super Hard 52 → 13%):
   - L606 40%;
   - L616 37%;
   - L727 38%;
   - L724 45%;
   - L744 35%;
   - L742 40%, giữ nguyên.

   Kẹt board là cách thua chính của Casual ở các level này. Đề xuất cho vòng sau: thêm gate "agency", tức tỷ lệ thua vì kẹt trên tổng số thua.
3. **Skilled win giảm ở vài level** nhưng vẫn qua gate của intent:
   - L519 100 → 86%;
   - L738 100 → 86%;
   - L749 100 → 80%;
   - L724 100 → 90%.

   Bù lại các level này có lựa chọn và comeback rõ hơn. Cần owner xem L749 (Hard, Skilled 80%).
4. **Lựa chọn List–SALE giảm** ở L509 (99 → 53%) và L516 (91 → 54%). Hai level Easy này được đổi lấy ít kẹt hơn và nhịp gọn hơn; vẫn trên ngưỡng 10%.
5. **Pack FLASH SALE 301–317** không được cân bằng và trượt gate mới. Đây là pack kiểm thử, gồm ca kẹt cố ý 307, 308, 317 và ca không có SALE. Nó không thuộc run mặc định, không ghi đè catalog. Nếu dùng lại pack để chơi, cần chạy `v5tune` trên metadata riêng.
6. **Production chỉ có một level Rival theo thời gian** (#11). Tỷ lệ timed/turn giữ nguyên như main vì chế độ Rival là quyết định đã duyệt; Balanced và Scale có nhiều level timed hơn.
7. **Thời gian chạy `v5tune`:** khoảng 3 phút/lượt cho level 5×5; level lớn hoặc nhiều Rival chạm giới hạn 5–15 phút.
8. **Chưa playtest người thật.** Mọi tỷ lệ là của bot và mô hình người chơi. Nhãn lớp, Experience và thời lượng phải được kiểm lại bằng playtest, nhất là Level 1–10.
