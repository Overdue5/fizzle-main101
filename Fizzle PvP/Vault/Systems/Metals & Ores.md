# Metals & Ores

#system

## Overview
23 mineable metals, weakest to strongest. Each one is a mining vein, an ore, an ingot and a row on the blacksmith (and tinker) material list. Armor made from a metal gets its AR bonus added to **every piece**; exceptional adds another +8 on top.

All numbers live in one table: `Scripts/Custom/Metals/Metals.cs`. Mining, smithing, smelting, resmelting, salvage, armor AR and `[ArmorShow` all read from it, so change a number there and everything follows. Vein weights and hues are the exceptions (see Files).

## Settings & numbers
| # | Metal | AR / piece | Mining & Smithing | Vein weight | Hue |
|---|---|---|---|---|---|
| 1 | Iron | +0 | 0 | 37.50 | 0 |
| 2 | Dull Copper | +2 | 35 | 13.50 | 0x973 |
| 3 | Shadow Iron | +4 | 40 | 10.50 | 0x966 |
| 4 | Copper | +6 | 45 | 8.50 | 0x96D |
| 5 | Bronze | +8 | 50 | 7.00 | 0x972 |
| 6 | Gold | +10 | 55 | 5.50 | 0x8A5 |
| 7 | Agapite | +12 | 60 | 4.25 | 0x979 |
| 8 | Verite | +14 | 65 | 3.25 | 0x89F |
| 9 | Valorite | +16 | 70 | 2.25 | 0x8AB |
| 10 | Ice | +18 | 73 | 1.75 | 1152 |
| 11 | Blackrock | +20 | 76 | 1.50 | 1175 |
| 12 | Mithril | +21 | 79 | 1.00 | 1560 |
| 13 | Bloodstone | +22 | 82 | 0.75 | 1398 |
| 14 | Molten | +23 | 85 | 0.60 | 2773 |
| 15 | Everboom | +24 | 86.5 | 0.52 | 2281 |
| 16 | Runic Steel | +25 | 88 | 0.45 | 2871 |
| 17 | Titansteel | +26 | 90 | 0.35 | 2825 |
| 18 | Solarite | +27 | 92 | 0.25 | 1593 |
| 19 | Kryptonite | +28 | 93 | 0.22 | 2253 |
| 20 | Aqualis | +29 | 94 | 0.20 | 2073 |
| 21 | Sacratus | +30 | 96 | 0.15 | 2974 |
| 22 | Soulsteel | +31 | 98 | 0.10 | 2930 |
| 23 | Void | +32 | 100 | 0.05 | 2070 |

**Rules**
- Example: a plate piece (base 40) is 40 AR in iron, 56 in valorite, 72 in void (regular quality).
- Vein weights add to 100.14; the engine scales them, so each real chance is a hair under its number.
- Every coloured vein has a 50% chance per dig of giving iron instead (`HarvestVein` fallback 0.5).
- Digging success runs from requirement − 40 (0%) to requirement + 40 (100%), so you have 50% at the requirement.
- Smelting: metals under 50 smelt like iron (difficulty 50); the rest need their requirement in Mining.
- Resmelt / salvage bag: need the requirement in Mining.
- Gargoyle's pickaxe elementals: stock ones up to valorite; every metal above valorite spawns a valorite elemental.
- Every ingot uses graphic **7151 (0x1BEF)** and can't be flipped; old ingots are fixed when the world loads (`BaseIngot.IngotID` in `Ingots.cs`).
- Weapons made from Ice and up get the same magic as valorite and blackrock (Vanquishing, Supremely accurate, Indestructible).

## Files
- `Scripts/Custom/Metals/Metals.cs`: the table (skill, AR, strength order).
- `Scripts/Misc/ResourceInfo.cs`: `CraftResource` enum, hues, names. **New metals are always appended after the last one**: the enum number is saved on every item, so inserting one in the middle would turn existing items into a different metal.
- `Scripts/Engines/Harvest/Mining.cs`: veins and their weights.
- `Scripts/Items/Resources/Blacksmithing/Ore.cs`, `Ingots.cs`: ore and ingot classes.
- `Scripts/Engines/Craft/DefBlacksmithy.cs`, `DefTinkering.cs`: material list.
- `Scripts/Custom/Menus/BlacksmithMenu.cs`: old-style menu ingot list and hues ([[Old-Style Menus]]).
- `Scripts/Items/Armor/BaseArmor.cs`, `Scripts/Items/Weapons/BaseWeapon.cs`, `Resmelt.cs`, `SalvageBag.cs`, `Scripts/Custom/AdminCommands/ArmorShow.cs` ([[Admin Tools]]).

## Known issues
- [ ] New metals have no granite of their own (stone mining is off on T2A, so plain granite is used).
- [ ] Mining carts, supply bags, BOD rewards and coloured anvils still only know the stock metals.
