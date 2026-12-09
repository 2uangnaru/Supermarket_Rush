# Supermarket Rush

Competitive Match Puzzle — puzzle thư giãn, cạnh tranh vui nhộn giữa hai bà nội trợ. USP: dùng Gravity để cứu hàng khỏi Red Zone trước khi AI lấy. Mục tiêu trước mắt là kiểm chứng 5 level, sau đó mới mở rộng 15 level MVP.

**Production direction:** Unity/C#, Android/iOS portrait. Web prototype is a reference harness only.

## Bắt đầu tại đây
1. [AGENTS.md](AGENTS.md) — nguyên tắc không được tự ý thay đổi khi phát triển bằng AI.
2. [Master Context V3](docs/MASTER_CONTEXT.md) — mindset, gameplay, art, reaction, progression và lịch sử quyết định.
3. [Sprint 0: Core + Level Tool + Solver](docs/SPRINT_0_LEVEL_TOOL_SOLVER.md) — quy tắc prototype và acceptance criteria.
4. [5 level fixtures](levels/prototype_levels.json) — board, goal, AI event, lời giải, kết quả kiểm chứng logic.

## Phạm vi hiện tại
5 board đã được replay và kiểm tra bằng mô phỏng BFS độc lập (không refill, không booster). Tất cả có lời giải; L2 có 1 sữa bị lấy trên mọi trạng thái thắng tìm được, L4 không có nước đầu ăn sữa, L5 cần 2 lượt để giải cứu toàn bộ sữa trong zone. Đã có core engine JavaScript độc lập, BFS và web playtest harness; đã có Unity Mobile starter với C# core, fixtures, UI runtime và scene builder; chưa import/compile bằng Unity hay human playtest.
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

## Chạy web reference prototype (không phải production)
Lựa chọn tạm thời: JavaScript ES modules + HTML/CSS thuần, không dependency, dùng để kiểm chứng gameplay trước khi quyết định engine production. Không phải art/engine production.

```bash
git clone https://github.com/2uangnaru/Supermarket_Rush.git
cd Supermarket_Rush
python -m http.server 8000
```
Mở http://localhost:8000/prototype/ trong trình duyệt. Không mở HTML bằng file:// vì phải tải JSON qua HTTP. Chạm hai ô liền kề hoặc vuốt để swap, chọn level, dùng Undo, Hint, Solver Step, Analyze cho GD. Emoji chỉ là placeholder. Reaction là biểu cảm đơn giản; chưa có art tay grab, animation final hay audio.

Chạy test core (Node.js hỗ trợ ES modules): `node tests/core.test.mjs`. Core và logic replay/BFS đã được thực thi trong môi trường JavaScript độc lập: 5/5 thắng theo fixture, tổng 1851 trạng thái, đúng số nước tối thiểu và AI grab/miss dự kiến; script Node và giao diện chưa được chạy trực tiếp trong môi trường Node/browser ở lần commit này. Không coi đây là UI QA pass.

Tiếp theo: kiểm thử thực tế UI, bổ sung Level Editor import/export, replay/debug và metric rescue/nhánh thắng thua theo Sprint 0; hoàn thiện unit tests countdown, stock/deadboard, AI tie-break, AI cascade, win precedence, input và edge cases. Art reference gốc và GDD Word chưa upload. Chỉ mở rộng production sau review Core Fun.

## Mobile starter
- [Mobile responsive specification](docs/MOBILE_RESPONSIVE_SPEC.md) — safe area, responsive fit, touch, tablet và device QA.
- [Unity UI source scaffold](unity/Assets/Scripts/UI/) — geometry + responsive controller; đã có starter project tối thiểu, version pin tạm thời 6000.0.80f1; xem unity/README.md.
- `node tests/mobile-layout-reference.mjs` — kiểm tra toán layout độc lập, 200 cases đã pass trong JS; không thay thế C# compile/device QA.
- Next: import Unity starter, chạy C# checks/replay, tạo scene bằng menu, test Device Simulator và máy thật, build Android APK nội bộ. Không phát triển web thành game chính.

## Unity mobile starter (latest handoff)
Open [unity/](unity/) as project root. Follow [Unity setup & QA guide](unity/README.md). Core C# port, BFS solver, normalized JSON, Safe Area UI, tap/swipe, scene builder and editor verification menu have been authored and committed. Unity Editor/compiler not available here, so this is source-ready for import review, not a verified build. The production art and full Level Editor are still pending.
