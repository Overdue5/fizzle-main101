# Paralysis

#system #spells #combat

## Overview
A paralyzed player can't move, but **can still cast** — on other players and on themselves. Casting does **not** free them.

The only ways out (besides the timer running out):
1. **Take damage from another player** — a weapon hit or a damage spell (Magic Arrow, Lightning, Explosion, an explosion potion they threw, etc.).
2. **Get hit by a spell cast by an NPC or monster** (Magic Arrow, Lightning, Flamestrike, Energy Bolt, etc.). Fields standing on the ground don't count, nor do your own pets and summons don't count, and monster melee hits and breath don't free you.
3. **Set off your own explosion potion** — throw it, let it blow in your backpack, or Magic Arrow one (on the ground in LOS, or in your pack, goes off at once). When it explodes you are freed, wherever it lands.

Things that **don't** free you: your own spells or potions hurting you, reflected spells, monster melee hits and breath, your own pet's or summon's spells, poison ticks, and non-damage spells (Clumsy, Weaken, Feeblemind, Curse, Mana Drain, Mana Vampire, Poison).

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Cast while paralyzed | Yes (Frozen still blocks) | `Spell.Cast` in `Scripts/Spells/Base/Spell.cs` |
| Damage that frees | from another player (`from.Player && from != this`), or spell damage from a creature that isn't your own pet/summon | `PlayerMobile.DamageBreaksParalysis` |
| NPC / monster spell damage | Frees (flag `PlayerMobile.SpellDamageInProgress`, set around damage in `SpellHelper.Damage`) | `Scripts/Spells/Base/SpellHelper.cs` |
| Poison ticks free | No (`PlayerMobile.SuppressParalysisBreak`) | `Scripts/Misc/Poison.cs` |
| Debuff spells free | No (removed `m.Paralyzed = false`) | `Scripts/Spells/*/Clumsy, Feeblemind, Weaken, Curse, ManaDrain, ManaVampire, Poison` |
| Magic Arrow → explosion potion | Detonates at once | `MagicArrowSpell.Target(BaseExplosionPotion)`, `BaseExplosionPotion.ArrowDetonate` |
| Own explosion potion goes off | Frees whoever set it off (thrown, in pack, or arrowed) | end of `BaseExplosionPotion.Explode` |
| Target-first cursor | Magic Arrow accepts explosion potions (`MagicArrowSpell.IsAcceptableTarget` override) | `Scripts/Spells/First/MagicArrow.cs` |
| Monsters | Unchanged: any damage frees them | `Mobile.DamageBreaksParalysis` default `true` |

## Files
- `Server/Mobile.cs` — new hook `virtual bool DamageBreaksParalysis( Mobile from )` used in `Damage`
- `Scripts/Mobiles/PlayerMobile.cs`
- `Scripts/Spells/Base/Spell.cs`, `Scripts/Spells/Base/SpellHelper.cs`
- `Scripts/Spells/First/MagicArrow.cs`
- `Scripts/Items/Skill Items/Magical/Potions/Explosion Potions/BaseExplosionPotion.cs`
- `Scripts/Misc/Poison.cs`
- Debuff spells listed above

Related: [[Spell Config]] · [[Potions]] · [[Sphere Style]]

## Known issues
- Dispel on yourself only works while polymorphed (drops the form). Otherwise "That cannot be dispelled." is expected, and Dispel never frees paralysis (not a damage spell).
- [ ] Not yet tested in game (needs a rebuild with `run.bat`)
