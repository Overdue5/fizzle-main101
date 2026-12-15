# Reward Vendors

#system

## Overview
Krazeykow's **[RC2] Rewards System** (v1.0.1), taken from Imagine Nation. Staff build reward stones or reward NPCs in game. Each one has its own currency and its own reward list. Nothing is hardcoded.

- `[add StoneRewardVendor`: a reward stone (default name "Stone Vendor"). Rename it with `[props`.
- `[add MobileRewardVendor`: a reward NPC. It is also a banker until `IsBanker` is set to false. Players can say "vendor buy" or use the context menu.
- Staff (above GameMaster) who double-click either one get the **Control Panel** and the **World Vendors** list. Players get the shop.

### Control Panel
| Button | What it does |
|---|---|
| Manage Rewards | Player view with Options / Delete on every reward, plus stock and buy counts |
| Add Item or Container | Target any item to copy it as a reward. All of its properties are copied, and containers are copied with their contents. Then set name, cost, description and optional restock |
| Target Payment Source | Pick a radio button, type a name if needed, then target |
| Get All Displays | (NPC only) A box of Exhibit items: a clickable mirror of each reward for building a reward room |
| Menu list | `JewlRewardGump` (default for stones) or `ClassicVendorGump` (default for NPCs, the normal buy window; NPC only) |
| World Vendors | Lists every reward vendor, with Go To and Copy Vendor (copy another vendor's rewards and currency here) |

### Currency (how players pay)
| Mode | How to set | Takes from |
|---|---|---|
| Gold | Default | Backpack, then bank |
| Consume Item | Radio "Consume Item", target an item (e.g. a token) | That item type in backpack, then bank |
| Property | Radio "[props Name", type an int property name, target yourself or an item | The player's own property, or the total of that property across matching items in pack and bank (e.g. `Charges`) |
| XML Attachment | Radio "XML Attachment", type the attachment class name (case-sensitive), target a player or item, pick an int property | An XmlSpawner attachment value, e.g. `XmlQuestPoints` points |

### Restock (optional, per reward)
Available count, optional maximum, restock rate (hours / minutes), and the amount added per cycle. If the rate is 0, the reward is "Limited" and never restocks.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Stone graphic | `0xEDC` | `StoneRewardVendor` constructor |
| Use range (NPC) | 4 tiles, needs line of sight | `MobileRewardVendor.OnDoubleClick` |
| Staff controls | AccessLevel above GameMaster | `MenuUploader.Display`, `ViewItemGump` |
| Items per menu page | 4 | `JewlRewardGump.AddEntryControl` |

## Files
- `Scripts/Custom/Rewards/RC2RewardsSystem/RC2RewardsSystem.cs` (unchanged from Imagine Nation: `Scripts/Custom/Adds/Mobiles/CC Vendor/[RC2] Rewards System - XML Attachments .cs`)
- Needs XmlSpawner2 (`Scripts/Custom/XmlSpawner2`)

## Known issues
- [ ] Restock time is not saved. `LastRestock` resets to the current time on every restart, so frequent restarts delay restocks.
- [ ] A stone vendor keeps a hidden "Display Container" 10 Z under itself. Don't delete it, or item display breaks.
- [ ] Types are in the global namespace (`Currency`, `Reward`, `Storage`, `Exhibit`, `InfoGump`, `ItemClone`), so they can clash with future scripts.
