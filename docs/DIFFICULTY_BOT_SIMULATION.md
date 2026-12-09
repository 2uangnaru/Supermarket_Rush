# Difficulty Control & Bot Simulation v1

## Scope
GD authoring, not runtime rival AI. No live difficulty adjustment or hidden manipulation. No changes to the five approved fixtures. Exact probability mass over uniform choices among equally ranked moves, not Monte Carlo or predicted real player win rate. All profiles use the same deterministic RuleEngine, no refill. State budget bounds distinct memoized policy states; if exhausted report UNKNOWN probability, do not label it loss. Two-ply candidate evaluation costs extra work outside that state count. Expected turns/stolen are partial expectations when unknown mass >0.

## Profiles
Random: every legal swap equally likely. Greedy: maximum player-collected item count across match waves. Objective: prioritize reduction of remaining Shopping List, then collected count. Rescue: terminal win first, avoid immediate loss, then projected stock deficit for already announced threat, stolen count, objective gain. Lookahead: current rescue score plus best next rescue score; one extra ply, no exhaustive solver. Simulates known scripted events via engine, therefore optimistic vs human information. Ties uniform, all probabilities reproducible. Optimal solver remains separate (proof of possible win, not behavior).

## Metrics & flags
WinningFirstMoveRatio = winning initial branches / legal initial swaps; TrapRatio = losing branches / legal initial swaps; if unknown branches exist do not present exact ratio. A first branch counts as winning if any subsequent winning path exists, not if the bot chooses it. Bot loss reason splits stock/dead board/other; unknown separate. ExpectedTurns and ExpectedStolen. Stock safety margin as defined by LevelAnalysis (not proof of eventual success).
Flags (provisional): opening <35% winning; levels 1–4 teaching opening <50%; critical threat with zero rescue buffer; rescue heuristic underperforms objective; incomplete search; unsolvable. No automatic board changes and no fabricated player metrics.

## Reference results, all policies fully evaluated
| Level | Random | Greedy | Objective | Rescue | Lookahead | Opening winning |
|---|---:|---:|---:|---:|---:|---:|
| 1 | 100% | 100% | 100% | 100% | 100% | 4/4 |
| 2 (rebalanced) | 36.33% | 100% | 100% | 66.67% | 100% | 6/8 |
| 3 | 27.38% | 100% | 100% | 100% | 100% | 5/7 |
| 4 | 3.67% | 6.67% | 6.67% | 0% | 100% | 3/5 |
| 5 (rebalanced) | 2.92% | 5.67% | 21.67% | 35% | 100% | 9/13 |

The heuristic scores are not monotonic skill tiers. L2 was rebalanced after user approval: opening 1/7 → 6/8 and lookahead 0% → 100%; rescue heuristic now 66.67% (down from 100%); L4 Rescue saves stock but can still end dead-board; L5 rebalanced: 9/13 winning openings, 5-move shortest path, two moves required for safe stock and no rescue buffer; Lookahead 100%, Rescue 35%. Dead-board traps still present after saving stock. This is a diagnostic for teaching progression, not a measured human failure rate. L2 no longer triggers narrow teaching flag; L5 has improved substantially but review with humans; prioritize more winning continuations and readable cues rather than weakening rival invisibly. Do not lock thresholds without playtest.

## Run
Unity Level Editor > Evaluate difficulty and 5 bot profiles (draft mode). Pure logic checked by standalone .NET runner, JS reference tests and CI; actual Unity editor UI still requires compilation and manual QA. Next: author tutorial cue state machine and evaluate alternative teaching boards as separate drafts.
