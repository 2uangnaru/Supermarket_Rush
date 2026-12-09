# Unity Mobile Starter

Target: Android/iOS portrait. Initial editor pin 6000.0.80f1 (Unity 6.0); official release https://unity.com/releases/editor/whats-new/6000.0.80f1. This is a provisional choice, not a claim that the project has been imported or compiled. uGUI 2.0 is used for temporary UI, not a choice of final render pipeline.

## Open
1. Clone/pull repo. Install Unity 6000.0.80f1 via Unity Hub, with Android Build Support + SDK/NDK/OpenJDK if building APK. Use the `unity/` folder as project root (Add project from disk). Starter includes Assets, Packages manifest, ProjectVersion. Let Unity import and generate missing default settings and .meta files. If Hub does not recognize a minimal starter, create an empty 2D Unity 6.0 project then copy Assets and use the listed packages.
2. If necessary, set Project Settings > Player > Active Input Handling = Input Manager (Old) or Both (the placeholder uses StandaloneInputModule). Restart Editor if prompted. Set Android target with Build Profiles for APK. Set a package ID unique to your team before distribution.
3. Menu Supermarket Rush > Run Core and Layout Checks. Expected 3409 unique BFS states, min moves 1/3/1/3/5, 200 responsive geometry checks. Any exception is a blocker; do not proceed as if verified.
4. Menu Supermarket Rush > Create Mobile Prototype Scene. It creates Assets/Scenes/MobilePrototype.unity, adds it to build settings and sets portrait, or opens the existing scene without overwriting it. Press Play.
5. Game view / Device Simulator: portrait 16:9, 19.5:9, 20:9, small phone, tablet. Play levels 1–5 via Prev/Next. Tap or swipe two adjacent cells; invalid swap keeps turn. Red Zone target/countdown, AI grab/miss, goals and both character text reactions. Restart/Undo/Hint are debug tools. Test compact/tall safe area and app pause/resume. Art is intentionally text placeholder. No real hand/character art, production animation/audio, or booster.
6. Build Android from Build Profiles only after compile/play checks. Commit generated .meta, scene, package lock and ProjectSettings after review. Never commit Library or local SDK/secrets.

## Data
`../levels/prototype_levels.json` is canonical; run `node tools/sync-unity-fixtures.mjs` from repo root to regenerate Unity Resources JSON (arrays compatible with JsonUtility). No change to 5 levels or no-refill policies.

## Known limits
No Unity Editor or C# compiler was available during source authoring; C# compilation, scene opening, Device Simulator, touch testing and APK are NOT verified. Previous JS engine replay/BFS and 200 layout reference cases passed. The new C# checks are authored but not executed. Swipe gesture behavior outside board/multi-touch, layout scaling with actual device, memory/frame performance, art and full level editor remain open. Runtime uses simple snapshot frames and text dual reactions, not final movement animation. Do not ship this starter.

## Expanded unit checks
Run from repo root with .NET 8 SDK: `dotnet run --project tests/dotnet/SupermarketRush.Checks.csproj --configuration Release`. This compiles the actual pure C# core, solver, analysis and responsive geometry without Unity or external test packages. Or use Unity menu Supermarket Rush > Run Expanded Unit Checks. Assertions throw and fail immediately. GitHub Actions workflow Core unit checks also runs JS reference, fixture sync and .NET checks on pushes/PRs; check Actions for actual results.

Executed in JS against repository source: 135 expanded reference assertions passed. Winning first moves L1–L5 = 4/4, 6/8, 5/7, 3/5, 9/13. L4 safe-stock rescue margin +1; L5 margin 0. MinSafeMoves means first state with enough stock against current event; not a guarantee that later moves remain safe or that the level can be won. Budget-limited analysis returns unknown rather than claiming a loss. L2 rebalanced at user request: 6/8 winning first moves, sample replay still includes AI theft; other fixtures unchanged. C# checks authored; actual compile/run status must be confirmed in CI/local .NET. Unity UI/device and full Level Editor still pending.

## Level Editor (first authoring version)
In Unity, open Supermarket Rush > Level Editor. Load any of the 5 fixture levels or import a single normalized Unity level JSON (same object shape as an entry in Resources/PrototypeLevels.json). Edit ID/name/design intent, rows/columns, grocery palette, goals and a single rival event; toggle Red Zone cells, settle gravity, undo edit. Validate before simulation. Start simulation, click adjacent cells, inspect the trace slider (-1 means stable board), undo/reset/stop, solve or analyze first moves and stock threat/rescue margin. Capture winning replay only after victory. Export a new JSON file; existing files are protected. Drafts do not silently replace canonical fixtures. Import into the main catalog remains a deliberate review/sync step. Editing invalidates old verification and solution. The editor uses the same RuleEngine and Solver as mobile runtime.

Standalone C# unit checks now also cover LevelDraft clone isolation, edit undo, zone and board resize, simulation restrictions, invalid/valid moves, replay capture and solver. CI tests pure C# logic, NOT Unity EditorWindow compilation or its graphical interaction. Still pending actual Unity editor QA, integration of exported drafts into canonical catalog, per-wave warning visualization, bulk generation, production art, tutorial and mobile device checks. Do not infer that passing unit tests proves a working Unity UI.

Level 2 regression now verifies warning on turn 1, grab on turn 2 and victory on turn 3. Reference suite rerun: 122 expanded assertions; new C# CI status in Actions.

## Tutorial V1
See [Tutorial System](../docs/TUTORIAL_SYSTEM.md). Mobile scene shows contextual tutorial text and a verified green-outline swap for the teaching levels. All valid moves remain allowed. L5 starts text-only; help appears after two invalid attempts or via manual Hint. Expanded standalone checks include TutorialGuide. UI compilation/readability/device playtest remains pending. No level fixtures changed in this step.

## Level 5 rebalance
Level 5 now needs 5 moves minimum, 9/13 winning openings, retains 2-turn critical rescue. JS expanded regression 118 assertions executed (shorter replay). C# checks updated; consult CI. Other levels unchanged. No APK or UI QA yet.

## 15-level prototype progression
The catalog now contains 15 selectable levels. Levels 1–5 remain unchanged; 6–15 are new draft levels. See [progression](../docs/PROGRESSION_15.md). Updated regression expectation: 10,147 BFS states, 75 bot policies, 314 expanded JS assertions; minimum moves 1/3/1/3/5/2/2/3/3/3/2/2/2/2/5. Earlier five-level totals describe historical checkpoints, not the current full catalog. Unity compilation and real-device QA remain pending.

## Game Feel / replace assets
See [Visual Asset & Animation Map](../docs/VISUAL_ASSET_ANIMATION_MAP.md). Enable Show Visual Ids on MobilePrototype inspector before Play to see item IDs and coordinates. Sprite-bound IDs load from Assets/Resources/Visuals/ID.png. FeelSettings controls prototype durations and reduced motion. Frame mapping and reaction rules pass standalone CI #55. Actual Unity tween/rendering, final clips/art and device checks pending. No changes to level data.

## Internal playtest tracking
Enable **Enable Local Tracking** on MobilePrototype Inspector before Play. See [Analytics schema](../docs/ANALYTICS_TRACKING.md). Console prints the JSONL path. No external SDK or upload. The C# core tests use a synthetic clock and sink; Unity device writes still require QA.

## Feedback V2
See [Feedback V2](../docs/FEEDBACK_V2.md). Goal-specific collection flights and optional hand tweens are integrated in source. Import optional sprites/audio by stable ID; enableSound/sfxVolume and enableHaptics in Inspector. Actual assets and Unity device verification pending.

## Normal mobile flow and Codex handoff
Default starts Home. Enable Debug Play Mode in MobilePrototype inspector to retain previous Prev/Next/Undo/Hint tools without unlocking normal progress. Settings persist locally; see [mobile flow](../docs/MOBILE_FLOW.md) and [Codex local acceptance checklist](../docs/CODEX_HANDOFF.md). Unity UI and persistence not yet verified on device.
