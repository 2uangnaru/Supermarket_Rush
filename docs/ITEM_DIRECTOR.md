# Item Director: tự động chọn sản phẩm cho level tương lai (ĐỀ XUẤT 23/12/2026)

Generator tự chọn sản phẩm cho mọi level sau dải đã duyệt, không cần lịch viết tay. Level đã duyệt chỉ được đọc làm lịch sử, không bao giờ bị ghi lại.

Luật chơi không nhìn loại hàng. Vì vậy đổi sản phẩm không làm đổi lời giải hay độ khó đo được. Item Director chỉ quyết định người chơi **nhìn thấy gì, nhận ra gì và gặp món mới khi nào**.

Mã: `unity/Assets/Scripts/Core/Generation/ItemDirector.cs`. Kiểm thử: `ItemDirectorChecks.cs`.

## 1. Cách quyết định

Các level được xử lý lần lượt. Mỗi quyết định dùng những gì người chơi đã thấy và nhìn trước bốn level.

| Việc | Quy tắc |
|---|---|
| Ra mắt món mới | Chỉ trên Easy hoặc Normal không dạy cơ chế mới; ưu tiên Easy, sau 7 level chờ mới nhận Normal. Cách món mới trước ít nhất 3 level. Món đó phải là một dòng Shopping List và có nước match ngay ở board đầu. |
| Chọn món nào | Món cần điều kiện hiếm trước (nho cần level không Rival), rồi đến món dễ phân biệt nhất với những món đã biết. |
| Gặp lại | Ít nhất hai lần trong bốn level sau khi ra mắt. Không chắc gặp lại đủ thì chưa ra mắt. |
| Món chưa quen (thấy dưới 2 lần) | Mỗi level tối đa một món, không có trên Hard và Super Hard. |
| Luân phiên | Món vắng càng lâu càng được ưu tiên. Giới hạn vắng = ba vòng cả kho, tối thiểu 8 level (kho 12 món: 8–9 level). |
| Không lặp nhóm | Không trùng bộ món với ba level trước; cả bộ nghỉ khoảng mười level; không có ba món đi cùng nhau bốn level liền. Một hoặc hai món được giữ lại từ level trước để kệ hàng không đổi hoàn toàn. |
| Nhận diện | Không có cặp dễ nhầm trong cùng level (độ nhầm ≤ 0,45, tính từ màu, sắc độ và hình bóng). Món khó thấy trên nền đỏ lần đầu xuất hiện ở level không Rival, và luôn được xếp tránh vùng đỏ. |
| Shopping List | Món trong list đổi theo level và chia đều cho cả kho. |

Kết quả phụ thuộc vào lịch sử, danh sách level và seed. Cùng đầu vào thì ra cùng kết quả. Kéo dài dải level không làm đổi các quyết định trước đó.

Bốn level cuối của một đợt gen không có món ra mắt, vì chưa biết level sau có gặp lại được không. Món đó sẽ ra mắt ở đợt kế tiếp.

## 2. Mapping và ID

`MappingIssues` kiểm từng level: mã sản phẩm có trong kho, mỗi món một dòng list, đủ hàng cho từng dòng từ board và FLASH SALE, Rival chỉ nhắm món có trong level. `RenameIssues` so level trước và sau khi đổi tên: ánh xạ một–một ở board, Shopping List, Rival và FLASH SALE. `ItemPlanner.Relabel` từ chối gộp hai món thành một.

## 3. Dùng thế nào

**Gen tiếp một dải đã duyệt** (ví dụ 51–70). CLI build bằng `tools/timed-rival/build.sh`.

1. `v5journey plan 51 70 1 after=levels/production_journey_levels.json`
2. `v5journey pool 51 70 1 <display> <variant> <evals> <want> <pool>/<tên>.json seed=<n> after=...` cho từng slot, chạy song song được.
3. `v5journey assemble 51 70 1 <pool>[+<pool khác>] - - <out.json> <version> <id gốc> after=...`

Khi còn món khó thấy trên nền đỏ chưa ra mắt, bước 1 tự bỏ Rival ở một level Easy yên để có chỗ.

**Các lệnh khác**

| Lệnh | Việc |
|---|---|
| `v5items auto <đã duyệt> <level mới> <out> seed=<n>` | Chọn món cho một lô level có sẵn, chạy lại validator, solver, đánh giá độ khó; sai một level thì không ghi gì |
| `v5items audit <catalog>[+...] from=<display>` | Kiểm luật và in thống kê |
| `v5items scale <đã duyệt> <level cuối> seed=<n> puzzles=...` | Thử dải dài bất kỳ |
| `v5slot <display>:<lớp>:<intent>:items=auto ... after=<đã duyệt>` | Gen một level |

**Level Tool** (Unity: Supermarket Rush > Level Editor): mục *Item Director* chọn món cho draft đang mở hoặc cho cả một file catalog; ô *Products* ở phần Generate V5 có Auto, bảng màu gốc và nhập tay.

## 4. Thêm bộ sản phẩm mới

1. Đặt sprite `ITEM_13.png`… vào `unity/Assets/Resources/Visuals/` (512×512, 100 PPU).
2. Nối mã mới vào cuối `RuleEngine.Items`. Không đổi thứ tự cũ.
3. Chạy `node tools/measure-items.mjs N=ITEM_13 P=ITEM_14 …`. Công cụ đo sprite và in sẵn các dòng cho `ItemCatalog.Pairs` cùng độ tương phản trên nền đỏ.
4. Thêm dòng vào `ItemCatalog.All`, `Pairs` và một `ItemSet` mới trong `Sets`.
5. Cập nhật các check liệt kê đúng 12 mã (`ItemChecks`), rồi chạy lại kiểm thử.

Bộ mới chỉ mở sau khi mọi món của bộ trước đã ra mắt. Thuật toán không cần sửa; kiểm thử chạy với kho giả lập 18 món. Sprite và mã mới vẫn cần chủ dự án duyệt.

Khi gen nối tiếp, công cụ còn làm hai việc: loại draft là biến thể của level đã duyệt, và khi thiếu draft êm thì giữ riêng chúng cho đúng chỗ rồi ghép lại (`AssembleThin`). Mọi giới hạn giữ nguyên. Tùy chọn `avoid=<pool;pool>` của `v5journey pool` bắt lần tìm mới phải ra puzzle khác các draft đã có.

## 5. Kiểm thử thực tế: Level 31–50

Nối tiếp 30 level đầu (seed kế hoạch 43, seed sản phẩm 1). Chủ dự án duyệt **đưa vào run mặc định** ngày 23/12/2026: 20 level này nằm trong `levels/production_journey_levels.json`, run nay dài 50 level. Level 1–30 giữ nguyên. Người chơi đã xong Level 30 sẽ chơi tiếp từ Level 31.

| Level | Lớp, intent | Sản phẩm | Shopping List | Rival | Difficulty | Quality |
|---|---|---|---|---|---|---|
| 31 (L931) | Normal, Preparation | SDBO | B12 | 2 đợt | 57.2 | 55.7 |
| 32 (L932) | Normal, Rescue | ERFO | E7+F6+R6 | 1 đợt | 50.6 | 68.3 |
| 33 (L933) | Hard, Achievement | CLSRFD | L14+C9 | 2 đợt | 72.8 | 56.6 |
| 34 (L934) | Easy, Reward | TMLDB | T5+B11+D3 | không | 9.3 | 71.4 |
| 35 (L935) | Easy, Rescue | TCELF | E14+F3+L3 | 1 đợt (có timer) | 34.1 | 84.3 |
| 36 (L936) | Normal, Territory | SRFO | R9+S6 | 2 đợt | 54.9 | 62.7 |
| 37 (L937) | Hard, Clutch | SRDB | B11 | 2 đợt | 75.8 | 61.5 |
| 38 (L938) | Easy, Release | TMLGDB | G19+L3 | không | 43.4 | 67.8 |
| 39 (L939) | Normal, Rescue | TMCEO | E20 | 2 đợt (có timer) | 61.7 | 70.0 |
| 40 (L940) | SuperHard, Climax | ERFBO | B14+F2 | 2 đợt | 76.8 | 51.6 |
| 41 (L941) | Easy, Satisfaction | SGFO | G9+O2 | không | 23.4 | 72.1 |
| 42 (L942) | Normal, Preparation | TCLGFD | F15 | 2 đợt | 48.5 | 53.4 |
| 43 (L943) | Normal, Territory | TMEL | E13+L6+T1 | 1 đợt | 54.1 | 75.7 |
| 44 (L944) | Hard, CriticalRescue | LSRFB | R13+F4 | 2 đợt (có timer) | 72.6 | 60.7 |
| 45 (L945) | Easy, Satisfaction | CGRFDO | C16 | 1 đợt | 40.5 | 79.5 |
| 46 (L946) | Normal, Achievement | MCEO | E12+O8 | 1 đợt (có timer) | 61.1 | 63.6 |
| 47 (L947) | Hard, CriticalRescue | TMELB | B12+T2+L3 | 2 đợt (có timer) | 71.2 | 67.8 |
| 48 (L948) | Normal, Rescue | LSRD | R9 | 1 đợt | 52.1 | 54.0 |
| 49 (L949) | SuperHard, Climax | CSRFO | S18 | 2 đợt | 80.3 | 60.4 |
| 50 (L950) | Easy, Relief | MEGO | G10+E4 | không | 20.7 | 73.9 |

- Đủ 12 món. Nho, món cuối của Fresh Market, ra mắt ở Level 38: Easy yên, không Rival, 19 quả trong Shopping List.
- 20 level có 20 bộ món khác nhau. Món vắng lâu nhất 5 level (giới hạn 9). Trung bình 23% món giống level liền trước.
- Cặp dễ nhầm nhất trong một level: 0,44 (giới hạn 0,45).
- Cả 20 level đạt mọi gate, đúng lớp độ khó, đường thắng mẫu thắng thật. Gate không bị hạ.

## 6. Quy mô

Nối tiếp Level 30, seed 1 và 7, đều **0 vi phạm**, đủ 12 món, cặp dễ nhầm nhất 0,44:

| Đến level | Bộ món khác nhau | Vắng lâu nhất | Ít nhất / nhiều nhất | Thời gian chọn món |
|---|---|---|---|---|
| 100 | 62–65 | 6 | 0,56 | 0,2–0,3 giây |
| 500 | 226–227 | 6 | 0,52–0,54 | khoảng 1 giây |
| 1.000 | 300–303 | 6 | 0,55–0,58 | khoảng 1,2 giây |

Bài thử này kiểm việc **phân bổ sản phẩm**: nhịp level được lập thật, còn puzzle được dùng lại từ những level có sẵn. Nó không chứng minh rằng đã có 1.000 puzzle hay.

## 7. Kiểm chứng

- ĐÃ KIỂM CHỨNG: `ItemDirectorChecks` 1.086 kiểm tra. Gồm tái lập theo seed, seed khác ra bộ khác, đổi tên trước khi phân bổ không làm đổi kết quả, solver và độ khó giống hệt sau khi đổi món, 100/500/1.000 level, kho giả lập 18 món, và các ca sai phải bị bắt.
- ĐÃ KIỂM CHỨNG: hồi quy Mono, 8 bộ JS và kiểm layout, đồng bộ fixture, đo lại màu sắc và hình dáng từ sprite (`tools/measure-items.mjs --check`). Kế hoạch 4–30 và hai lần chạy generator mẫu cho kết quả giống hệt trước khi sửa.
- ĐÃ KIỂM CHỨNG trong Unity 6000.0.80f1 (batchmode, 23/12/2026): Expanded Unit Checks đạt; Play Mode đạt trên run mặc định 50 level (chơi thắng Level 4, 5, 7, 13, 19, 38, 49, 50; Level 30 ở lần chạy trước khi nối thêm), trên V5.0 và trên V5.2 Balanced. Bài Play Mode trước đó hỏng vì kiểm map ngay khi vừa bấm thoát, trong khi từ `261d20d` (21/12) thoát level đi qua Loading; main sạch hỏng y hệt. Bài kiểm nay chờ Loading xong rồi kiểm đủ các điều kiện cũ.
- CHƯA KIỂM CHỨNG: thao tác tay trong cửa sổ Level Editor, Level 31–50 trên điện thoại, playtest người thật.

## 8. Giới hạn

- **Puzzle là nút thắt, không phải sản phẩm.** Slot Hard và Super Hard cần nhiều lượt tìm mới ra puzzle không trùng họ với level cũ. Đợt đầu định gen 31–60, sau rút còn 31–50 vì thiếu puzzle Super Hard khác biệt; không hạ gate. Gen hàng trăm level cần chạy máy lâu hơn nhiều, chia song song được.
- Level 31 là Normal ngay sau Super Hard 30. Luật tiến trình chấp nhận nhưng có cảnh báo "nên là Easy".
- Nho xuất hiện bằng khoảng 55% món nhiều nhất, vì công cụ chủ động né nho trên level có Rival.
- Độ khó là số đo từ bot, chưa phải người chơi thật.
