# Blackthorn's Army

#system

## Overview
Lord Blackthorn's soldiers: warriors, archers and mages in plate, **as strong as a dragon** (dragon stats, hit points, resists, fame and loot).

- **Warriors** hit with their weapon (broadsword, longsword, mace or war axe) and do **+50% extra damage**. They carry a **chaos shield** that never drops.
- **Archers** shoot a bow or crossbow and also do +50% extra damage. Bows take both hands, so they carry no shield.
- **Mages** cast spells with Magery and Eval Int 100–110 and 900–1000 mana. They carry a full **spellbook** in hand, which never drops, and a lootable **bag of reagents** (50 of each). They wear standard iron plate of **Guarding** (every piece), and the pieces they drop are Guarding too. Every mage also drops a **spellbook**: 50% full, 50% half (circles 1–4).

Warriors and archers each spawn in one random plate set. **Rusty plate** and **old copper plate** are the army's own armor, hue 1455, and can only be found on these soldiers. Copper plate and bronze plate are the normal Copper and Bronze metals.

**Armor drop on every kill**: 65% one random piece (helm, gorget, tunic, arms, gloves or legs) of the plate that soldier wore, 35% two different pieces. The worn gear itself is locked and never drops; the drops are fresh copies.

`[add BlackthornWarrior`, `[add BlackthornArcher`, `[add BlackthornMage`. Add a number to pick the set: 0 rusty, 1 old copper, 2 copper, 3 bronze.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| `TwoPieceChance` | 0.35 (else one piece, 65%) | `BlackthornArmor` |
| `WeaponDamageBonus` | 1.5 (weapon / bow damage +50%) | `BlackthornArmor` |
| `FullSpellbookChance` | 0.5 (else a half book, circles 1–4) | `BlackthornMage` |
| `RustyHue` / `OldCopperHue` | 1455 / 1455 | `BlackthornArmor` |
| Stats (all) | Str 796–825, Dex 86–105, Int 436–475, 478–495 hp, resists as a dragon, VirtualArmor 60, Fame 15,000 | `BlackthornSoldier` |
| Loot | LootPack.FilthyRich ×2 (same as a dragon) | `BlackthornSoldier` |
| Mage | Mana 900–1000, Magery / Eval Int / Meditation 100–110, melee 16–22 | `BlackthornMage` |

## Files
- `Scripts/Custom/Monsters/BlackthornsArmy/BlackthornsArmy.cs`

## Known issues
- [ ] Not tested in game yet. With dragon Str, the warriors' weapon damage plus 50% may hit very hard; tune `WeaponDamageBonus` if so.