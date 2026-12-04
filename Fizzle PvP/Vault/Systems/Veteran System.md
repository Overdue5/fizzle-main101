# Veteran System

#system

Playtime ranks based on `PlayerMobile.GameTime` (already saved). Playtime also pays [[#Veteran coins]]. The rank shows above the name on single-click:
```
[Veteran]
Gavin
```
**Players:** `[veteran`, `[rank` or `[playtime` opens a gump with your rank, a progress bar and the ladder.

| Rank | Hours | Hue |
|---|---|---|
| Newbie | 0 | grey 0x3B2 |
| Novice | 15 | light blue 0x59 |
| Seasoned | 30 | green 0x3F |
| Veteran | 60 | yellow 0x35 |
| Superior Player | 100 | orange 0x2B |
| Legendary Player | 250 | red 0x21 |
| Elite Player | 500 | gold 0x501 |

| Setting | Default |
|---|---|
| Enabled | true |
| ShowForStaff | false |
| BroadcastRankUps (announce to everyone) | true |
| CheckInterval | 1 minute |

Code: `Scripts/Custom/VeteranSystem/`. Change the ladder in the `Ranks` array.

## Veteran coins
`VeteranCoins.cs`. Item `VeteranCoin` ("veteran coins"): gold graphic 0xEED, hue **1266**, stackable. Not gold, so vendors and gold totals ignore it. `[add VeteranCoin <amount>` for staff.
| Setting | Value |
|---|---|
| Pay | **10 coins per full hour** of playtime (`CoinsPerHour`) |
| Checked | every minute for online players, and on login |
| Paid to | bank box. Tops up any existing stack anywhere in the bank (any bag) first, then starts new stacks in the bank; 60,000 per stack |
| Message | "Thank you for your support! You have been rewarded N veteran coins, placed in your bank!" (hue 1266) |
| Sound | gold coin drop (0x2E6) plays with the message |
| Saved | hours already paid per character in `Saves/World/VeteranSystem/CoinHours.bin` |
| Start | a character seen for the first time starts from their current playtime, so only hours played after the update pay |
