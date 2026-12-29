# Coin: kiếm, tiêu và Challenge

Trạng thái 29/12/2026:

- **Campaign: ĐÃ DUYỆT làm, đã code, lên main 29/12/2026 để chơi thử.** Ví, thưởng thắng, nút x2, revive, mua booster. Chi tiết ở mục 7.
- **Nút x2 đang chạy quảng cáo giả**, chỉ có trong Editor và development build. Bản release ẩn nút này cho tới khi gắn SDK.
- **Challenge (thanh thưởng, vé 20 coin): ĐỀ XUẤT, chưa code.**

Số liệu lấy từ bot chạy trên engine thật, chưa phải người chơi thật.

## 1. Bộ số

Một loại tiền duy nhất. Không gem, không mạng (thua Campaign vẫn chơi lại free không giới hạn).

| Nguồn thu | Coin |
|---|---|
| Lần đầu vào game | **150** (đúng một lần revive) |
| Thắng lần đầu level Easy / Normal / Hard / Super Hard | **10 / 15 / 30 / 50** |
| Đang có chuỗi thắng từ 3 trở lên | **+5** mỗi level |
| Xem quảng cáo ở màn thắng (từ Level 5) | **x2** toàn bộ coin của level đó, gồm cả thưởng chuỗi |
| Thanh thưởng Challenge mỗi ngày | tối đa **320** |
| Chơi lại level đã qua | 0 |

| Chi | Coin |
|---|---|
| Revive ở màn thua (Campaign, một lần mỗi ván) | **150** |
| Quay lại 1 nước | **60** |
| Đảo hàng | **100** |
| Búa | **100** |
| Vào thêm một ván Challenge sau 3 ván free | **20**, không tăng giá |

Quảng cáo x2 không áp dụng cho thanh thưởng Challenge (lý do ở mục 4).

Vì sao giá booster như vậy: đo cùng một thời điểm (ngay trước nước thua), bot Casual thắng lại được 28% nhờ Quay lại, 35% nhờ Đảo hàng, 38% nhờ Búa. Hai món sau ngang sức nên ngang giá.

## 2. Revive

**Luật (đã code):** trả board về lúc gần nhất còn thắng được (solver chứng minh), bàn tay chỉ một nước đúng, giữ nguyên Win Streak. Đồng hồ của Rival bắt đầu lại đầy đủ. Booster đã dùng sau thời điểm đó được trả lại lượt. Mỗi ván một lần.

Đo khoảng 16.000 ván thua của bot Casual trên 50 level:

| Cách cứu | Thắng lại được |
|---|---|
| Lùi đúng 1 nước (như Undo ở màn thua hiện nay) | 28% |
| Lùi về lúc còn thắng được | 48% |
| Lùi về lúc còn thắng được và chỉ một nước | **82%** |

**Không bán revive khi chỉ còn cách về đầu level** (16% ván thua của Casual, 26% của người yếu): bấm Retry được đúng board đó mà không mất coin. Khi ấy màn thua chỉ có Retry và Map như cũ.

Bán revive mà chỉ lùi 1 nước thì 43% số lần người chơi trả tiền để về một board **không còn đường thắng** (nếu không dùng thêm booster). Undo ở màn thua từng có đúng lỗi này. Đã sửa: nút Undo ở màn thua mờ đi khi lùi 1 nước không cứu được, trừ khi người chơi còn lượt Đảo hàng để cứu tiếp.

Challenge không có revive: một ván mới chỉ 20 coin, còn bán "chơi tiếp" ngay lúc vừa thua một chế độ trả coin là chỗ dễ bị coi là dụ gỡ.

## 3. Challenge: cách người chơi kiếm nhiều hơn số bỏ ra

Mở sau Level 10 như đang đề xuất.

1. Mỗi ngày 3 ván free, sau đó 20 coin một ván.
2. **Điểm của mọi ván trong ngày cộng dồn** vào một thanh thưởng. Chạm mốc nào nhận coin mốc đó.
3. Xong cả thanh: chơi free đến hết ngày để săn kỷ lục.
4. Hết ngày, điểm lẻ chưa đủ mốc kế tiếp được mang sang hôm sau.

| Tổng điểm trong ngày | 1.500 | 3.500 | 6.000 | 9.000 | 12.500 | 16.500 | 21.000 |
|---|---|---|---|---|---|---|---|
| Coin | 15 | 20 | 35 | 45 | 55 | 65 | 85 |

Lời mỗi ngày nếu chơi hết thanh (đã trừ tiền vào ván):

| Kiểu chơi | Điểm mỗi ván | Ván trả coin | Lời ròng | Phút chơi | Ngày bị lỗ |
|---|---|---|---|---|---|
| Yếu (chỉ săn combo) | 1.340 | 13 | +60 | 9 | 1% |
| Casual | 1.790 | 9 | **+140** | 16 | 0% |
| Cẩn thận | 2.680 | 5 | +220 | 15 | 0% |
| Giỏi | 3.820 | 3 | **+260** | 19 | 0% |

- Casual chỉ chơi 3 ván free lời khoảng 44 coin. Mỗi ván trả thêm lời trung bình 3–8 coin nữa, và phần lớn tiền nằm ở các mốc cuối.
- Người chơi yếu dừng giữa chừng thì lời ít hơn chỉ chơi free (14 so với 30 sau 6 ván trả coin). Điểm mang sang hôm sau bù lại phần này.
- Vì sao 20 coin: ở 30 coin, kiểu chơi yếu lỗ 99% số ngày; ở 40 coin, Casual lỗ 73% số ngày.

**Điều làm người chơi muốn thêm ván nữa:** luôn thấy còn bao nhiêu điểm tới mốc sau, không ván nào phí, chơi giỏi thì tốn ít ván trả tiền hơn, và mốc cuối trả nhiều nhất.

## 4. Quảng cáo x2 và độ chặt của cả hệ thống

Mô phỏng 2.000 người mỗi kiểu, 30 ngày, 12 lượt chơi Campaign mỗi ngày (giả định). Bảng dưới là người chơi Casual muốn revive mọi ván thua quan trọng: **đủ tiền trong bao nhiêu phần trăm số lần**.

| Xem quảng cáo x2 | Chỉ Campaign | Campaign và Challenge hết thanh |
|---|---|---|
| Không xem | 55% | 88% |
| Xem một nửa | **84%** | **97%** |
| Xem hết | 96% | 99% |

Bảng này đo lại bằng đúng luật revive trong game. Bản đề xuất đầu ghi 47/74/92% và 82/95/98%, vì khi đó revive còn được bán cả khi chỉ có thể về đầu level.

- Người không xem quảng cáo vẫn chơi được bình thường, vì chơi lại luôn free.
- Mỗi lần xem được trung bình 23 coin, hơn một vé Challenge.
- `tools/coin-economy` tự chấm 9 mục tiêu cân bằng, bộ số này **đạt 8, trượt 1**: người xem hết quảng cáo đủ tiền cho 96% số lần revive chỉ với Campaign, mục tiêu là tối đa 95%. Lệch 1 điểm và chỉ với người xem mọi quảng cáo, nên giữ nguyên bộ số đã duyệt. Xét lại khi làm Challenge.

**Vì sao phải giảm thưởng thắng.** Mức cũ 10/20/40/70 và chuỗi +10 được tính khi chưa có quảng cáo. Thêm x2 vào mức đó, chỉ cần xem một nửa số quảng cáo là riêng Campaign đã đủ cho 97% số lần revive, và Challenge mất lý do tồn tại.

**Không x2 thanh Challenge.** Lời mỗi ngày của Casual sẽ nhảy từ 140 lên 460 coin, tức ba lần revive mỗi ngày. Hệ số nhân đứng cạnh một khoản phí cũng dễ bị nhìn thành đặt cược.

**Chưa nên cho revive bằng quảng cáo.** Chỉ một lần mỗi ngày đã đưa mức 84% lên 98%, và lượng coin tiêu cho revive giảm 36%. Nếu vẫn muốn có thì phải giảm thưởng thắng thêm một lần nữa.

**Điểm yếu:**

- 50 level hết sau khoảng 6 ngày. Mỗi level chỉ trả coin một lần, nên quảng cáo x2 cũng **hết theo**: tối đa 46 lần xem trong cả đời một người chơi. Muốn có doanh thu quảng cáo lâu dài thì cần thêm level, hoặc một chỗ quảng cáo trong Challenge (gợi ý: xem để vào thêm một ván mỗi ngày, đáng giá 20 coin nên không làm lệch cân bằng).
- Sau Level 50, coin chỉ còn tiêu vào vé Challenge nên ví phình. Đến ngày 30, Casual có khoảng 5.000 coin, người giỏi khoảng 9.600.
- Người chơi yếu thua nhiều hơn hẳn, nên dù chơi hết thanh Challenge cũng chỉ đủ tiền cho 26% số lần muốn revive.

## 5. Tránh bị xếp là cờ bạc

Ranh giới cần nhớ: Apple có mục khai tuổi *Simulated Gambling* tính cả trò **đặt cược bằng tiền ảo không đổi ra tiền thật**. Dính vào là 13+ nếu thỉnh thoảng, 18+ nếu thường xuyên. Vì vậy "không rút được tiền" là chưa đủ, bản thân cơ chế không được là đặt cược.

| Làm | Không làm |
|---|---|
| Phí cố định cho một ván chơi | Cho chọn mức cược, x2, "được ăn cả ngã về không" |
| Thưởng theo tổng điểm, bảng thưởng hiện trước khi trả coin | Vòng quay, rương ngẫu nhiên, jackpot |
| Điểm cộng dồn, không mất | Thua một ván là mất trắng |
| Giá giữ nguyên sau khi thua | Tăng giá để gỡ, popup nạp tiền lúc vừa thua |
| Từ "Play", "Entry", "Reward" | Từ "bet", "stake", "win big", hình chip hay sòng bài |
| Coin chỉ dùng trong game | Đổi quà, đổi tiền, tặng hay bán giữa người chơi |

| Nguồn | Nói gì | Áp vào thiết kế này |
|---|---|---|
| [Google Play, Real-Money Gambling](https://support.google.com/googleplay/android-developer/answer/9877032?hl=en) | Cấm dùng tiền thật, kể cả vật phẩm mua bằng tiền, để giành phần thưởng có giá trị ngoài đời | Coin không có giá trị ngoài đời. Đừng bao giờ gắn quà thật |
| [Apple, age rating](https://developer.apple.com/help/app-store-connect/reference/app-information/age-ratings-values-and-definitions/) | *Simulated Gambling* như trên. *Contests* gồm thi đấu giành thứ hạng hoặc phần thưởng: 4+ nếu thỉnh thoảng, 13+ nếu thường xuyên | Chưa có đấu giữa người chơi. Thêm leaderboard có thưởng thì phải khai lại *Contests* |
| [Apple, Review Guidelines](https://developer.apple.com/app-store/review/guidelines/) 3.1.1 và 5.3 | Coin bán phải qua In-App Purchase và không được hết hạn; rương ngẫu nhiên bán lấy tiền phải công bố tỷ lệ | Coin không hết hạn. Không có rương |
| [AdMob, quảng cáo có thưởng](https://support.google.com/admob/answer/7313578) | Người chơi tự chọn xem và được báo trước phần thưởng; bỏ qua không bị phạt; thưởng chỉ dùng trong app, không chuyển nhượng, không đổi ra tiền; thưởng ngẫu nhiên phải báo tỷ lệ | x2 cố định, ghi rõ số coin nhận được. Không dùng vòng quay nhân x2 đến x5 |
| Nghị định 147/2024/NĐ-CP, Điều 57 ([tóm tắt](https://luatvietnam.vn/tin-van-ban-moi/quy-dinh-ve-vat-pham-ao-diem-thuong-trong-game-tu-25-12-2024-186-99885-article.html)) | Đơn vị ảo chỉ dùng trong game, đúng mục đích đã báo cáo, không quy đổi ngược | Đạt nếu giữ các luật trên. Mới đọc bản tóm tắt, chưa đọc văn bản gốc |

Đây là cách tôi đọc policy, không phải ý kiến pháp lý. Cần người phụ trách phát hành hoặc pháp chế xác nhận trước khi lên store, nhất là khi bắt đầu **bán coin**.

## 6. Luật chống lỗi và chống gian

- Trừ lượt hoặc coin ở **nước hợp lệ đầu tiên**, không trừ khi mới mở ván. Trước nước đó, thoát ra vào lại vẫn gặp đúng board cũ, nên không đổi board free được.
- Điểm vào thanh thưởng sau mỗi nước ổn định, giống Best Score. App bị tắt giữa ván không mất điểm.
- Ngày mới tính theo giờ máy và chỉ đi tới. Vặn lùi đồng hồ không mở ngày mới.
- Coin chỉ cộng ở run mặc định, không cộng ở Debug hay catalog thử.
- Revive và Undo không cộng thưởng thắng hai lần cho một level.

**Màn thắng có quảng cáo:**

- Cộng coin gốc và lưu **trước**, rồi mới hiện nút x2. Tắt app giữa quảng cáo vẫn còn coin gốc.
- Nút x2 ghi số coin thật (ví dụ "+15"). Nút Next Level hiện cùng lúc, rõ như nhau, không bắt chờ.
- Chỉ cộng phần x2 khi SDK báo đã xem xong, một lần cho mỗi level thắng.
- Không tải được quảng cáo hoặc mất mạng thì ẩn nút x2.
- Level 1–4 không có quảng cáo vì đang dạy cách chơi.

## 7. Đã làm và còn lại

**Đã code (29/12/2026) & cập nhật bố cục popup theo chuẩn puzzle (29/12/2026):**

- **Map:** số coin cạnh nút Settings.
- **Màn thắng (`WIN_01`):** giữ nguyên nhân vật, hào quang, bảng kết quả. Bỏ khung coin treo rời và nhãn streak; đưa thẳng `+Coin` vào nút xanh chính (`WIN_03`/`WIN_05`). Từ Level 5 có nút x2 màu hổ phách (`WIN_06`, gắn pill `AD` xanh dương + `+2x Coin`) nằm cạnh nút nhận coin, có sẵn số dư góc trên phải. Đóng quảng cáo sớm thì không mất gì và vẫn bấm lại được.
- **Màn thua — luồng 2 popup (`REVIVE_01` → `LOSE_01`):** khi có board đáng bán revive, hiện popup 1 (`Continue?`, `REVIVE_01`) gồm mục tiêu còn thiếu, lời mời quay về nước còn thắng và nút xanh `Play On` 150 coin (`LOSE_06`, mờ khi thiếu coin). Bấm `X` (`REVIVE_02`) hoặc nút Back để chuyển sang popup 2 (`YOU LOSE!`, `LOSE_01`) giữ nguyên nhân vật + bảng kết quả, bỏ nút Undo ở màn thua, chỉ giữ hàng nút `Try Again` + `Map`.
- **Hộp mua booster (`BUY_01`):** dùng khung `SET_01_PANEL` kèm thẻ kem bên trong (`UI_MODAL_INNER_CARD`), icon booster + nhãn `x1` góc dưới phải, mô tả luôn hiển thị (`BUY_01_TEXT`), dòng thiếu coin tách riêng (`BUY_01_SHORT`) và nút xanh ghi giá coin (`BUY_02`). Đồng hồ của Rival dừng khi hộp mua đang mở. Ô không có gì để làm (ví dụ Undo khi chưa đi nước nào) thì mờ và không bán.
- **Menu cho người thử:** trong Unity, `Supermarket Rush > Coins` để thêm 500, về 150 hoặc về 0.

Code ở `Core/Coins.cs` (giá, ví, revive), `UI/MobilePrototype.Coins.cs` (màn hình) và `Editor/CoinSmoke.cs` (test Play Mode). Mọi con số nằm trong `CoinRules`, simulator đọc thẳng từ đó. Coin lưu ở `rush.coin.v1`; coin và thứ vừa mua được lưu cùng một lần.

**Gắn SDK quảng cáo:** viết một lớp theo `IRewardedAds` (`Ready`, `Show`) rồi gán vào `MobilePrototype.Ads`. `Show` chỉ trả `true` khi SDK báo người chơi đã xem đủ. Không phải sửa màn thắng.

**Còn lại, theo thứ tự:**

1. Chơi thử Campaign rồi chỉnh số nếu cần.
2. Challenge: thanh thưởng, 3 ván free, vé 20 coin.
3. SDK quảng cáo: cần chọn SDK, xin đồng ý về dữ liệu người dùng và tài khoản quảng cáo của chủ dự án.
4. Về sau, chủ dự án quyết riêng: quảng cáo vào thêm ván Challenge, bán coin, món trang trí.

Không cần màn Shop ở V1.

## 8. Cần chủ dự án quyết

- Sau khi chơi thử: giữ hay chỉnh bộ số Campaign ở mục 1.
- Challenge: cách cộng dồn điểm ở mục 3 và giá vé 20 coin.
- SDK và tài khoản quảng cáo.
- Coin tiêu vào đâu sau Level 50.

CHƯA KIỂM CHỨNG: máy thật, quảng cáo thật, người chơi thật, tần suất họ chịu trả coin và chịu xem quảng cáo (đang giả định), thời lượng (tính 3,5 giây mỗi nước). Đo lại bằng [simulator](../tools/coin-economy/README.md).
