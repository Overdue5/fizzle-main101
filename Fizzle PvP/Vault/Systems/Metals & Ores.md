# Metals & Ores

#system

## Overview
27 mineable metals, weakest to strongest. Each one is a mining vein, an ore, an ingot and a row on the blacksmith (and tinker) material list. Armor made from a metal gets its AR bonus added to **every piece**; exceptional adds another +8 on top.

All numbers live in one table: `Scripts/Custom/Metals/Metals.cs`. Mining, smithing, smelting, resmelting, salvage, armor AR and `[ArmorShow` all read from it, so change a number there and everything follows. Vein weights and hues are the exceptions (see Files).

## Settings & numbers
| # | Metal | AR / piece | Mining & Smithing | Vein weight | Hue |
|---|---|---|---|---|---|
| 1 | Iron | +0 | 0 | 28.70 | 0 |
| 2 | Dull Copper | +2 | 35 | 13.50 | 0x973 |
| 3 | Shadow Iron | +4 | 40 | 10.50 | 0x966 |
| 4 | Copper | +6 | 45 | 8.50 | 0x96D |
| 5 | Bronze | +8 | 50 | 7.00 | 0x972 |
| 6 | Gold | +10 | 55 | 5.50 | 0x8A5 |
| 7 | Snow | +11 | 57.5 | 4.85 | 1153 |
| 8 | Agapite | +12 | 60 | 4.25 | 0x979 |
| 9 | Verite | +14 | 65 | 3.25 | 0x89F |
| 10 | Valorite | +16 | 70 | 2.25 | 0x8AB |
| 11 | Acid | +17 | 71.5 | 2.00 | 1272 |
| 12 | Ice | +18 | 73 | 1.75 | 1152 |
| 13 | Blackrock | +20 | 76 | 1.50 | 1175 |
| 14 | Fire | +21 | 77.5 | 1.25 | 1185 |
| 15 | Mithril | +22 | 79 | 1.00 | 1560 |
| 16 | Bloodstone | +23 | 82 | 0.75 | 1398 |
| 17 | Molten | +24 | 85 | 0.60 | 2773 |
| 18 | Bastile | +25 | 86 | 0.56 | 1559 |
| 19 | Everboom | +26 | 86.5 | 0.52 | 2281 |
| 20 | Runic Steel | +27 | 88 | 0.45 | 2871 |
| 21 | Titansteel | +28 | 90 | 0.35 | 2825 |
| 22 | Solarite | +29 | 92 | 0.25 | 1593 |
| 23 | Kryptonite | +30 | 93 | 0.22 | 2253 |
| 24 | Aqualis | +31 | 94 | 0.20 | 2073 |
| 25 | Sacratus | +32 | 96 | 0.15 | 2974 |
| 26 | Soulsteel | +33 | 98 | 0.10 | 2930 |
| 27 | Void | +34 | 100 | 0.05 | 2070 |

**Rules**
- Ore spots are 1×1 tiles: each tile has its own fixed metal (by location), so step one tile for a new spot. Each holds 10–34 ore and respawns in 10–20 min. Was 8×8 areas.
- Each dig takes 1–3 swings before it resolves, each with the dig animation and sound: 1 swing 25%, 2 swings 37.5%, 3 swings 37.5%. Random, not skill based (`EffectCounts` in `Mining.cs`, 1.6 s per swing). Was always 1.
- Example: a plate piece (base 40) is 40 AR in iron, 56 in valorite, 74 in void (regular quality).
- Vein weights must add to exactly 100. The engine does not scale them: anything past 100 can never be picked (Void could not be mined until 2026-12-02). Iron was trimmed 37.50 → 37.36.
- Every coloured vein has a 10% chance per dig of giving iron instead (`HarvestVein` fallback 0.1, was 0.5). Below the requirement you always get iron.
- Digging success runs from the requirement (0%) to 100 skill (100%), so a GM always succeeds (ImagineNation). Was requirement − 40 to + 40.
- Smelting: metals under 50 smelt like iron (difficulty 50); the rest need their requirement in Mining.
- Resmelt / salvage bag: need the requirement in Mining.
- Gargoyle's pickaxe elementals: stock ones up to valorite (Snow spawns a golden elemental); every metal above valorite spawns a valorite elemental.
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
