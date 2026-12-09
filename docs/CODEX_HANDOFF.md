# Codex handoff — open repository, not an assumed live session

Repository: 2uangnaru/Supermarket_Rush, branch main. Before changing anything: git status, check for local edits, git pull --ff-only origin main if clean; do not reset/overwrite user changes. Read AGENTS.md, docs/MASTER_CONTEXT.md, unity/README.md, docs/VISUAL_ASSET_ANIMATION_MAP.md, docs/MOBILE_FLOW.md. Git is the shared source of truth, not automatic transfer of conversation context. Use latest actual HEAD, not a historical hash.

## Local acceptance gates
1. Run node tests/core.test.mjs, node tests/expanded-reference.test.mjs, node tests/bot-reference.test.mjs, node tests/mobile-layout-reference.mjs; dotnet run --project tests/dotnet/SupermarketRush.Checks.csproj --configuration Release. Check exact commit CI.
2. Open unity/ in Unity Hub with pinned editor (see ProjectVersion.txt); import and compile all Unity scripts, fix compile errors first, preserve .meta GUIDs. Run Supermarket Rush > Run Expanded Unit Checks and Create Mobile Prototype Scene. Save generated scene/settings/metas deliberately; no Library/cache.
3. Normal mode: Home, Play, Win, Next, Retry, settings, restart app persistence, final level. Debug mode: all 15 levels, undo/hint, level editor. Confirm debug does not unlock normal progress. Enable local tracking only with opt-in.
4. Device Simulator compact/tall/notch/tablet, tap/swipe, red zone, no input or visual overlap, animation flights/hands, actual Android build. Check mobile safe area, pause and resume. If Unity unavailable, report blocked, do not claim success.
5. Keep stable asset and animation IDs. Use atomic commits, all regression tests. Do not add mechanics/shop/meta without approved design.

Standalone CI does not compile MonoBehaviours or EditorWindow. Current art/audio are placeholders or optional resource slots, no final asset import. ChatGPT's GitHub connection named Codex does not mean a local Codex agent has run or received tasks; user opens repo in Codex to carry on.
