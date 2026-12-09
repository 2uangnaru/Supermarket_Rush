# Unity Mobile Starter

Target: Android/iOS portrait. Initial editor pin 6000.0.80f1 (Unity 6.0); official release https://unity.com/releases/editor/whats-new/6000.0.80f1. This is a provisional choice, not a claim that the project has been imported or compiled. uGUI 2.0 is used for temporary UI, not a choice of final render pipeline.

## Open
1. Clone/pull repo. Install Unity 6000.0.80f1 via Unity Hub, with Android Build Support + SDK/NDK/OpenJDK if building APK. Use the `unity/` folder as project root (Add project from disk). Starter includes Assets, Packages manifest, ProjectVersion. Let Unity import and generate missing default settings and .meta files. If Hub does not recognize a minimal starter, create an empty 2D Unity 6.0 project then copy Assets and use the listed packages.
2. If necessary, set Project Settings > Player > Active Input Handling = Input Manager (Old) or Both (the placeholder uses StandaloneInputModule). Restart Editor if prompted. Set Android target with Build Profiles for APK. Set a package ID unique to your team before distribution.
3. Menu Supermarket Rush > Run Core and Layout Checks. Expected 1851 unique BFS states, min moves 1/5/1/3/7, 200 responsive geometry checks. Any exception is a blocker; do not proceed as if verified.
4. Menu Supermarket Rush > Create Mobile Prototype Scene. It creates Assets/Scenes/MobilePrototype.unity, adds it to build settings and sets portrait, or opens the existing scene without overwriting it. Press Play.
5. Game view / Device Simulator: portrait 16:9, 19.5:9, 20:9, small phone, tablet. Play levels 1–5 via Prev/Next. Tap or swipe two adjacent cells; invalid swap keeps turn. Red Zone target/countdown, AI grab/miss, goals and both character text reactions. Restart/Undo/Hint are debug tools. Test compact/tall safe area and app pause/resume. Art is intentionally text placeholder. No real hand/character art, production animation/audio, or booster.
6. Build Android from Build Profiles only after compile/play checks. Commit generated .meta, scene, package lock and ProjectSettings after review. Never commit Library or local SDK/secrets.

## Data
`../levels/prototype_levels.json` is canonical; run `node tools/sync-unity-fixtures.mjs` from repo root to regenerate Unity Resources JSON (arrays compatible with JsonUtility). No change to 5 levels or no-refill policies.

## Known limits
No Unity Editor or C# compiler was available during source authoring; C# compilation, scene opening, Device Simulator, touch testing and APK are NOT verified. Previous JS engine replay/BFS and 200 layout reference cases passed. The new C# checks are authored but not executed. Swipe gesture behavior outside board/multi-touch, layout scaling with actual device, memory/frame performance, art and full level editor remain open. Runtime uses simple snapshot frames and text dual reactions, not final movement animation. Do not ship this starter.

## Expanded unit checks
Run from repo root with .NET 8 SDK: `dotnet run --project tests/dotnet/SupermarketRush.Checks.csproj --configuration Release`. This compiles the actual pure C# core, solver, analysis and responsive geometry without Unity or external test packages. Or use Unity menu Supermarket Rush > Run Expanded Unit Checks. Assertions throw and fail immediately. GitHub Actions workflow Core unit checks also runs JS reference, fixture sync and .NET checks on pushes/PRs; check Actions for actual results.

Executed in JS against repository source: 135 expanded reference assertions passed. Winning first moves L1–L5 = 4/4, 1/7, 5/7, 3/5, 3/13. L4 safe-stock rescue margin +1; L5 margin 0. MinSafeMoves means first state with enough stock against current event; not a guarantee that later moves remain safe or that the level can be won. Budget-limited analysis returns unknown rather than claiming a loss. L2 has only one winning first move; tune teaching level after review, no silent changes to approved fixtures. C# checks authored; actual compile/run status must be confirmed in CI/local .NET. Unity UI/device and full Level Editor still pending.
