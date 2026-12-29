# Analytics & Tracking V1 — internal mobile playtest

Opt-in local tracking: enable **Enable Local Tracking** on MobilePrototype inspector before Play. One JSONL file per launch in Application.persistentDataPath; Unity Console prints exact path. Random session ID, attempt number, event sequence, level, turn, schema=1. No network, device identifier, personal data, ad ID or SDK. Files are not committed to Git. Collect only from testers who opt in. No production SDK, consent flow, retention policy or upload in this prototype.

| Event | Purpose |
|---|---|
| level_start / level_end | attempt funnel, win/lose/quit, reason |
| swap_valid / swap_invalid | valid move count, invalid attempts, time-to-input and resolution |
| match | item, quantity, source player/rival (one record per item type per wave) |
| combo | number of player match waves (2+) |
| rival_warning | Số ô trong vùng đỏ đã công bố, số lượt bảo đảm còn lại trong reason, mode turn/time/triggered (schema 2) |
| rival_timer_start | timed threat announced: quantity = move floor, reason = expiry rule, timerMs = announced active seconds (schema 2) |
| rival_timer_expire | active-time clock reached zero: quantity = floor moves still guaranteed, reason = expiry rule (schema 2) |
| rival_grab / rival_miss | Số món lấy được, item chỉ có giá trị khi cùng một loại hàng. Source là move hoặc timer. Hết giờ lúc đứng yên giữ nguyên Turn. |
| sale_wave | FLASH SALE wave landed (ĐỀ XUẤT): quantity = items restocked, source = `sale` (scheduled) or `sale-early` (dead board before the wave) |
| swap_valid reason after_timer | the move was accepted after a timer had expired (simultaneity rule: accepted before zero counts as in time) |
| booster_use | Người chơi dùng booster (ĐỀ XUẤT): item = `undo`, `shuffle` hoặc `hammer`, turn = lượt lúc bấm. Undo ở màn thua có reason `after_loss`: ván đó tiếp tục, nên một attempt có thể có hai `level_end`; tính theo `level_end` cuối. Món Búa lấy ghi ở `match` với source `booster` |
| coin_earn / coin_spend | Coin vào và ra ví (29/12/2026): quantity = số coin, source = `win`, `win_ad`, `revive` hoặc `booster_undo` / `booster_shuffle` / `booster_hammer`, balance = số dư sau đó |
| revive | Người chơi trả coin để chơi tiếp: quantity = số bước lùi. Ván đó tiếp tục nên một attempt có thể có hai `level_end`; tính theo `level_end` cuối |
| app_pause / app_resume | active-time correction, not a quit |
| debug_hint / debug_undo | exclude assisted attempts |

Active time excludes pause; decisionMs measures time from previous stable commit to attempted input, including prior invalid attempts (do not sum decision times); animationMs measures actual elapsed from submitted valid input to committed stable result (includes engine and presentation). All turn events emitted after authoritative state commit; remaining is final demand at that turn, not per-wave demand. Warning initial and on activation, no per-turn spam. Terminal recorded once; restart/navigation and scene exit close unfinished attempts as quit. Hard process kill can leave open attempts; classify separately, not as explicit quits. Debug mark is per attempt: exclude entire attempt if ANY event debug=true. Prev/Next without winning is debug navigation; debug undo starts a new flagged attempt. Normal retry after failure is legitimate. No forced tutorials or changes to 15 fixtures.

Metrics for internal QA: win rate = wins / (wins+losses), completion per started attempt including quit; loss reason stock/dead-board; invalid swap ratio; time per stable turn; grab/miss rate; repeat/restart rate; combo distribution; quit after grab on same attempt. First-time player funnel requires session cohort and progression filtering, not inferred D1. Real retention, CPI, ad revenue, ARPU/LTV require SDK/backend and actual market data; not measured here.

Standalone unit tests cover timing, pause exclusion, invalid, rival event counts, one terminal event, debug and 15 winning replays. Unity file writing, pause/kill behavior, performance and actual touch remain unverified until Unity playtest. Synchronous local append is for internal tests only; before market release replace with bounded buffered sink and review data consent, schema and batching.

## Schema 2 — Time-Based Rival (feature/time-based-rival)
Schema 2 adds `mode` and `timerMs` fields and the timer events above. Schema 1 readers ignore unknown fields; turn-only levels emit the same event sequence as before, except `schema=2`, `mode="turn"` on rival_warning and `source="move"` on rival_grab/rival_miss. The UI clock counts active seconds only (board idle, no modal, app focused and not paused), so `timerMs` is announced duration, not wall time. Still opt-in and local-only; never commit tester logs.

## Schema 3 — Generator V5 catalog context (16/12/2026, `feature/generator-v5`, ĐỀ XUẤT)
Schema 3 thêm vào mọi event: `display` (Display Level = vị trí 1-based trong progression đang chơi), `catalogVersion` (ví dụ `v5.0-...` của `ProductionLevels.json`, rỗng với catalog cũ/pack), `difficultyClass` (lớp **planned** Easy/Normal/Hard/SuperHard), `designIntent` (intent V5), `rivalConfig` (mỗi event `timing/zoneMode/T<trigger>+<countdown>`, nối bằng `;`) và `saleConfig` (mỗi wave `T<turn>:<số món cấu hình>`, nối bằng `|`). `level` vẫn là Internal ID; `attempt` là số lần Begin trong phiên. Số món **thực nhập** của từng wave đã có ở event `sale_wave` (`quantity` = số ô nhận hàng trong frame Sale). Mục đích: so tỷ lệ thắng người thật theo Display Level/lớp/intent với proxy bot trong [GENERATOR_V5_REPORT.md](GENERATOR_V5_REPORT.md) để hiệu chỉnh trọng số V5. Reader schema 1–2 bỏ qua field lạ. Vẫn opt-in, local-only; không commit log tester.
