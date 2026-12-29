# Endless Rush simulator

Chơi hàng loạt ván bằng chính `EndlessRushSession` với 7 kiểu bot, để so các tuning. Bot chỉ thấy những gì người chơi thấy; số liệu bot không phải dự báo cho người thật.

```bash
bash tools/endless-rush/build.sh
"C:/Program Files/Unity/Hub/Editor/6000.0.80f1/Editor/Data/MonoBleedingEdge/bin/mono.exe" tools/endless-rush/bin/endless-sim.exe report 1000
```

| Lệnh | Nội dung |
|---|---|
| `report [seeds]` | Độ dài ván, điểm, SALE, raid, combo, lý do thua, thoát hiểm theo từng bot |
| `sale`, `raid`, `ramp [seeds]` | So tuning, mỗi bảng đổi một nhóm thông số |
| `strategy [seeds]` | Né combo hay săn combo được nhiều điểm hơn |
| `records [players]` | Khả năng phá kỷ lục qua 10 ván, có và không có hỗ trợ |
| `score [seeds]` | So ba công thức điểm trên cùng một ván |
| `scores [seeds]` | Mỗi ván một dòng: bot, điểm, số nước. `tools/coin-economy` đọc bảng này |
| `digest [seeds]` | Một số đại diện cho mọi ván: đổi số nghĩa là hành vi đã đổi |

Tham số thứ ba là số luồng (mặc định: số nhân CPU trừ 2). Cấu hình nằm trong `EndlessRushConfig`, xem [báo cáo](../../docs/ENDLESS_RUSH_LOGIC_REPORT.md).
