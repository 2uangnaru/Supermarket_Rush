# Supermarket Rush — chỉ dẫn cho AI / team
Nguồn gốc: thiết kế đã thảo luận đến GDD V3.0 (09/12/2026). Đây là bộ ngữ cảnh chuyển giao, không phải game đã build. Đọc [Master Context](docs/MASTER_CONTEXT.md) trước khi sửa logic.

## Product mindset (không tự ý đổi)
- Competitive Match Puzzle: thư giãn, satisfying, hài hước, cạnh tranh công bằng. Người chơi thắng vì hiểu puzzle, không vì AI nhường hay vì phản xạ nhanh.
- USP: dùng Gravity cứu hàng khỏi Red Zone; AI là một phần của thiết kế level chứ không phải bộ phá game ngẫu nhiên. Mỗi threat có mục đích, cách cứu, hậu quả và đường thắng kiểm chứng được.
- Core được chọn: swap 4 hướng giữa hai ô liền kề; match ngang/dọc từ 3 món hoặc vuông 2x2; thu thập union các ô match, gravity và cascade. Không quay lại tap group/drag connect nếu chưa được chủ dự án duyệt.
- AI bắt đầu tranh hàng ở level 2. Vùng đỏ giữ nguyên tọa độ trong thời gian cảnh báo. Khi đến lượt Rival, board đã resolve xong swap, gravity và cascade của người chơi; Rival lấy mọi món còn trong vùng đỏ. Quy tắc áp dụng cho catalog gốc và hai pack. Win của người chơi vẫn được xét trước Rival.
- Time-Based Rival (ĐÃ DUYỆT 10/12/2026, nhánh feature/time-based-rival, chờ review): Turn-Based vẫn là mặc định. Timer chỉ đếm thời gian hoạt động (board ổn định, không modal/pause/nền), Hybrid luôn có sàn số nước bảo đảm (countdown) và chỉ lấy sau nước kế tiếp; True (expiry immediate, floor có thể bằng 0) chỉ dùng trên board có hàng dư, vùng đỏ nhỏ, còn đường phục hồi, và đang CHƯA CHỐT vì đi ngược luật "không lấy khi người chơi đang suy nghĩ". Mọi trường hợp: lấy hàng chỉ khi board ổn định, không giữa cascade. Không có timer toàn level; chỉ thêm timer khi Designer chứng minh hay hơn bản theo lượt. Xem docs/TIME_BASED_RIVAL.md.
- Multi-Rival Event (ĐÃ DUYỆT 11/12/2026, đã merge main sau smoke test Unity): một level có thể có nhiều Rival Event, mỗi event độc lập về mode, kích hoạt, countdown, timer, vùng đỏ và thời gian nghỉ. Ưu tiên nối tuần tự bằng `after`/`rest` để mỗi lúc chỉ một vùng đỏ và một đồng hồ. Level đầu game giữ một mối đe dọa. `target` dùng làm trọng tâm phân tích của designer. Ván lưu trước luật mới dùng cả `target` và `capacity` để dựng đúng lịch sử. Xem docs/TIME_BASED_RIVAL.md §11.
- FLASH SALE và Adaptive Red Zone (ĐÃ DUYỆT Core Logic, FLASH SALE, Adaptive Zone và Generator V2 ngày 13/12/2026; đã kiểm chứng Unity và merge main ngày 13/12/2026 — xem docs/CODEX_HANDOFF.md): đợt nạp hàng hữu hạn, deterministic, theo nước hợp lệ; hàng chỉ rơi vào ô trống còn nạp được, không bao giờ vào ô SOLD OUT; rival luôn xử lý trước SALE cùng lượt; kiểm tra thua tính cả nguồn hàng tương lai. Zone thích ứng chỉ resolve lúc công bố, cố định suốt countdown, không lớn hơn vùng gốc, không chứa ô SOLD OUT lúc công bố, không nhìn loại hàng; mặc định Fixed. Board kẹt trước SALE thì thua; SALE sớm chỉ là tùy chọn GD từng level (`saleRescue`), không phải luật chung. Level không có sale/zone mode chạy y hệt main. Pack thử nghiệm 301–317 không ghi đè catalog. Director: trong 10 level đầu không có hai level khó (≥ 0,85) liền nhau, không dạy mechanic mới ở level khó (> 0,6). Xem docs/FLASH_SALE.md.
- Generator V5 (ĐỀ XUẤT 16/12/2026, nhánh feature/generator-v5, chờ duyệt và Play Mode): run mặc định chơi `Resources/ProductionLevels.json` (20 level, Level 1–3 là level đã duyệt, không đổi) mà không cần bật pack; save slot riêng `.production`, migrate số level đã qua từ slot cũ. Từ Level 4 mọi level có FLASH SALE và **mọi trạng thái thắng** phải đi qua ít nhất một wave thực nhập ≥ 1 món, không trạng thái thắng nào đi qua wave nhập 0 món (kiểm exhaustive, đếm `Frame.Cells`, không dùng cấu hình). Ba trục Difficulty/Quality/Tension độc lập; 4 lớp Easy 0–29, Normal 30–54, Hard 55–79, Super Hard 80–100; Measured ≠ Target thì trượt, không đổi nhãn, không hạ gate để đủ số level; bot win ≠ human win. Không thêm luật, UI badge hay art. Xem docs/LEVEL_DESIGN_MINDSET_V5.md.
- Hai nhân vật đều có feedback: avatar mặc định, dynamic reaction ở sự kiện có ý nghĩa, cả bên được lợi lẫn bên bị mất đều phản ứng phù hợp. Không che board, không khóa input chỉ để phát reaction.
- Art: polished stylized 3D casual sạch, không noise, đúng visual gameplay đã duyệt (xem Master Context). Không tự đổi nhân vật, góc nhìn, palette hoặc layout sang style khác.
- MVP 10–20 level, mục tiêu 15; trước hết chứng minh core fun bằng 5 level, không mở rộng shop/meta/ads/skin/mechanic hàng loạt.

## Quy tắc làm việc
1. Phân biệt rõ ĐÃ DUYỆT, ĐỀ XUẤT, CHƯA CHỐT, ĐÃ KIỂM CHỨNG. Ghi thay đổi vào Decision Log trong Master Context.
2. Đọc repo/engine/version hiện có trước khi chọn công nghệ; không tự giả định Unity project tồn tại. Nếu chưa có project, đề xuất lựa chọn rõ ràng và ghi giả định.
3. Logic deterministic, tách presentation; level data và solver dùng cùng rule engine. Không random refill không kiểm soát, không thay đổi AI âm thầm, không dùng animation để quyết định logic.
4. Tạo level từ design intent và lời giải ngược; kiểm tra các nhánh sai, trạng thái vô nghiệm, số lượt tối thiểu và đường thắng không booster.
5. Ưu tiên playable vertical slice gồm 5 level và test; báo rõ asset placeholder, test nào đã chạy, lỗi hoặc giới hạn. Không tuyên bố build/push/solver thành công nếu chưa xác minh.
6. Giữ tài liệu tiếng Việt, thuật ngữ chuyên ngành tiếng Anh khi cần. Commit nhỏ rõ ràng; không force push, không ghi đè công việc người khác. Không đưa thông tin cá nhân, token, secret hay dữ liệu ngoài dự án vào repo.

## Mobile-first decision (đã duyệt)
Android/iOS portrait, Unity/C# production direction; web chỉ tham chiếu logic. Đọc docs/MOBILE_RESPONSIVE_SPEC.md. Bắt buộc Safe Area, fit board theo cả chiều rộng/cao, square cells, touch input responsive, hỗ trợ phone/tablet dọc, avatar-only khi không đủ chỗ pop-in. Không cố định pixel, không che board, không đổi core vì aspect ratio. Test nhiều màn hình trước khi review visual. Unity version/build chưa được xác nhận.

## Visual review IDs (mandatory)
Read docs/VISUAL_ASSET_ANIMATION_MAP.md before any asset or animation change. Stable IDs (BG_, HUD_, BOARD_, CHAR_, HAND_, ITEM_, ANIM_, CELL_Rxx_Cxx) are a review contract with the owner. Do not rename/reuse existing IDs; add new ones. Preserve responsive anchors and logic. Only sprite-bound slots load by filename; reserved clip/FX locations require explicit implementation. Do not claim final art or Unity QA from standalone CI.

## Atomic changes
Commit interdependent source, fixture, generated mirror and test updates together. Verify the exact main HEAD workflow, not a previous commit. Do not suppress failing tests or force-push. Analytics V1 is opt-in local-only; never commit tester logs.

## Codex handoff
Read docs/CODEX_HANDOFF.md for local acceptance gates. Never infer a running local agent or Unity build from GitHub connection/CI. Preserve user local edits; verify HEAD and actual Unity compile separately.
