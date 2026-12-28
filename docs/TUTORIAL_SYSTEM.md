# Tutorial System

## TUT lần đầu ở Level 1, 2, 4 và ba level mở booster

Level 1 và Level 4: đã lên main 24/12/2026. Level 2 (AI và vùng cảnh báo): đã lên main 28/12/2026 theo yêu cầu chủ dự án sau khi xem demo. Chưa thử trên máy thật và với người chơi mới.

Level 6, 12, 21 (booster): lên main 28/12/2026 theo yêu cầu chủ dự án để chơi thử, chờ xác nhận sau khi thử.

Người chơi mới được chỉ tận tay đúng sáu lần. Mỗi bài chỉ hiện một lần, và không hiện ở level đã qua.

| Level | Bước | Chữ trên khung | Phần được chiếu sáng |
|---|---|---|---|
| 1 | Mục tiêu | Collect 3 tomatoes! | Shopping List và mọi quả cà chua |
| 1 | Vuốt | Swipe to line up 3 tomatoes! | Các ô của match, bàn tay vuốt mẫu |
| 2 | Lượt đầu | (không có chữ) | Không làm tối, người chơi tự đi |
| 2 | AI báo trước | I'm taking everything in this zone! (mặt AI) | Các ô của vùng, viền vàng quanh số lượt |
| 2 | Đối phó | 1 move left! Grab what you need first! | Vùng, các ô của match, Shopping List, số lượt, bàn tay |
| 2 | Sau lượt AI | She took 3 items! Now finish your list. | Không làm tối |
| 4 | Vì sao cần SALE | You need 9 eggs. The shelf has only 8! | Shopping List và mọi vỉ trứng |
| 4 | Tích SALE | Match items not on your list to fill FLASH SALE! | Các ô của match, thẻ FLASH SALE, bàn tay |
| 4 | Nước cuối | One more off-list match to start the SALE! | Như trên |
| 4 | Hàng về | Fresh items are in! Now finish your list. | Không làm tối |
| 6 | Mở Undo | New booster! Undo takes back a move. | Nút Undo, viền vàng |
| 6 | Đi thử | First, make this move. | Các ô của match, bàn tay vuốt mẫu |
| 6 | Dùng thử | Changed your mind? Tap Undo! | Nút Undo, bàn tay chạm |
| 12 | Mở Đảo hàng | New booster! Shuffle mixes up the shelf. | Nút Đảo hàng, viền vàng |
| 12 | Dùng thử | Need a new layout? Tap Shuffle! | Nút Đảo hàng, bàn tay chạm |
| 21 | Mở Búa | New booster! Hammer grabs any item. | Nút Búa, viền vàng |
| 21 | Cầm Búa | Tap the Hammer to pick it up! | Nút Búa, bàn tay chạm |
| 21 | Chọn món | Now tap an item. Try this one! | Món nên lấy, bàn tay chạm |
| 6, 12, 21 | Dùng xong | Your move is back! / All mixed up! / Got it! + 1 free ... left. | Không làm tối |

- Level 4 là level đầu tiên có FLASH SALE. Code tự tìm level này, không ghi cứng số 4. Số món và tên món lấy từ level.
- Level 2 là level đầu tiên có AI, cũng do code tự tìm. Ở level này không nước nào cứu được hết đồ trong vùng (đã thử mọi nước hợp lệ), nên bài học không hứa cứu hết mà dạy lấy món mình cần trước. Bàn tay ưu tiên nước lấy được món cần trong vùng và vẫn còn đường thắng; không còn đường thắng thì chỉ hiện chữ. Chữ nói "this zone" thay vì "red zone" vì vùng đang hiển thị màu tím.
- Bài Level 2 chỉ ghi nhớ đã học khi AI lấy xong mà ván còn tiếp. Thua ngay ở lượt đó thì lần chơi lại vẫn có bài học.
- **Bài booster** ở đúng level mở booster đó (`BoosterRules.UnlockLevel`), và chỉ khi còn lượt. Lượt dùng trong bài là một trong hai lượt tặng, nên sau bài còn 1 lượt để dùng thật.
  - Ghi nhớ đã học ngay khi lượt được dùng. Người chơi không dùng mà đi tiếp thì bàn tay hỏi lại sau hai nước đầu, sau nước thứ ba thì thôi hẳn và giữ nguyên hai lượt.
  - Level 6: nước đi thử gom món cần và vẫn còn đường thắng, nên bỏ qua Undo cũng không sao. Level 21: bàn tay chỉ món cần, lấy được nhiều nhất và còn đường thắng; chạm món khác vẫn được. Cất Búa thì bài lùi lại một bước.
  - Bài booster không có gợi ý khi đứng yên sau khi xong.
- **Không khóa thao tác.** Lớp TUT bỏ qua mọi chạm; nước hợp lệ nào cũng được nhận. Người chơi đi nước khác thì bài học tính lại từ board mới.
- Bàn tay chỉ trỏ vào nước đã được solver chứng minh còn đường thắng. Không tìm được thì bàn tay không hiện, không chỉ bừa.
- Các hình mở đầu (mục tiêu, AI báo trước, vì sao cần SALE) tự chuyển sau 1,9 s, 2,8 s và 3 s, hoặc khi chạm màn hình.
- Sau bài học, đứng yên 4,5 s thì bàn tay hiện lại, không làm tối và không có chữ.
- TUT ẩn khi board đang chạy, khi mở Settings, popup, Loading hoặc intro. Reduced Motion: tay không trượt, không phóng to, chỉ đổi giữa ô đầu và ô cuối.
- Không đổi luật, board, thứ tự level, lượt đi hay save. Chỉ thêm các cờ PlayerPrefs `rush.tutorial.<bài>.v1` với `<bài>` là `basics`, `rival`, `sale`, `undo`, `shuffle`, `hammer`.
- Đây là ngoại lệ duy nhất cho quy tắc "No dimming" của V1 bên dưới. Chỉ dùng cho các bài lần đầu; phần còn lại của V1 giữ nguyên.

Asset: `HAND_04` là emoji 3D "Backhand index pointing up" của Microsoft Fluent Emoji, giấy phép MIT (`HAND_04_LICENSE.txt` đi kèm). Đã xoay nghiêng, thu bề ngang mu bàn tay, thêm viền và bóng. Đầu ngón trỏ luôn nằm đúng giữa món hàng.

Code: `TutorialPlan` (thuần, có test), `MobilePrototype.Tutorial.cs` (hiển thị), `TUT_DIM_01.shader` (làm tối có khoét ô). Test: `TutorialChecks` (CI và Expanded Checks) và `TutorialSmoke.Run` (Play Mode, đi theo bàn tay đến khi thắng Level 1, 2, 4), `BoosterSmoke.Run -boosterLessons` (ba bài booster).

Xem lại trong Editor: menu **Supermarket Rush → Replay Tutorial On Next Play**, chọn Level 1, 2, 4, 6, 12 hoặc 21, rồi bấm Play. Game mở thẳng level đó và giữ nguyên số level đã qua.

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
