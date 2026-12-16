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

## Veteran clothing
Ported from the Sphere `t_Vetaran_cloth` script. File: `Scripts/Custom/VeteranSystem/VeteranClothing.cs`. Not given out by anything yet: staff `[add veteranclothing` (a robe) or `[add veteranclothing "Kilt"` (any style by its list name).

- **Soulbound**: the first player to **wear** it owns it forever ("This veteran clothing is now soulbound to you."). After that only the owner can wear, lift, change, trade or be given it; others get *This is soulbound to Name.* Until it's worn anyone can hold, trade and restyle it, so staff can hand it out. Staff are exempt and can unbind it with `[set Owner null`.
- **Single-click** shows *(soulbound)* in place of *(blessed)* (also in the tooltip).
- **Double-click** opens the *Veteran Clothes* window (dark stone frame, see-through black, normal gump font): the piece in its own colour, its name and colour number, who it's soulbound to, **Equip** and **Change Style**. While it's worn it says to take it off first.
- **Change Style** is a plain list in three columns (gem button + name, the current style in gold) beside a preview of the piece, on two tabs: **Classic** (36) and **Elven & Samurai** (20). Picking a style changes it at once and redraws the window.
- **Change** keeps colour and owner; the name becomes *Veteran Kilt* etc.
- Blessed, never loses durability, can't be cut with scissors. **Only the veteran dye tubs can dye it** (any other tub: *Veteran clothing can only be dyed with a veteran dye tub.*), and once bound only its owner can dye it.
- The Sphere recolour windows were commented out in the original, so they aren't ported.

| Page | Styles |
|---|---|
| Change | Skirt, Robe, Bandana, Tricorne Hat, Skullcap, Feathered Hat, Wizard's Hat, Tall Straw Hat, Straw Hat, Cap, Wide-Brim Hat, Floppy Hat, Jester Hat, Jester Suit, Tunic, Doublet, Cloak, Half Apron, Kilt, Plain Dress, Fancy Dress, Long Pants, Short Pants, Fancy Shirt, Shirt, Deer Mask, Bear Mask, Deathshroud, Body Sash, Tribal Mask, Tribal Mask 2, Boots, Sandals, Shoes, Thigh Boots, Surcoat |
| Change 2 | Elven Robe, Female Elven Robe, Elven Pants, Elven Boots, Checkered Shirt, Kimono, Female Kimono, Kamishimo, Kasa, Hakama, Vest, Tattsuke-Hakama, Hakama-Shita, Obi, Bonnet, Orc Mask, Warrior Sandals, Warrior Boots, Full Apron, Cloak of Humility |

Item IDs and slots were checked against the client's `tiledata.mul`. *Cloak of Humility* has no named art in the 7.0.20 client, so it uses the unnamed cloak art 0x2B04 (a guess).

## Veteran dye tubs
Four dye tubs that each dye clothing one fixed colour and can't be re-dyed (like the stock black dye tub). File: `Scripts/Custom/VeteranSystem/VeteranDyeTubs.cs`. Not given out by anything yet: staff `[add` them.

| Tub | `[add` | Hue |
|---|---|---|
| veteran black dye tub | `veteranblackdyetub` | 1 (pure black; hue 0 means "no colour", so it would dye things back to plain) |
| veteran snow dye tub | `veteransnowdyetub` | 1150 |
| veteran ice dye tub | `veteranicedyetub` | 1152 |
| veteran fire dye tub | `veteranfiredyetub` | 2773 |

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
