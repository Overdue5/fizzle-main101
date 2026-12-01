# Loot Levels

#system

## Overview
Old-style (T2A) magic loot from `LootPack`. Creatures roll a number in each loot entry's range, and that number sets the item's level. Fizzle halves the chance of every level above 1, so Might/Force/Power/Vanquishing (and the matching accuracy, protection and durability levels) are rarer. A roll that loses the 50% check becomes level 1.

Levels: 1 Ruin / Accurate / Defense, 2 Might / Surpassingly / Guarding, 3 Force / Eminently / Hardening, 4 Power / Exceedingly / Fortification, 5 Vanquishing / Supremely / Invulnerability.

**Legendary Vanquishing** (Fizzle, weapons only): +14 damage (Vanquishing is +9). When a loot damage roll lands on Vanquishing, 33% of the time it becomes Legendary instead, so Legendary is half as common as Vanq. Only monster loot can make it; chests, quests and spawners top out at Vanquishing.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| `OldBonusKeepChance` | 50 (out of 100) chance a level above 1 is kept | `Scripts/Misc/LootPack.cs` |
| `LegendaryVanqChance` | 33 (out of 100) chance a Vanquishing loot roll becomes Legendary Vanquishing | `Scripts/Misc/LootPack.cs` |
| Damage bonus | Ruin +1, Might +3, Force +5, Power +7, Vanq +9, Legendary Vanq +14 | `BaseWeapon.GetBaseDamage` |
| Weapon property chance | accuracy 80%, damage 60%, durability 40%, silver slayer 5% | `LootPack.Mutate` |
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

For damage, Lv5 splits into Vanquishing (2/3) and Legendary Vanquishing (1/3): from an 80–100 roll a magic weapon is about 3.8% Vanq and 1.9% Legendary.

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
- `Scripts/Items/Weapons/WeaponEnums.cs` (`WeaponDamageLevel.LegendaryVanq`)
- `Scripts/Items/Weapons/BaseWeapon.cs` (damage, save clamp, label)
- `Scripts/Custom/ItemName.cs` ("legendary vanquishing" label text)

## Known issues
- [ ] Treasure chests, treasure map chests and paragon chests set levels with their own code, so the halving doesn't apply to them.
