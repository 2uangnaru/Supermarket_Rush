# Codex handoff — open repository, not an assumed live session

Repository: 2uangnaru/Supermarket_Rush, branch main. Before changing anything: git status, check for local edits, git pull --ff-only origin main if clean; do not reset/overwrite user changes. Read AGENTS.md, docs/MASTER_CONTEXT.md, unity/README.md, docs/VISUAL_ASSET_ANIMATION_MAP.md, docs/MOBILE_FLOW.md. Git is the shared source of truth, not automatic transfer of conversation context. Use latest actual HEAD, not a historical hash.

## Local acceptance gates
1. Run node tests/core.test.mjs, node tests/expanded-reference.test.mjs, node tests/bot-reference.test.mjs, node tests/mobile-layout-reference.mjs; dotnet run --project tests/dotnet/SupermarketRush.Checks.csproj --configuration Release. Check exact commit CI.
2. Open unity/ in Unity Hub with pinned editor (see ProjectVersion.txt); import and compile all Unity scripts, fix compile errors first, preserve .meta GUIDs. Run Supermarket Rush > Run Expanded Unit Checks and Create Mobile Prototype Scene. Save generated scene/settings/metas deliberately; no Library/cache.
3. Normal mode: Home, Play, Win, Next, Retry, settings, restart app persistence, final level. Debug mode: all 15 levels, undo/hint, level editor. Confirm debug does not unlock normal progress. Enable local tracking only with opt-in.
4. Device Simulator compact/tall/notch/tablet, tap/swipe, red zone, no input or visual overlap, animation flights/hands, actual Android build. Check mobile safe area, pause and resume. If Unity unavailable, report blocked, do not claim success.
5. Keep stable asset and animation IDs. Use atomic commits, all regression tests. Do not add mechanics/shop/meta without approved design.
6. Time-Based Rival branch: also run node tests/timed-rival.test.mjs; Expanded Unit Checks now include TimedRivalChecks and the TimeRivalLevels pack. The .meta files for RivalClock.cs, TimeAnalysis.cs, TimedRivalDesigner.cs, LevelPacks.cs, Checks/TimedRivalChecks.cs, PlaythroughAnalysis.cs, Core/Generation/*.cs and Resources/TimeRivalLevels.json are committed; do not regenerate them. Try Level Editor → Generate from Design Intent (Cancel must work). Play with Include Time Rival Pack on: timer pauses during cascade, Settings, app background; HUD_17 never covers the board. After the SOLD OUT merge also run the smoke test in TIME_BASED_RIVAL.md §10 (idle true grab → cascade → SOLD OUT stamp, Continue after app restart restores stamps and remaining time, debug Undo after an idle grab, expiry pulse is ANIM_14). The owner reported this Unity import + Play Mode smoke test as passed on 11/12/2026, and the branch is merged to main; rerun it after any change to timer, attempt or SOLD OUT code.

Standalone CI does not compile MonoBehaviours or EditorWindow. Current art/audio are placeholders or optional resource slots, no final asset import. ChatGPT's GitHub connection named Codex does not mean a local Codex agent has run or received tasks; user opens repo in Codex to carry on.

## Kết quả kiểm tra ngày 09/12/2026

- Source đầu phiên là `3bd1b709434eea9a4d3b2f38d685759eea7b5373`, đã đồng bộ với `origin/main`. [Core unit checks #64](https://github.com/2uangnaru/Supermarket_Rush/actions/runs/48308607999) pass trên đúng SHA này, gồm .NET 8. Chạy lại local pass cả bốn bài JavaScript và kiểm tra fixture sync. Local .NET 8 build pass, nhưng Windows Application Control chặn chạy chương trình kiểm tra.
- Unity `6000.0.80f1` import và compile các script Runtime và Editor sau khi thêm module Audio. Hai menu kiểm tra đều pass, gồm 2.288 assertion, 10.147 BFS states và 200 ca responsive geometry. Scene `Assets/Scenes/MobilePrototype.unity` đã có metadata và nằm trong danh sách scene chung của Build Profiles.
- Smoke test Play Mode pass qua đường thắng của 15 level, thua và Retry ở level 2, nạp lại Settings và tiến độ khi khởi tạo lại runtime, cùng Next, Hint và Undo trong debug. Thao tác được mô phỏng qua uGUI, gồm tap, swipe, kéo ra khỏi board và pointer thứ hai. Level Editor đã mở được trong Editor. Kiểm thử Play Mode dùng một Game view 640×480.
- APK QA build thành công trên đúng bản pin, dùng Android ARM64/IL2CPP và package ID `com.supermarketrush.prototypeqa`. `apksigner verify` pass. Gradle cần đường dẫn project ngắn trên máy Windows này để chạy script Prefab. ADB chưa thấy thiết bị kết nối nên còn gate cài APK, safe area, touch thật và pause/resume trên mobile.

## Tối ưu runtime và solver ngày 09/12/2026

- Đo trước/sau trên Unity Editor `6000.0.80f1` chạy Mono trên PC. Xử lý lượt p95 giảm từ 0,052 xuống 0,023 ms. Tìm nước hợp lệ p95 giảm từ 0,050 xuống 0,009 ms. Ca Hint chậm nhất trên 485 trạng thái thực giảm từ 32,5 xuống 8,3 ms. Bàn 8×8 thử tải dùng 175 ms CPU trung vị so với 979 ms trước đây, khi đo tìm kiếm đến khi hoàn tất. Runtime phân bổ công việc Hint qua nhiều frame. Đây là số đo thuật toán trong Editor.
- Bốn suite JavaScript, fixture mirror và hai menu Unity checks pass. Unity Expanded Checks chạy 2.569 assertion, đối chiếu 10.147 BFS states, 75 kết quả bot và 200 ca layout. Play Mode pass đường thắng của 15 level, Retry, lưu tiến độ, cache Hint và hủy hint khi rời board. .NET 8 build pass. Windows Application Control chặn chạy tập tin test .NET local.
- Play Mode chạy thêm bàn 8×8 thử tải. Tìm Hint trải qua 100 frame trong lần đo và board vẫn nhận tap khi đang tìm. APK QA tối ưu build bằng bản pin và pass xác minh chữ ký. ADB chưa có thiết bị để đo FPS/GC hoặc kiểm tra touch thật.

## Bố cục gameplay theo GDD V3 chương 15

- Đã kiểm tra ảnh Play Mode trên Unity `6000.0.80f1` ở 320×568, 390×844, 412×915 và 768×1024. HUD và khung ngoài giữ khoảng cách với board, các ô vẫn vuông, footer có ba vị trí booster placeholder. Các kích thước có inset nằm trong 200 ca geometry reference.
- Play Mode pass replay của 15 level, lượt thắng/thua và Retry, thanh VS cập nhật theo hàng đã gom/chộp, cùng Settings, Back, Restart và Home. Unity Expanded Checks pass 2.569 assertion. Bố cục dùng placeholder và hỗ trợ sprite qua Visual ID. Cần thiết bị thật để kiểm tra thao tác và Safe Area ở cấp hệ điều hành.
