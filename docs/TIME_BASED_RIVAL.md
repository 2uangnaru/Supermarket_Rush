# Time-Based Rival — Design Spec, triển khai và kết quả

Nhánh `feature/time-based-rival` (từ main `e953015`). Chưa merge, chờ chủ dự án review. Ngày: 10/12/2026.

**Mục tiêu:** game hay hơn, không phải thêm mechanic. Timer chỉ được dùng khi nó tạo ra khoảnh khắc "Mình vừa kịp cứu được món hàng!" nhiều hơn bản theo lượt và không bất công với người chơi chậm.

## 0. Trạng thái (phân biệt rõ)
| Mục | Trạng thái |
|---|---|
| Rule Engine C# (turn/time/triggered, Hybrid timing, expire) | ĐÃ TRIỂN KHAI, ĐÃ KIỂM CHỨNG bằng unit check trên Mono (Unity 6000.0.80f1) |
| JS mirror `prototype/core.mjs` + `tests/timed-rival.test.mjs` | ĐÃ TRIỂN KHAI, **CHƯA CHẠY** (máy không có Node). CI chạy khi push |
| Clock mô phỏng `RivalClock`, replay `TimedReplay` | ĐÃ TRIỂN KHAI, ĐÃ KIỂM CHỨNG (deterministic, unit check) |
| Solver/bot thời gian `TimeAnalysis` (5 profile) | ĐÃ TRIỂN KHAI, ĐÃ KIỂM CHỨNG tính nhất quán; số liệu là **giả thuyết tốc độ**, không phải người chơi |
| Generator/Designer `TimedRivalDesigner` + CLI | ĐÃ TRIỂN KHAI; ngưỡng gate là ĐỀ XUẤT, chưa kiểm chứng bằng người chơi |
| Pack mẫu 4 level (101–104) + progression | ĐÃ TRIỂN KHAI, solver verify + Designer gate pass |
| Unity UI (timer bar, pause, analytics, tutorial cue, Level Editor) | ĐÃ TRIỂN KHAI; biên dịch độc lập với DLL Unity OK; **chưa import/chạy trong Unity Editor** (batchmode bị chặn bởi license: exit 198) |
| Triggered: level mẫu | CHƯA CÓ. Engine/test/editor hỗ trợ đủ, nhưng generator chưa tạo được level triggered đạt gate (xem §6.3) |
| Cảm nhận người chơi, thời lượng timer thật | CHƯA KIỂM CHỨNG. Cần playtest |

## 1. Design Spec

### 1.1 Ba chế độ
| Mode | Kích hoạt | Hết hạn | Dùng khi |
|---|---|---|---|
| `turn` (mặc định, mọi level hiện có) | `triggerTurn` | sau `countdown` lượt hợp lệ | Puzzle cần suy luận sâu, cứu sát nút |
| `time` | `triggerTurn` | hết `timerSeconds` giây hoạt động **và** đã đi đủ `countdown` nước kể từ kích hoạt | Level có dư nước, cần tạo nhịp "vừa kịp" |
| `triggered` | `triggerTurn` **và** đã thu `activateCount` món `activateItem` | như `time` | Mối đe dọa xuất hiện giữa level khi người chơi chạm mốc |

Có thể trộn trong một level (ví dụ một event turn và một event time) miễn là các event có timer **không chồng nhau**. TimeAnalysis báo `overlap` khi hai timer cùng chạy, và Designer sẽ loại.

### 1.2 Luật Hybrid (khóa trong Rule Engine)
1. **Sàn nước bảo đảm F = `countdown`.** AI không bao giờ lấy trước khi người chơi có đủ F nước kể từ lúc công bố. Người chậm hơn đồng hồ nhận **đúng** ván theo lượt với countdown F, không khó hơn. Đây là điều kiện công bằng gốc.
2. **Timer chỉ đếm thời gian hoạt động:** board ổn định và nhận input. Dừng khi swap, match, gravity, cascade, animation khóa input, modal (Settings, kết quả), tutorial bắt buộc, pause, app ở nền hoặc mất focus. Trước khi đếm có 1,5 s công bố (`RivalClock.AnnounceSeconds`), trong lúc đó vẫn hiển thị đủ thời gian.
3. **Quy tắc đồng thời:** trạng thái timer được lấy mẫu lúc nước đi được nhận. Nước nhận trước 0 s là kịp giờ. Nước đi luôn resolve hết (kể cả cascade); AI chỉ hành động sau đó và chỉ khi người chơi chưa thắng (`winBeforeRival` giữ nguyên).
4. **Hết giờ:**
   - `nextMove` (mặc định, bắt buộc cho Intro): AI lấy ngay sau nước kế tiếp của người chơi. Người chơi không bao giờ bị lấy hàng khi đang đứng yên suy nghĩ.
   - `immediate` (chỉ cho Tension/Climax khi Designer duyệt): AI lấy ngay khi hết giờ nếu board rảnh và đã đủ sàn F. Không tính là một lượt.
5. **Công bố đầy đủ:** loại hàng, số lượng (`capacity`), vùng đỏ (ô tô đỏ, cố định tọa độ) và thời gian còn lại hoặc số nước bảo đảm. Không đổi bí mật.
6. **Không có timer toàn level, không booster bắt buộc.** Mọi level timed được verify thắng được với mọi thời điểm hết giờ (`RobustAnyTiming`), không cần booster.

### 1.3 Dữ liệu level (tương thích ngược)
Thêm các trường tùy chọn vào `rivalEvents[]`: `mode`, `timerSeconds` (3–60), `expiry` (`nextMove`|`immediate`), `activateItem`, `activateCount`. Thiếu `mode` thì là turn. `levels/prototype_levels.json` và `PrototypeLevels.json` **không đổi một byte**. Pack thử nghiệm nằm riêng ở `levels/time_rival_levels.json` (schema 2, có `progression`) và mirror `unity/Assets/Resources/TimeRivalLevels.json`.

State key chỉ thêm trạng thái timer khi level có event timed, nên số trạng thái BFS của 15 level cũ giữ nguyên (10147).

### 1.4 Hiển thị
- Text cảnh báo: `Rival: Milk x1 in 8s (min 2 moves)` → hết giờ: `after your next move!` / `after N more moves` / `now!` (immediate).
- HUD_17: thanh đếm ngược mảnh nằm dưới text cảnh báo, không che board. Chuyển màu Danger ở 3 s cuối. ANIM_13: nhịp nảy 350 ms khi chạm 0 (tắt khi Reduced Motion). Mặt hai nhân vật phản ứng ("Hurry!" / "Here I come!") và không khóa input.
- Lần đầu gặp: cue thông tin `TimedWarning` ("Clock is ticking…"), không ép nước đi, không khóa input.

## 2. Source code
| File | Nội dung |
|---|---|
| `Core/RuleEngine.cs` | `RivalMode`, `RivalStatus`, trường mới của `RivalEvent`, `State.TimedStatus`, `Play(l,s,m,timerExpired)`, `Expire`, `CanExpire`, `Activation`, `FloorMovesLeft`, `ThreatPending`, validate |
| `Core/RivalClock.cs` | Đồng hồ thời gian hoạt động deterministic, `TimedReplay` (input có timestamp → kết quả tái lập 100%) |
| `Core/TimeAnalysis.cs` | DP chính xác trên (state, bucket 0,5 s), 5 profile, các metric ở §5, `RescueMargin` |
| `Core/TimedRivalDesigner.cs` | Chọn mode/timer/floor/expiry theo intent, gate, điểm, lý do tiếng Việt, `Evaluate` cho level đã viết |
| `Core/LevelPacks.cs` | Ghép pack theo `progression` mà không sửa catalog gốc |
| `Core/LevelLoader.cs` | `WithTimeRivalPack` |
| `Core/LevelDraft.cs`, `Editor/LevelEditorWindow.cs` | Trường mode/timer/expiry/activation, nút **Suggest timer** + **Apply** |
| `UI/MobilePrototype.cs` | Clock, HUD_17, pause/focus, flag lúc nhận input, expire coroutine, toggle `includeTimeRivalPack` (mặc định tắt) |
| `Analytics/PlaytestTracker.cs` | Schema 2: `rival_timer_start`, `rival_timer_expire`, `after_timer`, `CommitRival` |
| `Core/TutorialGuide.cs` | `Lesson.TimedWarning` |
| `prototype/core.mjs` | Mirror JS cùng luật |
| `tools/timed-rival/` | CLI `scan/analyze/design/trigger/pack`, nguồn pack |

## 3. Generator (Designer) đã cập nhật

### 3.1 Tham số điều khiển → dữ liệu
| Yêu cầu | Trường / cơ chế |
|---|---|
| Rival Trigger Mode | `mode` |
| Timer Duration | `timerSeconds` (lưới mặc định 6, 8, 10, 12, 15, 20 s) |
| Activation Condition | `triggerTurn`; triggered thêm `activateItem`, `activateCount` |
| Threat Frequency | số event và khoảng cách `triggerTurn`; timer không được chồng nhau |
| Severity | `capacity` so với hàng dư → đo bằng Lost và PTR |
| Red Zone | `zone` |
| Grab Capacity | `capacity` |
| Decision Depth | `RequiredDepth`: số nước tối thiểu để cứu mọi thời điểm. Gate: depth ≥ 2 thì T ≥ 5 s × depth |
| Time Rescue Margin | sàn F + metric `RescueMargin` (xác suất đi kịp n nước trong T theo profile) |
| Post-Timeout Recoverability | metric PTR; Intro bắt buộc PTR(Beginner) ≥ 30% |
| Difficulty | baseline theo lượt + gate fairness |
| Design Intent | `TimedIntent` Intro / Tension / Climax |

Chọn tay: Level Editor (mode/timer/expiry/activation). Generator gợi ý: nút **Suggest timer** hoặc CLI `design`. Generator **không bao giờ tự áp dụng**; GD bấm Apply.

### 3.2 "Timer có thật sự hay hơn không?" (kiểm tra tự động)
Với mỗi ứng viên (T × F từ RequiredDepth đến countdown gốc × expiry [+ trigger]), Designer so sánh với **chính level đó chạy theo lượt** (baseline cùng engine, cùng profile):

| Gate | Intro | Tension | Climax |
|---|---|---|---|
| Thắng được với mọi thời điểm hết giờ | bắt buộc | bắt buộc | bắt buộc |
| Mỗi profile không thua bản theo lượt quá | 0 điểm | 3 điểm | 8 điểm |
| Sàn Beginner tuyệt đối | 70% | — | — |
| Beginner bị lấy hàng tối đa | 25% | — | — |
| PTR Beginner tối thiểu | 30% | — | — |
| Nới khoảng cách Expert − Beginner tối đa | 8 | 15 | 25 điểm |
| Áp lực đồng hồ (Average hết giờ) | 20–85% | 25–85% | 30–95% |
| Clutch Average tối thiểu | 5% | 10% | 20% |
| Clutch không thấp hơn bản theo lượt | −2 điểm | −2 | −2 |
| `immediate` | cấm | cho phép | cho phép |

Điểm = (clutch Average − clutch theo lượt) + 0,5 × clutch Casual − |áp lực − mục tiêu| − 2 × bất công − 0,5 × nới khoảng cách + 0,002 × T. Mục tiêu áp lực là 45 / 60 / 75%. Nếu không ứng viên nào pass, kết luận là **GIỮ TURN-BASED** kèm lý do. Đó là kết quả mong đợi cho phần lớn level.

## 4. Sample levels (pack thử nghiệm)
| ID | Tên | Intent | Cấu hình | Ý đồ |
|---|---|---|---|---|
| 101 | Beat the Clock | Intro | time, 12 s, F=2, nextMove | Lần đầu gặp đồng hồ: 1 nước cứu trực tiếp, dư 1 cà chua → hết giờ vẫn thắng được |
| 102 | Quick Hands | Tension | time, 8 s, F=2, nextMove | Cứu bằng cascade, dư 1 trứng; nhịp "vừa kịp" cao |
| 103 | Swap in Time | Tension | time, 8 s, F=2, nextMove | Không dư hàng; người chậm nhận đúng ván theo lượt |
| 104 | Rush Hour | Climax | time, 8 s, F=2, nextMove | Chọn giữ món nào trước đồng hồ; hết giờ vẫn còn đường thắng |

Nguồn: generator `TimedGen` (RD sandbox, 6 plan × 60 s × 3 seed). Đã curate: hai bản Intro/Tension đầu được giảm mục tiêu 1 món để có hàng dư (generator ban đầu cho PTR = 0%, vi phạm "intro dễ, có dư, tha thứ"). Từ đó thêm gate PTR cho Intro.

## 5. Progression đề xuất
`1 2 3 4 5 6 7 [101] 8 9 [102] 10 11 [103] 12 13 [104] 14 15`

Lý do (không áp 80/20 cứng; tỉ lệ timed 4/19 ≈ 21% là hệ quả, không phải mục tiêu):
- **L1–7 không có timer.** Người chơi phải hiểu cứu hàng bằng suy luận trước (direct, gravity, critical rescue). Timer sớm sẽ dạy phản xạ thay vì hiểu puzzle.
- **101 ngay sau L7:** L7 có slack và Designer chấp nhận timer (Tension/Climax); đến đây người chơi đã học đủ direct, gravity và critical rescue theo lượt (L3 cũng nhận timer nhưng còn quá sớm trong lộ trình học). 101 dễ hơn L7 (Beginner 94%): giới thiệu luật mới bằng puzzle dễ.
- **Cách nhau 2 level theo lượt** giữa các level timed, để timer là gia vị, không thành nhịp chính.
- **102 trước L10 (Easy Basket, nhịp nghỉ):** tension → nghỉ.
- **104 (climax) trước L14 (nhịp nhẹ) và finale L15 theo lượt:** finale giữ critical rescue suy luận sâu, không timer ("không dùng timer ngắn cho suy luận phức tạp").

Bật pack trong Unity: tick `Include Time Rival Pack` trên component MobilePrototype. Tiến trình lưu ở key riêng (`…timepack`) nên không làm hỏng save của campaign 15 level.

## 6. Kết quả solver/bot
Profile (giả thuyết, cấu hình được trong `PlayerProfile.Defaults`): think time lognormal σ 0,5, median × log2(1 + số nước hợp lệ)/3; chính sách nhiễu ε.

| Profile | Median (s) | ε |
|---|---|---|
| Beginner | 10 | 0,40 |
| Casual | 6,5 | 0,30 |
| Average | 4,5 | 0,20 |
| Experienced | 3,0 | 0,10 |
| Expert | 2,0 | 0,05 |

Metric:
- **Win**: thắng (time-constrained).
- **Perf**: thắng nếu chơi tối ưu với cùng tốc độ (Time-Constrained Solvability).
- **Press**: đồng hồ chạm 0 (Time Pressure).
- **Saved**: cứu được hàng.
- **Clutch**: cứu muộn ở nước cuối hoặc trong 2 s cuối, khi ≤ ½ số nước hợp lệ cứu được ("vừa kịp").
- **Lost**: bị lấy vì hết giờ.
- **PTR/PTS**: thắng được / còn thắng được về logic sau khi hết giờ và AI lấy.
- **LogicalWorst / RobustAnyTiming**: thắng được khi mọi timer đã hết / với mọi thời điểm hết giờ.

Decision Time thuộc mô hình profile. Solver compute time không được dùng làm think time.

### 6.1 Pack mẫu (Win theo lượt → timed; Average)
| ID | Beg | Cas | Avg | Exp | Expert | Avg press | Avg clutch (turn → timed) | Beg lost | PTR Beg/Avg |
|---|---|---|---|---|---|---|---|---|---|
| 101 | 94→94 | 97→97 | 99→99 | 100 | 100 | 49% | 8% → 9% | 5% | 37% / 50% |
| 102 | 93→93 | 96→96 | 98→99 | 100 | 100 | 81% | 4% → 22% | 4% | 44% / 51% |
| 103 | 65→66 | 76→78 | 85→90 | 94→97 | 97→99 | 76% | 11% → 50% | 28% | 0% / 0% |
| 104 | 85→85 | 90→90 | 95→95 | 98 | 99 | 75% | 4% → 69% | 3% | 47% / 89% |

Không profile nào thua bản theo lượt. Ở 103, người nhanh được thêm nước trước khi AI lấy (+5 điểm Average); đó là phần thưởng tốc độ, được giới hạn bởi gate nới khoảng cách.

### 6.2 Quét 15 level hiện có
Designer chạy trên 12 level có AI (L1, L6, L11 không có AI), 3 intent mỗi level; lưới T = 6–20 s, F từ độ sâu cứu tối thiểu đến countdown gốc, nextMove/immediate. `TIMER` = có ít nhất một ứng viên qua mọi gate.

| Level | Intro | Tension | Climax | Ghi chú |
|---|---|---|---|---|
| L2 | turn | turn | turn | AI lấy hàng dư, áp lực thấp: timer chỉ trang trí |
| L3 | turn | TIMER (6 s, F=2) | turn | |
| L4 | turn | turn | turn | Gravity rescue sát nút: timer làm giảm kịch tính |
| L5 | turn | turn | turn | Critical rescue: giữ theo lượt |
| L7 | turn | TIMER (8 s, F=2) | TIMER (6 s, F=2) | Intro bị loại vì hết giờ là thua chắc (PTR) |
| L8 | turn | turn | turn | |
| L9 | turn | TIMER (8 s, F=2) | TIMER (8 s, F=2) | |
| L10 | turn | turn | turn | |
| L12 | turn | TIMER (8 s, F=2) | TIMER (6 s, F=2, immediate) | |
| L13 | turn | turn | turn | |
| L14 | TIMER (6 s, F=2) | turn | turn | Level rất dễ (Beginner 98%) |
| L15 | turn | turn | turn | Finale critical rescue: giữ theo lượt |

Kết luận: 7/12 level giữ Turn-Based ở mọi intent. Designer không thêm timer chỉ vì engine hỗ trợ. **Không đổi 15 level gốc**: bảng này là gợi ý cho GD, không áp dụng.

### 6.3 Phát hiện thiết kế
1. **Timer có giá trị ở level có slack, không ở level cứu sát nút.** Level critical/gravity rescue (L4, L5, L8, L15…) đã tạo kịch tính ở nước cuối theo lượt; timer làm giảm khoảnh khắc đó. Designer tự loại.
2. **F = countdown gốc là đúng; F = 1 bất công** (Beginner −4/−5 điểm). Sàn nước là thứ giữ công bằng.
3. **Intro cần hàng dư.** Không có dư thì hết giờ là thua chắc (PTR 0%): trái tinh thần "tha thứ".
4. **Không ghép Triggered vào level cũ được:** khi điều kiện kích hoạt xảy ra, vùng đỏ thường đã tự giải (đồng hồ hầu như không hết, clutch ~0–11%). Triggered cần thiết kế ngược từ trạng thái lúc kích hoạt; đây là việc tiếp theo, chưa ship level ép buộc.

## 7. Benchmark và unit test
- `TimedRivalChecks` (dùng chung .NET/Mono/Unity): luật turn không đổi; worst-case timed = turn với mọi level có AI; Hybrid timing; immediate; triggered; validate; clock; replay deterministic; LevelPacks; analytics schema 2; TimeAnalysis nhất quán; Designer; pack verify.
- Chạy trên Mono (Unity 6000.0.80f1): `PASS: 2864 assertions` (295 timed), 10147 BFS state (không đổi), 200 layout case.
- `tests/timed-rival.test.mjs`: viết xong, **chưa chạy** (không có Node); CI sẽ chạy cùng kiểm tra đồng bộ `TimeRivalLevels.json`.
- Thời gian: phân tích 1 level 0,2–2 s; Designer 1 level × 1 intent 2–15 s; quét 15 level × 3 intent khoảng 3 phút.

## 8. Thay đổi tích hợp Unity
Xem §2. Mặc định không đổi gì cho người chơi: toggle `includeTimeRivalPack` tắt thì chỉ có 15 level turn, save key cũ. Visual ID mới: HUD_17, ANIM_13 (không đổi ID cũ). Kiểm tra: toàn bộ script runtime và Editor biên dịch được với DLL của Unity 6000.0.80f1 (csc Mono, C# 8; riêng một dòng C# 9 có sẵn từ trước được ép kiểu trong **bản sao tạm**, không sửa repo). **Chưa** import trong Unity Editor vì batchmode báo "No valid Unity Editor license" (exit 198). File `.meta` cho 5 script mới và `TimeRivalLevels.json` sẽ do Unity tạo khi mở project lần đầu; cần commit kèm.

## 9. Rủi ro và giả thuyết
| # | Rủi ro / giả thuyết | Mức tin cậy | Cách kiểm chứng |
|---|---|---|---|
| 1 | Profile tốc độ (median, σ, ε) là giả thuyết; ngưỡng gate chưa kiểm chứng | Thấp–trung bình | Playtest với analytics schema 2: so `decisionMs` thật với profile, hiệu chỉnh `PlayerProfile.Defaults` |
| 2 | Timer thưởng tốc độ (103: +5 điểm Average) có thể lệch khỏi "thắng vì hiểu puzzle" | Trung bình | A/B 103 timed vs turn; theo dõi tỉ lệ thắng theo nhóm tốc độ |
| 3 | Cảm giác bị ép vội ở Beginner (press ~100%) dù không thua thêm | Trung bình | Hỏi cảm nhận sau 101/102; nếu xấu thì tăng T hoặc chỉ dùng 101 |
| 4 | 1,5 s công bố và 0,5 s bucket là lựa chọn kỹ thuật | Trung bình | Playtest; thông số chỉnh được |
| 5 | JS mirror chưa chạy | Cần CI | Push nhánh để CI chạy `timed-rival.test.mjs` |
| 6 | Unity runtime (timer bar, pause, focus trên thiết bị) chưa chạy thật | Cần Unity | Gate CODEX_HANDOFF: mở Unity, chạy Expanded Checks, Device Simulator |
| 7 | Analysis chỉ hỗ trợ một timer chạy tại một thời điểm | Cao (giới hạn đã biết) | Designer loại `overlap`; mở rộng nếu cần level nhiều timer |
| 8 | Triggered chưa có level mẫu | Cao | Generator thiết kế ngược từ trạng thái kích hoạt |
