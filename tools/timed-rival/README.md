# Timed rival authoring CLI

Công cụ dòng lệnh dùng chung Rule Engine, TimeAnalysis và TimedRivalDesigner với Unity (`unity/Assets/Scripts/Core`).
Mọi tỉ lệ là **mô phỏng bot theo giả thuyết tốc độ** (PlayerProfile), không phải tỉ lệ thắng của người chơi.
Thời gian solver chạy không bao giờ được tính là thời gian suy nghĩ.

## Build và chạy (Windows, Mono đi kèm Unity 6000.0.80f1)
```
bash tools/timed-rival/build.sh
"C:/Program Files/Unity/Hub/Editor/6000.0.80f1/Editor/Data/MonoBleedingEdge/bin/mono.exe" tools/timed-rival/bin/timed-rival.exe <lệnh> ...
```
`bin/` bị ignore; không commit file build.

## Lệnh
| Lệnh | Ý nghĩa |
|---|---|
| `scan <canonical.json> [ids]` | Với từng level theo lượt và từng intent (Intro/Tension/Climax): Designer có nên thêm timer không, kèm lý do. |
| `analyze <canonical.json> [ids]` | Báo cáo thời gian của level như đang viết: win, perfect, pressure, saved, clutch, lost, PTR, PTS theo 5 profile. |
| `design <canonical.json> <id> <intent>` | Bảng đầy đủ ứng viên T × F × expiry, gate nào trượt, điểm số, lý do. |
| `trigger <canonical.json> <intent> [ids]` | Thử Triggered (mọi món mục tiêu × số lượng 1..3). |
| `pack <base canonical> <spec.tsv> <progression> <out canonical> <out unity>` | Dựng pack: verify lại bằng solver, chấm lại bằng Designer (trượt gate thì dừng), ghi canonical + mirror Unity. |

Tạo lại pack mẫu:
```
mono tools/timed-rival/bin/timed-rival.exe pack levels/prototype_levels.json tools/timed-rival/sources/pack.tsv 1,2,3,4,5,6,7,101,8,9,102,10,11,103,12,13,104,14,15 levels/time_rival_levels.json unity/Assets/Resources/TimeRivalLevels.json
```
`sources/` chứa bản nháp do generator (RD sandbox `harness/gen/TimedGen.cs`) sinh ra. Hai bản `-surplus` được giảm mục tiêu đi 1 để có hàng dư cho phần intro.
Mirror Unity cũng được tạo bằng `node tools/sync-unity-fixtures.mjs`; CI so sánh hai bản này.
