# Mobile First — Responsive UI & Device QA

## Quyết định
Supermarket Rush là game mobile portrait Android/iOS, không phải web game. Unity/C# là hướng triển khai đã thống nhất. Chưa khóa phiên bản Unity cụ thể; chọn patch LTS phù hợp môi trường team và commit ProjectVersion.txt sau khi tạo project bằng Unity Editor. Web prototype là reference cho deterministic core và fixture, không mở rộng web thành sản phẩm. Không thay đổi USP/AI/progression/art đã duyệt.

## Layout
- Canvas Screen Space Overlay, Canvas Scaler Scale With Screen Size, reference 1080x1920, match width/height 0.5 (khởi điểm). FullScreen/Background bleed edge-to-edge; SafeArea chứa Header, Board, Footer, Reaction. SafeArea là direct child của FullScreen phủ toàn viewport. Không đặt essential UI vào notch, home indicator hay navigation bar. Cập nhật khi Screen.safeArea, resolution, window hoặc board size đổi; không sửa game state trong resize.
- Header gồm logo, settings, Shopping List, turn count, VS/avatar, warning target+countdown. Turn count không phải move limit trong prototype. Hai bên phản ứng ở avatar. Footer chừa chỗ booster nhưng booster chưa hoạt động trong 5 level. Reaction panel chỉ hiện nếu đủ chỗ trống và có event; không tự phát liên tục.
- Geometry reference hiện có: content width min(safeWidth, safeHeight*0.72), header 24% safe height, footer 15%, cách vùng board 2% mỗi phía; board fit trong chiều rộng 94% content và chiều cao còn lại, ô luôn vuông, khoảng cách 0.8% contentWidth. Header/footer là vùng bố trí, không kéo méo icon/text. Số này là thiết lập prototype, tune bằng scene thật.
- Board canh giữa theo chiều ngang, mép trên cách header 2% chiều cao Safe Area. Phần trống còn lại dưới board dành cho phản ứng, giữ đủ khoảng cách với footer.
- Board 4–8 rows/columns, cell size theo cả width và height; không crop, không stretch theo tỷ lệ màn hình. Khung gỗ trang trí đặt bên ngoài grid nhưng trong khoảng đệm. Tile art và nền dùng sprite aspect-preserving / 9-slice nếu phù hợp; không scale nhân vật theo X/Y khác nhau. Layout HUD phải reflow nội bộ cho text lớn và nhiều mục tiêu, không được tràn vùng header.
- Tablet: content canh giữa, vùng hai bên dùng background/decoration; không phóng giãn board ra full width. Trên phone dài tận dụng khoảng trống cho character reaction. Nếu không đủ reaction room thì avatar-only, animation hai tay tranh hàng là feedback ngắn không chặn input khi stable.
- Popup/modal/tutorial cũng phải nằm trong SafeArea, không chồng nút back/home. Không hardcode tọa độ pixel hay resolution theo thiết bị cụ thể. Future banner/ad, nếu có, trừ chiều cao actual reserved trước khi fit; MVP chưa có ads.
- Touch: chạm hai ô liền kề / swipe 4 hướng. Tính hướng và ngưỡng theo cellSize và local UI coordinates, không raw pixel cố định; cancel khi drag rời grid hoặc pointer thứ hai; input lock chỉ trong resolution của board; resize giữ board state và reset gesture đang dở. Test tap vs swipe, back/resume và multi-touch. Chưa triển khai input C#.
- Target 60 FPS, stable frame pacing, pooling items/VFX, sprite atlas, pause khi background, giảm motion option; đo trên máy thật, chưa khẳng định đạt.

## Code scaffold
Assets/Scripts/UI/MobileGeometry.cs — pure C# geometry.
Assets/Scripts/UI/MobileResponsiveLayout.cs — MonoBehaviour, wire panels as direct children of SafeArea and board GridLayoutGroup; no nested competing LayoutGroup or ContentSizeFitter on board/panels. CellSize returned in canvas units. Ensure SafeArea/parent full screen and canvas scale correct. Grid cell sprites should use preserve aspect. Reaction panel is only a reserved container; animator controls visibility of actual character elements. Do not put essential controls inside reaction panel.
These files are import-ready source candidates, not a generated Unity project. Need Unity Editor to create scene, add Canvas/UI package, configure portrait Android/iOS, assign fields and run actual compilation. Commit Assets + .meta, Packages, ProjectSettings; ignore Library/Temp/Logs/UserSettings/Obj/builds. No APK/IPA yet.

Board Visual Rework giữ hình vuông trong lưới logical. `BoardProjection` dành chỗ cho khung trong vùng board responsive và chiếu hàng xa hẹp hơn. Hit test đi qua phép chiếu ngược; item giữ aspect ratio và dùng kích thước theo hàng. GridLayoutGroup vẫn là tùy chọn scaffold, board gameplay dùng projection để đặt ô.

## Loading và Level Map

- Loading dùng ảnh nền phủ viewport. Logo, nhân vật, tiến trình và tip nằm trong Safe Area. Sprite nhân vật giữ tỷ lệ gốc.
- Nền tím của map phủ cả viewport. Map giới hạn chiều rộng theo chiều cao Safe Area trên tablet. Header và Settings đứng ngoài ScrollRect, CTA Continue giữ ở dưới khi có save. Viewport cắt nền gạch, đường, props và node cùng một vùng.
- Bước dọc và kích thước node dựa vào chiều rộng map. Khi đường còn ngắn, khoảng cách giữa các node tăng theo chiều cao viewport. Cửa hàng nằm trong vùng riêng phía trên node cuối, giữ đúng tỷ lệ và chừa lề. Vị trí auto-scroll tính từ node thật và clamp theo chiều cao content. Khi đổi viewport, map giữ vị trí cuộn tương đối. Kéo map hủy chuyển động tự động.

## Device QA matrix (logical layout examples, not device measurements)
320x568 no insets; 360x640 top/bottom 24; 360x800 top/bottom 24; 390x844 top47/bottom34; 412x915 top30/bottom24; 768x1024 top24/bottom20; 834x1194 top24/bottom20; 360x800 left12/right6/top32/bottom24. 4–8 rows x 4–8 cols = 200 reference geometry checks. Verified in independent JS reference: all fit, square cells, no board/header/footer overlap. Not C# compilation or Unity scene QA. Example 320x568: cell5=58.1, cell6=48, cell8=35.4 logical units. Small cells are a usability risk; do not equate arbitrary pixels to dp/pt. Aim for controls ~44–48 logical touch units, verify platform scaling and user testing; avoid shipping 8x8 on compact phones before touch QA. Grid fit alone does not certify readability.
Actual QA: Unity Device Simulator + small Android/low-mid device + iPhone with notch/home bar + iPad/Android tablet. Check safe area and text, all board cells reachable, targets/countdown visible, selected cell highlights, no stale grid on resize, pop-in clear, touch hit mapping, no stretched art, app pause/resume, performance. Portrait only; decide foldables/multi-window policy after testing, must not crash or lose game state. Add screenshot per tested ratio with 5x5 and 6x6, plus dense 7x8/8x8 stress.
