# Timed rival authoring CLI

Công cụ dòng lệnh dùng chung Rule Engine, TimeAnalysis và TimedRivalDesigner với Unity (`unity/Assets/Scripts/Core`).
Mọi tỉ lệ là **mô phỏng bot theo giả thuyết tốc độ** (PlayerProfile), không phải tỉ lệ thắng của người chơi.
Thời gian solver chạy không bao giờ được tính là thời gian suy nghĩ.

## Build và chạy (Windows, Mono đi kèm Unity 6000.0.80f1)
```
bash tools/timed-rival/build.sh
"C:/Program Files/Unity/Hub/Editor/6000.0.80f1/Editor/Data/MonoBleedingEdge/bin/mono.exe" tools/timed-rival/bin/timed-rival.exe <lệnh> ...
```
`bin/` bị ignore; không commit file build.

## Lệnh
| Lệnh | Ý nghĩa |
|---|---|
| `scan <canonical.json> [ids]` | Với từng level theo lượt và từng intent (Intro/Tension/Climax): Designer có nên thêm timer không, kèm lý do. |
| `analyze <canonical.json> [ids]` | Báo cáo thời gian của level như đang viết theo 5 profile: win, perfect, activated, pressure, saved, last-second, overtime, last-turn, lost, PTR, TimeoutCost. |
| `design <canonical.json> <id> <intent>` | Bảng đầy đủ ứng viên T × F × expiry, gate nào trượt, điểm số, lý do. |
| `trigger <canonical.json> <intent> [ids]` | Thử Triggered (mọi món mục tiêu × số lượng 1..3). |
| `judge <canonical.json> <id:Intent,...>` | Chấm lại level timed đã viết bằng gate Designer (so với bản tham chiếu theo lượt của chính nó). |
| `generate <intent> <timing> <timedIntent> <seed> <attempts> <want> <out.json> [firstId] [events] [followUps]` (timing: turn, hybrid, true, auto; timedIntent: Intro, Tension, Climax) | Sinh level mới từ Design Intent (Direct, Swap, Cascade, Gravity, Critical, Sacrifice, Relax, FlashSale). `events`: 1 (mặc định) = một Rival Event; N = N event nối tiếp; 0 = generator tự quyết theo intent (Intro 1, Tension 2, Climax tới 3). `followUps`: timing của event #2 trở đi, phân cách dấu phẩy, lặp vòng (`turn`, `hybrid`, `true`, `triggered`, `auto`). Tái lập: cùng tham số → cùng file. Lý do loại in ra stderr. |
| `sequence <canonical.json> [ids]` | Phân tích từng Rival Event của level (nhiều event): có xuất hiện và bị đối mặt trên lời giải không, độ phơi bày và threat lúc kích hoạt, khoảng nghỉ thực tế, cách cứu (Direct/Swap/Gravity/Cascade), số lần grab gây thua / còn gỡ được / cứu sạch, số timer và số threat chạy cùng lúc, biên tồn kho, và kết quả gate chuỗi. |
| `quality <canonical.json> [ids]` | Chất lượng toàn màn (không chỉ nước đầu) theo hai mô hình timing: `slow` (luôn chậm hơn đồng hồ) và `onTime`. Gồm forgiveness theo từng lượt, Hidden Trap (nước gom nhiều nhất nhưng thua), Recovery (sai một nước có còn thắng không), Greedy/Random win và trap trên đường giải. |
| `bench <seedFrom-seedTo> <attempts> [configFilter\|all] [out.md]` | Benchmark generator trên 17 cấu hình intent × timing. Đo: success, thời gian, solvability, trap, recovery, mechanic necessity, độ đa dạng cấu trúc (dedup màu/gương) và chiến lược, phân bố độ khó, tỉ lệ và nguyên nhân loại. Mỗi cấu hình được chạy lại một seed để kiểm tra tái lập. Ví dụ: `bench 1-6 300 all bench.md`. |
| `pack <base canonical> <spec.tsv> <progression> <out canonical> <out unity>` | Dựng pack: verify lại bằng solver, chấm lại bằng Designer (trượt gate thì dừng), ghi canonical + mirror Unity. Cột 7 `review` (tùy chọn) cho phép một level đã duyệt vào pack dù gate đồng hồ còn trượt: `timeDesign` ghi `zoneGrabDesignGate: review` và danh sách lỗi `review`; level khác luôn ghi `pass`. Hiện chỉ L112 dùng cột này (Decision Log 13/12/2026). Level nhiều event: cột intent ghi một intent cho mỗi event (`Turn,Tension`); pack chạy gate chuỗi rồi chấm từng event timed với bản tham chiếu theo lượt của chính event đó. |
| `sale <intent> <bases> <seed> <attempts> <want> <out.json> [firstId]` | FLASH SALE thiết kế ngược (intent: IntroSale, ComboSale, SalePreparation, SaleComeback, LastChanceSale, CompetitiveSale, ReliefSale). bases = `file.json[:ids]` hoặc `gen:<RescueIntent>:<n>`. In lý do loại, bản gần đạt nhất và câu giải thích vì sao dùng SALE. |
| `salereport <canonical.json> [ids]` | Báo cáo chất lượng SALE: solvable có/không SALE, waves cần, openings, meaningful choice, post-sale, stakes, cascade nạp, deadlock, stuck-before-sale, rescue-only, behind/comeback, into-zone, fresh-target-in-zone, win-before-rival, bot có/không SALE, reach sale, flags. |
| `salecompare <canonical.json> [ids]` | So level SALE với bản không SALE công bằng (goal giới hạn bằng kho trên kệ): min, openings, choice, nước có cascade, 4 bot, complexity (bảng markdown). |
| `zone <canonical.json> <id> <event> [out.json]` | So 4 zone mode (fixed/shrink/replenish/relocate) cho một Rival Event: mất ô lúc công bố, trượt chắc chắn, độ phơi bày, bot; khuyến nghị kèm lý do (mặc định giữ Fixed). |
| `zoneintro <canonical.json> <ids\|all> [out.json newId]` | Tìm biến thể Adaptive Zone dễ nhất mà vùng dời hiện ra rõ (ô trống sẵn trong vùng, trigger, goal, countdown), chấm bằng việc Greedy/Random có thấy vùng dời và rival có ra tay trước khi thắng; verify bằng solver trước khi ghi. |
| `zoneteach <canonical.json> <ids\|all> [out.json newId]` | Level dạy Adaptive Zone qua hai chu kỳ: nguồn là một mối đe dọa theo lượt (hoặc chuỗi hai mối), chu kỳ 2 là cùng kệ quay lại ở chế độ Replenish. Chấm bằng việc Greedy/Random thấy vùng chu kỳ 1 mất ô (SOLD OUT) rồi vùng chu kỳ 2 được bù, AI chu kỳ 2 có lấy thật, độ dễ; in lý do loại (`rejected:`). Ghi biến thể tốt nhất nếu có `out.json newId`. |
| `chainintro <canonical.json> <ids\|all> [out.json newId]` | Biến level một mối đe dọa dễ thành chuỗi hai mối (cùng mặt hàng, sức chứa 1, cảnh báo 2–3 nước, mỗi lúc một vùng đỏ) để giới thiệu Multi-Rival; lọc bỏ biến thể thắng trước khi mối 2 xuất hiện hoặc mối 2 thường rỗng. Không có ứng viên trên catalog hiện tại (thắng trước mối 2), nên L315 lấy từ pool `generate ... Tension ... 2 turn` (xem `sources/sale/regen.sh`). |
| `salepack <spec.tsv> <progression> <out canonical> <out unity>` | Dựng pack FLASH SALE: verify lại bằng solver, SaleAnalysis không được NO_SOLUTION; srcId `950/nosale` tạo baseline không SALE. |
| `profile <canonical.json>...` | Độ khó proxy (1 - trung bình thắng Random/Greedy/Objective), mechanics, min, complexity, comeback, cascade. |
| `progression <beats.tsv> <base canonical> <pack canonical>...` | Progression Director: điền beat plan bằng level trong pool, so với 15 level cũ (before/after), gate cứng và điểm mềm (novelty, learning load, repetition, similarity, curve, tension-release, comeback, mastery). Mã thoát 1 nếu vi phạm gate cứng. |
| `progcompare <base canonical> <pack canonical>... -- <beats.tsv>...` | So nhiều beat plan × giới hạn số level SALE {3,4,5,6,∞} × khoảng cách tối thiểu {1,2,3}; in bảng ứng viên, tần suất SALE, sổ SALE trả lời câu hỏi GD (tiếng Việt) và slot gợi ý cho level pack chưa dùng. Mã thoát 1 nếu không ứng viên nào qua gate cứng. |
| `v5replay <canonical.json>` | Audit FLASH SALE: số món thực rơi (frame Sale) so với cấu hình trên expected solution, từng wave. |
| `v5eval <a.json+b.json> id:Intent:Class:display,...` | Chấm V5 một chuỗi level: Difficulty (lớp, điểm, confidence), Quality, Tension, near-loss/rescue/comeback/clutch/trap, restock trên mọi đường thắng, gate. |
| `v5slot <display:Class:Intent:flags> <seed> <evals> <want> <seedFiles>` | Tìm level cho một slot (mutate seed + RefillDesigner), in nguyên nhân loại và bản gần đạt nhất. Cờ `items=auto` (kèm `after=<đã duyệt>`, `itemseed=<n>`) để Item Director chọn sản phẩm, hoặc `items=TMEO`. |
| `v5build <plan.tsv> <seed> <evals> <alts> <out.json> <seedFiles> [catalogVersion] [firstId]` | Dựng catalog V5 theo plan (pin Level 1–3), verify solver 500k, đánh giá lại, ghi block `v5`. Slot không có ứng viên báo `NO CANDIDATE`, mã thoát 1. |
| `v5report <out.md> <name=catalog.json>...` | Level Quality, FLASH SALE per wave, Progression và so sánh phương án (markdown). Mã thoát 1 nếu catalog đầu vi phạm gate cứng. |
| `v5bench <seedFiles> <seed> <evals> <tsv> <md> [slots]` | Generator V5.1: benchmark độ khó trên pool và draft của các slot (thành phần, gate công bằng, hành vi bot) ra TSV/markdown. |
| `v5calib <tsv> <md>` | Hiệu chỉnh classifier: trần khả thi (p99 nhóm công bằng), tương quan thành phần, band tối ưu kappa, confusion matrix. |
| `v5audit <catalog.json> <out.md>` | Bảng metric V5.1 từng level: rescue stakes/critical, gravity/cascade, miss, relocation, sale comeback, contested restock, empty wave, strategy clusters. |
| `v5rescue <a.json+b.json> <out.md>` | Generator V5.2: bảng Rescue/GravityRescue/CriticalRescue từng level (casual win, cơ hội cứu, stakes/critical/decisive, choice, readability, gravity moments/stakes/choice/readable/planned) và gate V5.2. |
| `v5fill <catalog.json> <out.json> <v5.0\|v5.1\|v5.2> [board=<id>:ROW/ROW/...] [ids=<id,id>]` | INITIAL BOARD MUST BE FULL (20/12/2026): lấp mọi ô trống đầu level của một catalog V5. Thử mọi cách lấp không tạo match, giải lại, đánh giá lại với intent/target/display đã ghi; chỉ giữ phương án qua mọi gate, giữ lớp đo, Casual/Skilled giảm ≤ 5 điểm, đường thắng giảm ≤ một nửa, Tension lệch ≤ 15, Quality giảm ≤ 10. Không đạt thì retune nhỏ nhất (trigger/countdown ±1, mục tiêu ±1, một đổi chỗ/đổi màu, hai đổi chỗ). `board=` ghim board do owner chọn (vẫn kiểm đủ). Ghi lại board, lời giải, verification, metadata `v5`, ghi chú. |
| `v5patch <catalog.json> <out.json> <id> <ROW/ROW/...> [trigger=<t>] [countdown=<c>]` | Retune một level của catalog bất kỳ (kể cả pack): board mới và nhịp event đầu, giải lại bằng solver C# (`expectedSolution`, `verification`). Board đầu phải qua INITIAL BOARD MUST BE FULL. |
| `v5charge <catalog.json> <out.jsonl> <v5.0\|v5.1\|v5.2> [ids=<id,id>] [default=Intent:Target]` | Audit năng lượng FLASH SALE (22/12/2026): mỗi level một dòng JSON gồm report V5 (difficulty, quality, tension, gate) và `ChargeReport`: tỷ lệ thắng theo nhóm chiến lược (Random, ưu tiên Shopping List, ưu tiên SALE, cứu hàng, nhìn trước, Beginner/Casual/Skilled), số nước và thời lượng ước tính, tỷ lệ và thời điểm kích hoạt SALE, thắng có/không qua SALE, lựa chọn List–SALE, kẹt board, thiếu năng lượng khi cần, nước chỉ để tích, near-loss, comeback, Experience. Tính chính xác trên đồ thị `RuleEngine`. |
| `v5tune <catalog.json> <out.json> <v5.0\|v5.1\|v5.2> ids=<id,id> [evals=300] [seed=1] [unique=<catalog>] [exclude=<catalog>]` | Cân bằng lại một level V5 từ phiên bản hiện tại bằng `GeneratorV5.Mutate` (board, mục tiêu, Rival, ngưỡng/số đợt/thành phần SALE). Ứng viên phải qua mọi gate V5 và gate năng lượng, giữ lớp đo được, Tension lệch ≤ 15, board đầy và không trùng. Fitness = 0,4 Quality + 0,6 Experience − 0,3 \|ΔD\| − 0,5/ô hoặc tham số sửa; Level ≤ 10 không được giảm Casual win. Chỉ thay khi level đang trượt gate hoặc fitness tăng ≥ 3. Chạy nhiều seed và chọn bản tốt nhất. |
| `v5items compare\|apply <catalog.json>[+<catalog.json>] [production-v5\|v5.2-line\|balanced\|conservative\|active\|hypothesis] [samples=6000] [seed=1] [out=<file.md>]` | Fresh Market (22/12/2026): lịch giới thiệu 6 món mới. `compare` in bảng audit progression (lớp, Rival, SALE, mechanic gặp lần đầu), so sánh baseline, giả thuyết trong brief và ba triết lý (thận trọng, cân bằng, chủ động; mỗi triết lý là lịch tốt nhất của tìm kiếm có seed + local search) trên cùng tiêu chí, kèm độ nhạy trọng số. `apply` đổi tên item của từng level theo pool đã lập (board, Shopping List, Rival target/activateItem, hàng FLASH SALE) và ghi chú; từ chối catalog đã có món mới hoặc lịch vi phạm. Luật không phân biệt danh tính item nên solver và mọi số liệu giữ nguyên (`ItemChecks`). Generator: `SlotSpec.Items` đổi tên level chấp nhận theo màu palette. |
| `v5items auto <đã duyệt>[+...] <level mới> <out.json> [seed=1]` | Item Director (23/12/2026): tự chọn sản phẩm cho level nối tiếp dải đã duyệt, rồi kiểm mapping, solver và đánh giá lại; sai một level thì không ghi. |
| `v5items audit <catalog>[+...] [from=<display>]` | Kiểm luật sản phẩm từ một level trở đi và in số lần xuất hiện, thời gian vắng, số bộ khác nhau. |
| `v5items scale <đã duyệt>[+...] <level cuối> [seed=1] [puzzles=<catalog>[+...]]` | Thử phân bổ cho dải dài bất kỳ (100, 500, 1.000 level) và in thời gian. |
| `v5journey plan <from> <to> <planSeed>` | Lập nhịp cho một dải level: cảm xúc, lớp độ khó, kiểu Rival, số đợt SALE, bài học mới. Cùng một mã cho 4–30 và 31+. |
| `v5journey pool <from> <to> <planSeed> <display\|all> <variant a-b> <evals> <want> <out.json> [seed=1] [seeds=<catalog;catalog>]` | Tìm level cho các slot của kế hoạch. Level tốt gặp trên đường được giữ cho slot khác nếu hợp. `seeds`: level đã qua gate làm điểm xuất phát, bản trùng bị loại. |
| `v5journey assemble <from> <to> <planSeed> <pool dir> <pins.json\|-> <id,id,id\|-> <out.json> <catalogVersion> <firstId>` | Chọn chuỗi tốt nhất, chia sản phẩm cho cả dải, đánh giá lại đầy đủ rồi ghi catalog. Từ chối ghi khi thiếu slot hoặc vi phạm luật. |
| Thêm `after=<catalog đã duyệt>` vào mọi lệnh `v5journey` (và `- -` cho phần pins) | Nối tiếp dải đã duyệt: level cũ chỉ được đọc, biến thể của level cũ bị loại, sản phẩm do Item Director chọn (`itemseed=1`), chỉ ghi level mới. `<pool dir>` nhận nhiều thư mục `a+b`. |

Mọi lệnh `v5*` nhận thêm `classifier=v5.0|v5.1|v5.2` (mặc định v5.2: V5.1 + gate Rescue/Gravity theo ý đồ và gate SALE dưới mọi timing của timer). Plan flag V5.1: `cycles=N`, `multi`, `mixtimed`, `adaptive`, `fresh=x`, `motif=<RescueIntent>`; V5.2: `casual=x` / `casualmax=x` (cửa sổ Casual win của slot, ví dụ Hard đầu tiên không chặn người chơi sớm).

Tạo lại pack mẫu:
```
mono tools/timed-rival/bin/timed-rival.exe pack levels/prototype_levels.json tools/timed-rival/sources/pack.tsv 1,2,3,4,5,6,105,7,8,102,9,10,106,11,110,12,107,13,112,14,108,113,111,15 levels/time_rival_levels.json unity/Assets/Resources/TimeRivalLevels.json
```
`sources/`: các file `*_seedN.json` do lệnh `generate` trong repo sinh ra (lệnh đầy đủ ghi ở `pack.tsv` và TIME_BASED_RIVAL.md §5); chạy lại cho file giống từng byte. Các file cũ (`*_0.json`, `-surplus`) từ RD sandbox phase 1 được giữ để tra cứu; trong số đó chỉ 102 còn trong pack. `tension-flashsale-true_seed2.json` (109) giữ làm dự phòng, không còn trong pack.
Mirror Unity cũng được tạo bằng `node tools/sync-unity-fixtures.mjs`; CI so sánh hai bản này.
Vùng đỏ chỉnh lại sau luật "Rival lấy hết hàng trong vùng đỏ" giữ vùng cũ ở `previousZone` (và `legacyZone` nếu vùng của luật capacity cũ khác nữa) để Continue dựng đúng ván đã lưu; sửa file nguồn bằng tay thì giữ hai trường này. Tương tự, đổi `timerSeconds` của level đã phát hành thì ghi timer cũ ở `previousTimerSeconds` để đồng hồ đã hết trong ván lưu vẫn hết khi Continue.

Tạo lại pack FLASH SALE (ĐỀ XUẤT, id 301–304, 307–309, 311–314):
```
bash tools/timed-rival/sources/sale/regen.sh
mono tools/timed-rival/bin/timed-rival.exe salepack tools/timed-rival/sources/sale/pack.tsv 1,2,3,302,4,312,5,6,7,105,8,304,102,10,313,12,315,14,112,15 levels/flash_sale_levels.json unity/Assets/Resources/FlashSaleLevels.json
B=tools/timed-rival/sources/sale
mono tools/timed-rival/bin/timed-rival.exe progcompare levels/prototype_levels.json levels/time_rival_levels.json levels/flash_sale_levels.json -- $B/beats-sale-slot4.tsv $B/beats-sale-slot4-adaptive.tsv $B/beats-sale-slot5.tsv $B/beats-sale-slot6.tsv $B/beats-sale-slot8.tsv > $B/progression.md
```
`regen.sh` chỉ sinh lại nguồn v2; nguồn v1 giữ nguyên file (xem đầu script). Trường level `saleRescue: "early"` (tùy chọn GD) cho đợt kế tiếp đến sớm khi board kẹt; mặc định kẹt thì thua.
Luật và chỉ số: [docs/FLASH_SALE.md](../../docs/FLASH_SALE.md).
