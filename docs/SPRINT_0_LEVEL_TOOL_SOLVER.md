# Sprint 0 — Core, Level Tool & Solver (09/12/2026)

Đọc AGENTS.md và MASTER_CONTEXT.md trước. Tài liệu bổ sung GDD V3, không thay thế art reference hay quyết định sản phẩm. Các luật dưới đây là cấu hình prototype kiểm chứng, chưa khóa production.

## Rule engine prototype
- Swap hai ô có hàng khác loại liền kề 4 hướng. Không swap vào ô trống. Nếu không tạo match thì rollback, không mất lượt.
- Match ngang/dọc >=3 hoặc vuông 2x2 cùng loại. Union các ô match đồng thời, không đếm trùng, không có special item. Board đầu không có match sẵn.
- Remove toàn bộ match, credit player, gravity từng cột xuống dưới, giữ thứ tự tương đối; không refill trong 5 level này. Lặp đến stable. Cascade wave là một đợt resolve.
- Win nếu toàn bộ nhu cầu còn thiếu bằng 0, kể cả trước AI. Sau player resolve: tăng turn hợp lệ, cập nhật threat. Event trigger sau N lượt hợp lệ hoàn tất (0 = ngay đầu level). Due turn = triggerTurn + countdown; cảnh báo countdown ban đầu không giảm ngay khi mới trigger. Vùng cố định theo tọa độ, AI lấy trực tiếp tối đa capacity ô đúng loại hiện còn trong vùng, tie-break row-major (trên xuống dưới, trái sang phải). Không đổi vùng hay target giữa countdown. Nếu không có target thì grab hụt. Mỗi event thực hiện một lần.
- Sau AI remove: gravity và resolve cascade; credit cascade cho player trong prototype, không credit hàng AI chộp. Win check tiếp. Lose nếu thiếu stock theo từng loại hoặc không còn swap hợp lệ; không shuffle, không move limit, không booster. Một rival, một event mỗi board có threat. AI completion chưa là lose condition.
- State logic deterministic, không phụ thuộc animation. Reaction cả hai nhân vật; avatar mặc định, dynamic pop-in chỉ cho sự kiện có ý nghĩa. Không khóa input thêm vì reaction. AI chộp bằng tay tím; rescue sát nút có grab hụt.
- Lưu cấu hình refill, AI cascade ownership, dead board, move cap dưới dạng policy để thử nghiệm sau; không tự ý mở rộng scope.

## Level editor
P0: board grid 4x4–8x8, item palette, mục tiêu, red-zone cells, event trigger/countdown/target/capacity; chỉnh, reset/undo; import/export JSON; play mode, step simulation từng wave, replay lời giải; validate board đầu, stock, event và solver. Zone có tọa độ 1-based (row,column). Mỗi level ghi designIntent, expectedSolution, fail consequence, tutorial hint; không đánh giá difficulty chỉ bằng board size.
P1: refill queue deterministic, batch bot simulations, report/export. P2: auto generation sau khi core được kiểm chứng.
Data model: id, rows, columns, board (chuỗi theo hàng, '.' trống), goal map, rivalEvents, policies, expectedSolution, designIntent, verification. JSON fixture ở levels/prototype_levels.json. Không coi 5 fixture là production-ready.

## Solver
Dùng cùng rule engine với gameplay. Search BFS cho board nhỏ, canonical state = board stable + remaining demand + valid turn + pending/executed events (và refill queue nếu bật). Lưu trạng thái visited, parent/edge để replay. Enumerate mỗi cặp ô kề nhau một lần (right/down), bỏ invalid. Check win trước pruning; prune thiếu stock, không còn move. Dừng nếu vượt state/time budget và báo UNKNOWN, không kết luận unsolvable. Với không refill mỗi valid move xóa >=3 item nên cây hữu hạn. Nếu sau này có refill/shuffle phải bảo toàn state/rng seed/counter.
Metric: solvable (true/false/unknown), minimum winning moves, valid first moves, winning first moves (duyệt từng branch hoặc reachability), min rescue moves, rescue margin = countdown - min rescue moves, stock surplus = available stock - remaining demand, threat = expected steal - surplus, critical stock loss, dead-board branches, number of distinct winning terminal states (không phải số đường thắng), state count, cascade waves, actual stolen count. Phân biệt cứu hàng khỏi zone bằng gravity với collect trực tiếp; tính số hàng còn trong zone sau player resolution. Bot Random/Greedy/Objective/Rescue/Lookahead sau prototype.
QA: test match ngang/dọc/square/overlap, no-match rollback, gravity order, multi-wave, empty cell, start stable, countdown trigger, fixed zone, tie-break, cap, AI miss, cascade ownership, win before AI, stock conservation, terminal deficit/dead board.
Acceptance 5 level: L1 match; L2 square + AI lấy dư, vẫn thắng; L3 direct collect trước AI; L4 không có nước đầu collect milk, gravity cứu; L5 không thể giải cứu hết target bằng một nước đầu, có đường thắng sát nút. L3 lời giải 1 lượt thắng trước AI nên cần feedback thắng/chộp hụt mang tính biểu diễn không đổi logic. L2 lời giải kiểm chứng vẫn cho AI lấy sữa dư, nhưng cần playtest để người chơi không khó chịu vì mất hàng. 
## Kết quả kiểm tra reference Python BFS
L1 18 states / 12 terminal win / min 1; L2 60 / 1 / min 5; L3 98 / 5 / min 1; L4 145 / 7 / min 3; L5 1530 / 36 / min 7. Search hết hàng đợi theo state bao gồm cumulative steal count và turn; state counts chỉ đối chiếu khi key và pruning giống nhau. Tất cả initial stable, 5 lời giải replay thành công; L2 mọi winning terminal state tìm được có 1 milk stolen; L4 và L5 không có nước đầu collect milk; L5 tất cả valid first move còn >=1 milk trong zone. Đây là kiểm chứng mô phỏng độc lập, chưa phải test game engine hay playtest.
## Next
Dev chọn engine/version, dựng deterministic core + tests, implement fixtures, solver rồi chạy lại acceptance. Sau đó vertical slice đúng art và Dual Character Feedback. Không production 15 level trước core review.
