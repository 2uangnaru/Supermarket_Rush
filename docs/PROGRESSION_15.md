# Prototype progression 1–15

All 15 fixtures are selectable in mobile debug scene and Level Editor. Levels 1–5 unchanged from latest approved rebalances; L6–15 are playable prototype drafts, not release levels. No refill, boosters, new mechanic, move cap or random rival targeting. All AI events use fixed red zones with announced target. Rhythm: L6 rest, L7–8 practice, L9–10 surplus/mixed, L11 rest, L12–13 focused rescue, L14 relief, L15 finale. L8 and L15 intentionally adapt mirrored variants of L4/L5 with changed cells and objectives; they are not wholly novel mechanics.

| Level | Grid | Intent | Min moves | Winning openings | Random | Greedy | Objective | Rescue | Lookahead |
|---:|---|---|---:|---:|---:|---:|---:|---:|---:|
| 1 | 4×4 | Match | 1 | 4/4 | 100.0% | 100.0% | 100.0% | 100.0% | 100.0% |
| 2 | 5×5 | Square + rival | 3 | 6/8 | 36.3% | 100.0% | 100.0% | 66.7% | 100.0% |
| 3 | 5×5 | Direct rescue | 1 | 5/7 | 27.4% | 100.0% | 100.0% | 100.0% | 100.0% |
| 4 | 5×5 | Gravity rescue | 3 | 3/5 | 3.7% | 6.7% | 6.7% | 0.0% | 100.0% |
| 5 | 6×6 | Critical rescue | 5 | 9/13 | 2.9% | 5.7% | 21.7% | 35.0% | 100.0% |
| 6 | 5×5 | Rest/cascade | 2 | 7/7 | 79.5% | 100.0% | 100.0% | 100.0% | 100.0% |
| 7 | 5×5 | Direct rescue | 2 | 11/12 | 35.8% | 100.0% | 100.0% | 100.0% | 100.0% |
| 8 | 5×5 | Gravity practice | 3 | 3/4 | 6.2% | 12.5% | 12.5% | 0.0% | 100.0% |
| 9 | 5×5 | Surplus / sacrifice | 3 | 8/8 | 87.0% | 100.0% | 100.0% | 100.0% | 100.0% |
| 10 | 6×5 | Mixed goals | 3 | 13/15 | 69.0% | 100.0% | 100.0% | 100.0% | 100.0% |
| 11 | 5×5 | Rest/cascade | 2 | 10/10 | 81.8% | 100.0% | 100.0% | 100.0% | 100.0% |
| 12 | 5×5 | Swap rescue | 2 | 7/10 | 8.5% | 0.0% | 100.0% | 100.0% | 100.0% |
| 13 | 5×5 | Cascade rescue | 2 | 3/6 | 19.1% | 50.0% | 100.0% | 100.0% | 100.0% |
| 14 | 5×5 | Mixed recovery | 2 | 9/9 | 89.0% | 100.0% | 100.0% | 100.0% | 100.0% |
| 15 | 6×6 | Critical finale | 5 | 9/13 | 3.7% | 22.9% | 100.0% | 100.0% | 100.0% |

Winning openings count legal moves with at least one winning continuation. Bot probabilities are exact under the stated policies and uniform tie breaks, not human win rates. Difficulty is provisional; L4/L8 rescue heuristic underperforms, L12 greedy has no winning mass, L13 half its openings trap, L15 random has low win mass despite objective/rescue/lookahead at 100%. Review via playtest, not automatic changes. No forced path; replay shows intended mechanic but alternatives can win.

Reference checks: 15 replay wins, full BFS 10,147 unique states across fixtures, 75 bot policies with zero unknown mass, 314 expanded assertions. Unity data regenerated from canonical JSON. C# CI checks all fixtures, branch counts and bot parity; check Actions for actual results. Unity Editor/phone UI and production balancing are not verified. Next: Game Feel presentation system (collect, cascade, rival hands, dual reactions) and analytics instrumentation, then art/animation integration.
