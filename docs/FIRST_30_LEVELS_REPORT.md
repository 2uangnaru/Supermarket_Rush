# 30 level đầu: hành trình trải nghiệm và Generator (ĐỀ XUẤT 23/12/2026)

Nhánh `feature/first-30-levels`. Run mặc định đổi từ Production V5.0 (20 level) sang 30 level mới. Trạng thái: ĐỀ XUẤT, chờ chủ dự án duyệt và playtest.

> Cập nhật 23/12/2026: run mặc định đã nối thêm Level 31–50, xem [ITEM_DIRECTOR.md](ITEM_DIRECTOR.md). Báo cáo này nói về Level 1–30, không đổi.

**Giả định của người thực hiện.** Brief yêu cầu 30 level nằm trong catalog chơi được thực tế nên tôi đặt chúng làm run mặc định. Chủ dự án chưa chốt riêng điểm này. V5.0 vẫn chơi được qua `Supermarket Rush > Playtest Catalog > Previous default (V5.0, 20 levels)`. Muốn quay lại, đổi `ProductionCatalog.ResourceFor` hoặc chọn catalog này trong Inspector.

**Cách đọc số liệu.** Mọi tỷ lệ thắng, thời lượng, suýt thua và comeback là kết quả mô phỏng bằng bot trên đồ thị trạng thái. Chúng không phải retention và không thay cho playtest. Thời lượng ước tính theo công thức cố định: 3,5 s mỗi nước, 0,45 s mỗi bước match, 2 s mỗi đợt SALE, 1,2 s mỗi lần Rival lấy hàng.

## 1. Vấn đề của bản trước

- Level thắng sau 2–3 nước; phần lớn thời gian chơi nằm ở một lượt FLASH SALE rồi hết level.
- Mọi level từ 4 trở đi có đúng 4 loại hàng, chủ yếu trên board 5×5 và 6×5.
- Production V5.0 không có Super Hard. V5.2 có nhiều ván thua vì kẹt board (có level tới 40–45%), nên người chơi thua mà không do quyết định sai.
- Generator chọn level theo từng slot riêng, không có khái niệm nhịp cảm xúc hay sự lặp lại giữa các level.

## 2. Generator: bốn bước mới

Mã ở `Core/Generation/JourneyPlanner.cs`, `JourneyItems.cs` và phần `Layered` của `GeneratorV5.cs`. Không có quy tắc nào gắn cứng cho 30 level đầu.

1. **Plan.** Mỗi level có một cảm xúc: học, thư giãn, khám phá, cạnh tranh, suýt thua, lật kèo, thỏa mãn. Từ đó suy ra lớp độ khó, kiểu Rival, số đợt SALE và bài học mới. Luật cứng: hai level Hard trở lên không đứng liền nhau, không dạy cơ chế mới trên Hard, không có Super Hard trong 10 level đầu.
2. **Recipe.** Mỗi chương (4–10, 11–20, 21–30, rồi từng khối 10 level) có giới hạn riêng về kích thước board, số loại hàng, số dòng Shopping List, số nước, số nước cần quyết định, số nước còn lại sau SALE và tỷ lệ kẹt board.
3. **Search.** Board khởi đầu đầy 100%, có nhiều cách mở cho cả Shopping List lẫn tích SALE. Level tốt gặp trên đường tìm cho slot này được thử cho mọi slot khác. Level đã qua gate ở các catalog cũ được dùng làm điểm xuất phát, rồi phải biến đổi thành một puzzle khác.
4. **Assemble.** Chọn chuỗi 30 level tốt nhất theo chất lượng, trừ điểm khi giống level liền kề hoặc nhảy độ khó quá mạnh. Hai level lớn lên từ cùng một bản nháp không được cùng có mặt. Sau đó chia sản phẩm cho cả dải.

Gate V5.2 giữ nguyên, không hạ gate nào. Bốn chỉ số mới chỉ dùng để đặt yêu cầu cao hơn:

| Chỉ số | Nghĩa |
|---|---|
| Nước quyết định | Số nước mà lựa chọn tốt nhất và kém nhất lệch ít nhất 10 điểm phần trăm cơ hội thắng. |
| Nước sau SALE | Số nước còn chơi sau đợt nhập hàng đầu tiên. |
| Bước ngoặt | Số nước làm đổi tình thế: SALE nhập hàng, cứu hàng, mất hàng đang cần, xong một dòng Shopping List. |
| Cụm chiến thuật | Số nhóm đường thắng khác nhau. |

## 3. Ba mươi level: ý đồ và mức khác biệt

Cột "Giống trước" là độ giống với level liền trước (0 = khác hẳn, 1 = như nhau), gồm hình dạng puzzle và dấu vân tay trải nghiệm. "Cụm" là số nhóm đường thắng.

| # | Lớp | Cảm xúc | Ý đồ | Món mới | Cụm | Giống trước |
|---|---|---|---|---|---|---|
| 1 | Easy | Học | Học swap và match. Level đã duyệt, giữ nguyên. | – | 4 | – |
| 2 | Easy | Học | Gặp Rival lần đầu. Level đã duyệt, giữ nguyên. | – | 5 | 0.14 |
| 3 | Easy | Học | Học dùng gravity cứu hàng. Level đã duyệt, giữ nguyên. | – | 2 | 0.47 |
| 4 | Easy | Học | Học FLASH SALE khi chưa có Rival: tích đủ, hàng về, dùng hàng mới để thắng. | – | 5 | 0.20 |
| 5 | Easy | Khám phá | Rival và SALE xuất hiện cùng nhau lần đầu, nhịp nhẹ. | xà lách | 6 | 0.23 |
| 6 | Normal | Cạnh tranh | Cứu hàng khỏi vùng đỏ hai ô trong lúc tích SALE. | – | 11 | 0.17 |
| 7 | Normal | Suýt thua | Suýt thua rồi gỡ lại được. | đùi gà | 10 | 0.21 |
| 8 | Hard | Lật kèo | Đỉnh đầu tiên: bị dẫn trước, SALE là đường lật kèo. | – | 12 | 0.15 |
| 9 | Easy | Thỏa mãn | Thở sau đỉnh. Hai đợt SALE lớn, không Rival. | súp lơ | 8 | 0.32 |
| 10 | Normal | Khám phá | Chuẩn bị board trước khi hàng về, có Rival gây áp lực. | – | 3 | 0.17 |
| 11 | Easy | Cạnh tranh | Học Rival theo thời gian ở level dễ, board cao 7×5. | – | 27 | 0.22 |
| 12 | Normal | Cạnh tranh | Cứu hàng rồi lật kèo với hai đợt SALE. | – | 7 | 0.12 |
| 13 | Normal | Suýt thua | Học hai đợt tranh hàng nối tiếp. | – | 12 | 0.21 |
| 14 | Hard | Lật kèo | Rival theo lượt rồi theo thời gian trong cùng level. | – | 14 | 0.24 |
| 15 | Easy | Thư giãn | Nghỉ, ra mắt thịt bò, không Rival. | thịt bò | 6 | 0.07 |
| 16 | Normal | Khám phá | Học vùng đỏ thích ứng. | – | 25 | 0.08 |
| 17 | Hard | Suýt thua | Hai vùng đỏ khác nhau, cứu hàng đúng lúc. | – | 7 | 0.41 |
| 18 | Normal | Cạnh tranh | Đồng hồ và gravity, nhịp ngắn. | – | 3 | 0.16 |
| 19 | SuperHard | Lật kèo | Đỉnh Super Hard đầu tiên trên board 7×5. | – | 3 | 0.14 |
| 20 | Easy | Thỏa mãn | Thưởng sau đỉnh, ba dòng Shopping List, ra mắt cà rốt. | cà rốt | 5 | 0.15 |
| 21 | Normal | Khám phá | Vùng đỏ thích ứng lần hai, lập kế hoạch dài hơn. | – | 14 | 0.14 |
| 22 | Hard | Suýt thua | Hai vùng đỏ, năm nước tối thiểu. | – | 5 | 0.48 |
| 23 | Easy | Thỏa mãn | Thỏa mãn: ba dòng list, Rival nhẹ, ra mắt chuối. | chuối | 17 | 0.17 |
| 24 | Easy | Khám phá | Đồng hồ với hai đợt SALE, áp lực thấp. | – | 10 | 0.16 |
| 25 | Normal | Cạnh tranh | Hai kiểu Rival xen kẽ, comeback thường gặp. | – | 17 | 0.23 |
| 26 | Hard | Lật kèo | Hai vùng đỏ quanh một mục tiêu lớn. | – | 9 | 0.22 |
| 27 | Easy | Thư giãn | Nghỉ trước chặng cuối, ra mắt cá. | cá | 7 | 0.08 |
| 28 | Normal | Khám phá | Bị dẫn rồi lật nhờ chuẩn bị hai đợt SALE. | – | 5 | 0.10 |
| 29 | Normal | Cạnh tranh | Puzzle dài nhất (trung bình 5,2 nước), hai kiểu Rival. | – | 3 | 0.24 |
| 30 | SuperHard | Lật kèo | Đỉnh Super Hard, board 6×6, năm loại hàng. | – | 15 | 0.22 |

## 4. Trước và sau

Cả ba bộ được đo lại bằng cùng một công cụ và cùng classifier V5.2, nên lớp của V5.0 ở đây khác nhãn V5.0 đã ghi. Lớp viết tắt: E, N, H, S.

| Nhóm | Lớp | Casual | Nước | Giây | Quyết định | Sau Sale | Kẹt TB (max) | Suýt thua | Comeback | D | Q | Ex | Kích thước / số loại |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| V5.0 1–20 | EEEEEEEEEEEEEEEEHENN | 88% | 2.64 | 13.7 | 1.52 | 1.04 | 4% (18%) | 24% | 20% | 31.9 | 63.7 | 82.6 | 4 / 4 |
| V5.2 1–20 | EEEEENEHENENNENHENNS | 76% | 2.83 | 14.7 | 1.85 | 1.13 | 11% (40%) | 27% | 32% | 42.1 | 60.5 | 82.8 | 4 / 4 |
| Mới 1–20 | EEEEENNHENENNHENHNSE | 74% | 3.17 | 16.4 | 2.02 | 1.52 | 4% (11%) | 41% | 30% | 46.8 | 63.2 | 84.6 | 5 / 4,5 |
| V5.2 21–30 | ENNHENNENH | 69% | 2.92 | 15.8 | 2.07 | 1.57 | 14% (45%) | 41% | 16% | 47.6 | 66.4 | 83.8 | 2 / 4 |
| Mới 21–30 | NHEENHENNS | 69% | 4.01 | 21.4 | 2.59 | 2.50 | 5% (16%) | 36% | 47% | 47.8 | 63.0 | 83.1 | 4 / 4,5 |
| V5.2 4–30 | EENEHENENNENHENNSENNHENNENH | 71% | 2.97 | 15.9 | 2.01 | 1.42 | 13% (45%) | 34% | 26% | 45.7 | 64.7 | 83.1 | 3 / 4 |
| Mới 4–30 | EENNHENENNHENHNSENHEENHENNS | 70% | 3.62 | 19.2 | 2.32 | 2.06 | 5% (16%) | 43% | 36% | 49.2 | 65.5 | 84.2 | 5 / 4,5 |

Đọc bảng này:

- So với V5.2 ở level 4–30, tỷ lệ thắng Casual gần như giữ nguyên, trong khi số nước tăng 22%, số nước sau SALE tăng 45% và tỷ lệ kẹt board giảm từ 13% xuống 5%. Level dài hơn vì có thêm việc phải quyết định, không phải vì thêm nước tích năng lượng (gate nước chỉ để tích vẫn giữ).
- So với V5.0 (run mặc định cũ), bản mới **khó hơn rõ**: Casual trung bình ở level 1–20 giảm từ 88% xuống 74%. Đây là hệ quả của việc dùng đủ bốn lớp độ khó và cần playtest xác nhận.

## 5. Từng level, trước và sau

B/C/S = tỷ lệ thắng Beginner / Casual / Skilled. Rival ghi kiểu, lượt kích hoạt (t), đếm ngược (c), số ô (z). Sale ghi ngưỡng tích và hàng rơi. Dòng **đậm** là level mới, hai dòng dưới là level cùng số ở V5.0 và V5.2.

| # | Lớp | Ý đồ | Board, loại, List | Rival / Sale | B/C/S win | Nước | Giây | Quyết định | Sau Sale | Sale reach | Kẹt | Suýt thua | Comeback | D | Q | Ex |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| **1** | Easy | Teaching | 4x4, 4, T3 | 0 – / – | 100%/100%/100% | 1.2 | 5 | 0.0 | 0.0 | – | 0% | 0% | 0% | 4 | 43 | 85 |
| **2** | Easy | Surprise | 5x5, 4, T3+M4 | 1 turn t1 c1 z4 / – | 72%/89%/100% | 3.2 | 14 | 2.3 | 0.0 | – | 11% | 0% | 93% | 33 | 35 | 83 |
| **3** | Easy | Rescue | 5x5, 4, M4 | 1 turn t0 c2 z4 / – | 81%/95%/100% | 1.3 | 5 | 1.2 | 0.0 | – | 1% | 21% | 4% | 48 | 48 | 82 |
| **4** | Easy | IntroSale | 5x5, 4, E9+T3 | 0 – / 2:c2EEE | 96%/99%/100% | 4.0 | 18 | 1.0 | 2.0 | 100% | 1% | 0% | 0% | 8 | 64 | 86 |
| V5.0 | Easy | IntroSale | 5x5, 4, M9+C1+T1 | 0 – / 1:c4MMMM | 83%/96%/100% | 2.3 | 12 | 1.1 | 1.2 | 100% | 1% | 0% | 0% | 16 | 71 | 95 |
| V5.2 | Easy | IntroSale | 6x5, 4, C9+E3 | 0 – / 2:c3CCCC | 79%/93%/100% | 2.3 | 13 | 2.0 | 0.3 | 99% | 7% | 0% | 0% | 15 | 67 | 84 |
| **5** | Easy | Rescue | 5x5, 5, L6+C12 | 1 turn t0 c3 z6 / 1:c2CCCC,c3CCM | 74%/91%/100% | 2.0 | 11 | 1.1 | 0.9 | 99% | 2% | 3% | 3% | 37 | 67 | 88 |
| V5.0 | Easy | Satisfaction | 6x6, 4, M9+C4 | 0 – / 2:c4MMM,c5MMM | 93%/99%/100% | 2.1 | 12 | 1.1 | 0.1 | 100% | 1% | 0% | 0% | 3 | 67 | 85 |
| V5.2 | Easy | Satisfaction | 5x5, 4, C10 | 0 – / 1:c2CCC | 86%/95%/100% | 2.0 | 11 | 1.0 | 1.0 | 100% | 0% | 0% | 0% | 33 | 68 | 89 |
| **6** | Normal | Rescue | 6x5, 4, T12 | 1 turn t1 c3 z2 / 2:c3TTTTM;3:c3CTTCTL | 43%/67%/100% | 3.8 | 20 | 2.5 | 1.8 | 99% | 3% | 100% | 0% | 60 | 70 | 69 |
| V5.0 | Easy | GravityRescue | 6x5, 4, O9+M1 | 1 turn t1 c2 z4 / 1:c4OOOO | 58%/80%/100% | 2.5 | 13 | 1.1 | 1.5 | 100% | 1% | 0% | 20% | 32 | 60 | 87 |
| V5.2 | Normal | GravityRescue | 5x5, 4, C8 | 1 turn t0 c3 z4 / 2:c3CCC | 45%/60%/94% | 2.7 | 14 | 2.0 | 0.1 | 100% | 40% | 0% | 0% | 49 | 47 | 66 |
| **7** | Normal | Tension | 5x6, 4, D10 | 1 turn t0 c3 z6 / 2:c1DDDD,c2CL | 64%/80%/100% | 3.0 | 15 | 2.0 | 0.9 | 100% | 3% | 33% | 5% | 49 | 65 | 77 |
| V5.0 | Easy | Tension | 6x5, 4, T10+O7 | 1 turn t0 c2 z4 / 2:c3TMTTTT | 72%/92%/100% | 2.9 | 16 | 2.0 | 0.9 | 98% | 2% | 100% | 7% | 37 | 79 | 79 |
| V5.2 | Easy | Tension | 5x5, 4, C7+T11 | 1 turn t0 c2 z4 / 1:c2TTTTT | 82%/94%/100% | 2.2 | 12 | 1.1 | 0.1 | 99% | 2% | 100% | 2% | 37 | 80 | 83 |
| **8** | Hard | Achievement | 5x5, 4, C11+M5 | 1 turn t0 c2 z4 / 1:c2EE,c3CCCT;2:c2CMMCC | 20%/43%/87% | 3.1 | 19 | 2.4 | 2.1 | 100% | 8% | 100% | 99% | 71 | 62 | 91 |
| V5.0 | Easy | GravityRescue | 5x5, 4, O7+T11 | 1 turn t0 c2 z4 / 1:c2TTTTT | 56%/80%/100% | 2.7 | 14 | 1.1 | 0.8 | 99% | 2% | 4% | 2% | 45 | 62 | 81 |
| V5.2 | Hard | Tension | 6x6, 4, C9+M5 | 1 turn t0 c2 z6 / 1:c3CCCC | 17%/53%/100% | 2.3 | 13 | 1.6 | 1.3 | 100% | 12% | 100% | 12% | 63 | 69 | 67 |
| **9** | Easy | Reward | 5x5, 4, O23 | 0 – / 1:c3OOO,c4OOOO;2:c2OOOO,c4OOOOO | 85%/96%/100% | 2.1 | 14 | 1.1 | 1.0 | 100% | 3% | 0% | 0% | 26 | 70 | 83 |
| V5.0 | Easy | Relief | 5x5, 4, F9 | 0 – / 2:c2FFF,c4FCF | 91%/98%/100% | 3.0 | 15 | 1.1 | 1.0 | 100% | 1% | 0% | 0% | 26 | 68 | 97 |
| V5.2 | Easy | Relief | 5x5, 4, C12+E2 | 0 – / 2:c1CCCCT,c2CCC | 92%/99%/100% | 2.7 | 14 | 1.2 | 0.6 | 100% | 1% | 0% | 0% | 8 | 67 | 95 |
| **10** | Normal | Preparation | 5x6, 5, D15+L6 | 1 turn t0 c3 z6 / 1:c4DDDD,c5DDDD | 31%/66%/100% | 3.1 | 15 | 2.2 | 2.0 | 100% | 1% | 100% | 30% | 58 | 70 | 80 |
| V5.0 | Easy | Achievement | 6x5, 4, E7+T13 | 1 turn t1 c1 z4 / 2:c1TTTTT,c2TTTTTTT | 54%/83%/100% | 4.3 | 21 | 3.3 | 2.2 | 99% | 16% | 47% | 24% | 39 | 65 | 72 |
| V5.2 | Normal | Achievement | 6x5, 4, E6+T10+M5 | 1 turn t0 c2 z4 / 3:c2TTTTTT | 49%/79%/100% | 3.9 | 20 | 3.7 | 0.9 | 98% | 19% | 1% | 3% | 53 | 45 | 55 |
| **11** | Easy | Novelty | 7x5, 4, M13+O1 | 1 time t0 c4 z6 / 2:c2MMMM | 83%/94%/100% | 3.4 | 17 | 1.7 | 0.7 | 99% | 3% | 0% | 0% | 39 | 74 | 87 |
| V5.0 | Easy | Novelty | 5x5, 4, F6+O8 | 1 time t0 c2 z3 / 1:c2OOOOO | 85%/95%/100% | 3.0 | 16 | 1.1 | 1.9 | 100% | 2% | 0% | 2% | 22 | 67 | 84 |
| V5.2 | Easy | Novelty | 5x5, 4, E14 | 1 time t0 c2 z3 / 2:c2EEEEE,c5EETE | 68%/89%/100% | 3.0 | 16 | 2.0 | 0.9 | 99% | 1% | 1% | 94% | 43 | 62 | 98 |
| **12** | Normal | Rescue | 5x5, 4, T13 | 1 turn t0 c1 z4 / 1:c4ET;2:c1TTTT,c5TTE | 22%/60%/100% | 3.4 | 19 | 3.3 | 2.4 | 100% | 3% | 100% | 99% | 74 | 72 | 91 |
| V5.0 | Easy | Satisfaction | 5x5, 4, M9 | 1 turn t0 c2 z4 / 1:c3MMMM,c5EM | 78%/93%/100% | 2.4 | 13 | 1.1 | 1.4 | 100% | 0% | 3% | 31% | 23 | 81 | 95 |
| V5.2 | Normal | Preparation | 6x5, 4, C12+M5 | 1 turn t0 c2 z2 / 1:c3CCCCME;2:c3CCMCCM | 21%/58%/100% | 3.3 | 20 | 1.6 | 2.3 | 100% | 5% | 0% | 52% | 52 | 50 | 79 |
| **13** | Normal | Novelty | 5x6, 4, M10+C6+D2 | 2 turn t0 c3 z6;turn t0 c2 z6 / 1:c5MMMM | 23%/60%/100% | 3.6 | 18 | 1.9 | 1.7 | 100% | 5% | 34% | 95% | 60 | 70 | 91 |
| V5.0 | Easy | Preparation | 5x5, 4, M11 | 1 turn t0 c3 z4 / 1:c2TT,c3MMM;2:c2MCMM | 63%/87%/100% | 3.0 | 17 | 2.0 | 1.9 | 100% | 4% | 1% | 1% | 44 | 51 | 54 |
| V5.2 | Normal | Achievement | 6x5, 4, C7+T5+M4 | 2 turn t0 c2 z3;time t0 c3 z4 / 1:c5CCM | 33%/65%/99% | 3.9 | 19 | 3.1 | 2.3 | 100% | 14% | 22% | 76% | 52 | 57 | 90 |
| **14** | Hard | Achievement | 5x6, 5, O13 | 2 turn t1 c2 z6;time t0 c1 z6 / 2:c5OCCOTE;3:c1OOM | 26%/40%/90% | 4.4 | 24 | 3.5 | 2.3 | 100% | 5% | 99% | 25% | 71 | 58 | 86 |
| V5.0 | Easy | Release | 5x5, 4, C9+D3 | 0 – / 1:c2CC,c3CCC | 95%/99%/100% | 2.3 | 12 | 1.2 | 0.4 | 100% | 1% | 0% | 0% | 4 | 65 | 87 |
| V5.2 | Easy | Relief | 5x5, 4, G10+T7 | 0 – / 1:c3GTG,c5GGGG | 90%/97%/100% | 2.1 | 11 | 1.1 | 1.0 | 100% | 0% | 0% | 0% | 17 | 74 | 90 |
| **15** | Easy | Release | 5x5, 4, S10+M1 | 0 – / 2:c1SSSS | 82%/94%/100% | 3.0 | 15 | 1.1 | 0.8 | 99% | 3% | 0% | 0% | 17 | 70 | 83 |
| V5.0 | Easy | Territory | 6x5, 4, C12+F6 | 1 turn t1 c2 z3 / 1:c1CCCC,c3FCDC | 59%/85%/100% | 3.0 | 15 | 2.0 | 1.9 | 100% | 10% | 0% | 2% | 41 | 55 | 64 |
| V5.2 | Normal | Territory | 5x5, 4, T9+E7 | 2 turn t1 c2 z4;turn t0 c4 z4 / 1:c3ETE | 43%/69%/96% | 3.6 | 18 | 2.6 | 2.6 | 100% | 20% | 31% | 46% | 52 | 77 | 83 |
| **16** | Normal | Territory | 6x5, 4, S12+O7+C2 | 2 turn t0 c1 z4;turn t0 c3 z4 / 1:c2SC;2:c2SSMS,c4SCSSS | 45%/65%/94% | 4.5 | 24 | 3.3 | 3.5 | 100% | 9% | 23% | 16% | 50 | 64 | 83 |
| V5.0 | Easy | Satisfaction | 6x5, 4, O12 | 1 turn t0 c3 z1 / 2:c4OOOO,c5OOOC | 95%/99%/100% | 2.0 | 11 | 1.1 | 0.0 | 100% | 0% | 0% | 1% | 9 | 71 | 98 |
| V5.2 | Hard | CriticalRescue | 5x5, 4, C11+E4 | 1 turn t0 c2 z4 / 1:c4CMET,c5CC;2:c5CC | 13%/38%/92% | 3.7 | 20 | 2.4 | 2.0 | 100% | 37% | 100% | 70% | 73 | 68 | 90 |
| **17** | Hard | CriticalRescue | 6x5, 4, M8+D19 | 2 turn t1 c2 z6;turn t0 c1 z6 / 1:c2DDDDD;2:c2MDDSDD,c4DDSDDL | 29%/51%/96% | 4.2 | 24 | 3.2 | 3.2 | 100% | 9% | 81% | 75% | 70 | 72 | 84 |
| V5.0 | Hard | CriticalRescue | 6x6, 4, C11+T5 | 1 turn t0 c1 z6 / 2:c3CCCCC,c4CCC | 17%/42%/92% | 3.1 | 16 | 1.8 | 1.1 | 94% | 18% | 100% | 100% | 71 | 66 | 83 |
| V5.2 | Easy | Release | 5x5, 4, M9+C3 | 0 – / 1:c4GMMM | 74%/92%/96% | 3.0 | 15 | 1.1 | 1.9 | 100% | 0% | 0% | 0% | 26 | 72 | 99 |
| **18** | Normal | GravityRescue | 5x5, 4, O11 | 1 time t0 c3 z4 / 1:c4OOOO,c5EM | 49%/75%/99% | 3.2 | 16 | 3.1 | 2.2 | 100% | 6% | 36% | 41% | 54 | 70 | 90 |
| V5.0 | Easy | Relief | 5x5, 4, R13 | 0 – / 2:c2RRRRR,c3RRRR | 84%/96%/100% | 2.1 | 11 | 1.1 | 0.0 | 100% | 2% | 0% | 0% | 18 | 70 | 95 |
| V5.2 | Normal | Competition | 5x5, 4, G9+E3 | 2 turn t0 c2 z4;time t0 c1 z4 / 1:c3CGGG,c5GG | 20%/58%/100% | 4.0 | 21 | 2.1 | 3.0 | 100% | 11% | 37% | 87% | 53 | 71 | 80 |
| **19** | SuperHard | Climax | 7x5, 5, M17+S4 | 2 turn t0 c3 z6;turn t0 c3 z6 / 2:c2SMMCMM,c4MMDMLM | 7%/26%/80% | 3.8 | 19 | 2.3 | 1.1 | 100% | 11% | 100% | 5% | 84 | 52 | 87 |
| V5.0 | Normal | Competition | 5x5, 4, F10+R3 | 1 turn t0 c3 z4 / 1:c4F,c5FF | 70%/79%/86% | 3.2 | 16 | 2.2 | 2.1 | 100% | 9% | 100% | 14% | 52 | 73 | 76 |
| V5.2 | Normal | Tension | 5x5, 4, C7 | 1 time t0 c2 z4 / 1:c4CCCC | 42%/69%/100% | 2.8 | 14 | 2.4 | 1.2 | 100% | 20% | 20% | 14% | 53 | 53 | 62 |
| **20** | Easy | Satisfaction | 5x6, 5, R10+C5+O3 | 0 – / 1:c4RR,c6RRRR | 89%/97%/100% | 3.1 | 15 | 1.1 | 2.0 | 100% | 2% | 0% | 0% | 22 | 68 | 85 |
| V5.0 | Normal | CriticalRescue | 5x5, 4, C13 | 1 turn t0 c1 z4 / 1:c4MC;2:c1CCCC,c5CCM | 34%/64%/100% | 3.4 | 19 | 2.7 | 2.4 | 100% | 1% | 100% | 99% | 70 | 73 | 93 |
| V5.2 | SuperHard | Climax | 5x5, 4, M11+C1 | 2 turn t0 c2 z4;turn t0 c6 z4 / 2:c2TT,c3MMM;3:c2TCMM | 5%/24%/78% | 3.5 | 19 | 2.8 | 1.3 | 100% | 11% | 100% | 85% | 80 | 56 | 92 |
| **21** | Normal | Territory | 6x5, 4, S11+M6 | 2 turn t1 c1 z4;turn t0 c2 z4 / 1:c1LSS;2:c1SMSSS,c3MMSRS | 38%/67%/100% | 4.0 | 22 | 2.7 | 2.9 | 100% | 9% | 1% | 27% | 52 | 51 | 64 |
| V5.2 | Easy | Reward | 6x5, 4, C6+G6 | 0 – / 2:c3GCCC | 89%/98%/100% | 3.2 | 16 | 1.1 | 1.2 | 100% | 0% | 0% | 0% | 13 | 73 | 97 |
| **22** | Hard | CriticalRescue | 5x5, 4, R14+D2 | 2 turn t0 c2 z4;turn t0 c1 z4 / 1:c2RR,c5RRR;2:c4RODRR | 29%/53%/90% | 4.4 | 24 | 2.8 | 3.4 | 100% | 2% | 91% | 42% | 70 | 68 | 87 |
| V5.2 | Normal | Competition | 5x5, 4, C6+M1+T2 | 1 turn t0 c2 z4 / 1:c2MCCM | 22%/60%/100% | 2.2 | 12 | 1.7 | 1.1 | 99% | 7% | 2% | 49% | 54 | 59 | 72 |
| **23** | Easy | Satisfaction | 5x6, 4, B11+L6+T3 | 1 turn t1 c2 z6 / 1:c4BBB,c5BB | 77%/92%/100% | 3.9 | 19 | 2.0 | 2.8 | 100% | 2% | 0% | 3% | 17 | 76 | 86 |
| V5.2 | Normal | GravityRescue | 5x5, 4, E9+T4 | 1 turn t0 c2 z4 / 1:c2M,c4EEME | 38%/70%/100% | 3.5 | 17 | 3.3 | 1.6 | 100% | 9% | 100% | 2% | 64 | 73 | 84 |
| **24** | Easy | Achievement | 6x5, 4, O18 | 1 time t0 c1 z4 / 2:c3OOOOB,c5OOOOO;3:c1OOOOOO,c5OOOOO | 72%/92%/100% | 3.1 | 19 | 2.0 | 1.1 | 100% | 3% | 0% | 8% | 22 | 57 | 80 |
| V5.2 | Hard | CriticalRescue | 5x5, 4, C6+G6+T4 | 1 turn t0 c3 z4 / 1:c3CGC,c4CCT | 29%/49%/90% | 3.4 | 17 | 2.8 | 2.4 | 100% | 45% | 100% | 1% | 67 | 65 | 79 |
| **25** | Normal | Rescue | 5x5, 4, B9+S3+M4 | 2 turn t0 c1 z6;time t0 c2 z6 / 1:c2BL,c4SS;2:c2BBSB | 45%/76%/100% | 3.7 | 21 | 2.6 | 2.7 | 99% | 2% | 100% | 100% | 51 | 79 | 89 |
| V5.2 | Easy | Relief | 6x5, 4, E11+R3 | 1 turn t0 c2 z2 / 2:c1EEEE,c5R | 56%/87%/100% | 3.0 | 16 | 2.3 | 0.7 | 98% | 5% | 0% | 1% | 28 | 70 | 94 |
| **26** | Hard | Achievement | 5x6, 4, R18 | 2 turn t1 c2 z4;turn t0 c2 z4 / 2:c4ERORRR,c5RREER | 31%/52%/84% | 4.3 | 21 | 3.6 | 2.2 | 100% | 10% | 53% | 37% | 63 | 58 | 88 |
| V5.2 | Normal | Preparation | 5x5, 4, C14 | 1 turn t0 c2 z4 / 1:c1CCCCE;2:c1CCCCME,c3RREERC | 28%/63%/100% | 2.4 | 16 | 1.7 | 1.4 | 100% | 1% | 2% | 67% | 50 | 57 | 80 |
| **27** | Easy | Relief | 6x5, 5, D8+F2+B2 | 0 – / 1:c3DDD | 93%/98%/100% | 3.1 | 15 | 1.1 | 1.9 | 100% | 1% | 0% | 0% | 11 | 72 | 86 |
| V5.2 | Normal | Tension | 5x5, 4, C6+R3+G6 | 1 time t0 c1 z4 / 1:c5CC | 42%/59%/94% | 2.8 | 15 | 2.0 | 1.7 | 98% | 38% | 100% | 26% | 58 | 72 | 86 |
| **28** | Normal | Preparation | 5x5, 4, S10+C6 | 2 turn t0 c1 z4;turn t0 c1 z4 / 1:c2SC,c3SFS;2:c1SS,c3OSSS | 39%/71%/100% | 4.0 | 24 | 2.7 | 3.0 | 100% | 4% | 0% | 100% | 53 | 51 | 87 |
| V5.2 | Easy | Satisfaction | 5x5, 4, M15 | 1 turn t0 c1 z4 / 1:c3MM,c4TMMMM;2:c3MME,c4MMMM | 81%/95%/100% | 2.0 | 15 | 1.1 | 1.0 | 100% | 0% | 0% | 7% | 26 | 70 | 98 |
| **29** | Normal | Rescue | 5x6, 5, F12+R1 | 2 turn t1 c1 z6;time t0 c2 z6 / 2:c1EFR,c2BFF;3:c4FBFF | 40%/58%/90% | 5.2 | 26 | 3.0 | 3.1 | 98% | 3% | 92% | 100% | 59 | 69 | 86 |
| V5.2 | Normal | Territory | 5x5, 4, T9 | 2 turn t0 c2 z4;turn t0 c2 z4 / 1:c3ETC | 55%/74%/85% | 3.5 | 17 | 2.3 | 2.5 | 100% | 16% | 100% | 5% | 52 | 76 | 69 |
| **30** | SuperHard | Climax | 6x6, 5, D15 | 2 turn t0 c4 z4;turn t0 c1 z4 / 2:c3DDM,c5DDODD | 20%/29%/61% | 4.6 | 22 | 3.4 | 1.9 | 100% | 16% | 23% | 56% | 79 | 49 | 77 |
| V5.2 | Hard | CriticalRescue | 5x5, 4, M11+G2 | 1 turn t1 c3 z4 / 1:c2RR,c3MMM;2:c2MGGMM | 13%/39%/80% | 3.2 | 17 | 2.5 | 2.1 | 100% | 15% | 8% | 6% | 63 | 49 | 79 |

## 6. Riêng 10 level đầu

- Level 1–3 giữ nguyên level đã duyệt; check so sánh board, mục tiêu, Rival và lời giải.
- Level 4 dạy SALE khi chưa có Rival, Beginner thắng 96% (V5.0: 83%, V5.2: 79%).
- Level 5 thêm Rival ngay sau bài học SALE nên khó hơn trước: Beginner 74%, V5.0 là 93%.
- Level 6–8 là đoạn leo dốc. Level 8 (Hard) có Beginner 20%, Casual 43%. V5.2 có mức tương tự, còn V5.0 nhẹ hơn nhiều. **Đây là điểm cần theo dõi đầu tiên khi playtest.**
- Kẹt board ở level 4–10 cao nhất là 8,4% (Level 8). V5.2 có Level 6 kẹt 40%.

## 7. Sản phẩm

- Bảy món gia nhập trong 30 level: xà lách #5, đùi gà #7, súp lơ #9, thịt bò #15, cà rốt #20, chuối #23, cá #27. Xà lách và thịt bò là asset gốc nhưng chưa từng xuất hiện ở level đã duyệt.
- Mỗi món ra mắt một mình, là mục tiêu trong Shopping List, có sẵn nước match ở board đầu, không trùng ngày với cơ chế mới và không ra mắt trên Hard.
- Nho chưa được dùng: nền tím sát màu vùng đỏ nên cần một level không Rival, mà chuỗi này đã dùng các chỗ đó cho món khác. Bộ chia sẽ có thể đưa nho vào sau Level 30.
- Mỗi level có 4 hoặc 5 loại hàng. Các bản 6 loại đã sinh được nhưng không thắng về điểm khi ghép chuỗi.
- Không có asset nào được tạo hoặc sửa.

## 8. Đã cải thiện, chưa cải thiện, cần playtest

**Đã cải thiện (theo mô phỏng)**
- Nhiều giai đoạn hơn trong một level: 2,1 nước sau SALE, trước là 1,4.
- Ít thua vì kẹt board hơn: tối đa 16%, trước là 45%.
- Đủ bốn lớp độ khó, hai Super Hard ở #19 và #30, không có hai đỉnh liền nhau.
- Năm kích thước board, hai mức số loại hàng, độ giống trung bình giữa hai level liền nhau 0,21.

**Chưa cải thiện**
- Super Hard #30 kẹt board 16% và Quality 49, thấp nhất trong các level từ 4.
- Level 21 và 28 có Quality khoảng 51; Level 21 gần như không có khoảnh khắc suýt thua.
- Level 19 mang nhịp lật kèo nhưng bot Casual hiếm khi bị dẫn rồi gỡ được (5%).
- Vài dòng Shopping List chỉ cần 1 món (#11, #15, #29). Đúng luật nhưng ít giá trị.
- Độ khó nhảy mạnh nhất là +42 điểm từ #27 sang #28, trong giới hạn 50.
- Mức độ khó và nhịp dựa trên giả thuyết thiết kế. Trọng số chấm điểm chưa được hiệu chỉnh bằng dữ liệu người thật.

**Cần playtest người thật**
- Tỷ lệ bỏ cuộc ở #6–#8, #12, #19.
- Cảm giác "suýt thua" và "lật kèo" có thật sự được người chơi nhận ra không.
- Thời gian thật mỗi level so với ước tính 11–26 giây.
- Độ dễ nhận diện của món mới trên máy nhỏ, nhất là board 7×5.

## 9. Kiểm chứng

| Kiểm tra | Kết quả |
|---|---|
| `JourneyChecks` (mới, Mono) | PASS: 30 level qua mọi gate V5.2, giới hạn chương, luật chuỗi, luật sản phẩm, không trùng puzzle; planner chạy đúng cho cả 4–30 và 31–60 |
| Engine JS độc lập (`production-v5.test.mjs`) | PASS: mọi trạng thái thắng từ Level 4 đi qua ít nhất một đợt nhập có hàng, ở mọi thời điểm hết giờ của timer |
| Mọi suite JS và fixture sync | PASS |
| Mono UnitChecks đầy đủ, kể cả V5.0, V5.1, V5.2 | PASS |
| Generator cũ cho slot không thuộc hành trình | Giống hệt bản trên main với cùng seed |
| Ghép chuỗi hai lần | Ra cùng một file |
| Biên dịch Game và Editor bằng Roslyn với DLL Unity 6000.0.80f1 | 0 lỗi |
| **Unity Expanded Checks** | **ĐẠT ngày 23/12/2026**, chạy bổ sung trên nhánh `feature/auto-item-planner` (lúc viết báo cáo, máy chưa có license, exit 198) |
| **Unity Play Mode smoke** | **ĐẠT ngày 23/12/2026**, chạy bổ sung: chơi thắng Level 4, 5, 7, 13, 19, 30. Lỗi cũ "exit did not return to level 4 Play" là do bài kiểm không chờ màn Loading, đã sửa bài kiểm |

Không có thay đổi nào ở luật chơi, UI, animation hay VFX. Mã runtime chỉ thêm một lựa chọn catalog.

## 10. Tạo lại

Cần `mono` và CLI từ `tools/timed-rival/build.sh`.

1. `v5journey plan 4 30 1` in kế hoạch.
2. `v5journey pool 4 30 1 <display> <variant> <evals> <want> <pool>/<tên>.json seed=<n>` cho từng slot, chạy song song được.
3. `v5journey assemble 4 30 1 <pool> levels/production_v5_2_balanced.json 1,2,3 levels/production_journey_levels.json v5.3-journey-30 900`
4. `node tools/sync-unity-fixtures.mjs`

Level 31+ dùng đúng các lệnh này với dải `31 60`. Pool ứng viên của lần này không được commit; catalog cuối là nguồn chuẩn.
