# Ethereal Mounts

#system

## Overview
Only **six** ethereal mounts exist on Fizzle. Each statue is named plainly ("Ethereal Horse", no "Statuette", no "Veteran Reward"), with a **(soulbound)** tag above the name on single-click (and in the tooltip); donation ethereals still say *Donation Ethereal*. The **statue keeps the see-through ethereal hue** (0x4001) the mount has when ridden; older plain statues get it on load. Double-click to mount. The summon takes 2 s as stock, but **you can keep walking while it summons** (it doesn't freeze you).

**Soulbound.** Every ethereal binds to the first player who picks it up, double-clicks it, or gets it in their backpack ("This ethereal is now soulbound to you."). After that only the owner can lift it, ride it or receive it: others get *"This ethereal is soulbound to Name."*, and it can't be secure-traded or dropped on another player. Staff are exempt and can unbind with `[set Owner null`. Saved in `EtherealMount` (save version 4; older statues load unbound and bind on next pickup).

| Mount | Class | Statue | Mounted |
|---|---|---|---|
| Ethereal Horse | `EtherealHorse` | 0x20DD | 0x3EAA |
| Ethereal Llama | `EtherealLlama` | 0x20F6 | 0x3EAB |
| Ethereal Ostard | `EtherealOstard` | 0x2135 | 0x3EAC |
| Ethereal Zostrich | `EtherealZostrich` (new) | 0x2136 (red frenzied ostard) | 0x3EA4 |
| Ethereal Polarbear | `EtherealPolarBear` (new, replaces `RideablePolarBear`) | 0x20E1 | 0x3EC5 |
| Ethereal Beetle | `EtherealBeetle` | 0x260F | 0x3E97 |

Removed: Ridgeback, Unicorn, Ki-Rin, Swamp Dragon, Rideable Polar Bear, Cu Sidhe, Hiryu, Reptalon, Charger of the Fallen. None were in the world save when they were removed. The four kept stock classes keep their names so existing statues still load.

Also updated: the `[add` menu's Ethereal Mounts list (`Data/objects.xml`), the Test Center bank bag (`CharacterCreation.cs`), the stock veteran rewards (disabled on Fizzle; `RewardSystem.cs`), and Tokuno pigments (Charger removed).

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Names | `DefaultName` on each class | `Ethereals.cs` |
| Soulbound owner | `Owner` ([props, GM) | `EtherealMount` |
| Move while summoning | `BlocksMovement` = `false` | `EtherealSpell` |

## Files
- `Scripts/Custom/Mounts/Ethereal/Ethereals.cs` (moved from `Scripts/Mobiles/Animals/Mounts/Ethereals.cs`, which was deleted)
- `Data/objects.xml`, `Scripts/Misc/CharacterCreation.cs`, `Scripts/Engines/VeteranRewards/RewardSystem.cs`, `Scripts/Engines/Treasures of Tokuno/BasePigmentsOfTokuno.cs`

## Known issues
- [x] Zostrich is the red frenzied ostard (0x2136 / 0x3EA4).
