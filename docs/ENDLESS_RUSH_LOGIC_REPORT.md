# Endless Rush: logic, test và cân bằng (28/12/2026)

Nhánh `feature/endless-rush-logic`, tạo từ commit contract `f88194b`. Trạng thái: đã tích hợp với `feature/endless-rush-visual` ngày 28/12/2026 (xem [visual và tích hợp](ENDLESS_RUSH_VISUAL.md)); tuning vẫn là **ĐỀ XUẤT** cho tới khi có playtest người thật.

## 1. File

| File | Vai trò |
|---|---|
| `Core/EndlessRush/EndlessRushRules.cs` | Tuning, công thức điểm, RNG cố định, luật board |
| `Core/EndlessRush/EndlessRushSession.cs` | Một ván chơi: `Current`, `TrySwap`, chuỗi frame |
| `Core/EndlessRush/EndlessRushBinding.cs` | Đăng ký `EndlessRushProvider.Create` trước scene đầu tiên |
| `Core/Checks/EndlessRushChecks.cs` | Unit test, chạy ở CI .NET và Unity Expanded Checks |
| `tools/endless-rush/` | Simulator |

Match, gravity và nước hợp lệ gọi thẳng `RuleEngine` của Campaign, không chép lại. Contract, UI, asset, luật Campaign, catalog và generator không đổi.

## 2. Luật của một nước hợp lệ

1. Swap, match, gravity, cascade của người chơi. Match đầu tiên cộng 1 năng lượng.
2. Raid đến hạn: lấy hàng còn ở đúng các ô đã công bố, bỏ qua ô trống.
3. FLASH SALE khi đủ 4 năng lượng, năng lượng về 0.
4. Board ổn định: giảm đếm ngược 2 → 1 hoặc công bố raid mới, rồi mới xét thua.

Chi tiết cho phía UI:

| Frame | Nội dung |
|---|---|
| `Swap` | Hai ô, theo thứ tự board |
| `Match` | Union các ô match. `Combo` = số wave của người chơi, 0 nếu do raid hoặc SALE gây ra |
| `Gravity` | Luôn theo sau `Match`. `Motions` From/To, `Cells` là các ô đích |
| `Raid` | Các món thật sự bị lấy. **`Cells` rỗng = người chơi cứu được hết** |
| `Sale` | Các ô thật sự được nạp |
| `Stable` | Frame cuối. Chỉ ở đây đếm ngược đổi số, raid mới xuất hiện và có lý do thua |

- Số đếm ngược và tọa độ giữ nguyên trong mọi frame trước `Raid` hoặc `Stable`.
- Chỉ chuỗi của chính người chơi được cộng điểm. Match do raid hoặc SALE gây ra không có điểm, không có năng lượng.
- `SoldOut`: không loại nào còn đủ 3 món. `NoMoves`: còn hàng nhưng không còn nước.
- Swap sai không đổi state, không đổi RNG, không có frame.
- Best Score: engine chỉ nhận `bestAtStart` và trả `BestScore`. UI lưu ở key riêng `rush.endless.best.v1`; engine không ghi gì.

## 3. Thông số đề xuất

| Thông số | Giá trị | Nguồn |
|---|---|---|
| Năng lượng mỗi SALE | 4 | Theo yêu cầu |
| Hàng mỗi SALE | 20, giảm 1 sau mỗi 4 đợt, thấp nhất 14 | **Đề xuất**, trong giới hạn "tối đa 20" |
| Món nạp về | Ngẫu nhiên đều, nhưng không tự tạo match | **Đề xuất** |
| Ô được nạp | Ô trống thấp nhất trước | **Đề xuất** |
| Raid | Tối đa 4 ô, không ô nào chạm nhau, kể cả góc | Theo yêu cầu |
| Nhịp raid | Rơi vào nước 10, 16, 22, 27, 32, 37, rồi mỗi 4 nước | **Đề xuất** |
| Điểm một wave | (10 mỗi món + 10 mỗi món từ món thứ tư) × số wave | **Đề xuất** |
| Hỗ trợ từ kỷ lục | 0% (OFF) | Theo yêu cầu |

Độ khó chỉ tăng theo số raid và số SALE đã qua. Nó không nhìn điểm, kỷ lục, loại hàng hay số nước còn lại; test xác nhận kỷ lục không làm ván chơi khác đi.

## 4. Vì sao chọn như vậy

Bot chỉ thấy những gì người chơi thấy. Số liệu dùng để so tuning, **không phải dự báo cho người thật**.

- **Casual**: thấy khoảng một nửa số match, chọn cái to nhất.
- **Planner**: cân giữa điểm, giữ hàng và nước kế tiếp.
- **Miser**: chỉ lo sống lâu, né combo.

**Nạp hàng không tự nổ.** Nạp ngẫu nhiên hoàn toàn thì 35–41% hàng mới biến mất ngay lúc rơi, và trung vị của Casual tụt từ 22 xuống 11 nước.

**SALE nhỏ dần.** Nếu luôn nạp 20 món, người né combo gần như không bao giờ thua: 87% ván Miser chạm trần đo 600 nước (khoảng 35 phút) và điểm gấp gần 4 lần Planner. Với 20 → 14, mọi ván đều kết thúc.

**Có combo mới được điểm cao.** Cùng một bot, tăng dần mức coi trọng việc giữ hàng (200 seed):

| Coi trọng giữ hàng | Không | Ít | Vừa | Khá | Nhiều | Tuyệt đối |
|---|---|---|---|---|---|---|
| Nước (trung vị) | 35 | 43 | 55 | 75 | 91 | 123 |
| Nước có combo | 24% | 22% | 18% | 12% | 8% | 2% |
| Điểm (trung vị) | 2.970 | 3.380 | 4.020 | **4.860** | 4.820 | 4.010 |

**Nhịp raid.** Chu kỳ 4 trùng nhịp SALE 4 nước, nên điểm bắt đầu quyết định raid rơi vào pha nào. Raid đầu ở nước 8 thì 32% ván Planner chết vì raid lấy mất nước cuối (raid rơi ngay trước SALE). Ở nước 10 chỉ 2%, và ván chết trước nước 8 của Casual giảm từ 26% (raid đầu ở nước 6) còn 13%. Đổi một trong ba số này thì phải đo lại.

**Điểm.** Hệ số bằng đúng số `COMBO xN` trên màn hình. So với tính phẳng 10 điểm mỗi món, Planner thắng Casual 93,6% thay vì 89,0% số cặp ván, và điểm dao động ít hơn (độ lệch trên trung bình của bot Careful 0,34 so với 0,44).

## 5. Kết quả mô phỏng với tuning đề xuất (1.000 seed mỗi bot)

Phút ước tính theo 3,5 giây mỗi nước (giả định, chưa đo người thật).

| | Casual | Careful | Planner | Miser |
|---|---|---|---|---|
| Nước p10 / p50 / p90 | 7 / 22 / 39 | 11 / 31 / 55 | 23 / 55 / 82 | 98 / 115 / 131 |
| Phút (trung vị) | 1,3 | 1,8 | 3,2 | 6,7 |
| Điểm p10 / p50 / p90 | 930 / 1.760 / 2.680 | 1.440 / 2.810 / 3.810 | 2.330 / 3.960 / 4.900 | 3.520 / 3.990 / 4.470 |
| SALE mỗi ván | 4,9 | 7,2 | 12,7 | 27,9 |
| Raid mỗi ván | 2,9 | 4,9 | 9,9 | 24,9 |
| Món bị lấy mỗi raid | 2,9 | 2,8 | 3,1 | 3,4 |
| Nước có combo ≥ x2 | 20,5% | 26,5% | 18,5% | 2,5% |
| Raid lấy mất nước cuối | 12,8% | 2,4% | 2,2% | 2,3% |
| Thua trước SALE đầu | 4,0% | 3,6% | 1,1% | 0% |

- **Lý do thua:** trên 97% là hết nước đi. 72–87% ván kết thúc khi đang có 3/4 năng lượng, tức thiếu đúng một nước.
- **Suýt thua mà thoát:** board chỉ còn một nước xảy ra 1,3–1,8 lần mỗi ván, 69–79% số lần đó vẫn sống. SALE cứu board đã hết nước trong 60% ván Casual và 92% ván Planner.
- **Phá kỷ lục khi chơi lại (Casual):** ván 2 là 50%, ván 3 là 36%, ván 4–6 khoảng 23%, ván 7–10 khoảng 13%.

## 6. Hỗ trợ từ kỷ lục cũ (đang OFF)

Đã có sẵn `HeadStartPercent`: ván mới bắt đầu với x% kỷ lục, hiện rõ trên điểm số, không đụng board hay RNG. Đo 150 người chơi × 10 ván:

| Casual | 0% | 10% | 20% |
|---|---|---|---|
| Phá kỷ lục ở ván 2 | 50% | 55% | 61% |
| Kỷ lục sau 10 ván | 2.800 | 3.035 | 3.350 |
| Phần thật sự kiếm được | 2.800 | 2.800 | 2.800 |

Kỷ lục phồng lên trong khi trình độ không đổi, và cộng dồn qua từng ván. Đề xuất giữ OFF; nếu muốn bật thì không quá 10%.

## 7. Kiểm chứng

| Kiểm tra | Kết quả |
|---|---|
| Endless Rush checks (Mono, Unity) | ĐẠT: 4.931 nước của 150 ván được dựng lại từng frame bằng bộ luật thứ hai viết riêng; 770 raid, 1.136 SALE, 211 lượt raid rồi SALE, 180 board hết nước được SALE cứu |
| Cố tình làm hỏng engine 9 kiểu | Bị bắt cả 9 |
| Unity Expanded Checks (gồm toàn bộ regression Campaign) | ĐẠT |
| 10 bộ test JavaScript, đồng bộ fixture | ĐẠT, fixture không đổi nội dung |
| Lời giải mẫu Campaign chạy lại sau các ván Endless | Giống hệt, vẫn thắng |
| Ghép thử với `feature/endless-rush-visual` (`cd45f40`), bản tạm, không commit | ĐẠT: ghép không xung đột; Play Mode chơi trọn 2 ván qua input của UI; hàng, dấu SOLD OUT, đếm ngược, kỷ lục và tiến độ Campaign đều khớp; smoke Campaign mặc định đạt |
| Biên dịch với .NET của Unity | Sạch; **chạy** trên .NET 8 do CI xác nhận (máy local chặn DLL vừa biên dịch) |

CHƯA KIỂM CHỨNG: máy thật, người chơi thật.

## 8. Giới hạn và điểm cần chủ dự án quyết

- **Ván của người chơi thường khá ngắn** (trung vị bot Casual khoảng 1,3 phút). Đòn bẩy mạnh nhất là 3 năng lượng mỗi SALE: Casual lên 41 nước, nhưng 26% ván chết vì raid và người né combo lại chơi vô hạn. Vì vậy vẫn giữ 4 theo yêu cầu.
- **Săn combo bằng mọi giá là tự sát:** bot chỉ nhìn điểm trước mắt có 22% ván thua trước SALE đầu. Người mới dễ rơi vào kiểu chơi này; nên theo dõi khi playtest.
- **Raid khó tránh hoàn toàn:** với bot, dưới 1% raid bị vô hiệu cả bốn ô, dù khoảng một phần tư số món vẫn thoát. Người thật cứu tốt hơn hay không thì chưa đo.
- Chưa có playtest người thật; mọi con số ở trên là của bot.
