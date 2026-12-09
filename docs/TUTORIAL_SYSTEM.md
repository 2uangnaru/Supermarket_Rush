# Tutorial System V1 — Adaptive, non-blocking

## Goal
Teach the five existing level intents without forcing a scripted solution or adding real-time pressure. No changes to level data, rival rules, move limit, refill, booster or visual direction.

| Level | Opening cue | Assistance |
|---|---|---|
| 1 | Swipe two items to match 3 | Suggest one verified swap |
| 2 | Make a square of 4 items | Suggest a genuine square-producing winning continuation; after turn 1 show AI warning separately |
| 3 | Match threatened items first | Suggest direct collection and reduced target exposure |
| 4 | Match below to drop items out of red | Suggest a non-target-collecting swap whose player gravity reduces zone exposure |
| 5 | Plan rescue before rival grabs | Text only initially; offer verified pair after two consecutive invalid attempts or manual Hint |

After initial teaching, use concise contextual text: active warning, collection, retry. All legal swaps remain accepted even if not highlighted. Correct alternate solutions are not penalized. No timer/countdown changes caused by tutorial. Invalid attempts are local presentation state and reset after valid moves, restart, undo or level change. Manual Hint is a prototype/GD control, not a paid booster. No auto hint for later level IDs unless assistance requested.

## Architecture
TutorialGuide is pure C#, based on stable State and RuleEngine outcomes. At a reveal point, enumerate legal moves, prioritize lesson-specific candidates and revalidate authored first move when applicable; certify winning continuation through bounded BFS. If no mechanic-specific winning continuation is proved, use a generic verified hint; if none is proved, return text only. Budget exhaustion is not proof of unsolvability. The cue classification for Gravity is reduced target exposure after player resolution without collecting that item; it is a practical cue heuristic, not individual item identity tracking. No suggestion on terminal states. Level 5 assistance is triggered by invalid swaps, not inactivity; an idle-timer or adaptive learning persistence is deferred.

## Mobile presentation
Separate concise tutorial line in the safe-area Header; actual target/countdown remains visible separately. Green outline on the two suggested cells, red background continues to show danger zone. No dimming, modal, forced gesture, camera movement or extra input lock. Cue hidden while board resolves, refreshed only on stable state, invalid swap, undo, load and explicit hint. All actual art remains placeholder; check small phone/tablet readability in Unity. English placeholder text intended for Tier 1 testing; localization/content tone pending.

## Verification
Standalone C# checks cover initial lessons, assistance level, real square creation, direct/Gravity rescue, winning continuation of suggestions, no state mutations, alternate legal moves, warning without forced swap, terminal states and no misleading hint on a known losing branch. CI compiles actual pure C# core; it does not compile or exercise Unity MonoBehaviour/Canvas. Existing regression tests must still pass.

## Tối ưu Hint

Hiện nội dung hướng dẫn ngay. Luồng tìm nước gợi ý kiểm tra lại một đoạn replay mẫu từ trạng thái thực nếu áp dụng được, hoặc dừng BFS khi tìm được đường thắng đầu tiên. Unity chia công việc theo ngân sách khoảng 2 ms mỗi frame và giữ input hoạt động. Bấm lại Hint trên cùng trạng thái dùng chung tiến trình tìm hoặc kết quả đã có. Đổi lượt hoặc rời board hủy tìm kiếm cũ. Solver báo cáo cho Level Editor vẫn duyệt đầy đủ.
