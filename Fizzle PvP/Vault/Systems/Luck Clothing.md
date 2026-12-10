# Luck Clothing

#system #loot

## Overview
Luck is an AOS stat and does nothing on a T2A core, so Fizzle has its own. **Luck clothing** is ordinary clothing in **hue 68** that rolls a random **1–5% luck** when it's made. Each piece is named plainly, e.g. **luck bandana**, **luck fancy shirt** (no luck % in the name). Single-click shows `(decay: 10079 minutes)` above the name. Worn pieces add up, capped at **25%**, and the total shows as **Luck** on the character status window (`PlayerMobile.Luck`); it refreshes when a piece is put on or taken off. `[luck` also tells a player their total. A piece's own roll is visible to GMs with `[props` → `LuckBonus`.

**Status window:** to send the Luck field, the status packet is always type 4 (stock T2A sends type 3). Type 4 also carries fire/cold/poison/energy resists; pre-AOS these are always sent as **0** (worn gear still has AOS resist values that the core adds up, which showed as 40s, but T2A combat ignores them). It also carries weapon damage min–max and tithing points. Changed in `Server/Network/Packets.cs` (`MobileStatusExtended` and `MobileStatus`), so the core needs a rebuild (`run.bat` does it).

**Decay:** luck clothing uses the same decay as [[Wind Souls]] gear: it lasts **7 days** (`WindSoulConfig.GearDecayDays`) from when it's made, counts down in minutes, and crumbles when the time runs out ("Your shirt crumbles away on the wind."). GMs can change it with `[props` → `DecayEnd`.

Luck belongs to whoever gets the loot: the top damager with looting rights (a pet's or summon's damage counts for its owner). It's kept small on purpose:
- **Gold:** a luck% chance that the corpse gold is raised by 10–25%.
- **Weapons:** when a looted magic weapon is made, a luck% chance to roll its **damage level** twice and keep the better one, and the same, separately, for **accuracy**. See [[Loot Levels]].
- **Rare drops:** rare-drop chances are multiplied by (1 + luck%). At 25% luck a 4% drop becomes 5%. Used by [[Wind Souls]] (every drop roll) and [[Blackthorn's Army]] (the two-piece chance).

**Where it drops:** any monster with **10,000+ fame** has a 1% chance (2% at 20,000+ fame) to drop one random luck piece. Luck doesn't raise this chance.

**Pieces (18):** shirt, fancy shirt, doublet, tunic, surcoat, robe, cloak, kilt, skirt, long pants, short pants, bandana, skull cap, floppy hat, boots, sandals, body sash, half apron. Classes are `Luck` + the stock name (`LuckShirt`, `LuckRobe`…). `[add randomluckclothing` gives a random piece. GMs can set a piece's luck with `[props` → `LuckBonus`.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| `ClothingHue` | 68 | `LuckSystem` |
| `PieceMinLuck` – `PieceMaxLuck` | 1 – 5 % per piece | `LuckSystem` |
| `MaxLuck` | 25 % total | `LuckSystem` |
| `GoldBonusMinPct` – `GoldBonusMaxPct` | 10 – 25 % more gold (on a luck% chance) | `LuckSystem` |
| `DropMinFame` / `DropChance` | 10,000 / 1 % | `LuckSystem` |
| `DropHighFame` / `DropChanceHigh` | 20,000 / 2 % | `LuckSystem` |
| Weapon reroll | luck% chance, damage and accuracy separately | `LootPackEntry.Mutate` |
| Rare-drop boost | chance × (1 + luck/100) | `LuckSystem.Boost` |
| `Enabled` | true (off switch) | `LuckSystem` |
| Decay | 7 days (shared with wind soul gear) | `WindSoulConfig.GearDecayDays` |

## Files
- `Scripts/Custom/LuckClothing/LuckSystem.cs`: config, luck total, killer luck, gold bonus and clothing drops, labels, `[luck`.
- `Scripts/Custom/LuckClothing/LuckClothing.cs`: the 18 pieces and `RandomLuckClothing`.
- Status window: `Scripts/Mobiles/PlayerMobile.cs` (`Luck` returns worn luck pre-AOS), `Server/Network/Packets.cs` (status type 4).
- Hooks: `Scripts/Mobiles/BaseCreature.cs` (`OnBeforeDeath` calls `LuckSystem.OnLootGenerated`), `Scripts/Misc/LootPack.cs` (`GetLuckChance` returns luck % pre-AOS; weapon reroll in `Mutate`), `Scripts/Custom/Monsters/WindMonsters/WindSouls.cs` (`LuckRoll`), `Scripts/Custom/Monsters/BlackthornsArmy/BlackthornsArmy.cs`.

## Known issues
- [ ] Not tested in-game yet.
- [ ] Luck clothing can be dyed like normal clothing, so it may not stay hue 68.
