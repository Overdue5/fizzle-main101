# Loot Levels

#system

## Overview
Old-style (T2A) magic loot from `LootPack`. Creatures roll a number in each loot entry's range, and that number sets the item's level. Fizzle halves the chance of every level above 1, so Might/Force/Power/Vanquishing (and the matching accuracy, protection and durability levels) are rarer. A roll that loses the 50% check becomes level 1.

Levels: 1 Ruin / Accurate / Defense, 2 Might / Surpassingly / Guarding, 3 Force / Eminently / Hardening, 4 Power / Exceedingly / Fortification, 5 Vanquishing / Supremely / Invulnerability.

**Legendary Vanquishing** (Fizzle, weapons only): +14 damage (Vanquishing is +9). When a loot damage roll lands on Vanquishing, 33% of the time it becomes Legendary instead, so Legendary is half as common as Vanq. Only monster loot can make it; chests, quests and spawners top out at Vanquishing.

**Silver** and **Golden** (Fizzle, weapons only, monster loot only). A weapon whose damage roll isn't Vanquishing gets a second roll made the same way; if that lands on level 5 it becomes Golden 33% of the time, Silver otherwise. So Silver is about as common as Vanq and Golden as Legendary Vanq.
- **Silver**: Vanquishing damage (+9), +25% damage to undead monsters and NPCs (the old silver slayer list), hue **2337**, label "(silver)".
- **Golden**: Legendary Vanquishing damage (+14), 25% chance per hit of a **devastating blow** ("You deliver a devastating blow!", always the weapon's max damage + its damage level + 8) instead of the normal 3%, hue **2369**, label "(golden)".

Setting the level with `[props` paints the hue; changing it away clears that hue unless the weapon was re-dyed.

**No fire horns** (Fizzle): stock turned 1% of looted weapons into a Fire Horn, and Grimmoch Drummel dropped one 3% of the time. Both are removed; fire horns never drop from monsters (staff can still `[add` one).

**Luck** (Fizzle): the killer's luck % from [[Luck Clothing]] is a chance to roll a magic weapon's damage level twice and keep the better one, and the same, separately, for accuracy.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| `OldBonusKeepChance` | 50 (out of 100) chance a level above 1 is kept | `Scripts/Misc/LootPack.cs` |
| `LegendaryVanqChance` | 33 (out of 100) chance a Vanquishing loot roll becomes Legendary Vanquishing (and a Silver/Golden roll becomes Golden) | `Scripts/Misc/LootPack.cs` |
| `DamageLevelChance` | 70 (out of 100) chance a magic weapon gets a damage level (stock 60) | `Scripts/Misc/LootPack.cs` |
| `DamageKeepChance` | 60 (out of 100) chance a damage level above Ruin is kept, also used for the Silver/Golden roll (other properties use `OldBonusKeepChance` 50) | `Scripts/Misc/LootPack.cs` |
| `SilverGoldenLoot` | true: Silver and Golden can drop | `Scripts/Misc/LootPack.cs` |
| `SilverUndeadBonusPercent` | 25 (extra damage % vs undead) | `Scripts/Misc/CombatConfig.cs` (`[combat`) |
| `GoldenCriticalChance` | 0.25 (devastating blow chance with Golden; normal weapons 3%) | `Scripts/Misc/CombatConfig.cs` (`[combat`) |
| `SilverHue` / `GoldenHue` | 2337 / 2369 | `BaseWeapon` |
| Damage bonus | Ruin +1, Might +3, Force +5, Power +7, Vanq +9, Silver +9, Legendary Vanq +14, Golden +14 | `BaseWeapon.GetBaseDamage` |
| Weapon property chance | accuracy 80%, damage 70%, durability 40%, silver slayer 5% (does nothing: slayers are disabled, see [[Combat Config]]) | `LootPack.Mutate` |
| Armor property chance | protection 80%, durability 40% | `LootPack.Mutate` |
| Weapon turns into a FireHorn | 1% | `LootPack.Mutate` |
| Magic item type weights | armor 4, weapon 3, bow 1, shield 1, jewel 1 | `OldMagicItems` |

### Level odds per property (after the Fizzle halving)
| Roll range | Lv1 | Lv2 | Lv3 | Lv4 | Lv5 |
|---|---|---|---|---|---|
| 0–60 | 91% | 9.0% | — | — | — |
| 10–70 | 83% | 17% | — | — | — |
| 20–80 | 75% | 20% | 4.9% | — | — |
| 30–90 | 66% | 20% | 11% | 1.6% | — |
| 40–100 | 58% | 20% | 11% | 6.6% | 3.3% |
| 50–100 | 50% | 25% | 14% | 7.8% | 3.9% |
| 60–100 | 50% | 18% | 17% | 9.8% | 4.9% |
| 65–100 | 50% | 14% | 19% | 11% | 5.6% |
| 70–100 | 50% | 8.1% | 23% | 13% | 6.5% |
| 80–100 | 50% | — | 21% | 19% | 9.5% |

Damage levels use a 60% keep chance instead of 50%, so their Lv2–Lv5 odds are 1.2× the table above. For damage, Lv5 splits into Vanquishing (2/3) and Legendary Vanquishing (1/3). From an 80–100 roll a magic weapon is about 5.4% Vanq, 2.6% Legendary, 4.7% Silver and 2.3% Golden.

### Magic item rolls per creature tier
| Tier | Rolls (chance, range) |
|---|---|
| Poor | none |
| Meager | 1% 0–60, 0.2% 10–70 |
| Average | 5% 20–80, 2% 30–90, 0.5% 40–100 |
| Rich | 20% 60–100, 10% 65–100, 1% 70–100 |
| Filthy Rich | 33% 50–100, 33% 60–100, 20% 70–100, 5% 80–100 |
| Ultra Rich | 100% ×2 each at 40–100, 50–100, 60–100 |
| Super Boss | 100% ×3 each at 40–100, 50–100, 60–100, plus 1 at 70–100 |

## Files
- `Scripts/Misc/LootPack.cs`
- `Scripts/Items/Weapons/WeaponEnums.cs` (`WeaponDamageLevel.LegendaryVanq`, `Silver`, `Golden`)
- `Scripts/Items/Weapons/BaseWeapon.cs` (damage, save clamp, label)
- `Scripts/Custom/ItemName.cs` ("legendary vanquishing", "silver", "golden" label text)

## Known issues
- [ ] Treasure chests, treasure map chests and paragon chests set levels with their own code, so the halving doesn't apply to them.
