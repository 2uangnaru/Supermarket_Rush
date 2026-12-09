# Supermarket Rush

Competitive Match Puzzle — puzzle thư giãn, cạnh tranh vui nhộn giữa hai bà nội trợ. USP: dùng Gravity để cứu hàng khỏi Red Zone trước khi AI lấy. Mục tiêu trước mắt là kiểm chứng 5 level, sau đó mới mở rộng 15 level MVP.

## Bắt đầu tại đây
1. [AGENTS.md](AGENTS.md) — nguyên tắc không được tự ý thay đổi khi phát triển bằng AI.
2. [Master Context V3](docs/MASTER_CONTEXT.md) — mindset, gameplay, art, reaction, progression và lịch sử quyết định.
3. [Sprint 0: Core + Level Tool + Solver](docs/SPRINT_0_LEVEL_TOOL_SOLVER.md) — quy tắc prototype và acceptance criteria.
4. [5 level fixtures](levels/prototype_levels.json) — board, goal, AI event, lời giải, kết quả kiểm chứng logic.

## Phạm vi hiện tại
5 board đã được replay và kiểm tra bằng mô phỏng BFS độc lập (không refill, không booster). Tất cả có lời giải; L2 có 1 sữa bị lấy trên mọi trạng thái thắng tìm được, L4 không có nước đầu ăn sữa, L5 cần 2 lượt để giải cứu toàn bộ sữa trong zone. Chưa có project/engine, chưa có bản chơi được hay playtest.
L2 trên đường mẫu bị lấy sữa khi mục tiêu sữa đã hoàn thành: phù hợp giới thiệu AI không phạt nặng, nhưng cần review cảm xúc người chơi. L3 có thể thắng trước khi AI thực hiện, cần review thời lượng tutorial.
Các số BFS là số trạng thái theo cách định nghĩa key trong Sprint 0, không phải số đường thắng khác nhau.

## Sprint 01–04: Development kickoff
- S01: xác nhận engine/version và môi trường. Nếu chưa có Unity project, ghi lựa chọn engine, version và lý do trước khi khởi tạo. Không cam kết build Unity khi chưa có môi trường. Tách runtime logic và presentation; không thêm feature ngoài scope.
- S02: deterministic board state, swap, match union, gravity, cascade, goals, invalid rollback, win/lose. Tải JSON fixture, debug board, step/replay. Unit tests theo Sprint 0.
- S03: rival event, fixed red zone, countdown theo lượt, grab capacity/type và thứ tự resolve. Hiển thị UI cảnh báo; feedback cả hai nhân vật. Chưa cần asset final. Test L2/L4/L5 đặc biệt.
- S04: Level Tool và Solver dùng chung core engine; verify toàn bộ 5 fixture, xem nhánh sai, min moves, winning first moves, rescue margin. Chỉ sau khi pass mới review Core Fun và làm vertical slice.
- S05: Art & Game Feel theo reference đã duyệt, animation hand grab, square collect, combo, dual reaction. Không thay style bằng asset tùy ý.
- S06–07: 15 level, tutorial, MVP UI, tracking, QA và market test sau khi core được duyệt.

## Art/GDD handoff (cần bổ sung file gốc)
File Word gốc: Supermarket_Rush_Master_GDD_v3_Tieng_Viet.docx.
Gameplay reference dọc đã duyệt: Generated image 1.png (và image(20261209-053830).png trong chat).
Animation concept: Supermarket_Rush_Dynamic_Rival_Demo.mp4 (mockup layer, chưa final).
Các file binary này chưa được upload vào repo; lấy đúng bản từ chủ dự án/attachment trước khi làm art. Không thay bằng ảnh tìm kiếm hoặc storyboard cũ. 
MVP art: 2 nhân vật, 6 grocery, board, UI. Dynamic Dual Reaction cả hai phía, không cản board.
 
## Definition of done mỗi sprint
Có thay đổi commit được kiểm tra, hướng dẫn chạy, test/replay hoặc ghi rõ blocker và các test chưa chạy, screenshot/video cho phần visual. Báo branch, commit, giả định mới, rủi ro, mục cần chủ dự án duyệt. Không tự coi tài liệu hoặc bản wireframe là implementation.
