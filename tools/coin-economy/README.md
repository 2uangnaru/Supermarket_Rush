# Coin economy simulator

Đo giá và phần thưởng trong [COIN_ECONOMY.md](../../docs/COIN_ECONOMY.md) bằng engine thật: 50 level production với ba kiểu bot của Generator V5, và Endless Rush với bot của `tools/endless-rush`. Build khoảng 2 giây, chạy khoảng 15 giây. Lần build đầu, hoặc sau khi đổi luật Endless, lâu hơn khoảng nửa phút vì phải chơi lại các ván Endless.

```bash
bash tools/coin-economy/build.sh
"C:/Program Files/Unity/Hub/Editor/6000.0.80f1/Editor/Data/MonoBleedingEdge/bin/mono.exe" tools/coin-economy/bin/coin-sim.exe levels/production_journey_levels.json tools/coin-economy/bin/scores.tsv
```

- `CampaignProbe.cs`: mỗi ván thua cần lùi mấy nước mới còn thắng được, và Undo, Đảo hàng, Búa, revive cứu được bao nhiêu.
- `ReviveProbe.cs`: thêm chữ `revive` vào cuối lệnh trên để kiểm mọi revive đều dẫn tới đường thắng và đo thời gian tìm.
- `CoinSim.cs`: giá và thưởng Campaign đọc từ `CoinRules` của game, phần Challenge nằm ở `Tuning`; `Persona` là giả định về người chơi. Cuối bản in là các mục tiêu PASS/FAIL, exit code khác 0 khi có mục trượt (hiện có một mục, xem mục 4 của tài liệu coin).

Đổi level, luật Endless hoặc giá thì build và chạy lại. Số liệu bot chỉ để so các phương án, không phải dự báo cho người thật.
