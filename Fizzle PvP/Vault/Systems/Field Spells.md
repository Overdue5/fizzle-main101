# Field Spells

#system #spells

## Overview
Fixed durations for every wall/field spell, caster immunity to their own harmful fields, and a "top field wins" rule so fields don't stack.

- **Your own field can't hurt you.** Fire, Poison and Paralyze Field never affect the player who cast them (walking in or standing in).
- **Whoever's field is on top wins.** A new field tile is always placed over any existing field tile (any of the five spells) and removes it. If you cast your field on top of an enemy's, his is gone on those tiles: you walk through freely and he is affected. Parts of his field you didn't cover still work. Fields never stack.
- **Fields hit blue players.** Fire, Poison and Paralyze Field affect innocents too (stock RunUO skipped them unless the caster had 5+ kills). Guildmates, allies, party members and your own pets are still safe. Hitting a blue makes you criminal.
- Paralyze Field only triggers when someone walks onto it (stock); Fire and Poison also tick on anyone standing in them.
- Energy Field and Wall of Stone are replaced by a newer field on top too.
- **Fields can be cast in guarded towns** (`FieldRules.AllowInTown`, true): all five field spells skip the stock "You cannot cast this in town!" check, both when the cast starts (`GuardedRegion.OnBeginSpellCast` asks `FieldRules.IsTownFieldSpell`) and at the target (`FieldRules.CheckTown`). Blade Spirits and Energy Vortex are allowed through [[Town Guards]] (TownSummons); Meteor Swarm, Chain Lightning, Mass Curse and Earthquake are still blocked in town.
- **Field in town is criminal** (`FieldRules.FieldInTownIsCriminal`, true): casting Wall of Stone, Fire, Poison, Paralyze or Energy Field so that any tile lands inside a guarded town makes the caster criminal at once, even if they cast from outside the town. Fields laid entirely outside towns are free.
- **Town field crime** (`FieldRules.TownFieldCrime`, true): in a guarded town, if any of your fields is cast onto someone standing there (Wall of Stone skips occupied tiles, so in practice Fire, Poison, Paralyze and Energy Field), or someone steps onto your field (Fire, Poison, Paralyze once visible; Energy Field and Wall of Stone when the move is allowed), and that person is **innocent (blue) to you**, you become criminal. Allies, guild enemies, greys, reds, your party and yourself never count. Fire/Poison/Paralyze already flagged you anywhere through the harmful hit; this adds Wall of Stone and Energy Field and the cast-on case.

## Settings & numbers
| Spell | Duration | Length | Caster / party / guild immune | Replaced by newer field on top |
|---|---|---|---|---|
| Wall of Stone | 45 s | 4 tiles | n/a | Yes |
| Fire Field | 30 s | 4 tiles | Yes | Yes |
| Poison Field | 30 s | 4 tiles | Yes | Yes |
| Paralyze Field | 30 s | 4 tiles | Yes | Yes |
| Energy Field | 30 s | 4 tiles | n/a | Yes |

- Length is `FieldRules.FieldLength`: 4 tiles in total, whichever way the field faces (the tile you target, 1 on the west/north side, 2 on the east/south side). All tiles appear the instant the spell lands.
- Layout (`FieldRules.GetLine`): no per-tile line-of-sight check. Each side follows the ground up/down by up to 10 Z and stops only at solid terrain or a wall. Wall of Stone skips tiles with someone on them and carries on.
- Placing on top: field tiles have `BlocksFit => !FieldRules.IgnoreFieldFit`, so they don't block a new field being laid over them. All five tile classes implement `IFieldTile`.

Durations are `FieldRules.WallOfStoneDuration` and `FieldRules.FieldDuration` (no longer based on Magery). A tile is replaced as it appears, and only tiles within 10 Z of it are touched.

## Files
- `Scripts/Custom/FieldRules/FieldRules.cs` — durations, length, `IFieldTile`, `GetLine`, `ReplaceUnder`
- `Scripts/Spells/Base/SpellHelper.cs` — `ValidIndirectTarget( from, to, hitInnocents )`
- `Scripts/Spells/Fourth/FireField.cs`
- `Scripts/Spells/Fifth/PoisonField.cs`
- `Scripts/Spells/Sixth/ParalyzeField.cs`
- `Scripts/Spells/Seventh/EnergyField.cs`
- `Scripts/Spells/Third/WallOfStone.cs`

Related: [[Paralysis]] · [[Spell Config]] · [[Sphere Style]]

## Known issues
- [x] Running into Wall of Stone played the walk animation and rubber-banded. Fixed by the owner outside the scripts; the tiledata wall-picker experiment was reverted.
- [ ] Not yet tested in game
- Walls/fields loaded from a world save still use the stock 10 s / 5 s leftover timers (only matters across a restart).
