# Booster: Quay lại, Đảo hàng, Búa

Nhánh `feature/boosters`, 28/12/2026. Lên main 28/12/2026 theo yêu cầu chủ dự án để chơi thử. Đã có TUT ở ba level mở, xem [Tutorial](TUTORIAL_SYSTEM.md).

## Đã duyệt (chủ dự án, 28/12/2026)

| Ô | Booster | Mở ở | Tặng |
|---|---|---|---|
| Trái (`HUD_14`) | Quay lại 1 nước (Undo) | Level 6 | 2 lượt |
| Giữa (`HUD_15`) | Đảo hàng (Shuffle) | Level 12 | 2 lượt |
| Phải (`HUD_16`) | Búa (Hammer) | Level 21 | 2 lượt |

- Hai lượt tặng: một lượt cho TUT, một lượt để dùng thật.
- Trước level mở, ô hiện ổ khóa kèm số level (`LV 6`, `LV 12`, `LV 21`), dùng font Lilita One như `LEVEL n`. Chữ phải cách hai bên nút ít nhất 12% và cách đáy ít nhất 14%; `BoosterSmoke` tự kiểm điều này.
- TUT của Undo: hướng dẫn đi trước một nước, rồi bàn tay chỉ vào Undo.

## Luật (ĐỀ XUẤT, đã code, chờ chơi thử)

Chung cho cả ba:
- Không tốn nước, không làm Rival đếm lùi, không tích FLASH SALE.
- Chỉ dùng được khi board đứng yên. Level nào cũng vẫn thắng được không cần booster.
- Lượt đã dùng được lưu ngay. Chơi lại level không trả lại lượt.

**Quay lại 1 nước.** Trả board, Shopping List, hàng Rival đã lấy, FLASH SALE và đồng hồ về đúng trước nước vừa đi. Chỉ dùng trong lúc đang chơi (`Outcome.Playing`, đã bỏ nút Undo khỏi màn thua ngày 29/12/2026 theo quyết định chủ dự án để màn thua tập trung vào luồng Revive → Try Again). Nếu bước vừa rồi là Đảo hàng hoặc Búa thì lượt của booster đó được trả lại. Ô mờ đi khi chưa có gì để quay lại.

**Đảo hàng.** Xếp lại các món đang có vào đúng các ô đang có hàng, nên số món và ô trống không đổi. Cách xếp mới không có match sẵn, còn nước đi, và luôn được solver chứng minh còn đường thắng. Cùng một board luôn ra cùng một cách xếp. Nếu không tìm được cách xếp thắng, ô mờ đi và không trừ lượt.

**Búa.** Chạm Búa rồi chạm một món. Món đó vào Shopping List nếu còn cần, sau đó hàng rơi và cascade như thường. Dùng được trong vùng đỏ. Chạm Búa lần nữa để cất, không mất lượt; vuốt khi đang cầm Búa là đi một nước bình thường. Búa từ chối, không trừ lượt, nếu phá món đó làm board hết nước đi ngay.

## Mua thêm lượt bằng coin (đã code 29/12/2026, chờ chơi thử)

- Hết lượt thì ô hiện dấu `+`. Chạm vào để mua một lượt: Undo 60, Đảo hàng 100, Búa 100. Xem [COIN_ECONOMY.md](COIN_ECONOMY.md).
- Chỉ bán khi booster dùng được ngay lúc đó.
- Không hiển thị hay bán Undo ở màn thua (đã chuyển sang luồng 2 popup `Continue?` Revive → `YOU LOSE!`).
- Debug, catalog thử và Challenge không dùng coin, nên hết lượt vẫn hiện 0 như trước.

## Code

- `Core/Boosters.cs`: level mở, số lượt, `RuleEngine.Hammer`, `RuleEngine.ShuffleSearch`. Undo không cần luật riêng, chỉ trả về `State` cũ.
- `UI/MobilePrototype.Boosters.cs`: ba nút, ô khóa, số lượt, chế độ cầm Búa, chuyển động.
- `ProgressFlow.RevertLoss`: trả lại chuỗi thắng khi Undo ở màn thua.
- Lưu ở `rush.progress.v1<slot>.booster.undo|shuffle|hammer`. Chưa có key nghĩa là còn đủ 2 lượt tặng, nên người chơi cũ đã qua Level 21 có ngay đủ ba booster.
- Đảo hàng thử tối đa 120 cách xếp, chia nhỏ theo frame nên không đứng hình.
- `AttemptReplay` chưa ghi booster. Game hiện không lưu ván dở nên chưa ảnh hưởng; nếu bật lại lưu ván thì phải thêm.

## Đã kiểm chứng

- `BoosterChecks` trên 50 level: 30.249 kiểm tra, gồm cả phần ghi nhận dữ liệu.
- `BoosterSmoke` trong Unity Play Mode ở 390×844, 768×1024 và 360×640 (Reduced Motion): Level 5 khóa cả ba, Level 6 Undo trong ván và ở màn thua, Level 12 Đảo hàng, Level 21 Búa, Level 11 Undo trả đồng hồ về đúng giây lúc đi nước đó. Thêm `-boosterLessons` để chạy ba bài TUT, cũng ở ba cỡ màn hình trên.
- Đảo hàng lúc đầu level trên máy tính: trung bình 9 ms, lâu nhất 48 ms.

## Chưa làm, chưa chốt

- Khi cầm Búa ngoài bài TUT, gợi ý chỉ là món hàng nhấp nháy. Dòng "TAP AN ITEM" và "TRY ANOTHER ITEM" nằm ở hàng phản ứng chung, vốn không hiện trên các cỡ máy đã thử.
- Quảng cáo đổi lấy lượt booster: chưa có.
- Giới hạn số lần Undo mỗi ván: chưa đặt. Nay mua được bằng coin (60 mỗi lượt), xét lại sau khi chơi thử.
- Ở vài thế đã hỏng, không có cách xếp nào thắng được, nên Đảo hàng bị mờ đúng lúc người chơi muốn dùng.
- Chưa thử trên máy thật. Chưa đo thời gian Đảo hàng trên điện thoại.
